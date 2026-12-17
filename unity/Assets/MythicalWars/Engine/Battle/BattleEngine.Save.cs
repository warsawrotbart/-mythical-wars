using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;
using MythicalWars.Engine.Saves;
using Newtonsoft.Json.Linq;

namespace MythicalWars.Engine.Battle
{
    // The whole state of a battle as JSON for the battle save file. A restored engine continues exactly as the original:
    // the random state, NEU-001 offers, rituals, scheduled tasks and the order of every list are kept. Enumerations
    // are written through the explicit tables below, never through enum names.
    public sealed partial class BattleEngine
    {
        private const int MinInt = int.MinValue;
        private const int MaxInt = int.MaxValue;

        private static readonly string[] StateFields =
        {
            "cards", "serial", "graveSerial", "eventSerial", "turn", "firstPlayer", "time", "timeMode", "phase", "winner", "turns",
            "randomState", "players", "rituals", "scheduled", "discoveryOffers", "logs", "events"
        };

        private static readonly string[] PlayerFields =
        {
            "classId", "deckName", "heroName", "heroProfile", "health", "armor", "heroPowerUsed", "heroAttacked", "maxMana", "mana",
            "corpses", "fatigue", "lastDamageTurn", "nextSpiritDiscount", "spiritDiscountThisTurn", "nextSpellDiscount", "enemySpellTax",
            "turnAttackReduction", "nextTurnAttackReduction", "forestIgnoresTaunt", "heroProtectedFromAttacks", "deck", "hand", "board", "weapon", "discarded", "graveyard",
            "graveyardHistory", "corpseLedger"
        };

        private static readonly string[] HandFields = { "uid", "cardId", "costAdjustment", "burnTurnsLeft", "burnStartedAt" };
        private static readonly string[] CaptureFields = { "blockedThroughTurn", "wasResurrected" };

        private static readonly string[] MinionFields =
        {
            "uid", "cardId", "name", "attack", "health", "maxHealth", "affinity", "creatureType", "subtype", "taunt", "charge", "stealth",
            "silenced", "reborn", "ready", "attacked", "infected", "cursed", "noDeathrattle", "unsupported", "token", "summonedWithCorpses",
            "auraHealth", "summonedTurn", "healTriggeredTurn", "damageTriggeredTurn", "heroPowerToken", "expiresEndTurn", "timed", "swallowed"
        };

        private static readonly string[] TimedFields = { "kind", "amount", "untilOwner", "remaining", "source" };
        private static readonly string[] WeaponFields = { "cardId", "name", "attack", "durability", "lastTriggerTurn" };
        private static readonly string[] DiscardedFields = { "cardId", "reason", "source" };
        private static readonly string[] GraveFields = { "uid", "cardId", "name", "token", "turn", "hour", "attack", "health", "deathId" };

        private static readonly string[] GraveHistoryFields =
            { "eventId", "removed", "deathId", "cardId", "uid", "name", "turn", "hour", "source" };

        private static readonly string[] CorpseFields = { "eventId", "turn", "hour", "amount", "balance", "source" };
        private static readonly string[] RitualFields = { "cardId", "owner", "progress" };
        private static readonly string[] ScheduledFields = { "kind", "cardId", "isRitual", "owner", "targetUid", "amount", "remainingStarts" };
        private static readonly string[] OfferFields = { "key", "cards" };
        private static readonly string[] EventFields = { "id", "turn", "hour", "actor", "kind", "message", "cardId", "amount" };

        private static readonly SaveTable<TimeMode> TimeModes = new SaveTable<TimeMode>(
            ("off", TimeMode.Off), ("floor", TimeMode.Floor), ("ceil", TimeMode.Ceil));

        private static readonly SaveTable<BattlePhase> Phases = new SaveTable<BattlePhase>(
            ("mulligan", BattlePhase.Mulligan), ("battle", BattlePhase.Battle), ("ended", BattlePhase.Ended));

        private static readonly SaveTable<BattleWinner> Winners = new SaveTable<BattleWinner>(
            (null, BattleWinner.None), ("player", BattleWinner.Player), ("opponent", BattleWinner.Opponent), ("draw", BattleWinner.Draw));

        private static readonly SaveTable<TimedKind> TimedKinds = new SaveTable<TimedKind>(
            ("day", TimedKind.Day), ("night", TimedKind.Night), ("attack", TimedKind.Attack), ("frozen", TimedKind.Frozen),
            ("zeroAttack", TimedKind.ZeroAttack), ("tethered", TimedKind.Tethered));

        private static readonly SaveTable<ScheduledKind> ScheduledKinds = new SaveTable<ScheduledKind>(
            ("remove-hp", ScheduledKind.RemoveHealth), ("second-turn", ScheduledKind.SecondTurn));

        private static readonly SaveTable<HeroPowerToken> HeroPowerTokens = new SaveTable<HeroPowerToken>(
            (null, HeroPowerToken.None), ("idol", HeroPowerToken.Idol), ("undead", HeroPowerToken.Undead));

