using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    internal static class CardLocalization
    {
        private const string Preference = "mythical-wars.card-language";
        private static readonly string[] Languages = { "BY", "RU", "PL", "EN" };
        private static Dictionary<(string Id, string Language), Entry> _entries;

        public static string Language
        {
            get
            {
                var current = PlayerPrefs.GetString(Preference, "RU");
                return Array.IndexOf(Languages, current) >= 0 ? current : Languages[0];
            }
        }

        public static string LanguageName => Language switch
        {
            "RU" => "Русский",
            "PL" => "Polski",
            "EN" => "English",
            _ => "Беларуская"
        };

        public static string Text(string russian, string belarusian, string polish, string english) => Language switch
        {
            "BY" => belarusian,
            "PL" => polish,
            "EN" => english,
            _ => russian
        };

        public static string Label(string label) => label switch
        {
            "Все классы" => Text("Все классы", "Усе класы", "Wszystkie klasy", "All classes"),
            "Воин" => Text("Воин", "Воін", "Wojownik", "Warrior"),
            "Чернокнижник" => Text("Чернокнижник", "Чарнакніжнік", "Czarnoksiężnik", "Warlock"),
            "Некромант" => Text("Некромант", "Некрамант", "Nekromanta", "Necromancer"),
            "Хранитель леса" => Text("Хранитель леса", "Ахоўнік лесу", "Strażnik lasu", "Forest Keeper"),
            "Нейтральные" => Text("Нейтральные", "Нейтральныя", "Neutralne", "Neutral"),
            "Все типы" => Text("Все типы", "Усе тыпы", "Wszystkie typy", "All types"),
            "Существа" => Text("Существа", "Істоты", "Stworzenia", "Creatures"),
            "Заклинания" => Text("Заклинания", "Заклёны", "Zaklęcia", "Spells"),
            "Оружие" => Text("Оружие", "Зброя", "Broń", "Weapons"),
            "Любая цена" => Text("Любая цена", "Любы кошт", "Dowolny koszt", "Any cost"),
            "Существо" => Text("Существо", "Істота", "Stworzenie", "Creature"),
            "Заклинание" => Text("Заклинание", "Заклён", "Zaklęcie", "Spell"),
            "Обычная" => Text("Обычная", "Звычайная", "Pospolita", "Common"),
            "Стандартная" => Text("Стандартная", "Стандартная", "Standardowa", "Standard"),
            "Редкая" => Text("Редкая", "Рэдкая", "Rzadka", "Rare"),
            "Эпическая" => Text("Эпическая", "Эпічная", "Epicka", "Epic"),
            "Легендарная" => Text("Легендарная", "Легендарная", "Legendarna", "Legendary"),
            "Не указана" => Text("Не указана", "Не пазначана", "Nieokreślona", "Unspecified"),
            "Класс не указан" => Text("Класс не указан", "Клас не пазначаны", "Brak klasy", "Class unspecified"),
            "настройки" => Text("настройки", "налады", "ustawienia", "settings"),
            "партия" => Text("партия", "партыя", "partia", "battle"),
            "колода" => Text("колода", "калода", "talia", "deck"),
            "Последний ход не удалось сохранить." => Text("Последний ход не удалось сохранить.", "Не ўдалося захаваць апошні ход.", "Nie udało się zapisać ostatniej tury.", "Could not save the last turn."),
            "Новая колода" => Text("Новая колода", "Новая калода", "Nowa talia", "New deck"),
            "Без названия" => Text("Без названия", "Без назвы", "Bez nazwy", "Untitled"),
            "Не удалось сохранить колоду." => Text("Не удалось сохранить колоду.", "Не ўдалося захаваць калоду.", "Nie udało się zapisać talii.", "Could not save the deck."),
            "Ошибка удаления из хранилища." => Text("Ошибка удаления из хранилища.", "Не ўдалося выдаліць калоду.", "Nie udało się usunąć talii.", "Could not delete the deck."),
            " · не готова" => Text(" · не готова", " · не гатовая", " · niegotowa", " · not ready"),
            "…и ещё " => Text("…и ещё ", "…і яшчэ ", "…i jeszcze ", "…and more: "),
            "Сейчас не ваш ход." => Text("Сейчас не ваш ход.", "Цяпер не ваш ход.", "To nie twoja tura.", "It is not your turn."),
            "Герой не готов атаковать." => Text("Герой не готов атаковать.", "Герой не гатовы атакаваць.", "Bohater nie może jeszcze zaatakować.", "The hero is not ready to attack."),
            "Существо не готово атаковать." => Text("Существо не готово атаковать.", "Істота не гатовая атакаваць.", "Stworzenie nie może jeszcze zaatakować.", "The creature is not ready to attack."),
            "Атака равна 0." => Text("Атака равна 0.", "Атака роўная 0.", "Atak wynosi 0.", "Attack is 0."),
            "Место размещения недоступно." => Text("Место размещения недоступно.", "Месца недаступнае.", "To miejsce jest niedostępne.", "That slot is unavailable."),
            "Нужна подходящая цель." => Text("Нужна подходящая цель.", "Патрэбная прыдатная цэль.", "Wybierz prawidłowy cel.", "Choose a valid target."),
            "Выберите допустимую цель силы героя." => Text("Выберите допустимую цель силы героя.", "Выберыце дапушчальную цэль сілы героя.", "Wybierz prawidłowy cel mocy bohatera.", "Choose a valid target for the hero power."),
            "Карта не найдена." => Text("Карта не найдена.", "Карта не знойдзеная.", "Nie znaleziono karty.", "Card not found."),
            "Карта другого класса." => Text("Карта другого класса.", "Карта іншага класа.", "Karta innej klasy.", "Card belongs to a different class."),
            "Достигнут предел копий." => Text("Достигнут предел копий.", "Дасягнутая мяжа копій.", "Osiągnięto limit kopii.", "Copy limit reached."),
            "В колоде уже 30 карт." => Text("В колоде уже 30 карт.", "У калодзе ўжо 30 карт.", "W talii jest już 30 kart.", "The deck already has 30 cards."),
            "Выберите утверждённый класс героя." => Text("Выберите утверждённый класс героя.", "Выберыце зацверджаны клас героя.", "Wybierz dostępną klasę bohatera.", "Choose a supported hero class."),
            "Недостаточно маны." => Text("Недостаточно маны.", "Недастаткова маны.", "Za mało many.", "Not enough mana."),
            "Нет свободного места на поле." => Text("Нет свободного места на поле.", "Няма вольнага месца на полі.", "Brak miejsca na polu.", "No space on the board."),
            "Сила героя уже использована в этом ходу." => Text("Сила героя уже использована в этом ходу.", "Сіла героя ўжо выкарыстаная ў гэтым ходзе.", "Moc bohatera została już użyta w tej turze.", "Hero power already used this turn."),
            "Сила закрыта для текущего профиля кампании." => Text("Сила закрыта для текущего профиля кампании.", "Сіла недаступная ў гэтым сцэнарыі.", "Moc jest niedostępna w tym scenariuszu.", "Hero power is unavailable in this scenario."),
            _ => label
        };

        public static string HeroPowerName(string name) => name switch
        {
            "Призыв рекрута" => Text("Призыв рекрута", "Прызыў рэкрута", "Przywołanie rekruta", "Summon recruit"),
            "ФАКЕЛ" => Text("Факел", "Паходня", "Pochodnia", "Torch"),
            "Призыв идола" => Text("Призыв идола", "Прызыў ідала", "Przywołanie idola", "Summon idol"),
            "Призыв мертвеца" => Text("Призыв мертвеца", "Прызыў нябожчыка", "Przywołanie umarłego", "Summon undead"),
            "Броня Веліміра" => Text("Броня Веліміра", "Браня Веліміра", "Pancerz Wielimira", "Velimir’s armor"),
            "Тёмный удар Веліміра" => Text("Тёмный удар Веліміра", "Цёмны ўдар Веліміра", "Mroczne uderzenie Wielimira", "Velimir’s dark strike"),
            "Гартаванне зброі" => Text("Закалка оружия", "Гартаванне зброі", "Hartowanie broni", "Weapon tempering"),
            "Гартаванне" => Text("Закалка", "Гартаванне", "Hartowanie", "Tempering"),
            "Маскіроўка" => Text("Маскировка", "Маскіроўка", "Maskowanie", "Stealth"),
            "Усім мірам!" => Text("Всем миром!", "Усім мірам!", "Całą wsią!", "All Together!"),
            "Покліч продкаў" => Text("Зов предков", "Покліч продкаў", "Zew przodków", "Call of the Ancestors"),
            "Трымай строй!" => Text("Держи строй!", "Трымай строй!", "Trzymaj szyk!", "Hold Formation!"),
            "Начная варта" => Text("Ночная стража", "Начная варта", "Nocna straż", "Night Watch"),
            "Кіпцюр" => Text("Коготь", "Кіпцюр", "Pazur", "Claw"),
            "Призыв Апалчэнца" => Text("Призыв ополченца", "Прызыў апалчэнца", "Przywołanie pospolitego ruszenia", "Summon Militia"),
            "Призыв Барыкады" => Text("Призыв баррикады", "Прызыў барыкады", "Przywołanie barykady", "Summon Barricade"),
            "Сила героя" => Text("Сила героя", "Сіла героя", "Moc bohatera", "Hero power"),
            _ => name
        };

        public static event Action LanguageChanged;

        public static void NextLanguage()
        {
            PlayerPrefs.SetString(Preference, Languages[(Array.IndexOf(Languages, Language) + 1) % Languages.Length]);
            PlayerPrefs.Save();
            LanguageChanged?.Invoke();
        }

        public static string Title(CardDefinition card) => Find(card.CardId)?.title ?? card.Name;
        public static string Effect(CardDefinition card) => Find(card.CardId)?.effect ?? card.Ability ?? "";
        private static readonly Regex EffectHeadings = new Regex(
            @"(^|(?<=[.!?;])[^\S\r\n]*|^\s*)(Баявы\s+кліч|Боевой\s+клич|Okrzyk\s+bojowy|Battlecry|Перадсмяротны\s+хрып|Предсмертный\s+хрип|Agonia|Deathrattle|Правакацыя|Провокация|Prowokacja|Taunt|Маскіроўка|Маскировка|Maskowanie|Stealth|Націск|Натиск|Natarcie|Rush|Рывок|Szarża|Charge|Перараджэнне|Перерождение|Odrodzenie|Reborn)(?=\s*:|[.!?;]|$)",
            RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);

        public static string FormatEffect(string effect) =>
            EffectHeadings.Replace(effect ?? "", match =>
                (match.Index == 0 || effect[match.Index - 1] == '\n' ? "" : "\n") + "<color=#751C12><b>" + match.Groups[2].Value + "</b></color>");

        private static readonly Regex DamageNumbers = new Regex(
            @"\b\d+(?=\s+(?:урон\w*|damage\b|obraże\w*))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex AlternateDamageNumber = new Regex(
            @"(?<=\()5(?=,?\s)|(?<=(?:instead of |вместо |замест\s|zamiast ))3\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static string ApplySpellDamage(string text, string cardId, int bonus)
        {
            if (bonus == 0 || string.IsNullOrEmpty(text))
                return text;
            var updated = DamageNumbers.Replace(text, match => (int.Parse(match.Value) + bonus).ToString());
            return cardId is "CHR-010" or "KNZ-014"
                ? AlternateDamageNumber.Replace(updated, match => (int.Parse(match.Value) + bonus).ToString())
                : updated;
        }

        public static void SetFaceEffect(TMPro.TextMeshProUGUI label, string effect)
        {
            var formatted = FormatEffect(effect);
            var centered = !formatted.Contains('\n') &&
                label.GetPreferredValues(formatted, float.PositiveInfinity, float.PositiveInfinity).x <= label.rectTransform.rect.width;
            label.alignment = centered ? TMPro.TextAlignmentOptions.Center : TMPro.TextAlignmentOptions.TopLeft;
            label.text = centered ? formatted : string.Join("\n", Array.ConvertAll(formatted.Split('\n'),
                line => "<indent=4%><pos=0>" + line.Trim() + "</indent>"));
        }

        public static string Flavor(CardDefinition card) => Find(card.CardId)?.flavor ?? "";

        public static bool TryReadFace(string id, out (string Title, string Effect, string Flavor) text)
        {
            var entry = Find(id);
            text = entry == null ? default : (entry.title, entry.effect == "—" ? "" : entry.effect, entry.flavor);
            return entry != null;
        }

        private static Entry Find(string id)
        {
            if (_entries == null)
            {
                _entries = new Dictionary<(string, string), Entry>();
                var asset = Resources.Load<TextAsset>("CardTranslations");
                var rows = asset == null ? null : JsonUtility.FromJson<TranslationData>(asset.text);
                if (rows?.entries != null)
                    foreach (var entry in rows.entries)
                        _entries.Add((entry.id, entry.language), entry);
            }
            return _entries.TryGetValue((id, Language), out var result) ? result : null;
        }

        [Serializable]
        private sealed class TranslationData
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string id;
            public string language;
            public string title;
            public string effect;
            public string flavor;
        }
    }
}