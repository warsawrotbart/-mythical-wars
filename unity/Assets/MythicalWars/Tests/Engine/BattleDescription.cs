using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Tests
{
    // The same text as describe() in tools/export_unity_battle_traces.cjs.
    internal static class BattleDescription
    {
        public static string Of(BattleEngine engine)
        {
            var s = engine.State;
            var lines = new List<string>
            {
                Row(s.Serial, s.GraveSerial, s.EventSerial, s.Turn, s.FirstPlayer, s.Time, s.TimeMode.ToString().ToLowerInvariant(),
                    s.Phase.ToString().ToLowerInvariant(), Winner(s.Winner), s.Turns, s.RandomState)
            };
            foreach (var p in s.Players)
                Describe(engine, p, lines);
            foreach (var r in s.Rituals)
                lines.Add("ritual " + Row(r.CardId, r.Owner, r.Progress));
            foreach (var t in s.Scheduled)
                lines.Add("scheduled " + Row(t.Kind == ScheduledKind.RemoveHealth ? "remove-hp" : "second-turn", t.CardId, t.IsRitual, t.Owner,
                    t.TargetUid, t.Amount, t.RemainingStarts));
            foreach (var key in s.DiscoveryOffers.Keys.OrderBy(key => key, StringComparer.Ordinal))
                lines.Add("offer " + key + " " + string.Join(",", s.DiscoveryOffers[key]));
            foreach (var log in s.Logs)
                lines.Add("log " + log);
            foreach (var e in s.Events.Skip(Math.Max(0, s.Events.Count - 10)))
                lines.Add("event " + Row(e.Id, e.Turn, e.Hour, e.Actor, e.Kind, e.Message, e.CardId, e.Amount));
            return string.Join("\n", lines);
        }

        public static string Checksum(string source)
        {
            var hash = 2166136261u;
            foreach (var symbol in source)
                hash = unchecked((hash ^ symbol) * 16777619u);
            return hash.ToString("x8");
        }

        private static void Describe(BattleEngine engine, PlayerState p, List<string> lines)
        {
            lines.Add(Row(p.ClassId, p.DeckName, p.HeroName, p.HeroProfile, p.Health, p.Armor, p.HeroPowerUsed, p.HeroAttacked, p.MaxMana, p.Mana,
                p.Corpses, p.Fatigue, p.LastDamageTurn, p.NextSpiritDiscount, p.SpiritDiscountThisTurn, p.NextSpellDiscount, p.EnemySpellTax,
                p.TurnAttackReduction, p.NextTurnAttackReduction));
            lines.Add("deck " + string.Join(",", p.Deck));
            foreach (var h in p.Hand)
                lines.Add("hand " + Row(h.Uid, h.CardId, h.CostAdjustment, h.BurnTurnsLeft, h.BurnTurnsLeft == null ? null : (object)h.BurnStartedAt));
            foreach (var m in p.Board)
            {
                lines.Add("minion " + Row(m.Uid, m.CardId, m.Name, m.Attack, m.Health, m.MaxHealth, Source(CardVocabulary.TimeAffinities, m.Affinity),
                    Source(CardVocabulary.CreatureTypes, m.CreatureType), Source(CardVocabulary.Subtypes, m.Subtype), m.Taunt, m.Charge, m.Stealth,
                    m.Silenced, m.Reborn, m.Ready, m.Attacked, m.AuraHealth, m.Unsupported, m.Token, m.SummonedWithCorpses, m.SummonedTurn,
                    m.HealTriggeredTurn, m.Infected, m.NoDeathrattle, m.DamageTriggeredTurn,
                    m.HeroPowerToken == HeroPowerToken.None ? null : m.HeroPowerToken.ToString().ToLowerInvariant(), m.ExpiresEndTurn,
                    engine.EffectiveAttack(m)));
                foreach (var t in m.Timed)
                    lines.Add("timed " + Row(t.Kind.ToString().ToLowerInvariant(), t.Amount, t.UntilOwner, t.Remaining, t.Source));
            }
            if (p.Weapon != null)
                lines.Add("weapon " + Row(p.Weapon.CardId, p.Weapon.Name, p.Weapon.Attack, p.Weapon.Durability, p.Weapon.LastTriggerTurn));
            foreach (var d in p.Discarded)
                lines.Add("discarded " + Row(d.CardId, d.Reason, d.Source));
            foreach (var g in p.Graveyard)
                lines.Add("grave " + Row(g.Uid, g.CardId, g.Name, g.Token, g.Turn, g.Hour, g.Attack, g.Health, g.DeathId));
            foreach (var h in p.GraveyardHistory)
                lines.Add("history " + Row(h.EventId, h.Removed, h.DeathId, h.CardId, h.Uid, h.Name, h.Turn, h.Hour, h.Source));
            foreach (var c in p.CorpseLedger)
                lines.Add("corpses " + Row(c.EventId, c.Turn, c.Hour, c.Amount, c.Balance, c.Source));
        }

        private static string Winner(BattleWinner winner)
        {
            return winner == BattleWinner.Player ? "0" : winner == BattleWinner.Opponent ? "1" : winner == BattleWinner.Draw ? "draw" : null;
        }

        private static string Source<T>(IReadOnlyDictionary<string, T> table, T value)
        {
            return table.First(entry => entry.Value.Equals(value)).Key;
        }

        private static string Row(params object[] values)
        {
            return string.Join(";", values.Select(value => value == null ? "-" : value is bool flag ? flag ? "1" : "0" : value.ToString()));
        }
    }
}
