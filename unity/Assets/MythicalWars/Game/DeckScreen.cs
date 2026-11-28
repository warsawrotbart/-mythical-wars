using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class DeckScreen
    {
        private static int _deck;
        private static int _enemyDeck = 1;

        public static void Show(RectTransform stage, BattleArt art, CardData data, Action<DeckDefinition, DeckDefinition> onStart, Action onBack)
        {
            Backdrop.Create(stage, art);
            Ui.Title("Title", stage, "Выбор колоды", 96, 150, 70, 1200, 130).alignment = TextAlignmentOptions.Left;
            Ui.Line(stage, 40, 206, 1300);
            Column(stage, art, data.Decks, "Ваша колода", 150, _deck, index => _deck = index);
            Column(stage, art, data.Decks, "Колода соперника", 840, _enemyDeck, index => _enemyDeck = index);
            Ui.Button("Start", stage, art["Board/panel"], Ui.Chosen, "В бой", 52, 840, 900, 620, 104,
                () => onStart(data.Decks[_deck], data.Decks[_enemyDeck]));
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark, "Назад", 42, 150, 900, 300, 104, onBack);
        }

        private static void Column(RectTransform stage, BattleArt art, IReadOnlyList<DeckDefinition> decks, string title, float x, int selected, Action<int> onSelect)
        {
            Ui.Title(title, stage, title, 46, x, 232, 620, 70).alignment = TextAlignmentOptions.Left;
            var frames = new List<Image>();
            for (var i = 0; i < decks.Count; i++)
            {
                var index = i;
                var deck = decks[i];
                var button = Ui.Button(deck.DeckId, stage, art["Board/panel"], Ui.Dark, "", 30, x, 312 + i * 110, 620, 96, () =>
                {
                    onSelect(index);
                    Mark(frames, index);
                });
                Ui.Image("Hero", button.transform, HeroArt.Portrait(art, deck.Class, false), 18, 12, 72, 72);
                Ui.Text("Name", button.transform, deck.Name, 30, 112, 12, 490, 44, Ui.Pale, TextAlignmentOptions.Left).textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text("Class", button.transform, deck.ClassId, 22, 112, 52, 490, 32, Ui.Gold * .85f, TextAlignmentOptions.Left);
                frames.Add(button.GetComponent<Image>());
                Ui.PopIn(button.transform, button.gameObject.AddComponent<CanvasGroup>(), i * .05f);
            }
            Mark(frames, selected);
        }

        private static void Mark(List<Image> frames, int selected)
        {
            for (var i = 0; i < frames.Count; i++)
                frames[i].color = i == selected ? Ui.Chosen : Ui.Dark;
        }
    }
}
