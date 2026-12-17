using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    internal sealed class CampaignRun
    {
        internal sealed class Quest
        {
            public Quest(string id, Func<string> title, Func<string> description, Func<string> unlockHint, string enemyDeckId,
                float x, float y, int roadNode, params string[] prerequisites)
            {
                Id = id;
                _title = title;
                _description = description;
                _unlockHint = unlockHint;
                EnemyDeckId = enemyDeckId;
                Position = new Vector2(x, y);
                RoadNode = roadNode;
                Prerequisites = prerequisites;
            }

            public string Id { get; }
            private readonly Func<string> _title;
            private readonly Func<string> _description;
            private readonly Func<string> _unlockHint;
            public string Title => _title();
            public string Description => _description();
            public string UnlockHint => _unlockHint();
            public string EnemyDeckId { get; }
            public Vector2 Position { get; }
            public int RoadNode { get; }
            public IReadOnlyList<string> Prerequisites { get; }
        }

        // Text, deck IDs and dependencies are from the “Квесты” tab, read on 2026-12-08.
        // Coordinates are initial placements on the supplied Tusmur illustration.
        public static IReadOnlyList<Quest> Quests { get; } = new Quest[]
        {
            new Quest("Q000", () => CardLocalization.Text("Защита города — вступительный бой", "Абарона горада — уступны бой", "Obrona miasta — bitwa wstępna", "Defend the city — opening battle"),
                () => CardLocalization.Text("Яромир сражается с Чернобогом за город.", "Ярамір змагаецца з Чарнабогам за горад.", "Jaromir walczy z Czarnobogiem o miasto.", "Yaromir fights Chernobog for the city."), () => CardLocalization.Text("Начните новую игру.", "Пачніце новую гульню.", "Rozpocznij nową grę.", "Start a new game."), "D_TUTORIAL_CHERNOBOG",
                0.65f, 0.257f, 0),
            new Quest("Q005", () => CardLocalization.Text("Поединок за ополчение", "Паядынак за апалчэнне", "Pojedynek o dowództwo nad milicją", "Duel for the militia"),
                () => CardLocalization.Text("Основной Воин и Пакацігарошак определяют, кто возглавит ополчение.", "Воін і Пакацігарошак вызначаюць, хто ўзначаліць апалчэнне.", "Wojownik i Pakaciharoszak rozstrzygają, kto poprowadzi milicję.", "The Warrior and Pakaciharoshak duel for command of the militia."), () => CardLocalization.Text("Выиграйте вступительный бой за город.", "Перамажыце ва ўступным баі за горад.", "Wygraj bitwę wstępną o miasto.", "Win the opening battle for the city."), "D_START_MILITIA",
                0.630f, 0.381f, 4, "Q000"),
            new Quest("Q010", () => CardLocalization.Text("Тренировочный лагерь", "Трэніровачны лагер", "Obóz treningowy", "Training camp"),
                () => CardLocalization.Text("Яромир проходит тренировочный бой против дружины.", "Ярамір праходзіць трэніровачны бой супраць дружыны.", "Jaromir rozgrywa walkę treningową przeciwko drużynie.", "Yaromir faces the retinue in a training battle."), () => CardLocalization.Text("Победите в поединке за ополчение.", "Перамажыце ў паядынку за апалчэнне.", "Wygraj pojedynek o dowództwo nad milicją.", "Win the duel for the militia."), "D_TRAINING_WARRIOR",
                0.744f, 0.494f, 9, "Q005"),
            new Quest("Q020", () => CardLocalization.Text("Битва за кузню", "Бітва за кузню", "Bitwa o kuźnię", "Battle for the forge"),
                () => CardLocalization.Text("Кузня — одна из первых доступных боевых задач. Противник и подробности конфликта ещё не определены.", "Кузня — адна з першых баявых задач. Праціўнік і падрабязнасці канфлікту яшчэ не вызначаны.", "Kuźnia to jedno z pierwszych zadań bojowych. Przeciwnik i szczegóły konfliktu nie są jeszcze ustalone.", "The forge is one of the first combat quests. The opponent and details are still to be determined."), () => CardLocalization.Text("Завершите тренировку в лагере.", "Завяршыце трэніроўку ў лагеры.", "Ukończ trening w obozie.", "Complete training at the camp."), "D_FORGE",
                0.518f, 0.538f, 15, "Q010"),
            new Quest("Q030", () => CardLocalization.Text("Восстание крестьян", "Паўстанне сялян", "Bunt chłopów", "Peasant uprising"),
                () => CardLocalization.Text("Предстоит бой с тематической колодой восставших крестьян. Причины восстания ещё не описаны.", "Вас чакае бой з калодай паўсталых сялян. Прычыны паўстання яшчэ не апісаны.", "Czeka cię walka z talią zbuntowanych chłopów. Przyczyny buntu nie zostały jeszcze opisane.", "Face a deck of rebel peasants. The cause of the uprising is still to be determined."), () => CardLocalization.Text("Завершите тренировку в лагере.", "Завяршыце трэніроўку ў лагеры.", "Ukończ trening w obozie.", "Complete training at the camp."), "D_PEASANTS",
                0.767f, 0.635f, 9, "Q010"),
            new Quest("Q040", () => CardLocalization.Text("Задание ворожбитки", "Заданне варажбіткі", "Zadanie wróżbitki", "The seer’s task"),
                () => CardLocalization.Text("Ворожбитка даёт боевое задание. Противник и сюжетная задача ещё не определены.", "Варажбітка дае баявое заданне. Праціўнік і мэта яшчэ не вызначаны.", "Wróżbitka zleca zadanie bojowe. Przeciwnik i cel nie są jeszcze ustalone.", "The seer gives you a combat quest. The opponent and objective are still to be determined."), () => CardLocalization.Text("Завершите тренировку в лагере.", "Завяршыце трэніроўку ў лагеры.", "Ukończ trening w obozie.", "Complete training at the camp."), "D_WITCH",
                0.568f, 0.684f, 13, "Q010"),
            new Quest("Q050", () => CardLocalization.Text("Очистить мельницу", "Ачысціць млын", "Oczyść młyn", "Clear the mill"),
                () => CardLocalization.Text("После кузни открывается отдельное боевое задание на мельнице. Противник ещё не определён.", "Пасля кузні адкрываецца бой на млыне. Праціўнік яшчэ не вызначаны.", "Po bitwie o kuźnię odblokujesz walkę przy młynie. Przeciwnik nie jest jeszcze ustalony.", "The forge victory unlocks a battle at the mill. The opponent is still to be determined."), () => CardLocalization.Text("Одержите победу в битве за кузню.", "Перамажыце ў бітве за кузню.", "Wygraj bitwę o kuźnię.", "Win the battle for the forge."), "D_MILL",
                0.301f, 0.502f, 22, "Q020"),
            new Quest("Q060", () => CardLocalization.Text("Лес разбойников", "Лес разбойнікаў", "Las rozbójników", "Bandit woods"),
                () => CardLocalization.Text("Дополнительный бой с разбойниками позволяет усилить колоду. Выполнение задания ворожбитки должно облегчить этот бой.", "Дадатковы бой з разбойнікамі дазваляе ўзмацніць калоду. Заданне варажбіткі можа дапамагчы ў гэтым баі.", "Dodatkowa walka z rozbójnikami pozwala wzmocnić talię. Ukończenie zadania wróżbitki może ułatwić starcie.", "An optional battle against bandits can strengthen your deck. Completing the seer’s task may help in this fight."), () => CardLocalization.Text("Победите восставших крестьян.", "Перамажыце паўсталых сялян.", "Pokonaj zbuntowanych chłopów.", "Defeat the rebel peasants."), "D_BANDITS",
                0.894f, 0.196f, 5, "Q030"),
            new Quest("Q070", () => CardLocalization.Text("Варгин", "Варгін", "Wargin", "Vargin"),
                () => CardLocalization.Text("Необязательная встреча с Варгином после выполнения задания ворожбитки.", "Неабавязковая сустрэча з Варгінам пасля задання варажбіткі.", "Opcjonalne spotkanie z Warginem po ukończeniu zadania wróżbitki.", "An optional encounter with Vargin after the seer’s task."), () => CardLocalization.Text("Выполните задание ворожбитки.", "Выканайце заданне варажбіткі.", "Ukończ zadanie wróżbitki.", "Complete the seer’s task."), "D_VARGIN",
                0.097f, 0.563f, 23, "Q040"),
            new Quest("Q080", () => CardLocalization.Text("Страсти на холме", "Жарсці на ўзгорку", "Niepokoje na wzgórzu", "Trouble on the hill"),
                () => CardLocalization.Text("Первая битва с противником класса Чернокнижник открывает дальнейшие локации для усиления колоды.", "Першая бітва з Чарнакніжнікам адкрывае новыя месцы, дзе можна ўзмацніць калоду.", "Pierwsza bitwa z Czarnoksiężnikiem odblokowuje miejsca, w których możesz wzmocnić talię.", "Your first battle against a Warlock opens new locations where you can strengthen your deck."), () => CardLocalization.Text("Выполните задание ворожбитки.", "Выканайце заданне варажбіткі.", "Ukończ zadanie wróżbitki.", "Complete the seer’s task."), "D_HILL_WARLOCK",
                0.874f, 0.894f, 8, "Q040"),
            new Quest("Q090", () => CardLocalization.Text("Болотные топи", "Багна", "Bagniste mokradła", "The marshes"),
                () => CardLocalization.Text("Одна из локаций, открываемых победой в «Страстях на холме», для дополнительного усиления колоды.", "Гэта месца адкрываецца пасля перамогі ў «Жарсцях на ўзгорку» і дазваляе ўзмацніць калоду.", "To miejsce odblokowuje się po wygraniu zadania „Niepokoje na wzgórzu” i pozwala wzmocnić talię.", "This location opens after Trouble on the Hill and offers a chance to strengthen your deck."), () => CardLocalization.Text("Победите в «Страстях на холме».", "Перамажыце ў «Жарсцях на ўзгорку».", "Wygraj zadanie „Niepokoje na wzgórzu”.", "Win Trouble on the Hill."), "D_SWAMP",
                0.231f, 0.727f, 22, "Q080"),
            new Quest("Q100", () => CardLocalization.Text("Русалки", "Русалкі", "Rusałki", "Rusalkas"),
                () => CardLocalization.Text("Тематическая встреча с русалками в дополнительной ветке прохождения.", "Тэматычная сустрэча з русалкамі ў дадатковай галіне кампаніі.", "Spotkanie z rusałkami w opcjonalnej gałęzi kampanii.", "An optional campaign encounter with rusalkas."), () => CardLocalization.Text("Победите в «Страстях на холме».", "Перамажыце ў «Жарсцях на ўзгорку».", "Wygraj zadanie „Niepokoje na wzgórzu”.", "Win Trouble on the Hill."), "D_MERMAIDS",
                0.272f, 0.947f, 17, "Q080"),
            new Quest("Q120", () => CardLocalization.Text("Лепельский дракон", "Лепельскі цмок", "Smok z Lepela", "The Lepel dragon"),
                () => CardLocalization.Text("Поздний обязательный бой после подготовки колоды. Победа открывает финальную встречу с вернувшимся Чернобогом.", "Позні абавязковы бой пасля падрыхтоўкі калоды. Перамога адкрывае фінальную сустрэчу з Чарнабогам.", "Późna obowiązkowa bitwa po przygotowaniu talii. Zwycięstwo odblokowuje finałowe starcie z Czarnobogiem.", "A late, mandatory battle after preparing your deck. Victory unlocks the final encounter with Chernobog."), () => CardLocalization.Text("Победите восставших крестьян, освободите кузню и очистите мельницу.", "Перамажыце паўсталых сялян, вызваліце кузню і ачысціце млын.", "Pokonaj zbuntowanych chłopów, wyzwól kuźnię i oczyść młyn.", "Defeat the rebel peasants, free the forge and clear the mill."), "D_DRAGON",
                0.500f, 0.933f, 14, "Q020", "Q030", "Q050"),
            new Quest("Q130", () => CardLocalization.Text("Финальный босс — Чернобог", "Фінальны бос — Чарнабог", "Ostatni boss — Czarnobóg", "Final boss — Chernobog"),
                () => CardLocalization.Text("Чернобог, с которым игрок столкнулся в обучении, возвращается с более сильной колодой.", "Чарнабог, з якім вы сустрэліся ва ўступным баі, вяртаецца з мацнейшай калодай.", "Czarnobóg z bitwy wstępnej powraca z silniejszą talią.", "Chernobog returns from the opening battle with a stronger deck."), () => CardLocalization.Text("Победите Лепельского дракона.", "Перамажыце Лепельскага цмока.", "Pokonaj smoka z Lepela.", "Defeat the Lepel dragon."), "D_FINAL_CHERNOBOG",
                0.127f, 0.196f, 23, "Q120"),
        };

        public static readonly Vector2 Start = new Vector2(590f / 1692f, 210f / 929f);
        [Serializable]
        private sealed class Progress
        {
            public int version = 1;
            public bool reset;
            public bool provisions, departed;
            public string location;
            public string pendingReward;
            public bool ended;
            public List<string> rewardOptions = new List<string>();
            public List<string> completed = new List<string>();
            public List<string> earned = new List<string>();
            public List<string> deck = new List<string>();
        }

        private readonly CardData _data;
        private readonly string _file;
        private readonly Dictionary<string, DeckDefinition> _decks;
        private Progress _progress = new Progress();
        private readonly HashSet<string> _completed = new HashSet<string>();

        public CampaignRun(CardData data, string file)
        {
            _data = data;
            _file = file;
            _decks = data.Decks.ToDictionary(deck => deck.DeckId);
        }

        public static CampaignRun Load(CardData data, string file)
        {
            foreach (var candidate in new[] { file, file + ".bak" })
            {
                if (!File.Exists(candidate))
                    continue;
                try
                {
                    var progress = JsonUtility.FromJson<Progress>(File.ReadAllText(candidate));
                    if (progress?.version == 1 && progress.reset)
                        return null;
                    if (progress?.version != 1 || progress.completed == null || progress.earned == null || progress.deck == null)
                        continue;
                    var run = new CampaignRun(data, file) { _progress = progress };
                    run._completed.UnionWith(progress.completed);
                    return run;
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
                {
                    Debug.LogWarning("Campaign save: " + error.Message);
                }
            }
            return null;
        }

        public bool InVillage => !_progress.departed && string.IsNullOrEmpty(_progress.location)
            && _completed.Count == 0 && PendingReward == null && !Ended;
        public bool HasProvisions => _progress.provisions;
        public bool SaveVillage(bool provisions, bool departed)
        {
            var old = (_progress.provisions, _progress.departed);
            (_progress.provisions, _progress.departed) = (provisions, departed);
            if (Save()) return true;
            (_progress.provisions, _progress.departed) = old;
            return false;
        }

        public bool Save()
        {
            _progress.completed = _completed.OrderBy(id => id).ToList();
            return WriteProgress(_file, _progress, preserveBackup: true);
        }

        public static bool Reset(string file)
        {
            // Commit the reset before touching the backup so a failed write preserves recovery.
            if (!WriteProgress(file, new Progress { reset = true }, preserveBackup: false))
                return false;
            try
            {
                File.Delete(file + ".bak");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Campaign reset backup cleanup: " + error.Message);
            }
            return true;
        }

        private static bool WriteProgress(string file, Progress progress, bool preserveBackup)
        {
            var temp = file + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(temp, JsonUtility.ToJson(progress));
                if (File.Exists(file))
                    File.Replace(temp, file, preserveBackup ? file + ".bak" : null);
                else
                    File.Move(temp, file);
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning("Campaign save: " + error.Message);
                return false;
            }
        }

        public Quest Location
        {
            get => Quests.FirstOrDefault(entry => entry.Id == _progress.location);
            set => _progress.location = value?.Id;
        }
        public Quest PendingReward => Quests.FirstOrDefault(entry => entry.Id == _progress.pendingReward);
        public bool Ended => _progress.ended;
        public bool IsComplete(Quest quest) => _completed.Contains(quest.Id);
        public bool MeetsPrerequisites(Quest quest) => quest.Prerequisites.All(_completed.Contains);
        public bool CanPlay(Quest quest) => !Ended && !IsComplete(quest) && MeetsPrerequisites(quest)
            && EnemyDeck(quest) != null && PlayerDeck != null;
        public DeckDefinition EnemyDeck(Quest quest) => Deck(quest.EnemyDeckId);
        private DeckDefinition Starter => Deck("D_YAROMIR_START");
        public DeckDefinition PlayerDeck
        {
            get
            {
                if (Starter == null || _progress.deck.Count == 0)
                    return Starter;
                var entries = Entries(_progress.deck);
                return DeckRules.Check(Starter.ClassId, entries, _data).Ok && Owns(entries)
                    ? Starter.WithCards(entries) : Starter;
            }
        }

        public IReadOnlyList<CardDefinition> Collection => Owned.Keys.Where(_data.CardsById.ContainsKey)
            .Select(id => _data.CardsById[id]).OrderBy(card => card, DeckRules.Order).ToArray();

        private Dictionary<string, int> Owned => Starter.Cards.SelectMany(entry => Enumerable.Repeat(entry.CardId, entry.Count))
            .Concat(_progress.earned).GroupBy(id => id).ToDictionary(group => group.Key, group => group.Count());

        public int DeckLimit(CardDefinition card) => DeckRules.AllowedForClass(card, Starter.ClassId)
            ? Mathf.Min(DeckRules.CopyLimit(card), Owned.GetValueOrDefault(card.CardId)) : 0;

        public bool SaveDeck(IReadOnlyList<DeckEntry> cards)
        {
            if (!DeckRules.Check(Starter.ClassId, cards, _data).Ok || !Owns(cards))
                return false;
            var old = _progress.deck;
            _progress.deck = cards.SelectMany(entry => Enumerable.Repeat(entry.CardId, entry.Count)).ToList();
            if (Save())
                return true;
            _progress.deck = old;
            return false;
        }

        public IReadOnlyList<CardDefinition> RewardOptions(Quest quest) => _progress.rewardOptions?.Count > 0
            ? _progress.rewardOptions.Where(_data.CardsById.ContainsKey).Select(id => _data.CardsById[id]).ToArray()
            : ChooseRewards(quest);

        private CardDefinition[] ChooseRewards(Quest quest) => EnemyDeck(quest).Cards
            .Select(entry => _data.CardsById[entry.CardId])
            .Where(card => DeckRules.CopyLimit(card) > 0)
            .OrderByDescending(card => DeckRules.AllowedForClass(card, Starter.ClassId))
            .ThenByDescending(card => card.Rarity).ThenByDescending(card => card.CostValue)
            .ThenBy(card => card.CardId, StringComparer.Ordinal).Take(3).ToArray();

        public bool Claim(CardDefinition card)
        {
            var quest = PendingReward;
            if (quest == null || !RewardOptions(quest).Contains(card))
                return false;
            _progress.earned.Add(card.CardId);
            _progress.pendingReward = null;
            var options = _progress.rewardOptions;
            _progress.rewardOptions = new List<string>();
            _progress.ended = quest.Id == "Q130";
            if (Save())
                return true;
            _progress.earned.RemoveAt(_progress.earned.Count - 1);
            _progress.pendingReward = quest.Id;
            _progress.rewardOptions = options;
            _progress.ended = false;
            return false;
        }

        public IReadOnlyList<Quest> Complete(Quest quest)
        {
            var available = new HashSet<Quest>(Quests.Where(CanPlay));
            if (_completed.Add(quest.Id))
            {
                _progress.pendingReward = quest.Id;
                _progress.rewardOptions = ChooseRewards(quest).Select(card => card.CardId).ToList();
            }
            return Quests.Where(candidate => CanPlay(candidate) && !available.Contains(candidate)).ToArray();
        }

        public void Defeat() => _progress.ended = true;

        private bool Owns(IReadOnlyList<DeckEntry> entries)
        {
            var owned = Owned;
            return entries.All(entry => owned.GetValueOrDefault(entry.CardId) >= entry.Count);
        }

        private static DeckEntry[] Entries(IEnumerable<string> cards) =>
            cards.GroupBy(id => id).Select(group => new DeckEntry(group.Key, group.Count())).ToArray();

        private DeckDefinition Deck(string id) => _decks.TryGetValue(id, out var deck) ? deck : null;
    }
}
