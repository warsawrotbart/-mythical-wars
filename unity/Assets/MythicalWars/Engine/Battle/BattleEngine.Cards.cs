using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Cards;

namespace MythicalWars.Engine.Battle
{
    public sealed partial class BattleEngine
    {
        private const string FireSpirit = "ZAV-005";
        private const string DeckPrefix = "deck:";
        private const string GravePrefix = "grave:";
        private const string ZavPrefix = "zav:";
        private const string TargetPrefix = "target:";

        private static readonly string[] ZavIds = { "ZAV-001", "ZAV-002", "ZAV-003", "ZAV-004", FireSpirit };

        private static readonly string[] FatherLessons = { "TKN-025", "TKN-026", "TKN-027", "TKN-028", "TKN-029", "TKN-030", "TKN-031" };

        private static readonly HashSet<string> SupportedSpells = new HashSet<string>(FatherLessons)
        {
            "ROG-011", "ROG-012", "ROG-013", "ROG-014", "ROG-015", "ROG-017",
            "KNZ-046", "KNZ-047", "KNZ-048", "KNZ-049", "KNZ-050", "KNZ-051", "KNZ-052", "KNZ-053",
            "KNZ-054", "KNZ-055", "KNZ-056", "KNZ-057", "KNZ-058", "KNZ-059", "KNZ-060", "KNZ-061",
            "KNZ-001", "KNZ-004", "KNZ-011", "KNZ-014", "KNZ-026", "KNZ-031", "KNZ-036", "KNZ-037", "KNZ-038",
            "CHR-001", "CHR-003", "CHR-005", "CHR-008", "CHR-010", "CHR-018", "CHR-025", "CHR-037",
            "NEU-013", "NEU-015", "NEU-016", "NEU-018", "NEU-020", "NEU-021", "NEU-023",
            "NCR-017", "NCR-018", "NCR-019", "NCR-020", "NCR-021", "NCR-022", "NCR-023", "NCR-024", "NCR-025", "NCR-026", "NCR-027", "NCR-028",
            "KNZ-008", "KNZ-009", "KNZ-015", "KNZ-016", "KNZ-020", "CHR-014", "CHR-021", "NEU-014", "NEU-017", "CHR-038", "CHR-044",
            "TKN-007", "HLS-005", "HLS-010", "HLS-011", "HLS-012",
            "ARC-001", "ARC-002", "ARC-003", "ARC-004", "ARC-005", "ARC-006", "ARC-007", "ARC-008", "ARC-009", "ARC-014", "ARC-015", "ARC-018", "ARC-020", "ARC-021", "ARC-022"
        };

        private static readonly HashSet<string> SupportedCreatures = new HashSet<string>
        {
            "ROG-002", "ROG-003", "ROG-004", "ROG-005", "ROG-006", "ROG-007", "ROG-008", "ROG-010",
            "KNZ-005", "KNZ-013", "KNZ-017", "KNZ-019", "KNZ-023", "KNZ-024", "KNZ-027", "KNZ-028", "KNZ-034", "KNZ-035",
            "CHR-002", "CHR-004", "CHR-007", "CHR-009", "CHR-017", "CHR-026", "CHR-027", "CHR-028", "CHR-012", "CHR-013", "CHR-016", "CHR-020", "CHR-023", "CHR-024", "CHR-030", "CHR-032", "CHR-033",
            "CHR-034", "CHR-035", "CHR-036",
            "NEU-003", "NEU-004", "NEU-005", "NEU-006", "NEU-007", "NEU-008", "NEU-009", "NEU-010", "NEU-019",
            "NEU-001", "NEU-022", "NEU-024", "NEU-025", "NEU-026", "NEU-027", "NEU-029",
            "NEU-045", "NEU-046", "NEU-047", "NEU-048", "NEU-049",
            "ZAV-001", "ZAV-002", "ZAV-003", "ZAV-004", "ZAV-005", "NEU-031", "NEU-034", "NEU-035", "NEU-036", "NEU-037", "NEU-038", "NEU-039", "NEU-040",
            "NEU-041", "NEU-042", "NEU-043", "NEU-044",
            "NCR-001", "NCR-002", "NCR-003", "NCR-004", "NCR-007", "NCR-008", "NCR-009", "NCR-010", "NCR-011", "NCR-013", "NCR-014",
            "KNZ-010", "KNZ-022", "KNZ-007", "CHR-031", "HLS-004", "HLS-006", "HLS-007", "HLS-008", "HLS-009",
            "CHR-022", "CHR-029", "CHR-039", "CHR-040", "CHR-041", "CHR-042", "CHR-043", "CHR-045",
            "KNZ-040", "KNZ-041", "KNZ-042", "KNZ-043", "KNZ-044", "TKN-022", "NCR-015", "NEU-033", "NEU-028", "NEU-030", "NEU-032", "ARC-010", "ARC-012", "ARC-013", "ARC-016", "ARC-017"
        };

