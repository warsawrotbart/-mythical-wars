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
            var face = CardView.Create(window, art, card.CardId, null, 600);
            Ui.Place(face.Rect, 300, 90);
            face.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            // A solid plate under the text: nothing of the screen behind shows through the words.
            Ui.Window("Plate", window, art["Board/panel"], 930, 110, 820, 800);
            Ui.Title("Name", window, CardLocalization.Title(card), 56, 960, 140, 760, 90).alignment = TextAlignmentOptions.Left;
            Ui.Text("Meta", window, Meta(card), 26, 960, 240, 760, 50, Ui.Gold, TextAlignmentOptions.Left);
            Ui.Text("Ability", window, CardLocalization.FormatEffect(CardLocalization.Effect(card)).Replace("#751C12", "#FFC578"), 34, 960, 300, 760, 390, Ui.Pale, TextAlignmentOptions.TopLeft);
            Ui.Text("Flavor", window, CardLocalization.Flavor(card), 26, 960, 665, 760, 140, Ui.Pale, TextAlignmentOptions.TopLeft);
            var limit = DeckRules.CopyLimit(card);
            Ui.Text("Copies", window, limit > 0 ? CardLocalization.Text("Копий в колоде: до ", "Копій у калодзе: да ", "Kopii w talii: maks. ", "Copies per deck: up to ") + limit : CardLocalization.Text("В колоду не берётся", "У калоду не бярэцца", "Nie można dodać do talii", "Cannot be added to a deck"), 28, 960, 820, 760, 50, Ui.Pale,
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
            return $"{card.CardId} · {CardLocalization.Label(Types[card.Type])} · {CardLocalization.Label(rarity)} · {CardLocalization.Label(cls == "" ? "Класс не указан" : cls)}";
        }

        public void Close()
        {
            Destroy(gameObject);
        }
    }
}
