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
            "Шиш" => Text("Шиш", "Шыш", "Szysz", "Shysh"),
            "Чародей" => Text("Чародей", "Чарадзей", "Czarodziej", "Sorcerer"),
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
            "Эту карту можно разыграть с вашего следующего хода." => Text("Эту карту можно разыграть с вашего следующего хода.", "Гэтую карту можна разыграць з вашага наступнага ходу.", "Tę kartę możesz zagrać od swojej następnej tury.", "You can play this card starting on your next turn."),
            "Выберите существо, которое Хапун заберёт в руку." => Text("Выберите существо, которое Хапун заберёт в руку.", "Выберыце істоту, якую Хапун забярэ ў вашу руку.", "Wybierz stworzenie, które Chapun zabierze do twojej ręki.", "Choose a creature for Khapun to take into your hand."),
            "Недостаточно маны." => Text("Недостаточно маны.", "Недастаткова маны.", "Za mało many.", "Not enough mana."),
            "Нет свободного места на поле." => Text("Нет свободного места на поле.", "Няма вольнага месца на полі.", "Brak miejsca na polu.", "No space on the board."),
            "Сила героя уже использована в этом ходу." => Text("Сила героя уже использована в этом ходу.", "Сіла героя ўжо выкарыстаная ў гэтым ходзе.", "Moc bohatera została już użyta w tej turze.", "Hero power already used this turn."),
            "Сила закрыта для текущего профиля кампании." => Text("Сила закрыта для текущего профиля кампании.", "Сіла недаступная ў гэтым сцэнарыі.", "Moc jest niedostępna w tym scenariuszu.", "Hero power is unavailable in this scenario."),
            "В вашем кладбище нет подходящих существ." => Text("В вашем кладбище нет подходящих существ.", "На вашых могілках няма прыдатных істот.", "Na twoim cmentarzu nie ma odpowiednich stworzeń.", "There are no eligible creatures in your graveyard."),
            "Выберите карты для эффекта." => Text("Выберите карты для эффекта.", "Абярыце карты для эфекту.", "Wybierz karty dla efektu.", "Choose cards for this effect."),
            "Выберите существо или героя для лечения." => Text("Выберите существо или героя для лечения.", "Абярыце істоту або героя для лячэння.", "Wybierz stworzenie lub bohatera do uleczenia.", "Choose a creature or hero to heal."),
            "Для «ВОГНЕННЫ ДУХ» выберите вражеское существо." => Text("Для «ВОГНЕННЫ ДУХ» выберите вражеское существо.", "Для «ВОГНЕННЫ ДУХ» абярыце варожую істоту.", "Dla Ognistego Ducha wybierz wrogie stworzenie.", "Choose an enemy creature for Fire Spirit."),
            "Для этой ловушки нет свободного места или она уже выставлена." => Text("Для этой ловушки нет свободного места или она уже выставлена.", "Для гэтай пасткі няма месца або яна ўжо выстаўлена.", "Brak miejsca na tę pułapkę lub jest już ustawiona.", "There is no space for this trap, or it is already set."),
            "Карта больше недоступна. Обновите выбор." => Text("Карта больше недоступна. Обновите выбор.", "Карта больш недаступная. Абярыце зноў.", "Karta jest już niedostępna. Wybierz ponownie.", "That card is no longer available. Choose again."),
            "Касцяны ваяр не атакует героев." => Text("Касцяны ваяр не атакует героев.", "Касцяны ваяр не атакуе герояў.", "Kościany wojownik nie atakuje bohaterów.", "The Bone Warrior cannot attack heroes."),
            "Муллиган завершён." => Text("Муллиган завершён.", "Замена пачатковых карт завершана.", "Wymiana kart początkowych zakończona.", "Starting hand replacement is complete."),
            "На поле уже семь существ." => Text("На поле уже семь существ.", "На полі ўжо сем істот.", "Na polu jest już siedem stworzeń.", "There are already seven creatures on the board."),
            "Націск в ход появления разрешает атаковать только существ." => Text("Націск в ход появления разрешает атаковать только существ.", "Націск у ход з’яўлення дазваляе атакаваць толькі істот.", "W turze zagrania Natarcie pozwala atakować tylko stworzenia.", "On the turn it enters play, Rush can only attack creatures."),
            "Не ход управляемого игрока." => Text("Не ход управляемого игрока.", "Цяпер ход іншага гульца.", "Teraz jest tura drugiego gracza.", "It is the other player’s turn."),
            "Недопустимая цель: проверьте Правакацыю и Маскіроўку." => Text("Недопустимая цель: проверьте Правакацыю и Маскіроўку.", "Няправільная цэль: праверце Правакацыю і Маскіроўку.", "Nieprawidłowy cel. Sprawdź Prowokację i Kamuflaż.", "Invalid target. Check Taunt and Stealth."),
            "Недостаточно трупов." => Text("Недостаточно трупов.", "Недастаткова трупаў.", "Za mało zwłok.", "Not enough corpses."),
            "Нет атаки или здоровья." => Text("Нет атаки или здоровья.", "Няма атакі або здароўя.", "Brak ataku lub zdrowia.", "Attack or health is missing."),
            "Нет атаки или прочности." => Text("Нет атаки или прочности.", "Няма атакі або трываласці.", "Brak ataku lub wytrzymałości.", "Attack or durability is missing."),
            "Нет доступного вражеского существа." => Text("Нет доступного вражеского существа.", "Няма даступнай варожай істоты.", "Brak dostępnego wrogiego stworzenia.", "No enemy creature is available."),
            "Нет дружелюбного существа." => Text("Нет дружелюбного существа.", "Няма саюзнай істоты.", "Brak sojuszniczego stworzenia.", "No friendly creature is available."),
            "Нет места для оживления." => Text("Нет места для оживления.", "Няма месца для ажыўлення.", "Brak miejsca na wskrzeszenie.", "There is no room to revive a creature."),
            "Нет подходящей цели для карты." => Text("Нет подходящей цели для карты.", "Няма прыдатнай цэлі для карты.", "Brak odpowiedniego celu dla tej karty.", "There is no valid target for this card."),
            "Нет своего Дружынніка." => Text("Нет своего Дружынніка.", "Няма свайго Дружынніка.", "Brak sojuszniczego Drużynnika.", "You have no friendly Druzhina creature."),
            "Нужно экипировать оружие." => Text("Нужно экипировать оружие.", "Трэба экіпіраваць зброю.", "Musisz wyposażyć broń.", "Equip a weapon first."),
            "Нужны разные карты, а не копии одной." => Text("Нужны разные карты, а не копии одной.", "Патрэбны розныя карты, а не копіі адной.", "Wybierz różne karty zamiast kopii tej samej.", "Choose different cards rather than copies of one card."),
            "Один и тот же экземпляр выбран повторно." => Text("Один и тот же экземпляр выбран повторно.", "Адзін і той жа асобнік абраны паўторна.", "Ten sam egzemplarz wybrano ponownie.", "The same copy was selected twice."),
            "Уже ожидают три Ритуала." => Text("Уже ожидают три Ритуала.", "Ужо чакаюць тры Рытуалы.", "Trzy Rytuały już oczekują.", "Three Rituals are already pending."),
            "Условие ритуала: минимум три трупа." => Text("Условие ритуала: минимум три трупа.", "Умова рытуалу: не менш за тры трупы.", "Rytuał wymaga co najmniej trzech zwłok.", "The Ritual requires at least three corpses."),
            "Цель огня нужна только для «ВОГНЕННЫ ДУХ»." => Text("Цель огня нужна только для «ВОГНЕННЫ ДУХ».", "Цэль агню патрэбна толькі для «ВОГНЕННЫ ДУХ».", "Cel ognia wybiera się tylko dla Ognistego Ducha.", "Only Fire Spirit needs a fire target."),
            "Эффект заклинания ещё не реализован или текст изменён относительно библиотеки." => Text("Эффект заклинания ещё не реализован или текст изменён относительно библиотеки.", "Эфект заклёну яшчэ не рэалізаваны або яго тэкст змяніўся адносна бібліятэкі.", "Efekt zaklęcia nie jest jeszcze dostępny lub jego tekst różni się od biblioteki.", "This spell’s effect is not implemented yet or its text differs from the card library."),
            "Ведун" => Text("Ведун", "Вядун", "Wiedun", "Seer"),
            "Заклинатель" => Text("Заклинатель", "Заклінальнік", "Zaklinacz", "Conjurer"),
            "Разбойник" => Text("Разбойник", "Разбойнік", "Rozbójnik", "Rogue"),
            "Фракционные ограничения и требования ключевых карт без структурированного поля в исходной таблице не проверяются." =>
                Text(label, "Фракцыйныя абмежаванні і патрабаванні ключавых карт не правяраюцца без адпаведнага поля ў табліцы.",
                    "Ograniczenia frakcji i wymagania kart kluczowych bez odpowiedniego pola w tabeli nie są sprawdzane.",
                    "Faction restrictions and key card requirements cannot be checked without the corresponding fields in the source table."),
            _ => label
        };

        internal static string YaromirName => Text("Яромир", "Ярамір", "Jaromir", "Yaromir");

        internal static string YaromirDeckRole(bool test) => test
            ? Text("Тестовая колода Воина", "Тэставая калода Воіна", "Talia testowa Wojownika", "Warrior test deck")
            : Text("Стартовая колода Воина", "Стартавая калода Воіна", "Talia startowa Wojownika", "Warrior starter deck");

        public static string HeroPowerName(string name) => name switch
        {
            "Клинок" => Text("Клинок", "Клінок", "Ostrze", "Blade"),
            "Лассо" => Text("Лассо", "Ласо", "Lasso", "Lasso"),
            "Удар мечом" => Text("Удар мечом", "Удар мячом", "Cios mieczem", "Sword Strike"),
            "Закрыться щитом" => Text("Закрыться щитом", "Прыкрыцца шчытом", "Osłoń się tarczą", "Raise Shield"),
            "Призыв рекрута" => Text("Призыв рекрута", "Прызыў рэкрута", "Przywołanie rekruta", "Summon recruit"),
            "ФАКЕЛ" => Text("Факел", "Паходня", "Pochodnia", "Torch"),
            "Призыв идола" => Text("Призыв идола", "Прызыў ідала", "Przywołanie idola", "Summon idol"),
            "Призыв мертвеца" => Text("Призыв мертвеца", "Прызыў нябожчыка", "Przywołanie umarłego", "Summon undead"),
            "Светлы ўдар Веліміра" => Text("Светлый удар Велимира", "Светлы ўдар Веліміра", "Jasny cios Welimira", "Velimir’s Light Strike"),
            "Тёмный удар Веліміра" => Text("Тёмный удар Велимира", "Цёмны ўдар Веліміра", "Mroczne uderzenie Wielimira", "Velimir’s dark strike"),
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
            "Каменны жарон" => Text("Каменный жёрнов", "Каменны жарон", "Kamienne żarno", "Stone Millstone"),
            "Начны збор" => Text("Ночной сбор", "Начны збор", "Nocny zbiór", "Night Harvest"),
            "Прызваць яйка" => Text("Призыв яйца", "Прызваць яйка", "Przywołanie jaja", "Summon Egg"),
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
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.text = FormatEffect(effect).Trim();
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