        private static readonly HashSet<string> SupportedWeapons = new HashSet<string>
        {
            "ROG-020", "TKN-024",
            "KNZ-045", "TKN-021", "KNZ-006", "KNZ-018", "KNZ-021", "KNZ-029", "KNZ-032", "KNZ-033",
            "NEU-011", "NEU-012", "CHR-006", "CHR-011", "CHR-015", "CHR-019", "NCR-029", "NCR-030", "ARC-019"
        };

        private static readonly HashSet<string> PureAbilities = new HashSet<string>
        {
            "", "Правакацыя.", "Правакацыя", "Рывок.", "Рывок", "Маскіроўка.", "Маскіроўка", "Націск.", "Націск"
        };

        // Partly supported cards that can still be played.
        private const string PartialSpell = "KNZ-037";
        private const string PartialCreature = "NEU-028";

        // Cards whose effect needs a decision of the player. A draw "з калоды" is automatic.
        private static readonly HashSet<string> ChoiceSpells = new HashSet<string>
        {
            "CHR-014", "CHR-021", "NEU-017", "NCR-021", "TKN-007"
        };

        private static readonly Dictionary<string, TargetMode> Targets = new Dictionary<string, TargetMode>
        {
            { "ROG-004", TargetMode.AnyMinion }, { "ROG-006", TargetMode.EnemyMinion }, { "ROG-013", TargetMode.EnemyMinion },
            { "KNZ-001", TargetMode.OwnHuman }, { "KNZ-004", TargetMode.AnyHuman }, { "KNZ-011", TargetMode.OwnMinion },
            { "ARC-001", TargetMode.EnemyMinion }, { "ARC-002", TargetMode.EnemyMinion }, { "ARC-003", TargetMode.Any },
            { "KNZ-014", TargetMode.EnemyMinion }, { "KNZ-038", TargetMode.EnemyMinion },
            { "CHR-001", TargetMode.AnyMinion }, { "CHR-008", TargetMode.OwnMinion }, { "CHR-025", TargetMode.OwnMinion },
            { "NEU-013", TargetMode.OwnPeasant }, { "NEU-015", TargetMode.EnemyMinion }, { "NEU-023", TargetMode.Any },
            { "NCR-018", TargetMode.OwnMinion }, { "NCR-019", TargetMode.EnemyMinion }, { "NCR-020", TargetMode.AnyMinion },
            { "NCR-023", TargetMode.OwnMinion }, { "NCR-024", TargetMode.EnemyMinion },
            { "KNZ-017", TargetMode.OwnMinion }, { "CHR-024", TargetMode.EnemyMinion }, { "CHR-036", TargetMode.EnemyMinion },
            { "NCR-010", TargetMode.EnemyMinion },
            { "KNZ-037", TargetMode.OwnMinion }, { "ZAV-005", TargetMode.EnemyMinion },
            { "CHR-031", TargetMode.EnemyMinion }, { "CHR-028", TargetMode.EnemyMinion }, { "CHR-017", TargetMode.AnyMinion },
            { "NEU-048", TargetMode.Any },
            { "KNZ-048", TargetMode.AnyMinion }, { "KNZ-055", TargetMode.Any },
            { "KNZ-056", TargetMode.AnyMinion }, { "KNZ-058", TargetMode.EnemyMinion }
        };