        private static readonly SaveTable<TimeAffinity> Affinities = new SaveTable<TimeAffinity>(CardVocabulary.TimeAffinities);
        private static readonly SaveTable<CreatureType> CreatureTypes = new SaveTable<CreatureType>(CardVocabulary.CreatureTypes);
        private static readonly SaveTable<CardSubtype> Subtypes = new SaveTable<CardSubtype>(CardVocabulary.Subtypes);

        internal JObject WriteState(bool includeHistory = true)
        {
            var players = new JArray();
            foreach (var player in _s.PlayerList)
                players.Add(WritePlayer(player, includeHistory));
            var rituals = new JArray();
            foreach (var ritual in _s.RitualList)
                rituals.Add(new JObject { ["cardId"] = ritual.CardId, ["owner"] = ritual.Owner, ["progress"] = ritual.Progress });
            var scheduled = new JArray();
            foreach (var task in _s.ScheduledList)
                scheduled.Add(new JObject
                {
                    ["kind"] = ScheduledKinds.Name(task.Kind),
                    ["cardId"] = SaveJson.Value(task.CardId),
                    ["isRitual"] = task.IsRitual,
                    ["owner"] = task.Owner,
                    ["targetUid"] = SaveJson.Value(task.TargetUid),
                    ["amount"] = task.Amount,
                    ["remainingStarts"] = task.RemainingStarts
                });
            var offers = new JArray();
            foreach (var offer in _s.DiscoveryOffers)
                offers.Add(new JObject { ["key"] = offer.Key, ["cards"] = Strings(offer.Value) });
            var events = new JArray();
            foreach (var e in includeHistory ? _s.EventList : Enumerable.Empty<BattleEvent>())
                events.Add(new JObject
                {
                    ["id"] = e.Id,
                    ["turn"] = e.Turn,
                    ["hour"] = e.Hour,
                    ["actor"] = SaveJson.Value(e.Actor),
                    ["kind"] = SaveJson.Value(e.Kind),
                    ["message"] = SaveJson.Value(e.Message),
                    ["cardId"] = SaveJson.Value(e.CardId),
                    ["amount"] = SaveJson.Value(e.Amount)
                });
            return new JObject
            {
                ["cards"] = Strings(_s.CardTable.Keys),
                ["serial"] = _s.Serial,
                ["graveSerial"] = _s.GraveSerial,
                ["eventSerial"] = _s.EventSerial,
                ["turn"] = _s.Turn,
                ["firstPlayer"] = _s.FirstPlayer,
                ["time"] = _s.Time,
                ["timeMode"] = TimeModes.Name(_s.TimeMode),
                ["phase"] = Phases.Name(_s.Phase),
                ["winner"] = SaveJson.Value(Winners.Name(_s.Winner)),
                ["turns"] = _s.Turns,
                ["randomState"] = (long)_s.RandomState,
                ["players"] = players,
                ["rituals"] = rituals,
                ["scheduled"] = scheduled,
                ["discoveryOffers"] = offers,
                ["logs"] = includeHistory ? Strings(_s.LogList) : new JArray(),
                ["events"] = events
            };
        }

