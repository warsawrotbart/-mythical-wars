using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class DeckScreen
    {
        private const float ListTop = 312;
        private const float ListWidth = 620;
        private const float ListHeight = 560;
        private const float RowStep = 110;
        private const float RowHeight = 96;

        // The choice is kept by deck ID: a deck of the player may be deleted or stop being valid.
        private static string _deckId;
        private static string _enemyDeckId;

        // The ready decks of the data come first, then the decks of the player. An invalid deck is shown with its reason and is not chosen.
        public static void Show(RectTransform stage, BattleArt art, CardData data, IReadOnlyList<DeckDefinition> userDecks,
            Action<DeckDefinition, DeckDefinition> onStart, Action onBack)
        {
            var decks = data.Decks.Concat(DeckNames.Sorted(userDecks, deck => deck.Name)).ToList();
            var reasons = decks.Select(deck => CardLocalization.Label(DeckRules.Check(deck, data).Errors.FirstOrDefault())).ToList();
            var valid = decks.Where((deck, i) => reasons[i] == null).ToList();
            _deckId = Pick(valid, _deckId, 0);
            _enemyDeckId = Pick(valid, _enemyDeckId, 1);
            Backdrop.Create(stage, art);
            Ui.Title("Title", stage, CardLocalization.Text("Выбор колоды", "Выбар калоды", "Wybór talii", "Choose a deck"), 96, 150, 70, 1200, 130).alignment = TextAlignmentOptions.Left;
            Ui.Line(stage, 40, 206, 1300);
            var hint = Ui.Text("Hint", stage, "", 26, 150, 1016, 1300, 50, Ui.Amber, TextAlignmentOptions.Left);
            // Deck names are shown as typed: tags in them are not markup.
            hint.richText = false;
            Column(stage, art, decks, reasons, hint, CardLocalization.Text("Ваша колода", "Ваша калода", "Twoja talia", "Your deck"), 150, _deckId, id => _deckId = id);
            Column(stage, art, decks, reasons, hint, CardLocalization.Text("Колода соперника", "Калода суперніка", "Talia przeciwnika", "Opponent’s deck"), 840, _enemyDeckId, id => _enemyDeckId = id);
            var start = Ui.Button("Start", stage, art["Board/panel"], Ui.Chosen, CardLocalization.Text("В бой", "У бой", "Do walki", "To battle"), 52, 840, 900, 620, 104,
                () => onStart(Find(valid, _deckId), Find(valid, _enemyDeckId)));
            start.interactable = Find(valid, _deckId) != null && Find(valid, _enemyDeckId) != null;
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 42, 150, 900, 300, 104, onBack);
        }

        // A choice that is gone falls to the valid deck at the given place, or to the first one.
        private static string Pick(List<DeckDefinition> valid, string deckId, int fallback)
        {
            if (Find(valid, deckId) != null)
                return deckId;
            return valid.Count == 0 ? null : valid[Math.Min(fallback, valid.Count - 1)].DeckId;
        }

        private static DeckDefinition Find(List<DeckDefinition> decks, string deckId)
        {
            return deckId == null ? null : decks.FirstOrDefault(deck => deck.DeckId == deckId);
        }

        private static void Column(RectTransform stage, BattleArt art, List<DeckDefinition> decks, List<string> reasons, TextMeshProUGUI hint,
            string title, float x, string selected, Action<string> onSelect)
        {
            Ui.Title(title, stage, title, 46, x, 232, 620, 70).alignment = TextAlignmentOptions.Left;
            // The wheel scrolls the rows inside the window; the buttons of the screen stay below it.
            var window = Ui.Panel(title + " List", stage, null, Color.clear, x, ListTop, ListWidth, ListHeight, true);
            window.gameObject.AddComponent<RectMask2D>();
            var rows = Ui.Rect("Rows", window.transform, 0, 0, ListWidth, Math.Max(1, decks.Count) * RowStep);
            var frames = new List<Image>();
            var chosen = -1;
            for (var i = 0; i < decks.Count; i++)
            {
                var deck = decks[i];
                var reason = reasons[i];
                if (deck.DeckId == selected)
                    chosen = i;
                var button = Ui.Button(deck.DeckId, rows, art["Board/panel"], Ui.Dark, "", 30, 0, i * RowStep, ListWidth, RowHeight, () =>
                {
                    if (reason != null)
                    {
                        hint.text = deck.Name + ": " + reason;
                        return;
                    }
                    hint.text = "";
                    onSelect(deck.DeckId);
                    Mark(frames, decks, deck.DeckId);
                });
                Ui.Image("Hero", button.transform, HeroArt.Portrait(art, deck.Class, false), 18, 12, 72, 72);
                var name = Ui.Text("Name", button.transform, deck.Name, 30, 112, 12, 490, 44, Ui.Pale, TextAlignmentOptions.Left);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.richText = false;
                if (reason == null)
                    Ui.Text("Class", button.transform, deck.ClassId, 22, 112, 52, 490, 32, Ui.Gold * .85f, TextAlignmentOptions.Left);
                else
                    Ui.Text("Reason", button.transform, reason, 22, 112, 52, 490, 32, Ui.Red, TextAlignmentOptions.Left);
                frames.Add(button.GetComponent<Image>());
                Ui.PopIn(button.transform, button.gameObject.AddComponent<CanvasGroup>(), Math.Min(i, 6) * .05f);
            }
            Mark(frames, decks, selected);
            var visible = (int)(ListHeight / RowStep);
            window.gameObject.AddComponent<ListScroll>().Bind(rows, decks.Count * RowStep - (RowStep - RowHeight), ListHeight, RowStep,
                chosen - visible + 1);
        }

        private static void Mark(List<Image> frames, List<DeckDefinition> decks, string selected)
        {
            for (var i = 0; i < frames.Count; i++)
                frames[i].color = decks[i].DeckId == selected ? Ui.Chosen : Ui.Dark;
        }
    }
}