        private static bool NeedsSpellChoice(string cardId)
        {
            return cardId == "HLS-010" || ChoiceSpells.Contains(cardId);
        }

        public static AbilitySupport Support(CardDefinition card)
        {
            if (card.Type == CardType.Spell)
                return SupportedSpells.Contains(card.CardId) ? AbilitySupport.Complete
                    : card.CardId == PartialSpell ? AbilitySupport.Partial
                    : AbilitySupport.Unavailable;
            if (PureAbilities.Contains(card.Ability.Trim()))
                return AbilitySupport.Complete;
            var supported = card.Type == CardType.Creature ? SupportedCreatures : SupportedWeapons;
            return supported.Contains(card.CardId) ? AbilitySupport.Complete : AbilitySupport.Partial;
        }

        // Targets.
        private TargetMode ModeOf(int owner, string cardId)
        {
            if (cardId == "NEU-008")
                return P(owner).Weapon == null ? TargetMode.None : TargetMode.OwnPeasant;
            if (cardId == "CHR-007" && !IsDayForCreatures(owner))
                return TargetMode.EnemyMinion;
            return Targets.TryGetValue(cardId, out var mode) ? mode : TargetMode.None;
        }

        public bool IsCardTarget(int owner, string cardId, Target target)
        {
            var mode = ModeOf(owner, cardId);
            if (mode == TargetMode.None)
                return true;
            if (target == null || !target.HasOwner)
                return false;
            if (cardId == "KNZ-055" && target.Owner == owner)
                return false;
            if (target.IsHero)
                return mode == TargetMode.Any;
            var minion = FindMinion(target.Owner, target.Uid);
            if (minion == null || IsStealthed(minion) && target.Owner != owner)
                return false;
            if (cardId == "KNZ-058" && minion.Health >= minion.MaxHealth)
                return false;
            switch (mode)
            {
                case TargetMode.Any:
                case TargetMode.AnyMinion:
                    return true;
                case TargetMode.AnyHuman:
                    return minion.IsHuman;
                case TargetMode.OwnHuman:
                    return target.Owner == owner && minion.IsHuman;
                case TargetMode.OwnMinion:
                    return target.Owner == owner;
                case TargetMode.OwnPeasant:
                    return target.Owner == owner && minion.IsPeasant;
                case TargetMode.EnemyMinion:
                    return target.Owner != owner;
                case TargetMode.EnemyAttackAtMostThree:
                    return target.Owner != owner && EffectiveAttack(minion) <= 3;
                case TargetMode.EnemyWeak:
                    return target.Owner != owner && EffectiveAttack(minion) <= 5;
                default:
                    return false;
            }
        }

        private Target RandomSpellTarget(int owner, string cardId)
        {
            var mode = ModeOf(owner, cardId);
            var targets = AllMinions().Where(entry => entry.Owner == owner || !IsStealthed(entry.Minion))
                .Where(entry => mode switch
                {
                    TargetMode.AnyHuman or TargetMode.OwnHuman => entry.Minion.IsHuman,
                    TargetMode.OwnPeasant => entry.Minion.IsPeasant,
                    TargetMode.EnemyAttackAtMostThree => EffectiveAttack(entry.Minion) <= 3,
                    TargetMode.EnemyWeak => EffectiveAttack(entry.Minion) <= 5,
                    _ => true
                }).Select(entry => Target.Minion(entry.Owner, entry.Minion.Uid)).ToList();
            if (mode == TargetMode.Any)
            {
                targets.Add(Target.Hero(0));
                targets.Add(Target.Hero(1));
            }
            if (cardId is "KNZ-055" or "KNZ-058")
                targets.RemoveAll(target => !IsCardTarget(owner, cardId, target));
            return targets.Count == 0 ? null : Pick(targets);
        }

        private bool HasTargets(int owner, string cardId)
        {
            var mode = ModeOf(owner, cardId);
            return mode == TargetMode.None || mode == TargetMode.Any ||
                AllMinions().Any(entry => IsCardTarget(owner, cardId, Target.Minion(entry.Owner, entry.Minion.Uid)));
        }

