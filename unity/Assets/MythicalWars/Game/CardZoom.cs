using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;

namespace MythicalWars.Game
{
    // One card large with its details; any click or Esc closes it.
    internal sealed class CardZoom : MonoBehaviour
    {
        // deck-model.js:11-12.
        private static readonly Dictionary<CardType, string> Types = new Dictionary<CardType, string>
        {
            { CardType.Creature, "Существо" },
            { CardType.Spell, "Заклинание" },
            { CardType.Weapon, "Оружие" }
        };

        private static readonly Dictionary<CardRarity, string> Rarities = new Dictionary<CardRarity, string>
        {
            { CardRarity.Common, "Обычная" },
            { CardRarity.Standard, "Стандартная" },
            { CardRarity.Rare, "Редкая" },
            { CardRarity.Epic, "Эпическая" },
            { CardRarity.Legendary, "Легендарная" }
        };

        public static CardZoom Show(Transform parent, BattleArt art, CardDefinition card)
        {
            // Denser than the .9 of the contract: blended in linear colour, .9 lets the panels behind show through the text.
            var shade = Ui.Panel("Zoom", parent, null, new Color(.02f, .018f, .015f, .97f), 0, 0, Ui.Width, Ui.Height, true);
            var zoom = shade.gameObject.AddComponent<CardZoom>();
            var close = shade.gameObject.AddComponent<PointerRelay>();
            close.Clicked = zoom.Close;
            close.RightClicked = zoom.Close;
            EscapeClose.Add(shade.gameObject, zoom.Close);
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            Ui.Image("Face", window, CardView.Face(art, card.CardId), 300, 90, 600, 900);
            // A solid plate under the text: nothing of the screen behind shows through the words.
            Ui.Window("Plate", window, art["Board/panel"], 930, 110, 820, 800);
            Ui.Title("Name", window, card.Name, 56, 960, 140, 760, 90).alignment = TextAlignmentOptions.Left;
            Ui.Text("Meta", window, Meta(card), 26, 960, 240, 760, 50, Ui.Gold, TextAlignmentOptions.Left);
            Ui.Text("Ability", window, card.Ability ?? "", 30, 960, 300, 760, 500, Ui.Pale, TextAlignmentOptions.TopLeft);
            var limit = DeckRules.CopyLimit(card);
            Ui.Text("Copies", window, limit > 0 ? "Копий в колоде: до " + limit : "В колоду не берётся", 28, 960, 820, 760, 50, Ui.Pale,
                TextAlignmentOptions.Left);
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
            return zoom;
        }

        // deckgame.js metaLabel, with the ID first.
        private static string Meta(CardDefinition card)
        {
            var rarity = card.Rarity.HasValue && Rarities.TryGetValue(card.Rarity.Value, out var label) ? label : "Не указана";
            var cls = "";
            foreach (var field in card.Fields)
                if (field.Name == "classId")
                    cls = field.Text ?? "";
            return $"{card.CardId} · {Types[card.Type]} · {rarity} · {(cls == "" ? "Класс не указан" : cls)}";
        }

        public void Close()
        {
            Destroy(gameObject);
        }
    }
}
