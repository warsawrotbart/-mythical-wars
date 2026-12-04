using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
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
            ("Все классы", null, 60, 180),
            ("Воин", CardClass.Warrior, 250, 136),
            ("Чернокнижник", CardClass.Warlock, 396, 222),
            ("Некромант", CardClass.Necromancer, 628, 180),
            ("Хранитель леса", CardClass.ForestKeeper, 818, 274),
            ("Нейтральные", CardClass.Neutral, 1102, 208)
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
            Ui.Heading("Title", stage, CardLocalization.Text("Коллекция", "Калекцыя", "Kolekcja", "Collection"), 72, 60, 20, 800, 96).alignment = TextAlignmentOptions.Left;
            Ui.Divider(stage, 20, 118, 1300);
            var cards = data.Cards.OrderBy(card => card, DeckRules.Order).ToList();
            // What the search looks in, as the web: name, ID and keywords.
            var texts = cards.Select(card => (CardLocalization.Title(card) + " " + card.CardId + " " + (card.Keywords ?? "")).ToLowerInvariant()).ToList();
            var grid = CardGrid.Create(stage, art);
            var count = Ui.Text("Count", stage, "", 28, 320, 1008, 300, 60, Ui.Gold, TextAlignmentOptions.Left);
            var hint = Ui.Text("Hint", stage, "", 26, 640, 1008, 680, 60, Ui.Amber, TextAlignmentOptions.Left);
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 32, 60, 1008, 240, 60, onBack);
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
            var classItems = ClassFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList();
            var typeItems = TypeFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList();
            var costItems = CostFilters.Select(item => (CardLocalization.Label(item.Text), item.X, item.Width)).ToList();
            // The grooves go before all the segments: the rows are drawn in fewer batches.
            Groove(stage, 136, classItems);
            Groove(stage, 202, typeItems);
            Groove(stage, 202, costItems);
            var classButtons = Choice(stage, 136, classItems, index =>
            {
                cardClass = ClassFilters[index].Class;
                Apply();
            });
            Choice(stage, 202, typeItems, index =>
            {
                type = TypeFilters[index].Type;
                Apply();
            });
            Choice(stage, 202, costItems, index =>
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

        // The groove under a row of filter segments.
        private static void Groove(Transform parent, float y, IReadOnlyList<(string Text, float X, float Width)> items)
        {
            var last = items[items.Count - 1];
            Ui.Trough(parent, items[0].X, y, last.X + last.Width - items[0].X, FilterHeight);
        }

        // A row of filter segments; the first is chosen.
        private static List<Button> Choice(Transform parent, float y, IReadOnlyList<(string Text, float X, float Width)> items, Action<int> onChoose)
        {
            var buttons = new List<Button>();
            for (var i = 0; i < items.Count; i++)
            {
                var index = i;
                var item = items[i];
                var button = Ui.Chip(item.Text, parent, item.Text, FilterSize, item.X, y, item.Width, FilterHeight, () =>
                {
                    Choose(buttons, index);
                    onChoose(index);
                });
                // A long word gets smaller instead of breaking the line, but stays readable.
                button.GetComponentInChildren<TextMeshProUGUI>().fontSizeMin = 16;
                buttons.Add(button);
            }
            Choose(buttons, 0);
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

        private static void Choose(List<Button> buttons, int chosen)
        {
            for (var i = 0; i < buttons.Count; i++)
                Ui.SetChosen(buttons[i], i == chosen);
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