        // Choices from the deck, the graveyard and the board.
        private ChoiceSpec Choice(int owner, CardDefinition card)
        {
            if (card.CardId == "NEU-001")
                return ExcavationChoice(owner, card);
            if (card.CardId == "HLS-010")
            {
                var options = DeckOptions(owner, _ => true).Take(3).ToList();
                var order = new ChoiceStep("fernOrder", "Выберите по порядку: в руку, наверх колоды, следом",
                    options, options.Count, options.Count, false);
                return new ChoiceSpec(card.CardId, card.Name, new[] { order }, null);
            }
            if (!NeedsSpellChoice(card.CardId))
                return null;
            var free = MaxBoard - P(owner).BoardList.Count;
            ChoiceStep step;
            switch (card.CardId)
            {
                case "CHR-014":
                    step = Step("spirits", "До двух Духов стоимостью не более 2 маны для призыва",
                        DeckOptions(owner, other => IsSpiritCard(other) && other.CostType == CostType.Mana && (other.CostValue ?? 0) <= 2),
                        Math.Min(2, free));
                    break;
                case "CHR-021":
                    step = Step("spirits", "До трёх разных погибших Духов", GraveOptions(owner, IsSpiritCard, resurrection: true), Math.Min(3, free),
                        distinct: true, upTo: true);
                    break;
                case "NEU-017":
                    step = Step("peasants", "Два разных погибших Селянина", GraveOptions(owner, IsPeasantCard, resurrection: true), Math.Min(2, free), distinct: true);
                    break;
                case "NCR-021":
                    step = Step("grave", "Собственное нетокенное существо стоимостью до 4 маны",
                        GraveOptions(owner, other => other.Type == CardType.Creature && other.CostType == CostType.Mana && (other.CostValue ?? 0) <= 4), 1);
                    break;
                default:
                    step = Step("grave", "Кашчэй Бессмяротны на своём кладбище", GraveOptions(owner, other => other.CardId == "NCR-015"), 1);
                    break;
            }
            var blocked = step.Min == 0 || step.Options.Count < step.Min || card.CardId == "NEU-017" && step.Max < 2;
            return new ChoiceSpec(card.CardId, card.Name, new[] { step },
                blocked ? "Нет подходящих карт или свободных мест для указанного выбора." : null);
        }

        // Offers stay the same until the end of the turn, so a cancelled choice can be reopened.
        private ChoiceSpec ExcavationChoice(int owner, CardDefinition card)
        {
            var day = IsDay;
            var key = owner + ":" + _s.Turns + ":" + card.CardId;
            if (!_s.DiscoveryOffers.TryGetValue(key, out var ids))
            {
                var all = ZavIds.Where(id => _s.Card(id) != null).ToList();
                Shuffle(all);
                ids = all.Take(3).ToList();
                _s.DiscoveryOffers.Add(key, ids);
            }
            var steps = new List<ChoiceStep>
            {
                new ChoiceStep("zav", day ? "Выберите одну Карту Завальні" : "Ночь: разыграть все три Карты Завальні",
                    ids.Select(id => new ChoiceOption(ZavPrefix + id, id, CardName(id), 0, "Асобая карта · бясплатны прызоў")).ToList(),
                    day ? 1 : 3, day ? 1 : 3, true)
            };
            var enemyBoard = P(Other(owner)).BoardList;
            if (ids.Contains(FireSpirit) && enemyBoard.Count > 0)
                steps.Add(new ChoiceStep("fireTarget", "ВОГНЕННЫ ДУХ · выберите вражеское существо (если выбрана эта карта)",
                    enemyBoard.Where(minion => !IsStealthed(minion))
                        .Select(minion => new ChoiceOption(TargetPrefix + minion.Uid, minion.CardId, minion.Name, 0,
                            minion.Attack + "/" + minion.Health + " · поле противника"))
                        .ToList(),
                    0, 1, false));
            var reason = ids.Count != 3 ? "Не найдены все пять Карт Завальні." : null;
            return new ChoiceSpec(card.CardId, card.Name, steps, reason);
        }

        private static ChoiceStep Step(string key, string title, List<ChoiceOption> options, int requested, bool distinct = false, bool upTo = false)
        {
            var unique = distinct ? options.Select(option => option.CardId).Distinct().Count() : options.Count;
            var max = Math.Min(requested, unique);
            return new ChoiceStep(key, title, options, upTo ? Math.Min(1, max) : max, max, distinct);
        }

