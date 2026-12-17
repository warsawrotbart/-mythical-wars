using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    // Port of battle-engine.js (current rules only). The order of random calls and triggers is part of the rules.
    public sealed partial class BattleEngine
    {
        public const string CoinId = "__coin__";
        public const string CampaignProfile = "campaign";
        public const string PakaciharoshakProfile = "pakaciharoshak";
        public const string PeasantsProfile = "ivan-prastachok";
        public const string MeneskProfile = "menesk";
        public const string TrainingProfile = "ivan-darahan";
        public const string YaromirProfile = "yaromir";
        public const string YaromirStarterProfile = "yaromir-start";
        public const string ForgeProfile = "kuzma-kaval";
        public const string ShishProfile = "shish";
        public const string VarginProfile = "vargin";
        public const string ApprovedProfile = "approved-three-decks";
        public const string DemoProfile = "demo-unlocked";
        public const int MaxHeroHealth = 30;
        public const int MaxBoard = 7;
        public const int MaxHand = 10;
        public const int MaxMana = 10;

        private const int MaxLogs = 125;
        private const int MaxEvents = 1500;
        private const int MaxDeathWaves = 35;

        private static readonly Regex TauntText = Keyword("Правакацыя");
        private static readonly Regex ChargeText = Keyword("Рывок");
        private static readonly Regex StealthText = Keyword("Маскіроўка");

        private readonly CardData _data;
        private readonly BattleState _s = new BattleState();
        private readonly Dictionary<string, CardDefinition> _tokens = new Dictionary<string, CardDefinition>();
        private int _resolutionDepth;
        private DeathContext _deaths;

        private BattleEngine(CardData data)
        {
            _data = data;
            foreach (var token in data.Tokens)
                _tokens.Add(token.CardId, token);
        }

        public BattleState State => _s;

        public static BattleEngine Create(CardData data, DeckDefinition deckA, DeckDefinition deckB, BattleOptions options = null)
        {
            var engine = new BattleEngine(data);
            engine.Start(new[] { deckA, deckB }, options ?? new BattleOptions());
            return engine;
        }

        private void Start(DeckDefinition[] decks, BattleOptions options)
        {
            _s.RandomState = options.Seed ?? unchecked((uint)Guid.NewGuid().GetHashCode());
            var first = options.FirstPlayer ?? (NextRandom() < .5 ? 0 : 1);
            foreach (var deck in decks)
                foreach (var entry in deck.Cards)
                    _s.CardTable[entry.CardId] = _data.CardsById.TryGetValue(entry.CardId, out var card)
                        ? card
                        : throw new ArgumentException("Нет карты " + entry.CardId);
            // Related cards: created by effects, never put in starting decks.
            foreach (var id in ZavIds)
                if (_data.CardsById.TryGetValue(id, out var related))
                    _s.CardTable[id] = related;
            foreach (var token in _data.Tokens)
                _s.CardTable[token.CardId] = token;

            for (var owner = 0; owner < 2; owner++)
                _s.PlayerList[owner] = CreatePlayer(decks[owner], options, owner);
            _s.Turn = first;
            _s.FirstPlayer = first;
            _s.Time = options.Hour ?? (int)Math.Floor(NextRandom() * 24);
            _s.TimeMode = options.TimeMode;
            _s.Phase = BattlePhase.Mulligan;
            Log("Подготовка партии. " + (first == 0 ? "Первым ходит игрок." : "Первым ходит бот."));
            for (var owner = 0; owner < 2; owner++)
            {
                for (var i = 0; i < (owner == first ? 3 : 4); i++)
                    Draw(owner);
                if (owner != first)
                    P(owner).HandList.Add(new HandCard(NextUid(), CoinId));
            }
        }

        private PlayerState CreatePlayer(DeckDefinition deck, BattleOptions options, int owner)
        {
            var profile = options.HeroProfiles[owner] ?? CampaignProfile;
            var heroId = profile == YaromirStarterProfile ? YaromirProfile : profile;
            var hero = _data.Heroes.FirstOrDefault(entry => entry.Class == deck.Class && entry.Id == heroId)
                ?? Hero(deck.Class);
            var known = profile == ApprovedProfile || profile == DemoProfile || heroId == hero?.Id;
            var player = new PlayerState
            {
                ClassId = deck.ClassId,
                Class = deck.Class,
                DeckName = deck.Name,
                HeroName = options.HeroNames[owner] ?? (known ? hero?.Name ?? deck.ClassId : deck.ClassId),
                HeroProfile = profile,
                Armor = deck.Class == CardClass.Warrior && (heroId == hero?.Id || profile == ApprovedProfile) ? hero?.Armor ?? 0 : 0
            };
            foreach (var entry in deck.Cards)
                for (var i = 0; i < entry.Count; i++)
                    player.DeckList.Add(entry.CardId);
            Shuffle(player.DeckList);
            return player;
        }

        private HeroDefinition Hero(CardClass heroClass)
        {
            return _data.Heroes.FirstOrDefault(hero => hero.Class == heroClass);
        }

        // Randomness: xorshift32 in the state, so a battle is reproducible.
        private double NextRandom()
        {
            var x = _s.RandomState == 0 ? 0x9e3779b9u : _s.RandomState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _s.RandomState = x;
            return x / 4294967296.0;
        }

        private T Pick<T>(IReadOnlyList<T> list) where T : class
        {
            return list.Count == 0 ? null : list[Math.Min(list.Count - 1, (int)Math.Floor(NextRandom() * list.Count))];
        }

        private void Shuffle<T>(IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = (int)Math.Floor(NextRandom() * (i + 1));
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // State access.
        private PlayerState P(int owner)
        {
            return _s.PlayerList[owner];
        }

        private static int Other(int owner)
        {
            return 1 - owner;
        }

        private string NextUid()
        {
            return "u" + ++_s.Serial;
        }

        public static bool IsBright(int hour)
        {
            return hour >= 6 && hour < 18;
        }

        public static string PhaseOfHour(int hour)
        {
            return hour < 6 ? "Ночь" : hour < 12 ? "Утро" : hour < 18 ? "День" : "Вечер";
        }

        private bool IsDay => IsBright(_s.Time);

        public Minion FindMinion(int owner, string uid)
        {
            foreach (var minion in P(owner).BoardList)
                if (minion.Uid == uid)
                    return minion;
            return null;
        }

        private int BoardOwner(Minion minion)
        {
            return P(0).BoardList.Contains(minion) ? 0 : P(1).BoardList.Contains(minion) ? 1 : -1;
        }

        private int CountPeasants(int owner)
        {
            return P(owner).BoardList.Count(minion => minion.IsPeasant);
        }

        private bool HasSwarm(int owner, Minion minion)
        {
            return P(owner).BoardList.Any(other => other != minion && other.IsKasna);
        }

        private bool HasPrintedRush(Minion minion)
        {
            var ability = _s.Card(minion.CardId)?.Ability?.Trim();
            return !minion.Silenced && (ability == "Націск" || ability == "Націск." || minion.CardId is "KNZ-040" or "NCR-009");
        }

        private bool HasKasnaRush(int owner, Minion minion)
        {
            return minion.CardId == "CHR-029" && !minion.Silenced && HasSwarm(owner, minion);
        }

        private List<(int Owner, Minion Minion)> AllMinions(Func<Minion, bool> filter = null)
        {
            var result = new List<(int, Minion)>();
            for (var owner = 0; owner < 2; owner++)
                result.AddRange(Side(owner, filter));
            return result;
        }

        private IEnumerable<(int Owner, Minion Minion)> Side(int owner, Func<Minion, bool> filter = null)
        {
            return P(owner).BoardList.Where(minion => filter == null || filter(minion)).Select(minion => (owner, minion)).ToList();
        }

        // Journal.
        private void Log(string message, string kind = "system", int? owner = null, string cardId = null, int? amount = null)
        {
            _s.LogList.Add(message);
            if (_s.LogList.Count > MaxLogs)
                _s.LogList.RemoveAt(0);
            _s.EventList.Add(new BattleEvent
            {
                Id = ++_s.EventSerial,
                Turn = _s.Turns,
                Hour = _s.Time,
                Actor = owner,
                Kind = kind,
                Message = message,
                CardId = cardId,
                Amount = amount
            });
            if (_s.EventList.Count > MaxEvents)
                _s.EventList.RemoveAt(0);
        }

        private static string Side(int owner, string player, string opponent)
        {
            return owner == 0 ? player : opponent;
        }

        private static string Who(int owner)
        {
            return Side(owner, "Игрок", "Бот");
        }

        private static string Whose(int owner)
        {
            return Side(owner, "игрока", "бота");
        }

        // Hand, deck and discard.
        private bool AddHandCard(int owner, HandCard card, string source)
        {
            var player = P(owner);
            if (player.HandList.Count >= MaxHand)
                return Discard(owner, card.CardId, "overflow", source);
            player.HandList.Add(card);
            RecordHidden(BattleStepKind.Draw, owner, card.Uid, card.CardId, source);
            return true;
        }

        private void CreateHandCard(int owner, string cardId, string source, int costAdjustment = 0)
        {
            AddHandCard(owner, new HandCard(NextUid(), cardId, costAdjustment), source);
        }

        // A discard is never a death: no graveyard entry, corpse or deathrattle.
        private bool Discard(int owner, string cardId, string reason, string source, string uid = null)
        {
            P(owner).DiscardedList.Add(new DiscardedCard { CardId = cardId, Reason = reason, Source = source });
            Log(reason == "overflow" ? "Переполнение руки: карта сброшена." : "Карта сброшена: " + reason + ".");
            RecordHidden(BattleStepKind.Discard, owner, uid, cardId, source);
            return false;
        }

        private void Draw(int owner)
        {
            var player = P(owner);
            if (player.DeckList.Count == 0)
            {
                player.Fatigue++;
                Record(BattleStepKind.Fatigue, owner, amount: player.Fatigue);
                DamageHero(owner, player.Fatigue);
                Log("Усталость: " + player.Fatigue + " урона.");
                return;
            }
            var id = player.DeckList[0];
            player.DeckList.RemoveAt(0);
            if (player.HandList.Count >= MaxHand)
            {
                Discard(owner, id, "overflow", "deck");
                return;
            }
            CreateHandCard(owner, id, "deck");
            Log(Side(owner, "Игрок взял карту: " + CardName(id), "Бот взял карту") + " (верх колоды).", "draw", owner, owner == 0 ? id : null);
        }

        // Uniform choice among the eligible cards that remain in the deck; no fatigue when there are none.
        private void DrawRandomWhere(int owner, Func<CardDefinition, bool> filter, int adjustment = 0, bool free = false)
        {
            var player = P(owner);
            var matches = new List<Tuple<string, int>>();
            for (var i = 0; i < player.DeckList.Count; i++)
            {
                var card = _s.Card(player.DeckList[i]);
                if (card != null && filter(card))
                    matches.Add(Tuple.Create(player.DeckList[i], i));
            }
            var selected = Pick(matches);
            if (selected == null)
            {
                Log("Добор из колоды: подходящих карт не осталось.");
                return;
            }
            player.DeckList.RemoveAt(selected.Item2);
            if (player.HandList.Count >= MaxHand)
            {
                Discard(owner, selected.Item1, "overflow", "deck");
                return;
            }
            var costAdjustment = free ? -(_s.Card(selected.Item1).CostValue ?? 0) : adjustment;
            CreateHandCard(owner, selected.Item1, "deck", costAdjustment);
            Log(Side(owner, "Вы взяли карту: " + CardName(selected.Item1), "Бот взял карту") + " (случайный добор из колоды).", "draw", owner,
                owner == 0 ? selected.Item1 : null);
        }

        private string CardName(string cardId)
        {
            return _s.Card(cardId)?.Name ?? cardId;
        }

        public int CurrentCost(int owner, HandCard hand)
        {
            if (hand.IsCoin)
                return 0;
            if (ZavIds.Contains(hand.CardId))
                return Math.Max(0, hand.CostAdjustment);
            var player = P(owner);
            var card = _s.Card(hand.CardId);
            var cost = Math.Max(0, (card.CostValue ?? 0) + hand.CostAdjustment);
            if (card.Type == CardType.Spell)
                return Math.Max(0, cost - player.NextSpellDiscount) * (player.EnemySpellTax > 0 ? 2 : 1);
            if (IsSpiritCard(card))
                return Math.Max(0, cost - player.NextSpiritDiscount - player.SpiritDiscountThisTurn);
            return cost;
        }

        private static bool IsHumanCard(CardDefinition card)
        {
            return card.Type == CardType.Creature && card.CreatureType == CreatureType.Human;
        }

        private static bool IsSpiritCard(CardDefinition card)
        {
            return card.Type == CardType.Creature && card.CreatureType == CreatureType.Spirit;
        }

        private static bool IsPeasantCard(CardDefinition card)
        {
            return IsHumanCard(card) && card.Subtype == CardSubtype.Peasant;
        }

        private static bool IsRitualCard(CardDefinition card)
        {
            return card.Type == CardType.Spell && card.Form == SpellForm.Ritual;
        }

        // Turn flow.
        public ActionResult ConfirmMulligan(IEnumerable<string> selected = null)
        {
            if (_s.Phase != BattlePhase.Mulligan)
                return ActionResult.Fail("Муллиган завершён.");
            var replaced = ReplaceOpeningCards(0, selected);
            ReplaceOpeningCards(1, BotMulligan(1));
            _s.Phase = BattlePhase.Battle;
            Log("Игрок заменил " + replaced + " карт.");
            StartTurn(_s.Turn);
            return ActionResult.Success;
        }

        private int ReplaceOpeningCards(int owner, IEnumerable<string> selected)
        {
            var player = P(owner);
            var selection = new HashSet<string>(selected ?? Enumerable.Empty<string>());
            var removed = player.HandList.Where(card => selection.Contains(card.Uid) && !card.IsCoin).ToList();
            player.HandList.RemoveAll(card => selection.Contains(card.Uid) && !card.IsCoin);
            for (var i = 0; i < removed.Count; i++)
                Draw(owner);
            player.DeckList.AddRange(removed.Select(card => card.CardId));
            if (removed.Count > 0 || owner == 0)
                Shuffle(player.DeckList);
            return removed.Count;
        }

        private void StartTurn(int owner)
        {
            if (_s.Phase != BattlePhase.Battle)
                return;
            var player = P(owner);
            _s.Turn = owner;
            _s.Turns++;
            player.Torchlight = false;
            player.TurnAttackReduction = player.NextTurnAttackReduction;
            player.NextTurnAttackReduction = 0;
            player.HeroAttacked = false;
            player.LakeMist = false;
            player.HeroProtectedFromAttacks = false;
            player.HeroPowerUsed = false;
            foreach (var minion in player.BoardList)
            {
                minion.Ready = true;
                minion.Attacked = false;
            }
            Record(BattleStepKind.Turn, owner);
            // Pending rituals and temporary effects resolve before mana and draw.
            Resolve(() => OnStartTurn(owner));
            if (_s.Phase == BattlePhase.Ended)
                return;
            player.MaxMana = Math.Min(MaxMana, player.MaxMana + 1);
            player.Mana = player.MaxMana;
            Resolve(() => Draw(owner));
            if (_s.Phase != BattlePhase.Battle)
                return;
            Log("Ход " + _s.Turns + " · " + Who(owner) + " · " + _s.Time.ToString("00") + ":00 · " + PhaseOfHour(_s.Time) + ".", "turn", owner);
        }

        public ActionResult EndTurn(int owner)
        {
            if (_s.Phase != BattlePhase.Battle || _s.Turn != owner)
                return ActionResult.Fail("Сейчас не ваш ход.");
            Resolve(() => OnEndTurn(owner));
            if (_s.Phase != BattlePhase.Battle)
                return ActionResult.Success;
            Resolve(() => ExpireTurn(owner));
            if (_s.Phase == BattlePhase.Battle)
            {
                _s.Time = (_s.Time + 1) % 24;
                Resolve(() =>
                {
                    SyncAuras();
                    RemoveDead();
                });
                Record(BattleStepKind.Clock, owner, amount: _s.Time);
                if (_s.Phase == BattlePhase.Battle)
                    StartTurn(Other(owner));
            }
            return ActionResult.Success;
        }

        private void ExpireTurn(int owner)
        {
            var player = P(owner);
            if (player.FrozenThroughTurn is int frozenUntil && _s.Turns >= frozenUntil)
                player.FrozenThroughTurn = null;
            var before = player.HandList.Count;
            foreach (var card in player.HandList.ToList())
                Burn(owner, card);
            if (before != player.HandList.Count)
                Log("Падпал: сброшено " + (before - player.HandList.Count) + " карт.");
            foreach (var side in _s.PlayerList)
                foreach (var minion in side.BoardList)
                {
                    foreach (var effect in minion.TimedList)
                        if (effect.UntilOwner == owner)
                            effect.Remaining--;
                    minion.TimedList.RemoveAll(effect => effect.Remaining <= 0);
                }
            player.TurnAttackReduction = 0;
            player.HeroImmune = false;
            player.TemporaryHeroAttack = 0;
            player.ForestIgnoresTaunt = false;
            player.NextSpellDiscount = 0;
            player.SpiritDiscountThisTurn = 0;
            if (player.EnemySpellTax > 0)
                player.EnemySpellTax--;
            player.Mana = 0;
            RemoveDead();
        }

        private void Burn(int owner, HandCard card)
        {
            if (card.BurnTurnsLeft == null || card.BurnStartedAt >= _s.Turns)
                return;
            card.BurnTurnsLeft--;
            if (card.BurnTurnsLeft > 0)
                return;
            P(owner).HandList.Remove(card);
            Discard(owner, card.CardId, "burn", "hand", card.Uid);
            Log("Падпал: " + Side(owner, CardName(card.CardId), "Карта соперника") + " сгорела в руке " + Whose(owner) + ".");
        }

        private void IgniteHands()
        {
            var count = 0;
            foreach (var player in _s.PlayerList)
                foreach (var card in player.HandList)
                {
                    card.BurnTurnsLeft = 2;
                    card.BurnStartedAt = _s.Turns;
                    count++;
                }
            Log("Падпал: отмечено " + count + " карт в руках; два следующих собственных хода.");
        }

        // The end of the battle is checked once, when the outermost action is resolved.
        private void Resolve(Action action)
        {
            Resolve(() =>
            {
                action();
                return ActionResult.Success;
            });
        }

        private ActionResult Resolve(Func<ActionResult> action)
        {
            _resolutionDepth++;
            try
            {
                return action();
            }
            finally
            {
                if (--_resolutionDepth == 0)
                    CheckEnd();
            }
        }

        public ActionResult Surrender(int owner)
        {
            if (owner is not (0 or 1) || _s.Phase == BattlePhase.Ended)
                return ActionResult.Fail("Сдаться можно только в незавершённом бою.");
            End(owner == 0 ? BattleWinner.Opponent : BattleWinner.Player, Who(owner) + " сдаётся.");
            return ActionResult.Success;
        }

        private void CheckEnd()
        {
            if (_resolutionDepth > 0 || _deaths != null || _s.Phase == BattlePhase.Ended)
                return;
            var playerDead = P(0).Health <= 0;
            var opponentDead = P(1).Health <= 0;
            if (playerDead && opponentDead)
                End(BattleWinner.Draw, "Ничья: оба героя погибли.");
            else if (playerDead)
                End(BattleWinner.Opponent, "Победил бот.");
            else if (opponentDead)
                End(BattleWinner.Player, "Победил игрок.");
        }

        private void End(BattleWinner winner, string message)
        {
            _s.Phase = BattlePhase.Ended;
            _s.Winner = winner;
            Log(message);
        }

        private static Regex Keyword(string word)
        {
            return new Regex("(^|[.!]\\s*)" + word + "[.!]?(\\s|\\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private sealed class DeathContext
        {
            public readonly Queue<(int Owner, Minion Minion, Minion Next)> Queue = new Queue<(int, Minion, Minion)>();
            public int Waves;
        }
    }
}
