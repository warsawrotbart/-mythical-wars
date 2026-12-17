#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    // An isolated battle for the editor. Only the opening hands and mana are staged.
    public static class BattleAnimationSample
    {
        public static MinionSnapshot Portrait(CardDefinition card, int index) => new MinionSnapshot
        {
            Uid = "pose-" + index, CardId = card.CardId,
            Attack = card.Attack ?? 1, BaseAttack = card.Attack ?? 1,
            Health = card.Health ?? 1, BaseHealth = card.Health ?? 1, MaxHealth = card.Health ?? 1,
            Legendary = card.Rarity == CardRarity.Legendary,
            Frozen = index == 1, Poison = index == 2 || index == 4, Infected = index == 3 || index == 4,
            Tethered = index == 5
        };

        public static (BattleSnapshot Opening, IReadOnlyList<BattleStep> Steps, BattleEngine Battle)
            Magic(CardData data, bool counsel, int owner = 0)
        {
            var warrior = data.Decks.Single(d => d.DeckId == "D_YAROMIR_START");
            var bandits = data.Decks.Single(d => d.DeckId == "D_BANDITS_START");
            var e = BattleEngine.Create(data, warrior, counsel ? warrior : bandits, new BattleOptions
            {
                Seed = 47, Hour = 12, FirstPlayer = owner, TimeMode = TimeMode.Off,
                HeroProfiles = new[] { BattleEngine.YaromirStarterProfile,
                    counsel ? BattleEngine.YaromirStarterProfile : BattleEngine.ShishProfile }
            });
            e.ConfirmMulligan();
            foreach (var player in e.State.Players)
            {
                player.HandList.Clear();
                player.Mana = player.MaxMana = 10;
            }
            e.State.Players[owner].HandList.Add(new HandCard("preview", counsel ? "KNZ-060" : "KNZ-059"));
            var opening = e.Snapshot();
            e.RecordsSteps = true;
            if (!e.PlayCard(owner, "preview").Ok)
                throw new InvalidOperationException("Не удалось разыграть демонстрационную карту.");
            if (!counsel)
            {
                for (int side = 0; side < 2; side++)
                {
                    if (side == 1) e.EndTurn(0);
                    var player = e.State.Players[side];
                    player.Mana = 5;
                    e.State.Time = 12;
                    if (!e.UseHeroPower(side).Ok) throw new InvalidOperationException("Дневная сила");
                    player.HeroPowerUsed = false;
                    e.State.Time = 22;
                    var target = side == 0 ? null : Target.Minion(0, e.State.Players[0].Board.Single().Uid);
                    if (!e.UseHeroPower(side, target).Ok) throw new InvalidOperationException("Ночная сила");
                }
            }
            return (opening, e.TakeSteps(), e);
        }

        public static (BattleSnapshot Opening, IReadOnlyList<BattleStep> Steps, BattleEngine Battle)
            Create(CardData data, bool hero)
        {
            var deck = data.Decks.Single(d => d.DeckId == "D_BANDITS_START");
            var e = BattleEngine.Create(data, deck, deck, new BattleOptions
            {
                Seed = 41, Hour = 12, FirstPlayer = 0, TimeMode = TimeMode.Off,
                HeroProfiles = new[] { BattleEngine.ShishProfile, BattleEngine.ShishProfile }
            });
            e.ConfirmMulligan();
            for (var side = 0; side < 2; side++)
            {
                var player = e.State.Players[side];
                player.HandList.Clear();
                player.HandList.Add(new HandCard("sample" + side, side == 0 ? "ROG-010" : hero ? "ROG-020" : "ROG-005"));
                player.Mana = player.MaxMana = 5;
            }
            var opening = e.Snapshot();
            e.RecordsSteps = true;
            if (!e.PlayCard(0, "sample0").Ok || !e.EndTurn(0).Ok)
                throw new InvalidOperationException("Не удалось начать демонстрацию боя.");
            e.State.Players[1].Mana = 5;
            if (!e.PlayCard(1, "sample1").Ok)
                throw new InvalidOperationException("Не удалось разыграть карту соперника.");
            var attacker = hero ? null : e.State.Players[1].Board.Single().Uid;
            if (!e.Attack(1, attacker, Target.Minion(0, e.State.Players[0].Board.Single().Uid)).Ok)
                throw new InvalidOperationException("Не удалось разыграть атаку.");
            return (opening, e.TakeSteps(), e);
        }
    }
}
#endif