        private List<ChoiceOption> DeckOptions(int owner, Func<CardDefinition, bool> filter)
        {
            return P(owner).DeckList
                .Select((id, index) => (Card: _s.Card(id), Index: index))
                .Where(entry => entry.Card != null && filter(entry.Card))
                .Select(entry => new ChoiceOption(DeckPrefix + entry.Index, entry.Card.CardId, entry.Card.Name, entry.Card.CostValue ?? 0, "Из колоды"))
                .ToList();
        }

        private List<ChoiceOption> GraveOptions(int owner, Func<CardDefinition, bool> filter, bool resurrection = false)
        {
            return P(owner).GraveyardList
                .Select(grave => (Grave: grave, Card: _s.Card(grave.CardId)))
                .Where(entry => !entry.Grave.Token && entry.Card != null && filter(entry.Card) &&
                    (!resurrection || IsEligibleForResurrection(entry.Grave)))
                .Select(entry => new ChoiceOption(GravePrefix + entry.Grave.Uid, entry.Card.CardId, entry.Card.Name, entry.Card.CostValue ?? 0,
                    "Погибшее существо"))
                .ToList();
        }

        private static IReadOnlyList<string> Chosen(IReadOnlyDictionary<string, IReadOnlyList<string>> choices, string key)
        {
            return choices != null && choices.TryGetValue(key, out var ids) && ids != null ? ids : Array.Empty<string>();
        }

        private ActionResult CheckChoices(int owner, CardDefinition card, IReadOnlyDictionary<string, IReadOnlyList<string>> choices)
        {
            var spec = Choice(owner, card);
            if (spec == null)
                return ActionResult.Success;
            if (spec.Blocked)
                return ActionResult.Fail(spec.BlockedReason);
            if (choices == null)
                return ActionResult.Fail("Выберите карты для эффекта.", choice: spec);
            var used = new HashSet<string>();
            foreach (var step in spec.Steps)
            {
                if (!choices.TryGetValue(step.Key, out var ids) || ids == null || ids.Count < step.Min || ids.Count > step.Max)
                    return ActionResult.Fail("«" + step.Title + "»: выберите от " + step.Min + " до " + step.Max + ".", choice: spec);
                var names = new HashSet<string>();
                foreach (var id in ids)
                {
                    if (id == null || !used.Add(id))
                        return ActionResult.Fail("Один и тот же экземпляр выбран повторно.", choice: spec);
                    var option = step.Options.FirstOrDefault(item => item.Id == id);
                    if (option == null)
                        return ActionResult.Fail("Карта больше недоступна. Обновите выбор.", choice: spec);
                    if (!names.Add(option.CardId) && step.DistinctCardIds)
                        return ActionResult.Fail("Нужны разные карты, а не копии одной.", choice: spec);
                }
            }
            if (spec.Steps.Any(step => step.Key == "fireTarget"))
            {
                var fire = Chosen(choices, "zav").Contains(ZavPrefix + FireSpirit);
                var hasTarget = Chosen(choices, "fireTarget").Count > 0;
                if (fire && !hasTarget)
                    return ActionResult.Fail("Для «ВОГНЕННЫ ДУХ» выберите вражеское существо.", choice: spec);
                if (!fire && hasTarget)
                    return ActionResult.Fail("Цель огня нужна только для «ВОГНЕННЫ ДУХ».", choice: spec);
            }
            return ActionResult.Success;
        }