        private static JObject WritePlayer(PlayerState p, bool includeHistory)
        {
            var hand = new JArray();
            foreach (var card in p.HandList)
            {
                var item = new JObject
                {
                    ["uid"] = card.Uid,
                    ["cardId"] = card.CardId,
                    ["costAdjustment"] = card.CostAdjustment,
                    ["burnTurnsLeft"] = SaveJson.Value(card.BurnTurnsLeft),
                    ["burnStartedAt"] = card.BurnStartedAt
                };
                if (card.BlockedThroughTurn.HasValue || card.WasResurrected)
                    item["khapunCapture"] = new JObject
                    {
                        ["blockedThroughTurn"] = SaveJson.Value(card.BlockedThroughTurn),
                        ["wasResurrected"] = card.WasResurrected
                    };
                hand.Add(item);
            }
            var board = new JArray();
            foreach (var minion in p.BoardList)
                board.Add(WriteMinion(minion));
            var discarded = new JArray();
            foreach (var card in includeHistory ? p.DiscardedList : System.Array.Empty<DiscardedCard>().AsEnumerable())
                discarded.Add(new JObject
                {
                    ["cardId"] = card.CardId,
                    ["reason"] = SaveJson.Value(card.Reason),
                    ["source"] = SaveJson.Value(card.Source)
                });
            var graveyard = new JArray();
            foreach (var grave in p.GraveyardList)
                graveyard.Add(new JObject
                {
                    ["uid"] = SaveJson.Value(grave.Uid),
                    ["cardId"] = grave.CardId,
                    ["name"] = SaveJson.Value(grave.Name),
                    ["token"] = grave.Token,
                    ["summonedWithCorpses"] = grave.SummonedWithCorpses,
                    ["turn"] = grave.Turn,
                    ["hour"] = grave.Hour,
                    ["attack"] = grave.Attack,
                    ["health"] = grave.Health,
                    ["deathId"] = SaveJson.Value(grave.DeathId)
                });
            var history = new JArray();
            foreach (var entry in includeHistory ? p.GraveyardHistoryList : System.Array.Empty<GraveHistoryEntry>().AsEnumerable())
                history.Add(new JObject
                {
                    ["eventId"] = SaveJson.Value(entry.EventId),
                    ["removed"] = entry.Removed,
                    ["deathId"] = SaveJson.Value(entry.DeathId),
                    ["cardId"] = entry.CardId,
                    ["uid"] = SaveJson.Value(entry.Uid),
                    ["name"] = SaveJson.Value(entry.Name),
                    ["turn"] = entry.Turn,
                    ["hour"] = entry.Hour,
                    ["source"] = SaveJson.Value(entry.Source)
                });
            var ledger = new JArray();
            foreach (var entry in includeHistory ? p.CorpseLedgerList : System.Array.Empty<CorpseEntry>().AsEnumerable())
                ledger.Add(new JObject
                {
                    ["eventId"] = SaveJson.Value(entry.EventId),
                    ["turn"] = entry.Turn,
                    ["hour"] = entry.Hour,
                    ["amount"] = entry.Amount,
                    ["balance"] = entry.Balance,
                    ["source"] = SaveJson.Value(entry.Source)
                });
            return new JObject
            {
                ["classId"] = p.ClassId,
                ["deckName"] = SaveJson.Value(p.DeckName),
                ["heroName"] = SaveJson.Value(p.HeroName),
                ["heroProfile"] = SaveJson.Value(p.HeroProfile),
                ["health"] = p.Health,
                ["armor"] = p.Armor,
                ["heroPowerUsed"] = p.HeroPowerUsed,
                ["heroAttacked"] = p.HeroAttacked,
                ["heroImmune"] = p.HeroImmune,
                ["permanentHeroAttack"] = p.PermanentHeroAttack,
                ["temporaryHeroAttack"] = p.TemporaryHeroAttack,
                ["forestIgnoresTaunt"] = p.ForestIgnoresTaunt,
                ["heroProtectedFromAttacks"] = p.HeroProtectedFromAttacks,
                ["maxMana"] = p.MaxMana,
                ["mana"] = p.Mana,
                ["corpses"] = p.Corpses,
                ["fatigue"] = p.Fatigue,
                ["lastDamageTurn"] = p.LastDamageTurn,
                ["nextSpiritDiscount"] = p.NextSpiritDiscount,
                ["spiritDiscountThisTurn"] = p.SpiritDiscountThisTurn,
                ["nextSpellDiscount"] = p.NextSpellDiscount,
                ["enemySpellTax"] = p.EnemySpellTax,
                ["turnAttackReduction"] = p.TurnAttackReduction,
                ["torchlight"] = p.Torchlight,
                ["nextTurnAttackReduction"] = p.NextTurnAttackReduction,
                ["deck"] = Strings(p.DeckList),
                ["traps"] = Strings(p.Traps),
                ["spellHistory"] = Strings(p.SpellHistory),
                ["lakeMist"] = p.LakeMist,
                ["frozenThroughTurn"] = SaveJson.Value(p.FrozenThroughTurn),
                ["hand"] = hand,
                ["board"] = board,
                ["weapon"] = p.Weapon == null
                    ? (JToken)JValue.CreateNull()
                    : new JObject
                    {
                        ["cardId"] = p.Weapon.CardId,
                        ["name"] = SaveJson.Value(p.Weapon.Name),
                        ["attack"] = p.Weapon.Attack,
                        ["durability"] = p.Weapon.Durability,
                        ["lastTriggerTurn"] = p.Weapon.LastTriggerTurn
                    },
                ["discarded"] = discarded,
                ["graveyard"] = graveyard,
                ["graveyardHistory"] = history,
                ["corpseLedger"] = ledger
            };
        }

        private static JObject WriteMinion(Minion m)
        {
            var timed = new JArray();
            foreach (var effect in m.TimedList)
                timed.Add(new JObject
                {
                    ["kind"] = TimedKinds.Name(effect.Kind),
                    ["amount"] = effect.Amount,
                    ["untilOwner"] = effect.UntilOwner,
                    ["remaining"] = effect.Remaining,
                    ["source"] = SaveJson.Value(effect.Source)
                });
            return new JObject
            {
                ["uid"] = m.Uid,
                ["cardId"] = m.CardId,
                ["name"] = SaveJson.Value(m.Name),
                ["attack"] = m.Attack,
                ["health"] = m.Health,
                ["maxHealth"] = m.MaxHealth,
                ["affinity"] = Affinities.Name(m.Affinity),
                ["creatureType"] = CreatureTypes.Name(m.CreatureType),
                ["subtype"] = Subtypes.Name(m.Subtype),
                ["taunt"] = m.Taunt,
                ["charge"] = m.Charge,
                ["stealth"] = m.Stealth,
                ["silenced"] = m.Silenced,
                ["reborn"] = m.Reborn,
                ["ready"] = m.Ready,
                ["attacked"] = m.Attacked,
                ["infected"] = m.Infected,
                ["cursed"] = m.Cursed,
                ["noDeathrattle"] = m.NoDeathrattle,
                ["unsupported"] = m.Unsupported,
                ["token"] = m.Token,
                ["summonedWithCorpses"] = m.SummonedWithCorpses,
                ["wasResurrected"] = m.WasResurrected,
                ["auraHealth"] = m.AuraHealth,
                ["summonedTurn"] = m.SummonedTurn,
                ["healTriggeredTurn"] = m.HealTriggeredTurn,
                ["damageTriggeredTurn"] = SaveJson.Value(m.DamageTriggeredTurn),
                ["heroPowerToken"] = SaveJson.Value(HeroPowerTokens.Name(m.HeroPowerToken)),
                ["expiresEndTurn"] = SaveJson.Value(m.ExpiresEndTurn),
                ["swallowed"] = m.Swallowed == null ? null : new JArray(m.Swallowed.Select(entry => new JObject
                {
                    ["owner"] = entry.Owner,
                    ["minion"] = WriteMinion(entry.Minion)
                })),
                ["timed"] = timed
            };
        }

