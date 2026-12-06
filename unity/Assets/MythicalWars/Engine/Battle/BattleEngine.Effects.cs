using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public sealed partial class BattleEngine
    {
        private static readonly Dictionary<string, Action<BattleEngine, int>> Deathrattles =
            new Dictionary<string, Action<BattleEngine, int>>(StringComparer.Ordinal)
            {
                ["CHR-026"] = (battle, owner) => battle.DrawRandomWhere(owner, IsDarkSpell),
                ["CHR-002"] = (battle, owner) => battle.DamageHero(Other(owner), 1),
                ["CHR-023"] = (battle, owner) => battle.P(owner).NextSpiritDiscount++,
                ["CHR-034"] = (battle, owner) => battle.DamageHero(Other(owner), 2),
                ["KNZ-010"] = (battle, owner) => battle.DrawRandomWhere(owner, IsHumanCard),
                ["CHR-030"] = (battle, owner) => battle.AreaDamage(battle.AllMinions(), 1),
                ["HLS-008"] = (battle, owner) => battle.SummonTokens(owner, "TKN-013", 2, taunt: true),
                ["NEU-003"] = (battle, owner) => battle.SummonTokens(owner, "TKN-004", 1),
                ["NEU-005"] = (battle, owner) => battle.Buff(battle.RandomMinion(owner, other => other.IsPeasant), 1, 1),
                ["NEU-037"] = (battle, owner) => battle.HealHero(owner, 2),
                ["NEU-042"] = (battle, owner) => battle.AreaDamage(battle.AllMinions(), 2),
                ["ZAV-004"] = (battle, owner) => battle.Draw(owner),
                ["NCR-002"] = (battle, owner) => battle.AdjustCorpses(owner, 1, "Предсмертный эффект NCR-002"),
                ["NCR-013"] = (battle, owner) => battle.AdjustCorpses(owner, 2, "Предсмертный эффект NCR-013"),
                ["NCR-015"] = (battle, owner) => battle.CreateHandCard(owner, "TKN-007", "deathrattle")
            };

        private static Action<BattleEngine, int> ActiveDeathrattle(Minion minion)
            => !minion.Silenced && !minion.NoDeathrattle && Deathrattles.TryGetValue(minion.CardId, out var trigger)
                ? trigger
                : null;

        private static bool IsDragonEgg(Minion minion) => minion.CardId is "ARC-010" or "TKN-017";

        private static bool HasDeathrattle(Minion minion) =>
            ActiveDeathrattle(minion) != null ||
            (minion.CardId == "NEU-032" || IsDragonEgg(minion)) && !minion.Silenced && !minion.NoDeathrattle;

        private void OnDeathrattle(int owner, Minion minion, Minion next)
        {
            if (IsDragonEgg(minion) && HasDeathrattle(minion))
            {
                var board = P(owner).BoardList;
                var position = next == null ? -1 : board.IndexOf(next);
                Summon(owner, _tokens["TKN-018"], position: position < 0 ? board.Count : position);
                return;
            }
            ActiveDeathrattle(minion)?.Invoke(this, owner);
            if (minion.CardId != "NEU-032" || !HasDeathrattle(minion) || minion.Swallowed == null)
                return;
            foreach (var (originalOwner, creature) in minion.Swallowed)
            {
                var board = P(originalOwner).BoardList;
                if (board.Count >= MaxBoard)
                    continue;
                creature.SummonedTurn = _s.Turns;
                creature.Ready = false;
                creature.Attacked = false;
                board.Add(creature);
                Record(BattleStepKind.Summon, originalOwner, creature.Uid, creature.CardId);
            }
            minion.Swallowed = null;
        }

        private void OnFriendlyDeath(int owner, Minion dead)
        {
            foreach (var source in P(owner).BoardList.ToList())
            {
                if (source.Uid == dead.Uid || source.Silenced)
                    continue;
                if (source.CardId == "NCR-003" && _s.Turn == owner && source.HealTriggeredTurn != _s.Turns)
                {
                    source.HealTriggeredTurn = _s.Turns;
                    HealHero(owner, 2);
                }
                if (source.CardId == "NCR-011" && _s.Turn == owner && !dead.SummonedWithCorpses && source.HealTriggeredTurn != _s.Turns)
                {
                    source.HealTriggeredTurn = _s.Turns;
                    AdjustCorpses(owner, 1, "Аура NCR-011");
                }
                if (source.CardId == "CHR-016" && dead.IsSpirit)
                    Buff(source, 1, 0);
            }
            foreach (var ritual in _s.RitualList.Where(ritual => ritual.Owner == owner && ritual.CardId == "NCR-026").ToList())
            {
                ritual.Progress++;
                if (ritual.Progress < 2)
                    continue;
                AdjustCorpses(owner, 3, "Ритуал ТРЫЗНА");
                Draw(owner);
                ritual.Done = true;
                Log("Ритуал «ТРЫЗНА» завершён: +3 трупы, добор карты.");
            }
            _s.RitualList = _s.RitualList.Where(ritual => !ritual.Done).ToList();
        }

        private void CastSpell(int owner, CardDefinition card, Target target, IReadOnlyDictionary<string, IReadOnlyList<string>> choices)
        {
            var player = P(owner);
            var enemy = Other(owner);
            var spellPower = SpellPower(owner);
            var minion = target == null || target.IsHero ? null : FindMinion(target.Owner, target.Uid);
            if (NeedsSpellChoice(card.CardId))
            {
                ResolveChoices(owner, card, choices);
                return;
            }
            switch (card.CardId)
            {
                case "ARC-001":
                case "ARC-002":
                case "ARC-003":
                    var amount = (card.CardId == "ARC-001" ? 2 : 3) + spellPower;
                    if (target.IsHero)
                        DamageHero(target.Owner, amount);
                    else
                        DamageMinion(target.Owner, target.Uid, amount, batch: true);
                    if (card.CardId == "ARC-003")
                    {
                        if (target.IsHero && P(target.Owner).Health > 0)
                            FreezeHero(target.Owner);
                        else if (minion != null && minion.Health > 0)
                            AddTimed(minion, TimedKind.Frozen, 0, target.Owner);
                    }
                    RemoveDead();
                    break;
                case "ARC-004":
                    AreaDamage(AllMinions(), 3 + spellPower);
                    break;
                case "ARC-005":
                    AreaDamage(Side(enemy), 1 + spellPower);
                    break;
                case "ARC-006":
                    AreaDamage(AllMinions(), 5 + spellPower);
                    break;
                case "ARC-007":
                case "ARC-008":
                    Draw(owner);
                    if (card.CardId == "ARC-008")
                        Draw(owner);
                    break;
                case "ARC-009":
                    var previousId = player.SpellHistory.LastOrDefault(id => id != "ARC-009");
                    var previous = previousId == null ? null : _s.Card(previousId);
                    if (previous != null && previous.Form != SpellForm.Trap && !NeedsSpellChoice(previousId))
                    {
                        var needsTarget = ModeOf(owner, previousId) != TargetMode.None;
                        var repeatedTarget = needsTarget ? RandomSpellTarget(owner, previousId) : null;
                        if (!needsTarget || repeatedTarget != null)
                            CastSpell(owner, previous, repeatedTarget, null);
                    }
                    else if (previous?.Form == SpellForm.Trap && player.Traps.Count < 3 && !player.Traps.Contains(previousId))
                        player.Traps.Add(previousId);
                    break;
                case "ARC-014":
                    player.LakeMist = true;
                    break;
                case "ARC-020":
                    P(owner).BoardList.Clear();
                    P(enemy).BoardList.Clear();
                    break;
                case "ARC-015":
                    FreezeDragonTargets(enemy);
                    break;
                case "ARC-018":
                    SummonTokens(owner, "TKN-019", 2, taunt: true);
                    break;
                // "Вазьміце з калоды" is an automatic random draw, the player never picks.
                case "HLS-011":
                    player.ForestIgnoresTaunt = true;
                    break;
                case "HLS-012":
                    player.HeroProtectedFromAttacks = true;
                    if (IsDay)
                        Draw(owner);
                    break;
                case "HLS-005":
                    foreach (var beast in player.BoardList.Where(ally => ally.CreatureType == CreatureType.Beast))
                        beast.Stealth = true;
                    break;
                case "KNZ-008":
                    DrawRandomWhere(owner, other => IsHumanCard(other) && other.CostType == CostType.Mana && (other.CostValue ?? 0) <= 3);
                    break;
                case "KNZ-009":
                    DrawRandomWhere(owner, IsSpiritCard, IsDay ? 0 : -1);
                    break;
                case "KNZ-016":
                    DrawRandomWhere(owner, other => other.Type == CardType.Weapon);
                    DrawRandomWhere(owner, other => other.Type == CardType.Spell);
                    break;
                case "KNZ-020":
                    for (var i = 0; i < 2; i++)
                        DrawRandomWhere(owner, IsHumanCard, IsDay ? -1 : 0);
                    break;
                case "NEU-014":
                    var draws = CountPeasants(owner) >= 3 ? 2 : 1;
                    for (var i = 0; i < draws; i++)
                        DrawRandomWhere(owner, IsPeasantCard);
                    break;
                case "NEU-023":
                    if (target.IsHero)
                        DamageHero(target.Owner, 1 + spellPower);
                    else
                        DamageMinion(target.Owner, target.Uid, 1 + spellPower);
                    break;
                case "KNZ-001":
                    AddTimed(minion, TimedKind.Attack, 1, owner);
                    break;
                case "KNZ-037":
                    var removed = Cleanse(minion);
                    HealMinion(target.Owner, target.Uid, 2);
                    Log(card.Name + ": снято отрицательных состояний — " + removed + ".");
                    break;
                case "CHR-038":
                    AreaDamage(AllMinions(other => other.CreatureType != CreatureType.Nechysts), 2 + spellPower);
                    if (!IsDay)
                        DamageHero(enemy, 2 + spellPower);
                    break;
                case "CHR-044":
                    SummonTokens(owner, "TKN-008", 3);
                    break;
                case "KNZ-004":
                    Buff(minion, 0, 2);
                    minion.Taunt = true;
                    break;
                case "KNZ-011":
                    HealMinion(target.Owner, target.Uid, 4);
                    if (minion.IsSpirit)
                        Buff(minion, 1, 0);
                    break;
                case "KNZ-014":
                    DamageMinion(target.Owner, target.Uid, (player.Weapon != null ? 5 : 3) + spellPower);
                    break;
                case "KNZ-026":
                    SummonTokens(owner, "TKN-001", 3, IsDay ? 1 : 0);
                    break;
                case "KNZ-031":
                    foreach (var human in player.BoardList.Where(other => other.IsHuman).ToList())
                    {
                        Buff(human, 2, 2);
                        AddTimed(human, TimedKind.Day, 0, owner);
                    }
                    break;
                case "KNZ-036":
                    SummonTokens(owner, "TKN-001", 7, 2, taunt: true);
                    break;
                case "KNZ-038":
                    AddTimed(minion, TimedKind.Frozen, 0, target.Owner);
                    if (!IsDay)
                        DamageMinion(target.Owner, target.Uid, 2 + spellPower);
                    break;
                case "CHR-001":
                    var alive = minion.Health > 0;
                    DamageMinion(target.Owner, target.Uid, 1 + spellPower);
                    if (alive && FindMinion(target.Owner, target.Uid) == null)
                        Draw(owner);
                    break;
                case "CHR-003":
                    DamageHero(owner, 2);
                    player.SpiritDiscountThisTurn = 1;
                    break;
                case "CHR-005":
                    SummonTokens(owner, "TKN-002", 2);
                    break;
                case "CHR-008":
                    Destroy(target.Owner, target.Uid);
                    Draw(owner);
                    Draw(owner);
                    break;
                case "CHR-010":
                    AreaDamage(AllMinions(other => !other.IsSpirit), (IsDay ? 2 : 5) + spellPower);
                    break;
                case "CHR-018":
                    foreach (var shadow in SummonTokens(owner, "TKN-003", 3))
                        AddTimed(shadow, TimedKind.Night, 0, owner, 2);
                    foreach (var spirit in player.BoardList.Where(other => other.IsSpirit).ToList())
                        if (!spirit.Has(TimedKind.Night))
                            AddTimed(spirit, TimedKind.Night, 0, owner, 2);
                    break;
                case "CHR-025":
                    Buff(minion, 0, 3);
                    minion.Taunt = true;
                    if (IsDay)
                        Draw(owner);
                    break;
                case "CHR-037":
                    DamageHero(owner, 3);
                    var before = new HashSet<string>(player.HandList.Select(hand => hand.Uid));
                    Draw(owner);
                    Draw(owner);
                    if (!IsDay)
                        foreach (var hand in player.HandList)
                            if (!before.Contains(hand.Uid))
                                hand.CostAdjustment--;
                    break;
                case "NEU-013":
                    AddTimed(minion, TimedKind.Attack, CountPeasants(owner) >= 3 ? 2 : 1, owner);
                    break;
                case "NEU-015":
                    AddTimed(minion, TimedKind.Attack, -2, target.Owner);
                    if (CountPeasants(owner) >= 3)
                        Buff(minion, 0, -2);
                    RemoveDead();
                    break;
                case "NEU-016":
                    SummonTokens(owner, "TKN-004", 3);
                    break;
                case "NEU-018":
                    var community = CountPeasants(owner) >= 3;
                    foreach (var peasant in player.BoardList.Where(other => other.IsPeasant).ToList())
                        Buff(peasant, 1, 2);
                    if (community)
                        Draw(owner);
                    break;
                case "NEU-020":
                    foreach (var cat in player.BoardList.Where(other => other.IsCat))
                        cat.Reborn = true;
                    break;
                case "NEU-021":
                    for (var i = 0; i < 2; i++)
                        DrawRandomWhere(owner, other => other.Type == CardType.Creature && other.Subtype == CardSubtype.Cat);
                    break;
                case "NCR-017":
                    AdjustCorpses(owner, 2, "Заклинание NCR-017");
                    break;
                case "NCR-018":
                    Destroy(owner, minion.Uid);
                    Draw(owner);
                    Draw(owner);
                    break;
                case "NCR-019":
                    AddTimed(minion, TimedKind.Frozen, 0, target.Owner);
                    DamageMinion(target.Owner, target.Uid, 3 + spellPower);
                    break;
                case "NCR-020":
                    HealHero(owner, DamageMinion(target.Owner, target.Uid, 3 + spellPower));
                    break;
                case "NCR-022":
                    AreaDamage(AllMinions(), 3 + spellPower);
                    break;
                case "NCR-023":
                    Buff(minion, 0, 2);
                    AddTimed(minion, TimedKind.Night, 0, owner, 2);
                    minion.TimedList[minion.TimedList.Count - 1].Source = card.CardId;
                    _s.ScheduledList.Add(new ScheduledTask
                    {
                        Kind = ScheduledKind.RemoveHealth,
                        Owner = owner,
                        TargetUid = minion.Uid,
                        Amount = 2,
                        RemainingStarts = 1
                    });
                    break;
                case "NCR-024":
                    Destroy(target.Owner, target.Uid);
                    break;
                case "NCR-025":
                    AdjustCorpses(owner, -3, "Ритуал Дзяды");
                    Draw(owner);
                    Draw(owner);
                    HealHero(owner, 3);
                    break;
                case "NCR-026":
                    _s.RitualList.Add(new Ritual { CardId = card.CardId, Owner = owner });
                    break;
                case "NCR-027":
                    var entry = Pick(ResurrectionPool(owner));
                    if (entry != null && Summon(owner, _s.Card(entry.CardId), withCorpses: true) != null)
                        TakeFromGrave(owner, entry.Uid, "Карта NCR-027");
                    break;
                case "NCR-028":
                    _s.ScheduledList.Add(new ScheduledTask
                    {
                        Kind = ScheduledKind.SecondTurn,
                        CardId = card.CardId,
                        IsRitual = true,
                        Owner = owner,
                        RemainingStarts = 1
                    });
                    break;
                default:
                    throw new InvalidOperationException("Нет обработчика заклинания " + card.CardId);
            }
        }

        private static bool IsDarkSpell(CardDefinition card) => card.Type == CardType.Spell && card.School == SpellSchool.Darkness;

        private void OnMinionPlayed(int owner, Minion played, Target target, IReadOnlyDictionary<string, IReadOnlyList<string>> choices = null)
        {
            var player = P(owner);
            var enemy = Other(owner);
            switch (played.CardId)
            {
                case "CHR-028":
                    var cursedTarget = FindMinion(target.Owner, target.Uid);
                    if (cursedTarget.Cursed)
                        DamageMinion(target.Owner, target.Uid, 2);
                    else
                    {
                        cursedTarget.Cursed = true;
                        Record(BattleStepKind.Buff, target.Owner, cursedTarget.Uid, cursedTarget.CardId, target);
                    }
                    break;
                case "CHR-009":
                    DrawRandomWhere(owner, IsDarkSpell);
                    break;
                case "CHR-017":
                    var returnedCreature = FindMinion(target.Owner, target.Uid);
                    P(target.Owner).BoardList.Remove(returnedCreature);
                    SyncAuras();
                    CreateHandCard(target.Owner, returnedCreature.CardId, "board");
                    break;
                case "HLS-004":
                    if (!IsDay)
                        SummonTokens(owner, "TKN-012", 3);
                    break;
                case "HLS-006":
                    if (IsDay)
                    {
                        foreach (var (_, opponent) in Side(enemy))
                            AddTimed(opponent, TimedKind.Frozen, 0, enemy);
                    }
                    else
                    {
                        foreach (var (_, attacker) in Side(enemy).ToList())
                        {
                            if (_s.Phase != BattlePhase.Battle)
                                break;
                            if (!P(enemy).BoardList.Contains(attacker) || attacker.Health <= 0)
                                continue;
                            var forcedTarget = RandomMinion(enemy, other => other != attacker && other.Health > 0);
                            if (forcedTarget != null)
                                AttackResolved(enemy, attacker.Uid, Target.Minion(enemy, forcedTarget.Uid), forced: true);
                        }
                    }
                    break;
                case "HLS-008":
                    if (IsDay)
                        foreach (var ally in player.BoardList.Where(other => other != played))
                            ally.Stealth = true;
                    break;
                case "HLS-009":
                    for (var bear = 0; bear < 2 && player.BoardList.Count < MaxBoard; bear++)
                        Summon(owner, _tokens["TKN-014"], taunt: true);
                    break;
                case "HLS-007":
                    DrawRandomWhere(owner, IsSpiritCard);
                    break;
                case "KNZ-007":
                    DrawRandomWhere(owner, card => card.Type == CardType.Weapon);
                    DrawRandomWhere(owner, card => card.Type == CardType.Creature &&
                        (card.Subtype == CardSubtype.Druzhina || card.Subtype == CardSubtype.Druzhynnik));
                    break;
                case "CHR-031":
                    var victim = target == null || target.IsHero ? null : FindMinion(target.Owner, target.Uid);
                    if (victim != null && !victim.Infected)
                    {
                        victim.Infected = true;
                        Log(victim.Name + " заражена картой ЛІХАМАНКА.", "effect", owner, played.CardId);
                    }
                    break;
                case "NEU-001":
                    ResolveChoices(owner, _s.Card(played.CardId), choices);
                    break;
                case "NEU-030":
                    var opponents = AllMinions(other => other != played)
                        .Select(entry => (entry.Owner, entry.Minion, Counter: EffectiveAttack(entry.Minion)))
                        .ToList();
                    var strength = EffectiveAttack(played);
                    Together(() =>
                    {
                        foreach (var duel in opponents)
                        {
                            var dealt = DamageMinion(duel.Owner, duel.Minion.Uid, strength, true, source: played);
                            var returned = DamageMinion(owner, played.Uid, duel.Counter, true, source: duel.Minion);
                            Lifesteal(owner, played, dealt);
                            Lifesteal(duel.Owner, duel.Minion, returned);
                        }
                    });
                    RemoveDead();
                    break;
                case "NEU-032":
                    played.Swallowed = AllMinions(other => other != played);
                    foreach (var (originalOwner, creature) in played.Swallowed)
                        P(originalOwner).BoardList.Remove(creature);
                    if (played.Swallowed.Count > 0)
                    {
                        SyncAuras();
                        Record(BattleStepKind.Buff, owner, played.Uid, played.CardId, Target.Minion(owner, played.Uid));
                    }
                    break;
                case "ARC-016":
                    var dragonTargets = AllMinions(creature => creature != played);
                    FreezeHero(enemy);
                    foreach (var (side, creature) in dragonTargets)
                        AddTimed(creature, TimedKind.Frozen, 0, side);
                    Together(() =>
                    {
                        foreach (var (side, creature) in dragonTargets)
                            DamageMinion(side, creature.Uid, 5, true, source: played);
                        DamageHero(enemy, 5);
                    });
                    RemoveDead();
                    break;
                case "NEU-028":
                    Together(() =>
                    {
                        foreach (var (side, minion) in AllMinions(other => other.Uid != played.Uid))
                            DamageMinion(side, minion.Uid, 5, true, DamageVisual.Fire, played);
                        DamageHero(0, 5, DamageVisual.Fire);
                        DamageHero(1, 5, DamageVisual.Fire);
                    });
                    RemoveDead();
                    IgniteHands();
                    RemoveDead();
                    break;
                case "NEU-048":
                    if (target == null)
                        break;
                    if (target.IsHero)
                        HealHero(target.Owner, 6);
                    else
                        HealMinion(target.Owner, target.Uid, 6);
                    break;
                case "NEU-049":
                    foreach (var (_, human) in AllMinions(other => other.IsHuman))
                        Buff(human, 1, 1);
                    break;
                case "NEU-033":
                    P(enemy).NextTurnAttackReduction += 2;
                    break;
                case "ZAV-001":
                    HealHero(owner, 3);
                    if (!IsDay)
                        foreach (var minion in player.BoardList.ToList())
                            HealMinion(owner, minion.Uid, 2);
                    break;
                case "ZAV-002":
                    var stolen = Pick(P(enemy).HandList.Where(card => !card.IsCoin).ToList());
                    if (stolen != null)
                        CreateHandCard(owner, stolen.CardId, "created", 1);
                    break;
                case "ZAV-005":
                    if (target != null && !target.IsHero && target.Owner == enemy)
                        DamageMinion(target.Owner, target.Uid, IsDay ? 2 : 3);
                    else
                        Log("ВОГНЕННЫ ДУХ: нет выбранной вражеской цели, боевой клич пропущен.");
                    break;
                case "NEU-008":
                    if (player.Weapon != null)
                    {
                        player.Weapon.Durability++;
                        if (target != null && IsCardTarget(owner, played.CardId, target))
                            Buff(FindMinion(target.Owner, target.Uid), 1, 1);
                    }
                    break;
                case "KNZ-013":
                    if (player.Weapon != null)
                        player.Weapon.Durability++;
                    break;
                case "KNZ-022":
                    var costs = player.DeckList.Select(id => _s.Card(id)).Where(card => card != null).Select(card => card.CostValue ?? 0).ToList();
                    if (costs.Count > 0)
                    {
                        var highest = costs.Max();
                        DrawRandomWhere(owner, card => (card.CostValue ?? 0) == highest);
                    }
                    break;
                case "NCR-008":
                    DrawRandomWhere(owner, IsRitualCard);
                    break;
                case "KNZ-017":
                    HealMinion(owner, target.Uid, FindMinion(owner, target.Uid).IsSpirit ? 5 : 3);
                    break;
                case "KNZ-027":
                    var lost = Pick(player.GraveyardList
                        .Where(grave => !grave.Token && _s.Card(grave.CardId)?.CreatureType == CreatureType.Spirit)
                        .ToList());
                    if (lost != null)
                        CreateHandCard(owner, lost.CardId, "graveyard", -1);
                    break;
                case "KNZ-034":
                    SummonTokens(owner, "TKN-001", 2, charge: true);
                    break;
                case "KNZ-035":
                    foreach (var human in player.BoardList.Where(other => other.IsHuman && other != played).ToList())
                        Buff(human, 4, 4);
                    break;
                case "KNZ-041":
                    foreach (var retainer in player.BoardList.Where(other => other.IsDruzhina && other != played))
                    {
                        retainer.Taunt = true;
                        Buff(retainer, 2, 2);
                    }
                    break;
                case "KNZ-042":
                    GainArmor(owner, 10);
                    break;
                case "KNZ-043":
                    foreach (var (_, opponent) in Side(enemy))
                        AddTimed(opponent, TimedKind.ZeroAttack, 0, enemy);
                    break;
                case "KNZ-044":
                    Together(() =>
                    {
                        foreach (var (_, opponent) in Side(enemy))
                            DamageMinion(enemy, opponent.Uid, 4, true);
                        DamageHero(enemy, 4);
                    });
                    RemoveDead();
                    break;
                case "CHR-043":
                    if (HasSwarm(owner, played))
                        foreach (var ally in player.BoardList.Where(other => other.IsKasna && other != played))
                            Buff(ally, 1, 1);
                    break;
                case "CHR-004":
                    if (player.LastDamageTurn == _s.Turns)
                        Buff(played, 1, 1);
                    break;
                case "CHR-007":
                    // The reference fails here without a target; see openspec/rules-divergences.md.
                    if (!IsDay && target != null)
                        DamageMinion(enemy, target.Uid, 5);
                    break;
                case "CHR-020":
                    SummonTokens(owner, "TKN-002", 7);
                    foreach (var spirit in player.BoardList.Where(other => other != played && other.IsSpirit).ToList())
                        Buff(spirit, 1, 1);
                    break;
                case "CHR-012":
                    if (player.LastDamageTurn == _s.Turns)
                        played.Taunt = true;
                    break;
                case "CHR-024":
                    AddTimed(FindMinion(enemy, target.Uid), TimedKind.Attack, -2, enemy);
                    break;
                case "CHR-032":
                    DamageHero(owner, 2);
                    Draw(owner);
                    if (!IsDay)
                        Draw(owner);
                    break;
                case "CHR-033":
                    DamageHero(owner, 3);
                    Draw(owner);
                    Draw(owner);
                    break;
                case "CHR-034":
                    AreaDamage(Side(enemy), 1);
                    break;
                case "CHR-036":
                    var hit = FindMinion(enemy, target.Uid);
                    var alive = hit != null && hit.Health > 0;
                    DamageMinion(enemy, target.Uid, 4);
                    if (alive && FindMinion(enemy, target.Uid) == null)
                        Draw(owner);
                    break;
                case "NEU-009":
                    if (CountPeasants(owner) >= 3)
                        Draw(owner);
                    break;
                case "NEU-024":
                    P(enemy).EnemySpellTax = 1;
                    break;
                case "NEU-025":
                    if (player.BoardList.Count == 1)
                        Buff(played, 3, 3);
                    break;
                case "NEU-026":
                    SummonTokens(owner, "TKN-006", 1);
                    break;
                case "NEU-029":
                    for (var coin = 0; coin < 3; coin++)
                        CreateHandCard(owner, CoinId, "created");
                    break;
                case "NEU-034":
                    player.NextSpellDiscount = 1;
                    break;
                case "NEU-035":
                    if (!IsDay)
                        Draw(owner);
                    break;
                case "NEU-036":
                    Draw(owner);
                    if (IsDay)
                        HealHero(owner, 2);
                    break;
                case "NEU-038":
                    foreach (var minion in player.BoardList.ToList())
                        HealMinion(owner, minion.Uid, 2);
                    if (IsDay)
                        foreach (var minion in player.BoardList)
                            AddTimed(minion, TimedKind.Attack, 1, owner);
                    break;
                case "NEU-043":
                    Together(() =>
                    {
                        foreach (var (side, minion) in AllMinions(other => other != played))
                            DamageMinion(side, minion.Uid, minion.IsHuman ? 10 : 5, true);
                    });
                    RemoveDead();
                    break;
                case "NEU-044":
                    var targets = AllMinions(other => other.Uid != played.Uid);
                    Together(() =>
                    {
                        foreach (var (side, minion) in targets)
                            DamageMinion(side, minion.Uid, 3, true);
                    });
                    var dead = targets.Count(entry => entry.Minion.Health <= 0);
                    RemoveDead();
                    if (dead > 0)
                        HealHero(owner, dead);
                    break;
                case "NCR-001":
                    AdjustCorpses(owner, 1, "Боевой клич NCR-001");
                    break;
                case "NCR-004":
                    if (player.Corpses >= 3)
                        Draw(owner);
                    break;
                case "NCR-010":
                    HealHero(owner, DamageMinion(enemy, target.Uid, 2));
                    break;
            }
        }

        private void OnWeaponPlayed(int owner, Weapon weapon, Target target)
        {
            switch (weapon.CardId)
            {
                case "CHR-006":
                    DamageHero(owner, 2);
                    DrawRandomWhere(owner, IsSpiritCard);
                    break;
                case "KNZ-006":
                    foreach (var minion in P(owner).BoardList.Where(other => other.IsDruzhina))
                        Buff(minion, 2, 0);
                    break;
                case "CHR-015":
                    if (target == null)
                        break;
                    var spirit = FindMinion(owner, target.Uid).IsSpirit;
                    Destroy(owner, target.Uid);
                    if (spirit)
                        weapon.Durability += 2;
                    break;
            }
        }

        private void OnWeaponAttack(int owner, bool killedMinion, bool wasMinion)
        {
            var player = P(owner);
            switch (player.Weapon?.CardId)
            {
                case "KNZ-018":
                    var wounded = killedMinion ? MostWounded(owner) : null;
                    if (wounded != null)
                        HealMinion(owner, wounded.Uid, 2);
                    break;
                case "KNZ-021":
                    if (wasMinion)
                        SummonTokens(owner, "TKN-001", 1);
                    break;
                case "KNZ-029":
                    Buff(RandomMinion(owner, minion => minion.IsHuman), 1, 1);
                    break;
                case "KNZ-033":
                    foreach (var minion in player.BoardList.Where(other => other.IsHuman))
                        AddTimed(minion, TimedKind.Attack, 1, owner);
                    break;
                case "NEU-011":
                    Buff(RandomMinion(owner, minion => minion.IsPeasant), 1, 0);
                    break;
                case "NEU-012":
                    foreach (var minion in player.BoardList.Where(other => other.IsPeasant && EffectiveAttack(other) == 1).ToList())
                        AddTimed(minion, TimedKind.Attack, 1, owner);
                    break;
                case "CHR-019":
                    SummonTokens(owner, "TKN-003", 1);
                    break;
                case "NCR-029":
                    if (killedMinion)
                        AdjustCorpses(owner, 1, "Оружие NCR-029");
                    break;
            }
        }

        private void OnCardPlayed(int owner, CardDefinition card)
        {
            var weapon = P(owner).Weapon;
            if (!IsSpiritCard(card) || weapon?.CardId != "CHR-011" || weapon.LastTriggerTurn == _s.Turns)
                return;
            var weakest = P(Other(owner)).BoardList.OrderBy(minion => minion.Health).FirstOrDefault();
            if (weakest == null)
                return;
            weapon.LastTriggerTurn = _s.Turns;
            DamageMinion(Other(owner), weakest.Uid, 1);
        }

        private void OnEndTurn(int owner)
        {
            var player = P(owner);
            var enemy = Other(owner);
            var expiring = player.BoardList.Where(minion => minion.HeroPowerToken == HeroPowerToken.Undead && minion.ExpiresEndTurn == owner).ToList();
            foreach (var minion in expiring)
                minion.Health = 0;
            if (expiring.Count > 0)
                RemoveDead();
            foreach (var source in player.BoardList.ToList())
            {
                if (FindMinion(owner, source.Uid) == null || source.Silenced)
                    continue;
                switch (source.CardId)
                {
                    case "ARC-017":
                        var position = player.BoardList.IndexOf(source);
                        if (player.BoardList.Count < MaxBoard)
                            Summon(owner, _tokens["TKN-017"], position: position);
                        if (player.BoardList.Count < MaxBoard)
                            Summon(owner, _tokens["TKN-017"], position: position + 2);
                        break;
                    case "CHR-045":
                        SummonTokens(owner, "TKN-009", MaxBoard - player.BoardList.Count);
                        break;
                    case "KNZ-023":
                        HealAll(owner, minion => minion.IsHuman || minion.IsSpirit, 1);
                        break;
                    case "NEU-006":
                        HealAll(owner, minion => minion.Uid != source.Uid && minion.IsPeasant, 1);
                        break;
                    case "NEU-031":
                        HealHero(owner, 4);
                        HealAll(owner, minion => true, 4);
                        break;
                    case "NEU-037":
                        var wounded = MostWounded(owner);
                        if (wounded != null)
                            HealMinion(owner, wounded.Uid, 1);
                        break;
                    case "NEU-040":
                        var lowest = player.BoardList.Min(EffectiveAttack);
                        var minima = player.BoardList.Where(minion => EffectiveAttack(minion) == lowest).ToList();
                        var chosen = minima.Count == 1 ? minima[0] : Pick(minima);
                        Buff(chosen, 1, 1);
                        Log("ЖЫЦЕНЬ усиливает " + chosen.Name + " на +1/+1.", "buff", owner, chosen.CardId);
                        break;
                    case "NEU-041":
                        var victim = RandomMinion(enemy, minion => true);
                        if (victim != null)
                            DamageMinion(enemy, victim.Uid, 1);
                        if (IsDay)
                            HealHero(owner, 1);
                        break;
                    case "CHR-035":
                        AreaDamage(Side(enemy), 1);
                        DamageHero(enemy, 1);
                        break;
                }
            }
        }

        private void FreezeHero(int owner)
        {
            P(owner).FrozenThroughTurn = _s.Turns + (_s.Turn == owner ? 2 : 1);
        }

        private void FreezeDragonTargets(int owner)
        {
            var player = P(owner);
            FreezeHero(owner);
            foreach (var creature in player.BoardList)
                AddTimed(creature, TimedKind.Frozen, 0, owner);
        }

        private void HealAll(int owner, Func<Minion, bool> filter, int amount)
        {
            foreach (var minion in P(owner).BoardList.Where(filter).ToList())
                HealMinion(owner, minion.Uid, amount);
        }

        private void OnStartTurn(int owner)
        {
            var player = P(owner);
            if (player.Weapon?.CardId == "NCR-030")
            {
                DrawRandomWhere(owner, IsRitualCard);
                SpendDurability(player);
            }
            foreach (var minion in player.BoardList.Where(other => other.Infected).ToList())
                if (FindMinion(owner, minion.Uid) != null && _s.Phase == BattlePhase.Battle)
                    DamageMinion(owner, minion.Uid, 1, visual: DamageVisual.Infection);
            foreach (var task in _s.ScheduledList.ToList())
            {
                if (task.Owner != owner)
                    continue;
                task.RemainingStarts--;
                if (task.RemainingStarts > 0)
                    continue;
                var minion = task.TargetUid == null ? null : FindMinion(owner, task.TargetUid);
                if (task.Kind == ScheduledKind.SecondTurn)
                    foreach (var unit in player.BoardList)
                        Buff(unit, 2, 2);
                else if (minion != null)
                {
                    Buff(minion, 0, -task.Amount);
                    minion.TimedList.RemoveAll(effect => effect.Source == "NCR-023");
                    RemoveDead();
                }
                task.Done = true;
            }
            _s.ScheduledList = _s.ScheduledList.Where(task => !task.Done).ToList();
        }
    }
}