        private void ResolveChoices(int owner, CardDefinition card, IReadOnlyDictionary<string, IReadOnlyList<string>> choices)
        {
            var spec = Choice(owner, card);
            if (card.CardId == "NEU-001")
            {
                ResolveExcavation(owner, card, spec, choices);
                return;
            }
            var player = P(owner);
            if (card.CardId == "HLS-010")
            {
                var ordered = Chosen(choices, "fernOrder")
                    .Select(id => spec.Steps[0].Options.First(option => option.Id == id).CardId).ToList();
                player.DeckList.RemoveRange(0, ordered.Count);
                player.DeckList.InsertRange(0, ordered);
                if (ordered.Count > 0)
                    Draw(owner);
                return;
            }
            var entries = spec.Steps
                .SelectMany(step => Chosen(choices, step.Key).Select(id => step.Options.First(option => option.Id == id)))
                .ToList();
            foreach (var index in entries
                .Where(entry => entry.Id.StartsWith(DeckPrefix, StringComparison.Ordinal))
                .Select(entry => int.Parse(entry.Id.Substring(DeckPrefix.Length)))
                .OrderByDescending(index => index))
                player.DeckList.RemoveAt(index);
            foreach (var entry in entries)
                switch (card.CardId)
                {
                    case "CHR-014":
                        var spirit = Summon(owner, _s.Card(entry.CardId));
                        if (!IsDay)
                            Buff(spirit, 1, 1);
                        break;
                    case "NCR-021":
                        TakeFromGrave(owner, entry.Id.Substring(GravePrefix.Length), "Карта NCR-021");
                        if (player.HandList.Count >= MaxHand)
                            Discard(owner, entry.CardId, "overflow", "graveyard");
                        else
                            CreateHandCard(owner, entry.CardId, "graveyard");
                        break;
                    case "TKN-007":
                        var revived = Summon(owner, _s.Card(entry.CardId));
                        if (revived != null)
                        {
                            TakeFromGrave(owner, entry.Id.Substring(GravePrefix.Length), "Карта TKN-007");
                        }
                        break;
                    case "CHR-021":
                        var returned = Summon(owner, _s.Card(entry.CardId), resurrected: true);
                        if (returned != null)
                        {
                            TakeFromGrave(owner, entry.Id.Substring(GravePrefix.Length), card.CardId);
                            AddTimed(returned, TimedKind.Night, 0, owner, 2);
                        }
                        break;
                    case "NEU-017":
                        var ghost = Summon(owner, _s.Card(entry.CardId), resurrected: true);
                        if (ghost != null)
                        {
                            TakeFromGrave(owner, entry.Id.Substring(GravePrefix.Length), card.CardId);
                            ghost.CreatureType = CreatureType.Spirit;
                            ghost.Affinity = TimeAffinity.Night;
                        }
                        break;
                }
            Log(card.Name + ": выбранные карты обработаны (" + entries.Count + ").");
        }

        private void ResolveExcavation(int owner, CardDefinition card, ChoiceSpec spec, IReadOnlyDictionary<string, IReadOnlyList<string>> choices)
        {
            var day = IsDay;
            var offer = spec.Steps[0].Options.Select(option => option.CardId).ToList();
            var selected = day ? Chosen(choices, "zav").Select(id => id.Substring(ZavPrefix.Length)).ToList() : offer;
            var fire = Chosen(choices, "fireTarget").FirstOrDefault()?.Substring(TargetPrefix.Length);
            var returned = offer.Where(id => !selected.Contains(id)).ToList();
            foreach (var id in selected)
            {
                var summoned = Summon(owner, _s.Card(id));
                if (summoned != null)
                    OnMinionPlayed(owner, summoned, id == FireSpirit && fire != null ? Target.Minion(Other(owner), fire) : null);
                else
                    returned.Add(id);
            }
            if (returned.Count > 0)
            {
                P(owner).DeckList.AddRange(returned);
                Shuffle(P(owner).DeckList);
            }
            Log(card.Name + ": Раскопкі — " + (offer.Count - returned.Count) + " призвано" +
                (returned.Count > 0 ? ", остальные замешаны в колоду." : "."));
        }

        // Playing cards.
        public CardStatus Status(int owner, string uid)
        {
            var card = P(owner).HandList.FirstOrDefault(hand => hand.Uid == uid);
            var status = new CardStatus();
            status.Reason = _s.Phase != BattlePhase.Battle || _s.Turn != owner ? "Сейчас не ваш ход."
                : card == null ? "Карта отсутствует в руке."
                : card.IsCoin ? null
                : CardProblem(owner, card, status);
            status.Ok = status.Reason == null;
            return status;
        }