        private static JArray Strings(IEnumerable<string> values)
        {
            var array = new JArray();
            foreach (var value in values)
                array.Add(SaveJson.Value(value));
            return array;
        }

        // A new engine without Start: the card table comes from "cards", everything else from the file.
        // Errors are SaveDataException with the path of the field under "state".
        internal static BattleEngine ReadState(CardData data, JObject state)
        {
            const string path = "state";
            SaveJson.CheckFields(state, path, StateFields);
            var engine = new BattleEngine(data);
            var s = engine._s;
            var cards = SaveJson.List(state, path, "cards");
            for (var i = 0; i < cards.Count; i++)
            {
                var where = SaveJson.Index(path + ".cards", i);
                var id = SaveJson.IdItem(cards[i], where);
                if (!engine._tokens.TryGetValue(id, out var card) && !data.CardsById.TryGetValue(id, out card))
                    throw SaveJson.Error(where, $"unknown card \"{id}\"");
                if (s.CardTable.ContainsKey(id))
                    throw SaveJson.Error(where, $"repeated card \"{id}\"");
                s.CardTable.Add(id, card);
            }
            // Saves made before the seven lessons did not include these generated cards.
            foreach (var id in FatherLessons)
                if (engine._tokens.TryGetValue(id, out var lesson))
                    s.CardTable[id] = lesson;
            s.Serial = SaveJson.Number(state, path, "serial", 0, MaxInt);
            s.GraveSerial = SaveJson.Number(state, path, "graveSerial", 0, MaxInt);
            s.EventSerial = SaveJson.Number(state, path, "eventSerial", 0, MaxInt);
            s.Turn = SaveJson.Number(state, path, "turn", 0, 1);
            s.FirstPlayer = SaveJson.Number(state, path, "firstPlayer", 0, 1);
            s.Time = SaveJson.Number(state, path, "time", 0, 23);
            s.TimeMode = TimeModes.Read(state, path, "timeMode");
            s.Phase = Phases.Read(state, path, "phase");
            s.Winner = Winners.Read(state, path, "winner");
            s.Turns = SaveJson.Number(state, path, "turns", 0, MaxInt);
            s.RandomState = SaveJson.Unsigned(state, path, "randomState");

            var players = SaveJson.List(state, path, "players");
            if (players.Count != 2)
                throw SaveJson.Error(path + ".players", $"2 players expected, found {players.Count}");
            for (var owner = 0; owner < 2; owner++)
            {
                var where = SaveJson.Index(path + ".players", owner);
                s.PlayerList[owner] = ReadPlayer(s, SaveJson.ObjectItem(players[owner], where), where);
            }

            var rituals = SaveJson.List(state, path, "rituals");
            for (var i = 0; i < rituals.Count; i++)
            {
                var where = SaveJson.Index(path + ".rituals", i);
                var item = Entry(rituals[i], where, RitualFields);
                s.RitualList.Add(new Ritual
                {
                    CardId = CardRef(s, item, where, "cardId"),
                    Owner = SaveJson.Number(item, where, "owner", 0, 1),
                    Progress = SaveJson.Number(item, where, "progress", MinInt, MaxInt)
                });
            }

            var scheduled = SaveJson.List(state, path, "scheduled");
            for (var i = 0; i < scheduled.Count; i++)
            {
                var where = SaveJson.Index(path + ".scheduled", i);
                var item = Entry(scheduled[i], where, ScheduledFields);
                s.ScheduledList.Add(new ScheduledTask
                {
                    Kind = ScheduledKinds.Read(item, where, "kind"),
                    CardId = SaveJson.NullableText(item, where, "cardId") == null ? null : CardRef(s, item, where, "cardId"),
                    IsRitual = SaveJson.Flag(item, where, "isRitual"),
                    Owner = SaveJson.Number(item, where, "owner", 0, 1),
                    TargetUid = SaveJson.NullableText(item, where, "targetUid"),
                    Amount = SaveJson.Number(item, where, "amount", MinInt, MaxInt),
                    RemainingStarts = SaveJson.Number(item, where, "remainingStarts", MinInt, MaxInt)
                });
            }

            var offers = SaveJson.List(state, path, "discoveryOffers");
            for (var i = 0; i < offers.Count; i++)
            {
                var where = SaveJson.Index(path + ".discoveryOffers", i);
                var item = Entry(offers[i], where, OfferFields);
                var key = SaveJson.Id(item, where, "key");
                if (s.DiscoveryOffers.ContainsKey(key))
                    throw SaveJson.Error(SaveJson.Field(where, "key"), $"repeated key \"{key}\"");
                var ids = new List<string>();
                var list = SaveJson.List(item, where, "cards");
                for (var j = 0; j < list.Count; j++)
                    ids.Add(CardRefItem(s, list[j], SaveJson.Index(where + ".cards", j)));
                s.DiscoveryOffers.Add(key, ids);
            }

            var logs = SaveJson.List(state, path, "logs", MaxLogs);
            for (var i = 0; i < logs.Count; i++)
                s.LogList.Add(SaveJson.NullableTextItem(logs[i], SaveJson.Index(path + ".logs", i)));

            var events = SaveJson.List(state, path, "events", MaxEvents);
            for (var i = 0; i < events.Count; i++)
            {
                var where = SaveJson.Index(path + ".events", i);
                var item = Entry(events[i], where, EventFields);
                s.EventList.Add(new BattleEvent
                {
                    Id = SaveJson.Number(item, where, "id", MinInt, MaxInt),
                    Turn = SaveJson.Number(item, where, "turn", MinInt, MaxInt),
                    Hour = SaveJson.Number(item, where, "hour", 0, 23),
                    Actor = SaveJson.NullableNumber(item, where, "actor", 0, 1),
                    Kind = SaveJson.NullableText(item, where, "kind"),
                    Message = SaveJson.NullableText(item, where, "message"),
                    CardId = SaveJson.NullableText(item, where, "cardId"),
                    Amount = SaveJson.NullableNumber(item, where, "amount", MinInt, MaxInt)
                });
            }
            CheckUids(s, path);
            return engine;
        }

