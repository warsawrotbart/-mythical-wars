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
        // The window of a list reaches past it, its border clear of the rows; the light of a row reaches past the row.
        // The bar of the chosen row sits on its left border.
        private const float FrameOut = 16, RowReach = 10;
        private const float BarX = -3, BarY = 14, BarWidth = 8;
        private const float RingSize = 84;
        private const float GrainAlpha = .025f;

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
            Ui.Heading("Title", stage, CardLocalization.Text("Выбор колоды", "Выбар калоды", "Wybór talii", "Choose a deck"), 96, 150, 70, 1200, 130).alignment = TextAlignmentOptions.Left;
            Ui.Divider(stage, 40, 206, 1300);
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
            // The list lies in a forged window, behind it: the light of a row and its bar reach over the border.
            Ui.Window(title + " Frame", stage, art["Board/panel"], x - FrameOut, ListTop - FrameOut, ListWidth + FrameOut * 2, ListHeight + FrameOut * 2);
            // The wheel scrolls the rows inside the window; the buttons of the screen stay below it.
            var window = Ui.Panel(title + " List", stage, null, Color.clear, x, ListTop, ListWidth, ListHeight, true);
            // The mask lets the light of a row out to the sides and above the first one; below, a row cut by the window stays cut at it.
            window.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-RowReach, 0, -RowReach, -RowReach);
            var rows = Ui.Rect("Rows", window.transform, 0, 0, ListWidth, Math.Max(1, decks.Count) * RowStep);
            var buttons = new List<Button>();
            var chosen = -1;
            for (var i = 0; i < decks.Count; i++)
            {
                var deck = decks[i];
                var reason = reasons[i];
                if (deck.DeckId == selected)
                    chosen = i;
                var button = Row(rows, art, deck, reason, i * RowStep, () =>
                {
                    if (reason != null)
                    {
                        hint.text = deck.Name + ": " + reason;
                        return;
                    }
                    hint.text = "";
                    onSelect(deck.DeckId);
                    Choose(buttons, decks, deck.DeckId);
                });
                buttons.Add(button);
                Ui.PopIn(button.transform, button.gameObject.AddComponent<CanvasGroup>(), Math.Min(i, 6) * .05f);
            }
            Choose(buttons, decks, selected);
            var visible = (int)(ListHeight / RowStep);
            window.gameObject.AddComponent<ListScroll>().Bind(rows, decks.Count * RowStep - (RowStep - RowHeight), ListHeight, RowStep,
                chosen - visible + 1);
        }

        // A line of the list: a plate without a stone, the portrait in a ring; the chosen one has an amber bar on its left edge.
        private static Button Row(RectTransform rows, BattleArt art, DeckDefinition deck, string reason, float y, Action onClick)
        {
            var fill = Sliced(Ui.Panel(deck.DeckId, rows, art["Board/panel"], Ui.Dark, 0, y, ListWidth, RowHeight, true));
            var button = fill.gameObject.AddComponent<PlateButton>();
            // The look is drawn by ButtonMotion.
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());
            Ui.Panel("Grain", fill.transform, EffectSprites.Grain, new Color(1, 1, 1, GrainAlpha), 0, 0, ListWidth, RowHeight).type = Image.Type.Tiled;
            Sliced(Ui.Panel("Bevel", fill.transform, EffectSprites.Bevel, Color.white, 0, 0, ListWidth, RowHeight));
            var inset = Sliced(Ui.Panel("Inset", fill.transform, EffectSprites.Inset, Color.clear, 0, 0, ListWidth, RowHeight));
            var border = Ui.Frame(fill.transform, ListWidth, RowHeight);
            var halo = Sliced(Ui.Light("Halo", fill.transform, EffectSprites.Halo, Color.clear, -RowReach, -RowReach, ListWidth + RowReach * 2,
                RowHeight + RowReach * 2));
            var bar = Ui.Light("Bar", fill.transform, null, Color.clear, BarX, BarY, BarWidth, RowHeight - BarY * 2);
            var content = Ui.Rect("Content", fill.transform, 0, 0, ListWidth, RowHeight);
            Ui.Image("Hero", content, HeroArt.Portrait(art, deck.Class, false), 18, 12, 72, 72);
            Ui.Panel("Ring", content, EffectSprites.MetalRing, Ui.Gold, 54 - RingSize / 2, 48 - RingSize / 2, RingSize, RingSize);
            var name = Ui.Text("Name", content, deck.Name, 30, 112, 12, 490, 44, Ui.Pale, TextAlignmentOptions.Left);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.richText = false;
            if (reason == null)
                Ui.Text("Class", content, deck.ClassId, 22, 112, 52, 490, 32, Ui.Gold * .85f, TextAlignmentOptions.Left);
            else
                Ui.Text("Reason", content, reason, 22, 112, 52, 490, 32, Ui.Red, TextAlignmentOptions.Left);
            fill.gameObject.AddComponent<ButtonMotion>().Bind(button, ButtonKind.Row, name, border, fill, content, bar, halo, inset);
            return button;
        }

        private static void Choose(List<Button> buttons, List<DeckDefinition> decks, string selected)
        {
            for (var i = 0; i < buttons.Count; i++)
                Ui.SetChosen(buttons[i], decks[i].DeckId == selected);
        }

        private static Image Sliced(Image image)
        {
            image.type = Image.Type.Sliced;
            return image;
        }
    }
}