        private string CardProblem(int owner, HandCard hand, CardStatus status)
        {
            var player = P(owner);
            var card = _s.Card(hand.CardId);
            status.Cost = CurrentCost(owner, hand);
            status.Support = Support(card);
            if (hand.BlockedThroughTurn >= _s.Turns)
                return "Эту карту можно разыграть с вашего следующего хода.";
            if (card.CostType == CostType.Mana && status.Cost > player.Mana)
                return "Недостаточно маны.";
            if (card.CostType == CostType.Corpses && status.Cost > player.Corpses)
                return "Недостаточно трупов.";
            if (card.Type == CardType.Creature)
            {
                if (player.BoardList.Count >= MaxBoard)
                    return "На поле уже семь существ.";
                if (card.Attack == null || card.Health == null)
                    return "Нет атаки или здоровья.";
            }
            else if (card.Type == CardType.Weapon)
            {
                if (card.Attack == null || card.Durability == null)
                    return "Нет атаки или прочности.";
            }
            else
            {
                var problem = SpellProblem(owner, card, status);
                if (problem != null)
                    return problem;
            }
            status.TargetMode = ModeOf(owner, card.CardId);
            if (status.TargetMode != TargetMode.None && !HasTargets(owner, card.CardId))
            {
                if (card.Type != CardType.Creature)
                    return "Нет подходящей цели для карты.";
                status.TargetMode = TargetMode.None;
            }
            status.Choice = Choice(owner, card);
            return status.Choice?.BlockedReason;
        }

        private string SpellProblem(int owner, CardDefinition card, CardStatus status)
        {
            var player = P(owner);
            if (status.Support == AbilitySupport.Unavailable)
                return "Эффект заклинания ещё не реализован или текст изменён относительно библиотеки.";
            if (card.CardId == "KNZ-046" && player.Weapon == null)
                return "Нужно экипировать оружие.";
            if ((card.CardId is "KNZ-052" or "KNZ-053" or "KNZ-054" or "KNZ-057" or "TKN-028") &&
                (player.Weapon == null || player.Weapon.CardId == "TKN-021"))
                return "Нужно экипировать исправное оружие.";
            if (card.CardId == "KNZ-059" && player.BoardList.Count >= MaxBoard)
                return "На поле уже семь существ.";
            if (card.Form == SpellForm.Trap && (player.Traps.Count >= 3 || player.Traps.Contains(card.CardId)))
                return "Для этой ловушки нет свободного места или она уже выставлена.";
            if (card.AdditionalCorpseCost > player.Corpses)
                return "Нужно трупов: " + card.AdditionalCorpseCost + ".";
            if (card.CardId == "TKN-007" && player.BoardList.Count >= MaxBoard)
                return "Нет места для оживления.";
            if ((card.CardId is "NCR-026" or "NCR-027" or "NCR-028") &&
                _s.RitualList.Count(ritual => ritual.Owner == owner) + _s.ScheduledList.Count(task => task.Owner == owner && task.IsRitual) >= 3)
                return "Уже ожидают три Ритуала.";
            return null;
        }

        public ActionResult PlayCard(int owner, string uid, Target target = null,
            IReadOnlyDictionary<string, IReadOnlyList<string>> choices = null, int? position = null)
        {
            return Resolve(() => PlayCardResolved(owner, uid, target, choices, position));
        }