        // Cards in hands and on boards are found by uid, so a uid there is unique; a new uid is "u" + the next serial,
        // so the serial is not below the number of any "u<number>" uid of the state.
        private static void CheckUids(BattleState s, string path)
        {
            var live = new HashSet<string>();
            var top = 0;
            string topPath = null;
            void Track(string uid, string where)
            {
                if (uid == null || uid.Length < 2 || uid[0] != 'u' || !uid.Skip(1).All(char.IsDigit) ||
                    !int.TryParse(uid.Substring(1), out var number) || number <= top)
                    return;
                top = number;
                topPath = where;
            }
            void Unique(string uid, string where)
            {
                if (!live.Add(uid))
                    throw SaveJson.Error(where, $"repeated uid \"{uid}\"");
                Track(uid, where);
            }
            for (var owner = 0; owner < 2; owner++)
            {
                var player = s.PlayerList[owner];
                var where = SaveJson.Index(path + ".players", owner);
                for (var i = 0; i < player.HandList.Count; i++)
                    Unique(player.HandList[i].Uid, SaveJson.Field(SaveJson.Index(where + ".hand", i), "uid"));
                for (var i = 0; i < player.BoardList.Count; i++)
                    Unique(player.BoardList[i].Uid, SaveJson.Field(SaveJson.Index(where + ".board", i), "uid"));
                for (var i = 0; i < player.GraveyardList.Count; i++)
                    Track(player.GraveyardList[i].Uid, SaveJson.Field(SaveJson.Index(where + ".graveyard", i), "uid"));
                for (var i = 0; i < player.GraveyardHistoryList.Count; i++)
                    Track(player.GraveyardHistoryList[i].Uid, SaveJson.Field(SaveJson.Index(where + ".graveyardHistory", i), "uid"));
            }
            for (var i = 0; i < s.ScheduledList.Count; i++)
                Track(s.ScheduledList[i].TargetUid, SaveJson.Field(SaveJson.Index(path + ".scheduled", i), "targetUid"));
            if (top > s.Serial)
                throw SaveJson.Error(SaveJson.Field(path, "serial"), $"at least {top} expected (uid at {topPath}), found {s.Serial}");
        }

