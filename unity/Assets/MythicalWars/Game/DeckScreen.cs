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
            var trizna = decks.FirstOrDefault(deck => deck.DeckId == GameBootstrap.TriznaDeckId);
            if (trizna != null)
            {
                decks.Remove(trizna);
                decks.Insert(Math.Min(2, decks.Count), trizna);
            }
            var valid = decks.Where(deck => DeckRules.Check(deck, data).Ok).ToList();
            _deckId = Pick(valid, _deckId, 0);
            _enemyDeckId = Pick(valid, _enemyDeckId, 1);
            var active = 0;
            var slots = new RectTransform[2];
            var slotFaces = new RectTransform[2];
            var tiles = new List<Image>();
            RectTransform drag = null;
            var camera = stage.GetComponentInParent<Canvas>().worldCamera;

            Backdrop.Create(stage, art);
            Ui.Panel("Shade", stage, null, new Color(0, 0, 0, .48f), 58, 174, 1018, 555);
            Ui.Title("Title", stage, CardLocalization.Text("Выбор колоды", "Выбар калоды", "Wybór talii", "Choose a deck"),
                72, 90, 62, 970, 104).alignment = TextAlignmentOptions.Left;
            Ui.Line(stage, 65, 171, 1000);
            var sideLabels = new[]
            {
                CardLocalization.Text("Ты", "Ты", "Ty", "You"),
                CardLocalization.Text("Соперник", "Супернік", "Przeciwnik", "Opponent")
            };
            for (var index = 0; index < slots.Length; index++)
            {
                var side = index;
                var x = 90 + side * 498;
                Ui.Title(sideLabels[side], stage, sideLabels[side], 32, x, 183, 406, 40);
                var slot = Ui.Button("Side " + side, stage, art["Board/panel"], Ui.Dark, "", 26, x, 225, 406, 92, () =>
                {
                    active = side;
                    Refresh();
                });
                slots[side] = (RectTransform)slot.transform;
                slotFaces[side] = Ui.Rect("Selected deck", slot.transform, 0, 0, 406, 92);
            }
            Ui.Title("Versus", stage, "VS", 33, 508, 233, 68, 70);

            Ui.Title("Available", stage, CardLocalization.Text("Доступные колоды", "Даступныя калоды", "Dostępne talie", "Available decks"),
                33, 90, 335, 904, 44).alignment = TextAlignmentOptions.Left;
            Ui.Text("Instructions", stage,
                CardLocalization.Text("Перетащи колоду наверх или выбери сторону и нажми на колоду.",
                    "Перацягні калоду ўверх або выберы бок і націсні на калоду.",
                    "Przeciągnij talię do góry lub wybierz stronę i kliknij talię.",
                    "Drag a deck up, or select a side and click a deck."),
                20, 90, 378, 904, 32, Ui.Pale, TextAlignmentOptions.Left);

            var tileHeight = 68;
            var rowStep = 76;
            const float gridTop = 417;
            const int columns = 3;
            var rows = (decks.Count + columns - 1) / columns;
            var buttonsY = Mathf.Max(737, gridTop + (rows - 1) * rowStep + tileHeight + 28);
            for (var index = 0; index < decks.Count; index++)
            {
                var deck = decks[index];
                var allowed = valid.Contains(deck);
                var tile = Ui.Button(deck.DeckId, stage, art["Board/panel"], Ui.Dark, "", 26,
                    90 + index % columns * 308, gridTop + index / columns * rowStep, 292, tileHeight, () => { });
                tiles.Add(tile.GetComponent<Image>());
                DrawDeck(tile.transform, art, deck, 292, tileHeight);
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
                CardLocalization.Text("В бой", "У бой", "Do walki", "To battle"), 36, 764, buttonsY, 234, 72,
                () => onStart(Find(valid, _deckId), Find(valid, _enemyDeckId)));
            start.interactable = valid.Count > 0;
            Ui.Button("Back", stage, art["Board/panel"], Ui.Dark,
                CardLocalization.Text("Назад", "Назад", "Wróć", "Back"), 36, 90, buttonsY, 234, 72, onBack);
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
                    slots[side].GetComponent<Image>().color = side == active ? Ui.Chosen : Ui.Dark;
                    var deck = Find(valid, side == 0 ? _deckId : _enemyDeckId);
                    Ui.Clear(slotFaces[side]);
                    if (deck != null)
                        DrawDeck(slotFaces[side], art, deck, 406, 92);
                }
                var selected = active == 0 ? _deckId : _enemyDeckId;
                for (var index = 0; index < tiles.Count; index++)
                    tiles[index].color = decks[index].DeckId == selected ? Ui.Chosen : Ui.Dark;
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
                    slots[side].GetComponent<Image>().color = side == hovered ? Ui.Chosen : new Color(.22f, .16f, .09f, 1);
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
                GameBootstrap.TriznaDeckId => (HeroArt.BattlePortrait(art, HeroArt.TriznaHeroName, CardClass.Necromancer, true),
                    CardLocalization.Text(HeroArt.TriznaHeroName, "Правадыр Наўцаў", "Przywódca nawii", "Leader of the Nawcy"),
                    CardLocalization.Text("Некромант · Тризна", "Некрамант · Трызна", "Nekromanta · Tryzna", "Necromancer · Trizna")),
                "D_BANDITS_START" => (HeroArt.BattlePortrait(art, "Шиш", CardClass.Rogue, true),
                    CardLocalization.Label("Шиш"), CardLocalization.Text("Стартовая колода разбойников", "Стартавая калода разбойнікаў", "Talia startowa rozbójników", "Bandit starter deck")),
                "D_YAROMIR_START" => (HeroArt.BattlePortrait(art, "Яромир", CardClass.Warrior, true),
                    CardLocalization.YaromirName, CardLocalization.YaromirDeckRole(false)),
                "D_YAROMIR_TEST" => (HeroArt.BattlePortrait(art, "Яромир", CardClass.Warrior, true),
                    CardLocalization.YaromirName, CardLocalization.YaromirDeckRole(true)),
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
                "D_WARRIOR_MARCH" => (art.Find("Heroes/warrior_day"), CardLocalization.Text("Рагвалод", "Рагвалод", "Ragnvald", "Ragnvald"), CardLocalization.Text("Поход", "Паход", "Wyprawa", "March")),
                "D_VELIMIR_TWILIGHT" => (art.Find("Heroes/warlock"), CardLocalization.Text("Велимир", "Велімір", "Welimir", "Velimir"), CardLocalization.Text("Сумеречный дозор", "Змяркальная варта", "Straż Zmierzchu", "Twilight Watch")),
                "D_DRAGON" => (art.Find("HeroPortraits/HERO-DRAGON"),
                    CardLocalization.Text("Озёрный дракон", "Азёрны Цмок", "Smok Jeziorny", "Lake Dragon"),
                    CardLocalization.Text("Лепельский дракон", "Лепельскі цмок", "Smok Lepelski", "Lepel Dragon")),
                "D_MILL" => (art.Find("HeroPortraits/H-04"),
                    CardLocalization.Text("Менеск", "Менеск", "Menesk", "Menesk"),
                    CardLocalization.Text("Мельница", "Млын", "Młyn", "Mill")),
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