        private ActionResult PlayCardResolved(int owner, string uid, Target target, IReadOnlyDictionary<string, IReadOnlyList<string>> choices, int? position)
        {
            var player = P(owner);
            // Nothing is paid or changed until the place, the target and the choices are confirmed.
            if (position < 0 || position > player.BoardList.Count)
                return ActionResult.Fail("Место размещения недоступно.");
            var status = Status(owner, uid);
            if (!status.Ok)
                return ActionResult.Fail(status.Reason);
            var hand = player.HandList.First(entry => entry.Uid == uid);
            if (hand.IsCoin)
            {
                player.HandList.Remove(hand);
                player.Mana++;
                Record(BattleStepKind.CardPlayed, owner, uid, hand.CardId);
                Log("Монетка: +1 временная мана.");
                return ActionResult.Success;
            }
            var card = _s.Card(hand.CardId);
            if (card.CardId == "NEU-048" && target == null)
                return ActionResult.Fail("Выберите существо или героя для лечения.", true);
            if (card.CardId == "CHR-017" && status.TargetMode != TargetMode.None && target == null)
                return ActionResult.Fail("Выберите существо, которое Хапун заберёт в руку.", true);
            var needsTarget = status.TargetMode != TargetMode.None || target != null && Targets.ContainsKey(card.CardId);
            if (needsTarget && (target != null || card.Type == CardType.Spell || card.Type == CardType.Weapon) && !IsCardTarget(owner, card.CardId, target))
                return ActionResult.Fail("Нужна подходящая цель.", true);
            var verified = CheckChoices(owner, card, choices);
            if (!verified.Ok)
                return verified;
            if (card.Type == CardType.Spell && target != null && status.TargetMode != TargetMode.None && (P(0).LakeMist || P(1).LakeMist))
                target = RandomSpellTarget(owner, card.CardId) ?? target;
            if (card.CostType == CostType.Corpses)
                AdjustCorpses(owner, -status.Cost, "Стоимость карты " + card.CardId);
            else
                player.Mana -= status.Cost;
            if (card.AdditionalCorpseCost > 0)
                AdjustCorpses(owner, -card.AdditionalCorpseCost, "Стоимость карты " + card.CardId);
            player.HandList.Remove(hand);
            if (card.Form == SpellForm.Trap)
            {
                player.NextSpellDiscount = 0;
                player.Traps.Add(card.CardId);
                player.SpellHistory.Add(card.CardId);
                Log(Who(owner) + " выставляет ловушку.", "trap-set", owner);
                var visible = owner == Viewer;
                Record(BattleStepKind.TrapSet, owner, visible ? uid : null, visible ? card.CardId : null,
                    playedCard: visible && RecordsSteps ? SnapshotCard(owner, hand) : null);
                return ActionResult.Success;
            }
            Record(BattleStepKind.CardPlayed, owner, uid, hand.CardId, target,
                playedCard: card.Type == CardType.Spell && RecordsSteps ? SnapshotCard(owner, hand) : null);
            if (IsSpiritCard(card))
            {
                if (player.SpiritDiscountThisTurn > 0)
                    player.SpiritDiscountThisTurn = 0;
                else
                    player.NextSpiritDiscount = 0;
            }
            if (card.Type == CardType.Spell)
                player.NextSpellDiscount = 0;
            if (card.Type == CardType.Creature)
                PlayCreature(owner, card, target, choices, position, card.CostType == CostType.Corpses && status.Cost > 0, hand.WasResurrected);
            else if (card.Type == CardType.Weapon)
                PlayWeapon(owner, card);
            else
            {
                CastSpell(owner, card, target, choices);
                player.SpellHistory.Add(card.CardId);
            }
            OnCardPlayed(owner, card);
            SyncAuras();
            RemoveDead();
            CheckEnd();
            Log(Who(owner) + " разыгрывает " + card.Name + ".", "play", owner, card.CardId);
            return ActionResult.Success;
        }

        private void PlayCreature(int owner, CardDefinition card, Target target, IReadOnlyDictionary<string, IReadOnlyList<string>> choices, int? position, bool paidCorpses, bool wasResurrected)
        {
            var minion = Summon(owner, card, withCorpses: paidCorpses, position: position, resurrected: wasResurrected);
            if (minion.Unsupported)
                Log(card.Name + ": способность реализована не полностью.");
            if ((!minion.Unsupported || card.CardId == PartialCreature) && (target != null || !Targets.ContainsKey(card.CardId)))
                OnMinionPlayed(owner, minion, target, choices);
        }

        private void PlayWeapon(int owner, CardDefinition card)
        {
            var weapon = new Weapon(card.CardId, card.Name, card.Attack ?? 0, card.Durability ?? 0);
            if (P(owner).Weapon != null)
                RemoveWeapon(owner);
            P(owner).Weapon = weapon;
            if (Support(card) != AbilitySupport.Complete)
                Log(card.Name + ": дополнительная способность пока не реализована.");
            else
                OnWeaponPlayed(owner, weapon);
        }
    }
}
