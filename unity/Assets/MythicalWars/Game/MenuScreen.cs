using System;
using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    internal static class MenuScreen
    {
        private static int _deck;
        private static int _enemyDeck = 1;

        public static void Show(RectTransform stage, BattleArt art, CardData data, Action<DeckDefinition, DeckDefinition> onStart, Action onQuit)
        {
            Ui.Image("Field", stage, art["Board/field_day"], 0, 0, Ui.Width, Ui.Height);
            Ui.Panel("Shade", stage, null, new Color(0, 0, 0, .45f), 0, 0, Ui.Width, Ui.Height);
            Ui.Text("Title", stage, "Мифические войны", 92, 260, 60, 1400, 130, Ui.Gold);
            Ui.Text("Subtitle", stage, "Тестовый бой против бота", 36, 260, 180, 1400, 60);
            Column(stage, art, data.Decks, "Ваша колода", 260, _deck, index => _deck = index);
            Column(stage, art, data.Decks, "Колода соперника", 1000, _enemyDeck, index => _enemyDeck = index);
            Ui.Button("Start", stage, art["Board/panel"], new Color32(34, 92, 48, 245), "В бой!", 52, 760, 900, 400, 100,
                () => onStart(data.Decks[_deck], data.Decks[_enemyDeck]));
            Ui.Button("Quit", stage, art["Board/panel"], Ui.Dark, "Выход", 30, 1640, 960, 220, 64, onQuit);
        }

        private static void Column(RectTransform stage, BattleArt art, IReadOnlyList<DeckDefinition> decks, string title, float x, int selected, Action<int> onSelect)
        {
            Ui.Text(title, stage, title, 40, x, 270, 660, 60, Ui.Gold);
            var frames = new List<Image>();
            for (var i = 0; i < decks.Count; i++)
            {
                var index = i;
                var deck = decks[i];
                var button = Ui.Button(deck.DeckId, stage, art["Board/panel"], Ui.Dark, "", 30, x, 345 + i * 105, 660, 92, () =>
                {
                    onSelect(index);
                    Mark(frames, index);
                });
                Ui.Image("Hero", button.transform, HeroArt.Portrait(art, deck.Class, true), 14, 8, 76, 76);
                Ui.Text("Name", button.transform, deck.Name, 30, 110, 8, 530, 44, Color.white, TextAlignmentOptions.Left).textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text("Class", button.transform, deck.ClassId, 22, 110, 50, 530, 32, Ui.Gold, TextAlignmentOptions.Left);
                frames.Add(button.GetComponent<Image>());
            }
            Mark(frames, selected);
        }

        private static void Mark(List<Image> frames, int selected)
        {
            for (var i = 0; i < frames.Count; i++)
                frames[i].color = i == selected ? new Color32(120, 78, 28, 245) : (Color)Ui.Dark;
        }
    }
}
