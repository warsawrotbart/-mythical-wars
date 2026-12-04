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
        private static string _deckId;
        private static string _enemyDeckId;

        public static void Show(RectTransform stage, BattleArt art, CardData data,
            Action<DeckDefinition, DeckDefinition> onStart, Action onBack)
        {
            var decks = data.Decks.Where(deck => Presentation(art, deck.DeckId).Name != null).ToList();
            var valid = decks.Where(deck => DeckRules.Check(deck, data).Ok).ToList();
            _deckId = Pick(valid, _deckId, 0);
            _enemyDeckId = Pick(valid, _enemyDeckId, 1);
            var active = 0;
            var slots = new RectTransform[2];
            var slotFaces = new RectTransform[2];
            var tiles = new List<Button>();
            RectTransform drag = null;
            var camera = stage.GetComponentInParent<Canvas>().worldCamera;

            Backdrop.Create(stage, art);
            Ui.Panel("Shade", stage, null, new Color(0, 0, 0, .48f), 120, 194, 1440, 673);
            Ui.Heading("Title", stage, CardLocalization.Text("Выбор колоды", "Выбар калоды", "Wybór talii", "Choose a deck"),
                82, 150, 62, 1200, 120).alignment = TextAlignmentOptions.Left;
            Ui.Divider(stage, 40, 188, 1520);
            var sideLabels = new[]
            {
                CardLocalization.Text("Ты", "Ты", "Ty", "You"),
                CardLocalization.Text("Соперник", "Супернік", "Przeciwnik", "Opponent")
            };
            for (var index = 0; index < slots.Length; index++)
            {
                var side = index;
                var x = 150 + side * 790;
                Ui.Title(sideLabels[side], stage, sideLabels[side], 38, x, 207, 590, 52);
                var slot = Ui.Button("Side " + side, stage, art["Board/panel"], Ui.Dark, "", 26, x, 260, 590, 117, () =>
                {
                    active = side;
                    Refresh();
                });
                slots[side] = (RectTransform)slot.transform;
                slotFaces[side] = Ui.Rect("Selected deck", slot.transform, 0, 0, 590, 117);
            }
            Ui.Title("Versus", stage, "VS", 42, 761, 270, 158, 95);

            Ui.Title("Available", stage, CardLocalization.Text("Доступные колоды", "Даступныя калоды", "Dostępne talie", "Available decks"),
                38, 150, 408, 1380, 52).alignment = TextAlignmentOptions.Left;
            Ui.Text("Instructions", stage,
                CardLocalization.Text("Перетащи колоду наверх или выбери сторону и нажми на колоду.",
                    "Перацягні калоду ўверх або выберы бок і націсні на калоду.",
                    "Przeciągnij talię do góry lub wybierz stronę i kliknij talię.",
                    "Drag a deck up, or select a side and click a deck."),
                23, 150, 463, 1380, 38, Ui.Pale, TextAlignmentOptions.Left);

            var tileHeight = decks.Count > 9 ? 82 : 96;
            var rowStep = decks.Count > 9 ? 92 : 110;
            for (var index = 0; index < decks.Count; index++)
            {
                var deck = decks[index];
                var allowed = valid.Contains(deck);
                var tile = Ui.Button(deck.DeckId, stage, art["Board/panel"], Ui.Dark, "", 26,
                    150 + index % 3 * 466, 520 + index / 3 * rowStep, 448, tileHeight, () => { });
                tiles.Add(tile);
                DrawDeck(tile.transform, art, deck, 448, tileHeight);
                tile.interactable = allowed;
                if (!allowed)
                    tile.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
                else
                {
                    var relay = tile.gameObject.AddComponent<PointerRelay>();
                    relay.Clicked = () => Assign(deck, active);
                    relay.DragStarted = () =>
                    {
                        drag = Ui.Rect("Dragged deck", stage, 0, 0, 360, 82);
                        Ui.Panel("Background", drag, art["Board/panel"], Ui.Chosen, 0, 0, 360, 82);
                        DrawDeck(drag, art, deck, 360, 82);
                        MoveDrag();
                    };
                    relay.Dragging = MoveDrag;
                    relay.DragEnded = pointer =>
                    {
                        var side = HitSlot(pointer.position);
                        if (drag != null)
                            UnityEngine.Object.Destroy(drag.gameObject);
                        drag = null;
                        if (side >= 0)
                            Assign(deck, side);
                        else
                            Refresh();
                    };
                }
            }

            var start = Ui.Button("Start", stage, art["Board/panel"], Ui.Chosen,
                CardLocalization.Text("В бой", "У бой", "Do walki", "To battle"), 45, 940, 900, 590, 96,
                () => onStart(Find(valid, _deckId), Find(valid, _enemyDeckId)));
            start.interactable = valid.Count > 0;
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark,
                CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 38, 150, 900, 300, 96, onBack);
            Refresh();

            void Assign(DeckDefinition deck, int side)
            {
                if (!valid.Contains(deck))
                    return;
                active = side;
                if (side == 0)
                    _deckId = deck.DeckId;
                else
                    _enemyDeckId = deck.DeckId;
                Refresh();
            }

            void Refresh()
            {
                for (var side = 0; side < slots.Length; side++)
                {
                    // The look of a plate is drawn by ButtonMotion: the choice is told, not painted.
                    Ui.SetChosen(slots[side].GetComponent<Button>(), side == active);
                    var deck = Find(valid, side == 0 ? _deckId : _enemyDeckId);
                    Ui.Clear(slotFaces[side]);
                    if (deck != null)
                        DrawDeck(slotFaces[side], art, deck, 590, 117);
                }
                var selected = active == 0 ? _deckId : _enemyDeckId;
                for (var index = 0; index < tiles.Count; index++)
                    Ui.SetChosen(tiles[index], decks[index].DeckId == selected);
            }

            int HitSlot(Vector2 point)
            {
                for (var side = 0; side < slots.Length; side++)
                    if (RectTransformUtility.RectangleContainsScreenPoint(slots[side], point, camera))
                        return side;
                return -1;
            }

            void MoveDrag()
            {
                if (drag == null)
                    return;
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(stage, PointerRelay.Position, camera, out var point))
                    drag.position = point;
                var hovered = HitSlot(PointerRelay.Position);
                for (var side = 0; side < slots.Length; side++)
                    Ui.SetChosen(slots[side].GetComponent<Button>(), side == hovered);
            }
        }

        private static void DrawDeck(Transform parent, BattleArt art, DeckDefinition deck, float width, float height)
        {
            var entry = Presentation(art, deck.DeckId);
            var size = height - 20;
            var aperture = Ui.Image("Portrait mask", parent, art["Board/disc"], 14, 10, size, size);
            aperture.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            if (entry.Portrait != null)
            {
                var portrait = entry.Portrait.rect.size;
                portrait *= size / Mathf.Min(portrait.x, portrait.y);
                var offset = (new Vector2(size, size) - portrait) * .5f;
                Ui.Image("Portrait", aperture.transform, entry.Portrait, offset.x, offset.y, portrait.x, portrait.y);
            }
            var left = size + 27;
            var name = Ui.Text("Name", parent, entry.Name, 28, left, height * .15f, width - left - 12, height * .43f,
                Ui.Pale, TextAlignmentOptions.Left);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 18;
            name.richText = false;
            var quest = Ui.Text("Quest", parent, entry.Quest, 21, left, height * .56f, width - left - 12, height * .33f,
                Ui.Gold, TextAlignmentOptions.Left);
            quest.textWrappingMode = TextWrappingModes.NoWrap;
            quest.enableAutoSizing = true;
            quest.fontSizeMin = 15;
        }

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


        internal static (Sprite Portrait, string Name, string Quest) Presentation(BattleArt art, string deckId)
        {
            return deckId switch
            {
                "D_TUTORIAL_WARRIOR" => (art.Find("Heroes/warrior_day"),
                    CardLocalization.Text("Рагвалод", "Рагвалод", "Ragnvald", "Ragnvald"),
                    CardLocalization.Text("Старт", "Старт", "Start", "Start")),
                "D_TUTORIAL_CHERNOBOG" => (art.Find("Heroes/necromancer"),
                    CardLocalization.Text("Чернобог", "Чарнабог", "Czarnobóg", "Chernobog"),
                    CardLocalization.Text("Старт", "Старт", "Start", "Start")),
                "D_START_MILITIA" => (art.Find("HeroPortraits/H-06"),
                    CardLocalization.Text("Пакатигорошек", "Пакацігарошак", "Pakaćiharošak", "Pakatsiharoshak"),
                    CardLocalization.Text("Ополчение", "Аполчанне", "Pospolite ruszenie", "Militia")),
                "D_TRAINING_WARRIOR" => (art.Find("HeroPortraits/H-01"),
                    CardLocalization.Text("Иван-Дараган", "Іван-Дараган", "Iwan-Darahan", "Ivan-Darahan"),
                    CardLocalization.Text("Лагерь", "Лагер", "Obóz", "Camp")),
                "D_FORGE" => (art.Find("HeroPortraits/H-02"),
                    CardLocalization.Text("Кузьма-Коваль", "Кузьма-Каваль", "Kuźma-Kowal", "Kuzma-Kaval"),
                    CardLocalization.Text("Кузня", "Кузня", "Kuźnia", "Forge")),
                "D_PEASANTS" => (art.Find("HeroPortraits/H-03"),
                    CardLocalization.Text("Иван-Простачок", "Іван-Прастачок", "Iwan-Prostaczek", "Ivan-Prastachok"),
                    CardLocalization.Text("Крестьяне", "Сяляне", "Chłopi", "Peasants")),
                "D_VARGIN" => (art.Find("HeroPortraits/Vargin"),
                    CardLocalization.Text("Варгин", "Варгін", "Wargin", "Vargin"),
                    CardLocalization.Text("Варгин", "Варгін", "Wargin", "Vargin")),
                "D_HILL_WARLOCK" => (art.Find("Heroes/warlock"),
                    CardLocalization.Text("Велимир", "Велімір", "Welimir", "Velimir"),
                    CardLocalization.Text("Страсти на холме", "Страсці на ўзгорку", "Namiętności na wzgórzu", "Passions on the Hill")),
                "D_WARRIOR_BOGATYR_TEST" => (art.Find("Heroes/warrior_day"),
                    CardLocalization.Text("Силушка богатырская", "Волатава сіла", "Siła bohatera", "Heroic Might"),
                    CardLocalization.Text("Тест легендарок", "Тэст легендарных карт", "Test kart legendarnych", "Legendary card test")),
                "D_FINAL_CHERNOBOG" => (art.Find("Heroes/necromancer"),
                    CardLocalization.Text("Чернобог", "Чарнабог", "Czarnobóg", "Chernobog"),
                    CardLocalization.Text("Финал", "Фінал", "Finał", "Final")),
                _ => default
            };
        }

    }
}