        private static PlayerState ReadPlayer(BattleState s, JObject item, string path)
        {
            var fields = PlayerFields.Concat(new[] { "traps", "frozenThroughTurn", "spellHistory", "lakeMist", "permanentHeroAttack", "heroImmune", "torchlight" }.Where(name => item[name] != null)).ToArray();
            SaveJson.CheckFields(item, path, fields, "temporaryHeroAttack");
            var classId = SaveJson.Id(item, path, "classId");
            if (!CardVocabulary.Classes.TryGetValue(classId, out var playerClass))
                throw SaveJson.Error(SaveJson.Field(path, "classId"), $"unknown class \"{classId}\"");
            var player = new PlayerState
            {
                ClassId = classId,
                Class = playerClass,
                DeckName = SaveJson.NullableText(item, path, "deckName"),
                HeroName = SaveJson.NullableText(item, path, "heroName"),
                HeroProfile = SaveJson.NullableText(item, path, "heroProfile"),
                Health = SaveJson.Number(item, path, "health", MinInt, MaxInt),
                Armor = SaveJson.Number(item, path, "armor", MinInt, MaxInt),
                HeroPowerUsed = SaveJson.Flag(item, path, "heroPowerUsed"),
                HeroAttacked = SaveJson.Flag(item, path, "heroAttacked"),
                LakeMist = item["lakeMist"] != null && SaveJson.Flag(item, path, "lakeMist"),
                Torchlight = item["torchlight"] != null && SaveJson.Flag(item, path, "torchlight"),
                FrozenThroughTurn = item["frozenThroughTurn"] == null ? null : SaveJson.NullableNumber(item, path, "frozenThroughTurn", 0, MaxInt),
                ForestIgnoresTaunt = item["forestIgnoresTaunt"] != null && SaveJson.Flag(item, path, "forestIgnoresTaunt"),
                HeroProtectedFromAttacks = item["heroProtectedFromAttacks"] != null && SaveJson.Flag(item, path, "heroProtectedFromAttacks"),
                HeroImmune = item["heroImmune"] != null && SaveJson.Flag(item, path, "heroImmune"),
                PermanentHeroAttack = item["permanentHeroAttack"] == null ? 0 : SaveJson.Number(item, path, "permanentHeroAttack", 0, MaxInt),
                TemporaryHeroAttack = item["temporaryHeroAttack"] == null ? 0 : SaveJson.Number(item, path, "temporaryHeroAttack", 0, MaxInt),
                MaxMana = SaveJson.Number(item, path, "maxMana", MinInt, MaxInt),
                Mana = SaveJson.Number(item, path, "mana", MinInt, MaxInt),
                Corpses = SaveJson.Number(item, path, "corpses", MinInt, MaxInt),
                Fatigue = SaveJson.Number(item, path, "fatigue", MinInt, MaxInt),
                LastDamageTurn = SaveJson.Number(item, path, "lastDamageTurn", MinInt, MaxInt),
                NextSpiritDiscount = SaveJson.Number(item, path, "nextSpiritDiscount", MinInt, MaxInt),
                SpiritDiscountThisTurn = SaveJson.Number(item, path, "spiritDiscountThisTurn", MinInt, MaxInt),
                NextSpellDiscount = SaveJson.Number(item, path, "nextSpellDiscount", MinInt, MaxInt),
                EnemySpellTax = SaveJson.Number(item, path, "enemySpellTax", MinInt, MaxInt),
                TurnAttackReduction = SaveJson.Number(item, path, "turnAttackReduction", MinInt, MaxInt),
                NextTurnAttackReduction = SaveJson.Number(item, path, "nextTurnAttackReduction", MinInt, MaxInt)
            };

            if (item["spellHistory"] != null)
            {
                var spells = SaveJson.List(item, path, "spellHistory");
                for (var i = 0; i < spells.Count; i++)
                {
                    var where = SaveJson.Index(path + ".spellHistory", i);
                    var spellId = CardRefItem(s, spells[i], where);
                    if (s.Card(spellId).Type != CardType.Spell)
                        throw SaveJson.Error(where, "spell expected");
                    player.SpellHistory.Add(spellId);
                }
            }
            if (item["traps"] != null)
            {
                var traps = SaveJson.List(item, path, "traps", 3);
                for (var i = 0; i < traps.Count; i++)
                {
                    var where = SaveJson.Index(path + ".traps", i);
                    var trapId = CardRefItem(s, traps[i], where);
                    if (s.Card(trapId).Form != SpellForm.Trap || player.Traps.Contains(trapId))
                        throw SaveJson.Error(where, "invalid or duplicate trap");
                    player.Traps.Add(trapId);
                }
            }
            var deck = SaveJson.List(item, path, "deck");
            for (var i = 0; i < deck.Count; i++)
                player.DeckList.Add(CardRefItem(s, deck[i], SaveJson.Index(path + ".deck", i)));

            var hand = SaveJson.List(item, path, "hand", MaxHand);
            for (var i = 0; i < hand.Count; i++)
            {
                var where = SaveJson.Index(path + ".hand", i);
                var card = Entry(hand[i], where, HandFields, "khapunCapture");
                var capturePath = where + ".khapunCapture";
                var capture = card["khapunCapture"] == null ? null : Entry(card["khapunCapture"], capturePath, CaptureFields);
                var uid = SaveJson.Id(card, where, "uid");
                var cardId = CardRef(s, card, where, "cardId", true);
                player.HandList.Add(new HandCard(uid, cardId, SaveJson.Number(card, where, "costAdjustment", MinInt, MaxInt))
                {
                    BurnTurnsLeft = SaveJson.NullableNumber(card, where, "burnTurnsLeft", MinInt, MaxInt),
                    BurnStartedAt = SaveJson.Number(card, where, "burnStartedAt", MinInt, MaxInt),
                    BlockedThroughTurn = capture == null ? null : SaveJson.NullableNumber(capture, capturePath, "blockedThroughTurn", MinInt, MaxInt),
                    WasResurrected = capture != null && SaveJson.Flag(capture, capturePath, "wasResurrected")
                });
            }

            var board = SaveJson.List(item, path, "board", MaxBoard);
            for (var i = 0; i < board.Count; i++)
            {
                var where = SaveJson.Index(path + ".board", i);
                player.BoardList.Add(ReadMinion(s, Entry(board[i], where, MinionFields, "wasResurrected"), where));
            }

            var weapon = SaveJson.NullableObject(item, path, "weapon");
            if (weapon != null)
            {
                var where = SaveJson.Field(path, "weapon");
                SaveJson.CheckFields(weapon, where, WeaponFields);
                player.Weapon = new Weapon(CardRef(s, weapon, where, "cardId"), SaveJson.NullableText(weapon, where, "name"),
                    SaveJson.Number(weapon, where, "attack", MinInt, MaxInt), SaveJson.Number(weapon, where, "durability", MinInt, MaxInt))
                {
                    LastTriggerTurn = SaveJson.Number(weapon, where, "lastTriggerTurn", MinInt, MaxInt)
                };
            }

            var discarded = SaveJson.List(item, path, "discarded");
            for (var i = 0; i < discarded.Count; i++)
            {
                var where = SaveJson.Index(path + ".discarded", i);
                var entry = Entry(discarded[i], where, DiscardedFields);
                player.DiscardedList.Add(new DiscardedCard
                {
                    CardId = CardRef(s, entry, where, "cardId", true),
                    Reason = SaveJson.NullableText(entry, where, "reason"),
                    Source = SaveJson.NullableText(entry, where, "source")
                });
            }

            var graveyard = SaveJson.List(item, path, "graveyard");
            for (var i = 0; i < graveyard.Count; i++)
            {
                var where = SaveJson.Index(path + ".graveyard", i);
                var entry = Entry(graveyard[i], where, GraveFields, "summonedWithCorpses");
                player.GraveyardList.Add(new GraveEntry
                {
                    Uid = SaveJson.NullableText(entry, where, "uid"),
                    CardId = CardRef(s, entry, where, "cardId"),
                    Name = SaveJson.NullableText(entry, where, "name"),
                    Token = SaveJson.Flag(entry, where, "token"),
                    SummonedWithCorpses = entry["summonedWithCorpses"] != null
                        ? SaveJson.Flag(entry, where, "summonedWithCorpses")
                        : s.Card(SaveJson.NullableText(entry, where, "cardId"))?.CostType == CostType.Corpses,
                    Turn = SaveJson.Number(entry, where, "turn", MinInt, MaxInt),
                    Hour = SaveJson.Number(entry, where, "hour", 0, 23),
                    Attack = SaveJson.Number(entry, where, "attack", MinInt, MaxInt),
                    Health = SaveJson.Number(entry, where, "health", MinInt, MaxInt),
                    DeathId = SaveJson.NullableText(entry, where, "deathId")
                });
            }

            var history = SaveJson.List(item, path, "graveyardHistory");
            for (var i = 0; i < history.Count; i++)
            {
                var where = SaveJson.Index(path + ".graveyardHistory", i);
                var entry = Entry(history[i], where, GraveHistoryFields);
                player.GraveyardHistoryList.Add(new GraveHistoryEntry
                {
                    EventId = SaveJson.NullableText(entry, where, "eventId"),
                    Removed = SaveJson.Flag(entry, where, "removed"),
                    DeathId = SaveJson.NullableText(entry, where, "deathId"),
                    CardId = CardRef(s, entry, where, "cardId"),
                    Uid = SaveJson.NullableText(entry, where, "uid"),
                    Name = SaveJson.NullableText(entry, where, "name"),
                    Turn = SaveJson.Number(entry, where, "turn", MinInt, MaxInt),
                    Hour = SaveJson.Number(entry, where, "hour", 0, 23),
                    Source = SaveJson.NullableText(entry, where, "source")
                });
            }

            var ledger = SaveJson.List(item, path, "corpseLedger");
            for (var i = 0; i < ledger.Count; i++)
            {
                var where = SaveJson.Index(path + ".corpseLedger", i);
                var entry = Entry(ledger[i], where, CorpseFields);
                player.CorpseLedgerList.Add(new CorpseEntry
                {
                    EventId = SaveJson.NullableText(entry, where, "eventId"),
                    Turn = SaveJson.Number(entry, where, "turn", MinInt, MaxInt),
                    Hour = SaveJson.Number(entry, where, "hour", 0, 23),
                    Amount = SaveJson.Number(entry, where, "amount", MinInt, MaxInt),
                    Balance = SaveJson.Number(entry, where, "balance", MinInt, MaxInt),
                    Source = SaveJson.NullableText(entry, where, "source")
                });
            }
            return player;
        }

