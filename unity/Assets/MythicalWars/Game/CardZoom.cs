using System.Collections.Generic;
using MythicalWars.Engine.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicalWars.Game
{
    // One card large with its details. Outside clicks and Esc close it.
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

        public static CardZoom Show(Transform parent, BattleArt art, CardDefinition card,
            IReadOnlyList<CardDefinition> browse = null)
        {
            // Denser than the .9 of the contract: blended in linear colour, .9 lets the panels behind show through the text.
            var shade = Ui.Panel("Zoom", parent, null, new Color(.02f, .018f, .015f, .97f), 0, 0, Ui.Width, Ui.Height, true);
            var zoom = shade.gameObject.AddComponent<CardZoom>();
            var close = shade.gameObject.AddComponent<PointerRelay>();
            close.Clicked = zoom.Close;
            close.RightClicked = zoom.Close;
            EscapeClose.Add(shade.gameObject, zoom.Close);
            var window = Ui.Rect("Window", shade.transform, 0, 0, Ui.Width, Ui.Height);
            RectTransform content = null;
            Button previous = null;
            Button next = null;
            var index = -1;
            if (browse != null)
                for (var i = 0; i < browse.Count; i++)
                    if (browse[i].CardId == card.CardId)
                    {
                        index = i;
                        break;
                    }

            void Draw(CardDefinition current)
            {
                if (content != null)
                {
                    content.gameObject.SetActive(false);
                    Destroy(content.gameObject);
                }
                content = Ui.Rect("Card preview", window, 0, 0, Ui.Width, Ui.Height);
                DrawCard(content, art, current);
            }

            void Navigate(int delta)
            {
                var target = index + delta;
                if (target < 0 || target >= browse.Count)
                    return;
                index = target;
                Draw(browse[index]);
                RefreshArrow(previous, index > 0);
                RefreshArrow(next, index + 1 < browse.Count);
                previous.transform.SetAsLastSibling();
                next.transform.SetAsLastSibling();
            }

            Draw(card);
            if (index >= 0)
            {
                previous = Arrow(window, art, false, () => Navigate(-1), index > 0);
                next = Arrow(window, art, true, () => Navigate(1), index + 1 < browse.Count);
            }
            Ui.PopIn(window, window.gameObject.AddComponent<CanvasGroup>());
            return zoom;
        }

        private static Button Arrow(RectTransform window, BattleArt art, bool next, System.Action action, bool enabled)
        {
            var button = Ui.Button(next ? "Next card" : "Previous card", window, art["Board/panel"], Ui.Dark,
                next ? ">" : "<", 44, next ? 1785 : 140, 484, 74, 80, action);
            // Disabled Selectables can otherwise look the same against the dark panel.
            button.gameObject.AddComponent<CanvasGroup>();
            RefreshArrow(button, enabled);
            return button;
        }

        private static void RefreshArrow(Button button, bool enabled)
        {
            button.interactable = enabled;
            button.GetComponent<CanvasGroup>().alpha = enabled ? 1f : .45f;
        }

        private static void DrawCard(RectTransform window, BattleArt art, CardDefinition card)
        {
            var face = CardView.Create(window, art, card.CardId, null, 600);
            Ui.Place(face.Rect, 300, 90);
            face.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            // A solid plate under the text: nothing of the screen behind shows through the words.
            Ui.Window("Plate", window, art["Board/panel"], 930, 110, 820, 800);
            Ui.Title("Name", window, CardLocalization.Title(card), 56, 960, 140, 760, 90).alignment = TextAlignmentOptions.Left;
            Ui.Text("Id", window, card.CardId, 24, 960, 230, 760, 36, Ui.Gold, TextAlignmentOptions.Left);
            var details = Details(card);
            var effect = CardLocalization.FormatEffect(CardLocalization.Effect(card)).Replace("#751C12", "#FFC578");
            var flavorText = CardLocalization.Flavor(card);
            var glossary = Glossary(card.Ability);
            const int rowHeight = 29;
            var glossaryHeight = glossary.Count * 64;
            var detailsBottom = (string.IsNullOrWhiteSpace(flavorText) ? 808 : 738) - glossaryHeight;
            var latestTop = detailsBottom - details.Count * rowHeight;
            var detailsTop = 282f;
            if (!string.IsNullOrWhiteSpace(effect) && effect != "—")
            {
                var ability = Ui.Text("Ability", window, effect, 33, 960, 280, 760, latestTop - 296, Ui.Pale, TextAlignmentOptions.TopLeft);
                ability.enableAutoSizing = true;
                ability.fontSizeMin = 20;
                ability.fontSizeMax = 33;
                var preferred = ability.GetPreferredValues(effect, 760, float.PositiveInfinity).y;
                detailsTop = Mathf.Clamp(296 + preferred, 310, latestTop);
            }
            for (var index = 0; index < details.Count; index++)
            {
                var property = Ui.Text("Property", window, details[index], 23, 960, detailsTop + rowHeight * index, 760, rowHeight,
                    Ui.Pale, TextAlignmentOptions.Left);
                property.enableAutoSizing = true;
                property.fontSizeMin = 18;
                property.fontSizeMax = 23;
            }
            if (!string.IsNullOrWhiteSpace(flavorText))
            {
                var flavorTop = detailsTop + details.Count * rowHeight + 14;
                var flavor = Ui.Text("Flavor", window, flavorText, 24, 960, flavorTop, 760, 809 - glossaryHeight - flavorTop, Ui.Pale,
                    TextAlignmentOptions.TopLeft);
                flavor.fontStyle = FontStyles.Italic;
                flavor.enableAutoSizing = true;
                flavor.fontSizeMin = 18;
                flavor.fontSizeMax = 24;
            }
            for (var index = 0; index < glossary.Count; index++)
            {
                var help = Ui.Text("Keyword", window, glossary[index], 23, 960, 809 - glossaryHeight + index * 64, 760, 60,
                    Ui.Pale, TextAlignmentOptions.TopLeft);
                help.enableAutoSizing = true;
                help.fontSizeMin = 18;
                help.fontSizeMax = 23;
            }
            var limit = DeckRules.CopyLimit(card);
            Ui.Text("Copies", window, limit > 0 ? CardLocalization.Text("Копий в колоде: до ", "Копій у калодзе: да ", "Kopii w talii: maks. ", "Copies per deck: up to ") + limit : CardLocalization.Text("В колоду не берётся", "У калоду не бярэцца", "Nie można dodać do talii", "Cannot be added to a deck"), 28, 960, 820, 760, 50, Ui.Pale,
                TextAlignmentOptions.Left);
        }

        private static List<string> Glossary(string effect)
        {
            var entries = new List<string>();
            void Add(string name, string definition)
            {
                entries.Add("<color=#D1AA61><b>" + name + "</b></color> · " + definition);
            }

            if (effect.IndexOf("Грамад", System.StringComparison.OrdinalIgnoreCase) >= 0)
                Add(CardLocalization.Text("Громада", "Грамада", "Gromada", "Community"), CardLocalization.Text(
                    "Действует, если на вашей стороне поля есть хотя бы три Крестьянина-Человека.",
                    "Дзейнічае, калі на вашым баку поля ёсць не менш за трох Сялян-Людзей.",
                    "Działa, gdy po twojej stronie pola jest co najmniej trzech Chłopów-Ludzi.",
                    "Active while you control at least three Human Peasants."));
            if (effect.IndexOf("Стая", System.StringComparison.OrdinalIgnoreCase) >= 0)
                Add(CardLocalization.Text("Стая", "Стая", "Stado", "Pack"), CardLocalization.Text(
                    "Действует, если на вашей стороне поля есть другая Касна.",
                    "Дзейнічае, калі на вашым баку поля ёсць іншая Касна.",
                    "Działa, gdy kontrolujesz inną Kasnę.",
                    "Active while you control another Kasna."));
            if (effect.IndexOf("замароз", System.StringComparison.OrdinalIgnoreCase) >= 0)
                Add(CardLocalization.Text("Заморозка", "Замарозка", "Zamrożenie", "Freeze"), CardLocalization.Text(
                    "Цель не может атаковать до конца следующего хода своего владельца.",
                    "Цэль не можа атакаваць да канца наступнага ходу свайго ўладальніка.",
                    "Cel nie może atakować do końca następnej tury swojego właściciela.",
                    "The target cannot attack until the end of its owner's next turn."));
            return entries;
        }

        private static List<string> Details(CardDefinition card)
        {
            var details = new List<string>();
            void Add(string label, string value)
            {
                if (!string.IsNullOrWhiteSpace(value) && value != "—" && value != "-")
                    details.Add("<color=#D1AA61><b>" + label + "</b></color> · " + value);
            }
            string Field(string name)
            {
                foreach (var field in card.Fields)
                    if (field.Name == name)
                        return field.Text;
                return null;
            }

            Add(CardLocalization.Text("Тип карты", "Тып карты", "Typ karty", "Card type"), CardLocalization.Label(Types[card.Type]));
            Add(CardLocalization.Text("Класс", "Клас", "Klasa", "Class"), PropertyValue(Field("classId")));
            if (card.Rarity.HasValue && Rarities.TryGetValue(card.Rarity.Value, out var rarity))
                Add(CardLocalization.Text("Редкость", "Рэдкасць", "Rzadkość", "Rarity"), CardLocalization.Label(rarity));
            Add(CardLocalization.Text("Тип существа", "Тып істоты", "Typ stworzenia", "Creature type"), PropertyValue(Field("creatureTypeId")));
            Add(CardLocalization.Text("Подтип", "Падтып", "Podtyp", "Subtype"), PropertyValue(Field("subtype")));
            Add(CardLocalization.Text("Время суток", "Час сутак", "Pora dnia", "Time affinity"), PropertyValue(Field("timeAffinityId")));
            Add(CardLocalization.Text("Школа", "Школа", "Szkoła", "School"), PropertyValue(Field("schoolId")));
            Add(CardLocalization.Text("Форма", "Форма", "Forma", "Form"), PropertyValue(Field("spellForm")));
            if (card.CostValue.HasValue)
            {
                var resource = card.CostType == CostType.Corpses
                    ? CardLocalization.Text("трупы", "трупы", "zwłoki", "Corpses")
                    : CardLocalization.Text("мана", "мана", "mana", "Mana");
                Add(CardLocalization.Text("Стоимость", "Кошт", "Koszt", "Cost"), $"{card.CostValue} ({resource})" + (card.AdditionalCorpseCost > 0
                    ? $" + {card.AdditionalCorpseCost} ({CardLocalization.Text("трупы", "трупы", "zwłoki", "Corpses")})"
                    : ""));
            }
            if (card.Attack.HasValue && card.Health.HasValue)
                Add(CardLocalization.Text("Атака / здоровье", "Атака / здароўе", "Atak / zdrowie", "Attack / health"), $"{card.Attack} / {card.Health}");
            if (card.Attack.HasValue && card.Durability.HasValue)
                Add(CardLocalization.Text("Атака / прочность", "Атака / трываласць", "Atak / trwałość", "Attack / durability"), $"{card.Attack} / {card.Durability}");
            return details;
        }

        private static string PropertyValue(string value) => value switch
        {
            "Чалавек" => CardLocalization.Text("Человек", "Чалавек", "Człowiek", "Human"),
            "Дух" => CardLocalization.Text("Дух", "Дух", "Duch", "Spirit"),
            "Нежыць" => CardLocalization.Text("Нежить", "Нежыць", "Nieumarły", "Undead"),
            "Мярцвяк" => CardLocalization.Text("Мертвец", "Мярцвяк", "Trup", "Corpse"),
            "Звер" => CardLocalization.Text("Зверь", "Звер", "Bestia", "Beast"),
            "Дракон" => CardLocalization.Text("Дракон", "Дракон", "Smok", "Dragon"),
            "Нечысць" => CardLocalization.Text("Нечисть", "Нечысць", "Nieczystość", "Unholy creature"),
            "Нячысьцік" => CardLocalization.Text("Нечистик", "Нячысьцік", "Nieczystek", "Imp"),
            "Русалка" => CardLocalization.Text("Русалка", "Русалка", "Rusałka", "Rusalka"),
            "Конструкт" => CardLocalization.Text("Конструкт", "Конструкт", "Konstrukt", "Construct"),
            "Дружына" => CardLocalization.Text("Дружина", "Дружына", "Drużyna", "Retinue"),
            "Дружыннік" => CardLocalization.Text("Дружинник", "Дружыннік", "Drużynnik", "Retainer"),
            "Ахоўнік" => CardLocalization.Text("Страж", "Ахоўнік", "Strażnik", "Guard"),
            "Злыдзень" => CardLocalization.Text("Злыдень", "Злыдзень", "Złyduń", "Zlydzen"),
            "Начніца" => CardLocalization.Text("Ночница", "Начніца", "Nocnica", "Night Hag"),
            "Мара" => CardLocalization.Text("Мара", "Мара", "Mara", "Mare"),
            "Пачвара" => CardLocalization.Text("Чудовище", "Пачвара", "Potwór", "Monster"),
            "Вупыр" => CardLocalization.Text("Упырь", "Вупыр", "Upiór", "Vampire"),
            "Збіральнік" => CardLocalization.Text("Собиратель", "Збіральнік", "Zbieracz", "Collector"),
            "Хапун" => CardLocalization.Text("Хапун", "Хапун", "Chapun", "Khapun"),
            "Прывід" => CardLocalization.Text("Призрак", "Прывід", "Duch", "Ghost"),
            "Птушка" => CardLocalization.Text("Птица", "Птушка", "Ptak", "Bird"),
            "Абаротні" => CardLocalization.Text("Оборотни", "Абаротні", "Zmiennokształtni", "Shapeshifters"),
            "Стыхія" => CardLocalization.Text("Стихия", "Стыхія", "Żywioł", "Element"),
            "Селянін" => CardLocalization.Text("Крестьянин", "Селянін", "Chłop", "Peasant"),
            "Кот" => CardLocalization.Text("Кот", "Кот", "Kot", "Cat"),
            "Касны" => CardLocalization.Text("Касны", "Касны", "Kasny", "Kasna"),
            "Цень" => CardLocalization.Text("Тень", "Цень", "Cień", "Shadow"),
            "Воўк" => CardLocalization.Text("Волк", "Воўк", "Wilk", "Wolf"),
            "Мядзведзь" => CardLocalization.Text("Медведь", "Мядзведзь", "Niedźwiedź", "Bear"),
            "Расліна" => CardLocalization.Text("Растение", "Расліна", "Roślina", "Plant"),
            "Парадак" => CardLocalization.Text("Порядок", "Парадак", "Porządek", "Order"),
            "Жыццё" => CardLocalization.Text("Жизнь", "Жыццё", "Życie", "Life"),
            "Вада" => CardLocalization.Text("Вода", "Вада", "Woda", "Water"),
            "Агонь" => CardLocalization.Text("Огонь", "Агонь", "Ogień", "Fire"),
            "Цемра" => CardLocalization.Text("Тьма", "Цемра", "Ciemność", "Darkness"),
            "Прырода" => CardLocalization.Text("Природа", "Прырода", "Natura", "Nature"),
            "Свет" => CardLocalization.Text("Свет", "Свет", "Światło", "Light"),
            "Ритуал" => CardLocalization.Text("Ритуал", "Рытуал", "Rytuał", "Ritual"),
            "Призыв" => CardLocalization.Text("Призыв", "Прызыў", "Przywołanie", "Summon"),
            "Ловушка" => CardLocalization.Text("Ловушка", "Пастка", "Pułapka", "Trap"),
            "Дзень" => CardLocalization.Text("День", "Дзень", "Dzień", "Day"),
            "Ноч" => CardLocalization.Text("Ночь", "Ноч", "Noc", "Night"),
            "Дзень і Ноч" => CardLocalization.Text("День и ночь", "Дзень і Ноч", "Dzień i noc", "Day and night"),
            "Нейтральная" => CardLocalization.Text("Нейтральная", "Нейтральная", "Neutralna", "Neutral"),
            _ => CardLocalization.Label(value)
        };

        public void Close()
        {
            Destroy(gameObject);
        }
    }
}
