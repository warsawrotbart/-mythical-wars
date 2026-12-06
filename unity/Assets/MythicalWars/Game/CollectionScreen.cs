using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Saves;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // All the cards of the data with filters and the decks on the right, as the web deck editor (deckgame.js:430-446).
    internal static class CollectionScreen
    {
        private const float FilterHeight = 56;
        private const float FilterSize = 26;
        private const float HintTime = 4.2f;

        private static readonly (string Text, CardClass? Class, float X, float Width)[] ClassFilters =
        {
            ("Все классы", null, 60, 163),
            ("Воин", CardClass.Warrior, 231, 110),
            ("Чернокнижник", CardClass.Warlock, 349, 206),
            ("Некромант", CardClass.Necromancer, 563, 162),
            ("Хранитель леса", CardClass.ForestKeeper, 733, 229),
            ("Чародей", CardClass.Sorcerer, 970, 130),
            ("Нейтральные", CardClass.Neutral, 1108, 202)
        };

        private static readonly (string Text, CardType? Type, float X, float Width)[] TypeFilters =
        {
            ("Все типы", null, 60, 136),
            ("Существа", CardType.Creature, 204, 139),
            ("Заклинания", CardType.Spell, 351, 150),
            ("Оружие", CardType.Weapon, 509, 120)
        };

        // From and to, both included; a card without a cost is hidden by any range.
        private static readonly (string Text, int From, int To, float X, float Width)[] CostFilters =
        {
            ("Любая цена", int.MinValue, int.MaxValue, 651, 158),
            ("0–2", 0, 2, 817, 66),
            ("3–5", 3, 5, 891, 66),
            ("6+", 6, int.MaxValue, 965, 66)
        };

        public static void Show(RectTransform stage, BattleArt art, CardData data, SaveStore store, Action onBack)
        {
            Backdrop.Create(stage, art);
            Ui.Panel("Shade", stage, null, new Color32(10, 9, 9, 230), 0, 0, Ui.Width, Ui.Height);
            Ui.Title("Title", stage, CardLocalization.Text("Коллекция", "Калекцыя", "Kolekcja", "Collection"), 72, 60, 20, 800, 96).alignment = TextAlignmentOptions.Left;
            Ui.Line(stage, 20, 118, 1300);
            var cardsPage = Ui.Rect("Cards page", stage, 0, 0, Ui.Width, Ui.Height);
            var heroesPage = Ui.Rect("Heroes page", stage, 0, 0, Ui.Width, Ui.Height);
            ShowHeroes(heroesPage, art, data);
            heroesPage.gameObject.SetActive(false);
            Choice(stage, art, 48, new[]
            {
                (CardLocalization.Text("Карты", "Карты", "Karty", "Cards"), 930f, 170f),
                (CardLocalization.Text("Герои", "Героі", "Bohaterowie", "Heroes"), 1110f, 200f)
            }, index =>
            {
                cardsPage.gameObject.SetActive(index == 0);
                heroesPage.gameObject.SetActive(index == 1);
            });
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 32, 60, 1008, 240, 60, onBack);
            stage = cardsPage;
            var cards = data.Cards.OrderBy(card => card, DeckRules.Order).ToList();
            // What the search looks in, as the web: name, ID and keywords.
            var texts = cards.Select(card => (CardLocalization.Title(card) + " " + card.CardId + " " + (card.Keywords ?? "")).ToLowerInvariant()).ToList();
            var grid = CardGrid.Create(stage, art);
            var count = Ui.Text("Count", stage, "", 28, 320, 1008, 300, 60, Ui.Gold, TextAlignmentOptions.Left);
            var hint = Ui.Text("Hint", stage, "", 26, 640, 1008, 680, 60, Ui.Amber, TextAlignmentOptions.Left);
            CardClass? cardClass = null;
            CardType? type = null;
            var cost = CostFilters[0];
            var search = "";
            DeckEditor editor = null;
            void Apply()
            {
                var shown = new List<CardDefinition>();
                for (var i = 0; i < cards.Count; i++)
                {
                    var card = cards[i];
                    // An open deck of the player shows only the cards its class may take.
                    if (editor?.ClassId != null && !DeckRules.AllowedForClass(card, editor.ClassId))
                        continue;
                    if (cardClass.HasValue && card.Class != cardClass)
                        continue;
                    if (type.HasValue && card.Type != type)
                        continue;
                    if (cost.From != int.MinValue && (!card.CostValue.HasValue || card.CostValue < cost.From || card.CostValue > cost.To))
                        continue;
                    if (search.Length > 0 && !texts[i].Contains(search))
                        continue;
                    shown.Add(card);
                }
                grid.Show(shown);
                count.text = CardsText(shown.Count);
            }
            var classButtons = Choice(stage, art, 136, ClassFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList(), index =>
            {
                cardClass = ClassFilters[index].Class;
                Apply();
            });
            Choice(stage, art, 202, TypeFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList(), index =>
            {
                type = TypeFilters[index].Type;
                Apply();
            });
            Choice(stage, art, 202, CostFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList(), index =>
            {
                cost = CostFilters[index];
                Apply();
            });
            var field = Ui.Input("Search", stage, 1050, 202, 260, FilterHeight, 22,
                CardLocalization.Text("Название или ID…", "Назва або ID…", "Nazwa lub ID…", "Name or ID…"), 40);
            field.onValueChanged.AddListener(text =>
            {
                search = text.ToLowerInvariant();
                Apply();
            });
            // The classes a deck cannot take are closed; a chosen one of them gives way to all classes.
            void OnDeck()
            {
                var foreign = false;
                for (var i = 0; i < ClassFilters.Length; i++)
                {
                    var closed = editor.ClassId != null && Foreign(ClassFilters[i].Class, ClassFilters[i].Text, editor.ClassId);
                    classButtons[i].interactable = !closed;
                    // A closed button fades: the tint of a disabled button is lost on the dark plate.
                    if (!classButtons[i].TryGetComponent<CanvasGroup>(out var group))
                        group = classButtons[i].gameObject.AddComponent<CanvasGroup>();
                    group.alpha = closed ? .35f : 1;
                    foreign |= closed && cardClass == ClassFilters[i].Class;
                }
                if (foreign)
                    classButtons[0].onClick.Invoke();
                else
                    Apply();
            }
            editor = new DeckEditor(stage, art, data, store, text => Tell(hint, text), OnDeck, grid.Refresh);
            grid.Copies = editor.Copies;
            grid.Refused = editor.Refused;
            grid.Clicked = card =>
            {
                if (editor.ClassId != null)
                    editor.Add(card);
                else
                    CardZoom.Show(stage, art, card);
            };
            grid.RightClicked = card => CardZoom.Show(stage, art, card);
            Apply();
        }

        private static void ShowHeroes(RectTransform page, BattleArt art, CardData data)
        {
            var decks = data.Decks
                .GroupBy(deck => (Name: deck.HeroName ?? data.Heroes.FirstOrDefault(hero => hero.Class == deck.Class)?.Name,
                    Profile: GameBootstrap.SelectionProfile(deck), deck.Class))
                .Where(group => !string.IsNullOrEmpty(group.Key.Name))
                .OrderBy(group => group.Key.Name, StringComparer.CurrentCulture).ToList();
            string DisplayName(int index) => decks[index]
                .Select(deck => DeckScreen.Presentation(art, deck.DeckId).Name)
                .FirstOrDefault(name => !string.IsNullOrEmpty(name)) ?? decks[index].Key.Name;
            RectTransform selected = null;
            void Select(int index)
            {
                if (selected != null)
                {
                    selected.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(selected.gameObject);
                }
                var group = decks[index];
                var deck = group.First();
                var heroClass = deck.Class;
                selected = Ui.Rect("Hero details", page, 650, 144, 1200, 814);
                Ui.Window("Hero panel", selected, art["Board/panel"], 0, 0, 1200, 814);
                var portrait = Ui.Image("Hero portrait", selected, HeroArt.BattlePortrait(art, group.Key.Name, heroClass, true), 44, 75, 320, 320);
                portrait.preserveAspect = true;
                Ui.Title("Hero name", selected, DisplayName(index), 47, 400, 55, 755, 84).alignment = TextAlignmentOptions.Left;
                for (var period = 0; period < 2; period++)
                {
                    var day = period == 0;
                    var battle = BattleEngine.Create(data, deck, deck, new BattleOptions
                    {
                        Seed = 1, FirstPlayer = 0, Hour = day ? 12 : 0,
                        HeroNames = new[] { group.Key.Name, group.Key.Name },
                        HeroProfiles = new[] { group.Key.Profile, group.Key.Profile }
                    });
                    var power = battle.HeroPower(0);
                    var y = 172 + period * 285;
                    Ui.Window("Power panel", selected, art["Board/panel"], 395, y, 754, 257);
                    var icon = Ui.Image("Power icon", selected, HeroArt.BattlePower(art, power.Id, heroClass, day), 421, y + 32, 86, 86);
                    icon.preserveAspect = true;
                    var periodName = day ? CardLocalization.Text("День", "Дзень", "Dzień", "Day")
                        : CardLocalization.Text("Ночь", "Ноч", "Noc", "Night");
                    Ui.Text("Period", selected, periodName, 25, 532, y + 16, 580, 40, Ui.Gold, TextAlignmentOptions.Left);
                    var name = power.Id == HeroPowerId.Unavailable
                        ? CardLocalization.Text("Сила не утверждена", "Сіла не зацверджана", "Moc niezatwierdzona", "Power not approved")
                        : CardLocalization.HeroPowerName(power.Name) + " · " + power.Cost + " " + CardLocalization.Text("маны", "маны", "many", "mana");
                    Ui.Title("Power name", selected, name, 34, 532, y + 54, 580, 57).alignment = TextAlignmentOptions.Left;
                    var description = Ui.Text("Power description", selected, BattleScreen.PowerDescription(power.Id, battle.State.Cards),
                        27, 532, y + 118, 580, 108, Ui.Pale, TextAlignmentOptions.TopLeft);
                    description.enableAutoSizing = true;
                    description.fontSizeMin = 20;
                    description.fontSizeMax = 27;
                }
            }

            var frames = new List<Image>();
            for (var index = 0; index < decks.Count; index++)
            {
                var choice = index;
                var button = Ui.Button("Hero", page, art["Board/panel"], Ui.Dark, DisplayName(index),
                    30, 60, 145 + index * 75, 540, 63, () =>
                    {
                        Mark(frames, choice);
                        Select(choice);
                    });
                frames.Add(button.GetComponent<Image>());
            }
            if (decks.Count > 0)
            {
                Mark(frames, 0);
                Select(0);
            }
        }

        // A row of filter buttons; the first is chosen.
        private static List<Button> Choice(Transform parent, BattleArt art, float y, IReadOnlyList<(string Text, float X, float Width)> items,
            Action<int> onChoose)
        {
            var buttons = new List<Button>();
            var frames = new List<Image>();
            for (var i = 0; i < items.Count; i++)
            {
                var index = i;
                var item = items[i];
                var button = Ui.Button(item.Text, parent, art["Board/panel"], Ui.Dark, item.Text, FilterSize, item.X, y, item.Width, FilterHeight, () =>
                {
                    Mark(frames, index);
                    onChoose(index);
                });
                // A long word gets smaller instead of breaking the line.
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontSizeMin = 16;
                label.enableAutoSizing = true;
                buttons.Add(button);
                frames.Add(button.GetComponent<Image>());
            }
            Mark(frames, 0);
            return buttons;
        }

        // A class button other than all classes and the neutral cards, for another class than the deck's.
        private static bool Foreign(CardClass? filter, string text, string classId)
        {
            return filter.HasValue && filter != CardClass.Neutral && text != classId;
        }

        // 1 карта, 2–4 карты, 5 карт; 11–14 карт.
        private static string CardsText(int count)
        {
            var tens = count % 100;
            var ones = count % 10;
            var word = tens >= 11 && tens <= 14 ? "карт" : ones == 1 ? "карта" : ones >= 2 && ones <= 4 ? "карты" : "карт";
            var polish = count == 1 ? "karta" : ((tens < 12 || tens > 14) && ones >= 2 && ones <= 4) ? "karty" : "kart";
            var belarusian = tens >= 11 && tens <= 14 ? "карт" : ones == 1 ? "карта" : ones >= 2 && ones <= 4 ? "карты" : "карт";
            return count + " " + CardLocalization.Text(word, belarusian, polish, count == 1 ? "card" : "cards");
        }

        private static void Mark(List<Image> frames, int chosen)
        {
            for (var i = 0; i < frames.Count; i++)
                frames[i].color = i == chosen ? Ui.Chosen : Ui.Dark;
        }

        // A line at the bottom that fades out by itself.
        private static void Tell(TextMeshProUGUI hint, string text)
        {
            Tween.StopAll(hint);
            hint.text = CardLocalization.Label(text);
            hint.alpha = 1;
            Tween.Alpha(hint, 0, .6f, startDelay: HintTime, useUnscaledTime: true);
        }
    }
}