        private static Minion ReadMinion(BattleState s, JObject item, string path)
        {
            var minion = new Minion
            {
                Uid = SaveJson.Id(item, path, "uid"),
                CardId = CardRef(s, item, path, "cardId"),
                Name = SaveJson.NullableText(item, path, "name"),
                Attack = SaveJson.Number(item, path, "attack", MinInt, MaxInt),
                Health = SaveJson.Number(item, path, "health", MinInt, MaxInt),
                MaxHealth = SaveJson.Number(item, path, "maxHealth", MinInt, MaxInt),
                Affinity = Affinities.Read(item, path, "affinity"),
                CreatureType = CreatureTypes.Read(item, path, "creatureType"),
                Subtype = Subtypes.Read(item, path, "subtype"),
                Taunt = SaveJson.Flag(item, path, "taunt"),
                Charge = SaveJson.Flag(item, path, "charge"),
                Stealth = SaveJson.Flag(item, path, "stealth"),
                Silenced = SaveJson.Flag(item, path, "silenced"),
                Reborn = SaveJson.Flag(item, path, "reborn"),
                Ready = SaveJson.Flag(item, path, "ready"),
                Attacked = SaveJson.Flag(item, path, "attacked"),
                Infected = SaveJson.Flag(item, path, "infected"),
                Cursed = item["cursed"] != null && SaveJson.Flag(item, path, "cursed"),
                NoDeathrattle = SaveJson.Flag(item, path, "noDeathrattle"),
                Unsupported = SaveJson.Flag(item, path, "unsupported"),
                Token = SaveJson.Flag(item, path, "token"),
                SummonedWithCorpses = SaveJson.Flag(item, path, "summonedWithCorpses"),
                WasResurrected = item["wasResurrected"] != null && SaveJson.Flag(item, path, "wasResurrected"),
                AuraHealth = SaveJson.Number(item, path, "auraHealth", MinInt, MaxInt),
                SummonedTurn = SaveJson.Number(item, path, "summonedTurn", MinInt, MaxInt),
                HealTriggeredTurn = SaveJson.Number(item, path, "healTriggeredTurn", MinInt, MaxInt),
                DamageTriggeredTurn = SaveJson.NullableNumber(item, path, "damageTriggeredTurn", MinInt, MaxInt),
                HeroPowerToken = HeroPowerTokens.Read(item, path, "heroPowerToken"),
                ExpiresEndTurn = SaveJson.NullableNumber(item, path, "expiresEndTurn", 0, 1)
            };
            var timed = SaveJson.List(item, path, "timed");
            for (var i = 0; i < timed.Count; i++)
            {
                var where = SaveJson.Index(path + ".timed", i);
                var entry = Entry(timed[i], where, TimedFields);
                minion.TimedList.Add(new TimedEffect(TimedKinds.Read(entry, where, "kind"), SaveJson.Number(entry, where, "amount", MinInt, MaxInt),
                    SaveJson.Number(entry, where, "untilOwner", 0, 1), SaveJson.Number(entry, where, "remaining", MinInt, MaxInt))
                {
                    Source = SaveJson.NullableText(entry, where, "source")
                });
            }
            if (item["swallowed"] != null && item["swallowed"].Type != JTokenType.Null)
            {
                minion.Swallowed = new List<(int Owner, Minion Minion)>();
                var swallowed = SaveJson.List(item, path, "swallowed");
                for (var index = 0; index < swallowed.Count; index++)
                {
                    var where = SaveJson.Index(path + ".swallowed", index);
                    var entry = Entry(swallowed[index], where, new[] { "owner", "minion" });
                    var owner = SaveJson.Number(entry, where, "owner", 0, 1);
                    var creature = ReadMinion(s, Entry(entry["minion"], where + ".minion", MinionFields, "wasResurrected"), where + ".minion");
                    minion.Swallowed.Add((owner, creature));
                }
            }
            return minion;
        }

