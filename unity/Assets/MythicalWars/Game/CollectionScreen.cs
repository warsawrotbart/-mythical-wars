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
            var backsPage = Ui.Rect("Card backs page", stage, 0, 0, Ui.Width, Ui.Height);
            ShowCardBacks(backsPage, art);
            backsPage.gameObject.SetActive(false);
            ShowHeroes(heroesPage, art, data);
            heroesPage.gameObject.SetActive(false);
            Choice(stage, art, 48, new[]
            {
                (CardLocalization.Text("Карты", "Карты", "Karty", "Cards"), 930f, 170f),
                (CardLocalization.Text("Герои", "Героі", "Bohaterowie", "Heroes"), 1110f, 200f),
                (CardLocalization.Text("Рубашки", "Кашулі", "Rewersy", "Card backs"), 1320f, 220f)
            }, index =>
            {
                cardsPage.gameObject.SetActive(index == 0);
                heroesPage.gameObject.SetActive(index == 1);
                backsPage.gameObject.SetActive(index == 2);
            });
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 32, 60, 1008, 240, 60, onBack);
            var collectionRoot = stage;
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
            IReadOnlyList<CardDefinition> visibleCards = Array.Empty<CardDefinition>();
            void Preview(CardDefinition card) => CardZoom.Show(collectionRoot, art, card, visibleCards);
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
                visibleCards = shown;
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
            editor = new DeckEditor(stage, art, data, store, text => Tell(hint, text), OnDeck, grid.Refresh, Preview);
            grid.Copies = editor.Copies;
            grid.Refused = editor.Refused;
            grid.Clicked = card =>
            {
                if (editor.ClassId != null)
                    editor.Add(card);
                else
                    Preview(card);
            };
            grid.RightClicked = Preview;
            Apply();
        }

        private static void ShowCardBacks(RectTransform page, BattleArt art)
        {
            var names = new[]
            {
                CardLocalization.Text("Стандартная", "Стандартная", "Domyślny", "Default"),
                CardLocalization.Text("Синяя", "Сіняя", "Niebieski", "Blue"),
                CardLocalization.Text("Зелёная", "Зялёная", "Zielony", "Green"),
                CardLocalization.Text("Красная", "Чырвоная", "Czerwony", "Red")
            };
            var frames = new List<Image>();
            for (var i = 0; i < names.Length; i++)
            {
                var index = i;
                var button = Ui.Button("Card back option", page, art["Board/panel"], Ui.Dark, "", 28,
                    278 + i * 350, 240, 314, 486, () =>
                    {
                        CardBacks.Selected = index;
                        Mark(frames, index);
                    });
                frames.Add(button.GetComponent<Image>());
                Ui.Image("Preview", button.transform, CardBacks.Sprite(art, index), 50, 26, 214, 346).preserveAspect = true;
                Ui.Text("Card back name", button.transform, names[i], 32, 16, 395, 282, 64, Ui.Gold, TextAlignmentOptions.Center);
            }
            Mark(frames, CardBacks.Selected);
        }

        private static void ShowHeroes(RectTransform page, BattleArt art, CardData data)
        {
            var catalog = data.Decks
                .Select(deck => (Deck: deck, Name: GameBootstrap.SelectionHeroName(deck) ?? data.Heroes.FirstOrDefault(hero => hero.Class == deck.Class)?.Name,
                    Profile: GameBootstrap.SelectionProfile(deck)))
                .Where(entry => !string.IsNullOrEmpty(entry.Name))
                .GroupBy(entry => (entry.Name, Profile: entry.Profile == BattleEngine.YaromirStarterProfile
                    ? BattleEngine.YaromirProfile : entry.Profile, entry.Deck.Class))
                // One collection entry for Yaromir. Prefer his current abilities, not the tutorial loadout.
                .Select(group => group.OrderByDescending(entry => entry.Profile == BattleEngine.YaromirProfile).First())
                .Select(entry =>
                {
                    var presentation = DeckScreen.Presentation(art, entry.Deck.DeckId);
                    return (entry.Deck, SourceName: entry.Name, Name: presentation.Name ?? entry.Name, entry.Profile,
                        Portrait: presentation.Portrait ?? HeroArt.BattlePortrait(art, entry.Name, entry.Deck.Class, true));
                })
                .OrderBy(entry => entry.Name, StringComparer.CurrentCulture).ToList();

            const int columns = 3;
            const float galleryWidth = 806, galleryHeight = 820;
            const float tileWidth = 250, tileHeight = 196, gap = 12;
            var viewport = Ui.Panel("Hero gallery", page, null, Color.clear, 60, 145, galleryWidth, galleryHeight, true).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();
            var rows = (catalog.Count + columns - 1) / columns;
            var contentHeight = Mathf.Max(galleryHeight, 2 * gap + rows * tileHeight + Mathf.Max(0, rows - 1) * gap);
            var content = Ui.Rect("Hero tiles", viewport, 0, 0, galleryWidth, contentHeight);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 68;
            var track = Ui.Panel("Hero scrollbar", page, null, new Color(0, 0, 0, .45f), 874, 145, 12, galleryHeight, true);
            var slide = Ui.Rect("Sliding area", track.transform, 0, 0, 12, galleryHeight);
            var thumb = Ui.Panel("Handle", slide, null, Ui.Bronze, 0, 0, 12, 0, true);
            thumb.rectTransform.sizeDelta = Vector2.zero;
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = thumb.rectTransform;
            scrollbar.targetGraphic = thumb;
            scrollbar.value = 1;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalNormalizedPosition = 1;

            var abilities = new (HeroPowerStatus Power, Sprite Icon, string Description)[catalog.Count, 2];
            string PeriodName(int period) => period == 0 ? CardLocalization.Text("День", "Дзень", "Dzień", "Day")
                : CardLocalization.Text("Ночь", "Ноч", "Noc", "Night");

            RectTransform selected = null;
            void Select(int index)
            {
                if (selected != null)
                {
                    selected.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(selected.gameObject);
                }
                var hero = catalog[index];
                selected = Ui.Window("Hero details", page, art["Board/panel"], 918, 145, 942, galleryHeight);
                Ui.Image("Hero portrait", selected, hero.Portrait, 34, 96, 235, 280).preserveAspect = true;
                var title = Ui.Title("Hero name", selected, hero.Name, 46, 307, 30, 600, 86);
                title.alignment = TextAlignmentOptions.Left;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                for (var period = 0; period < 2; period++)
                {
                    var (power, sprite, effect) = abilities[index, period];
                    var panel = Ui.Window("Power panel", selected, art["Board/panel"], 302, 151 + period * 280, 606, 248);
                    if (sprite != null)
                        Ui.Image("Power icon", panel, sprite, 20, 32, 76, 76).preserveAspect = true;
                    Ui.Text("Period", panel, PeriodName(period), 25, 117, 18, 455, 36, Ui.Gold, TextAlignmentOptions.Left);
                    var name = power.Id == HeroPowerId.Unavailable
                        ? CardLocalization.Text("Сила не утверждена", "Сіла не зацверджана", "Moc niezatwierdzona", "Power not approved")
                        : CardLocalization.HeroPowerName(power.Name) + " · " + power.Cost + " " + CardLocalization.Text("маны", "маны", "many", "mana");
                    Ui.Title("Power name", panel, name, 30, 117, 56, 455, 56).alignment = TextAlignmentOptions.Left;
                    var description = Ui.Text("Power description", panel, effect, 25, 117, 116, 455, 105, Ui.Pale, TextAlignmentOptions.TopLeft);
                    description.fontSizeMin = 18;
                }
            }

            var frames = new List<Image>();
            for (var index = 0; index < catalog.Count; index++)
            {
                var choice = index;
                var hero = catalog[index];
                var button = Ui.Button("Hero tile", content, art["Board/panel"], Ui.Dark, "", 26,
                    gap + index % columns * (tileWidth + gap), gap + index / columns * (tileHeight + gap),
                    tileWidth, tileHeight, () =>
                    {
                        Mark(frames, choice);
                        Select(choice);
                    });
                frames.Add(button.GetComponent<Image>());
                Ui.Image("Portrait", button.transform, hero.Portrait, 75, 12, 100, 100).preserveAspect = true;
                Ui.Text("Hero name", button.transform, hero.Name, 28, 12, 113, 226, 29, Ui.Gold)
                    .textWrappingMode = TextWrappingModes.NoWrap;
                for (var period = 0; period < 2; period++)
                {
                    var day = period == 0;
                    var battle = BattleEngine.Create(data, hero.Deck, hero.Deck, new BattleOptions
                    {
                        Seed = 1, FirstPlayer = 0, Hour = day ? 12 : 0,
                        HeroNames = new[] { hero.SourceName, hero.SourceName },
                        HeroProfiles = new[] { hero.Profile, hero.Profile }
                    });
                    var power = battle.HeroPower(0);
                    var sprite = HeroArt.BattlePower(art, power.Id, hero.Deck.Class, day);
                    abilities[index, period] = (power, sprite, BattleScreen.PowerDescription(power.Id, battle.State.Cards));
                    var x = 35 + period * 95;
                    if (sprite != null)
                        Ui.Image("Ability icon " + period, button.transform, sprite, x, 147, 33, 33).preserveAspect = true;
                    Ui.Text("Ability period " + period, button.transform, PeriodName(period), 17,
                        x + (sprite == null ? 0 : 35), 148, sprite == null ? 79 : 50, 31, day ? Ui.Gold : Ui.Steel, TextAlignmentOptions.Left);
                }
            }
            if (catalog.Count > 0)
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