        private static JObject Entry(JToken token, string path, string[] fields, string optionalField = null)
        {
            var item = SaveJson.ObjectItem(token, path);
            SaveJson.CheckFields(item, path, fields, optionalField);
            return item;
        }

        // A card of the battle: one of "cards" (the coin is allowed only where coins can be).
        private static string CardRef(BattleState s, JObject item, string path, string name, bool coin = false)
        {
            var id = SaveJson.Id(item, path, name);
            if (!(coin && id == CoinId) && !s.CardTable.ContainsKey(id))
                throw SaveJson.Error(SaveJson.Field(path, name), $"card \"{id}\" is not in state.cards");
            return id;
        }

        private static string CardRefItem(BattleState s, JToken token, string path)
        {
            var id = SaveJson.IdItem(token, path);
            if (!s.CardTable.ContainsKey(id))
                throw SaveJson.Error(path, $"card \"{id}\" is not in state.cards");
            return id;
        }

        // Explicit names of an enumeration in the file; null stands for JSON null.
        private sealed class SaveTable<T>
        {
            private readonly Dictionary<T, string> _names = new Dictionary<T, string>();
            private readonly List<(string Name, T Value)> _entries;

            public SaveTable(params (string Name, T Value)[] entries)
            {
                _entries = entries.ToList();
                foreach (var (name, value) in entries)
                    _names.Add(value, name);
            }

            public SaveTable(IReadOnlyDictionary<string, T> vocabulary)
                : this(vocabulary.Select(entry => (entry.Key, entry.Value)).ToArray())
            {
            }

            public string Name(T value)
            {
                return _names[value];
            }

            public T Read(JObject item, string path, string field)
            {
                var name = SaveJson.NullableText(item, path, field);
                foreach (var entry in _entries)
                    if (entry.Name == name)
                        return entry.Value;
                throw SaveJson.Error(SaveJson.Field(path, field),
                    $"one of {string.Join(", ", _entries.Select(entry => entry.Name == null ? "null" : "\"" + entry.Name + "\""))} expected, found {(name == null ? "null" : "\"" + name + "\"")}");
            }
        }
    }
}
