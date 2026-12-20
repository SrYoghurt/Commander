using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Resuelve los pasos de daño de combate (First Strike y daño normal) con Commander Damage, Trample, Deathtouch y Lifelink.
/// </summary>
public sealed class CombatDamageResolver
{
    public void Resolve(GameState state, StateBasedActionProcessor sba, List<GameEvent> events)
    {
        if (state.Combat.AttackerToDefender.Count == 0 || state.PreventCombatDamageThisTurn) return;
        if (AnyCombatCreatureHasFirstOrDoubleStrike(state))
        {
            ExecuteDamagePass(state, isFirstStrikePass: true, events);
            sba.Process(state, events);
        }

        ExecuteDamagePass(state, isFirstStrikePass: false, events);
        sba.Process(state, events);
    }

    private static void ExecuteDamagePass(GameState state, bool isFirstStrikePass, List<GameEvent> events)
    {
        foreach (var (attackerId, defenderId) in state.Combat.AttackerToDefender)
        {
            var attacker = state.GetCard(attackerId);
            if (attacker.CurrentZone != Zone.Battlefield)
            {
                continue;
            }

            var wasBlocked = state.Combat.AttackerToBlockers.TryGetValue(attackerId, out var blockerIds)
                && blockerIds.Count > 0;
            if (ShouldDealDamageInPass(state, attacker, isFirstStrikePass))
            {
                DealAttackerDamage(state, attacker, defenderId, wasBlocked, blockerIds ?? [], events);
            }

            if (wasBlocked)
            {
                DealBlockersDamage(state, attacker, blockerIds!, isFirstStrikePass, events);
            }
        }
    }

    private static void DealAttackerDamage(
        GameState state,
        CardInstance attacker,
        int defenderId,
        bool wasBlocked,
        IReadOnlyList<int> blockerIds,
        List<GameEvent> events)
    {
        if (attacker.PreventAllCombatDamageThisTurn) return;
        var power = CardCharacteristicEvaluator.GetEffectivePower(state, attacker);
        if (power <= 0)
        {
            return;
        }

        if (!wasBlocked)
        {
            DealCombatDamageToDefender(state, attacker, defenderId, power, events);
            return;
        }

        var remaining = AssignDamageToBlockers(state, attacker, power, blockerIds, events);
        if (remaining > 0 && CardCharacteristicEvaluator.HasKeyword(state, attacker, "Trample"))
        {
            DealCombatDamageToDefender(state, attacker, defenderId, remaining, events);
        }
    }

    private static void DealCombatDamageToDefender(
        GameState state, CardInstance attacker, int defenderId, int amount, List<GameEvent> events)
    {
        if (state.Combat.AttackerToPlaneswalker.TryGetValue(attacker.InstanceId, out var pwId))
        {
            DealCombatDamageToPlaneswalker(state, attacker, pwId, amount, events);
            return;
        }

        DealCombatDamageToPlayer(state, attacker, defenderId, amount, events);
    }

    private static void DealCombatDamageToPlaneswalker(
        GameState state, CardInstance attacker, int pwId, int amount, List<GameEvent> events)
    {
        if (attacker.PreventAllCombatDamageThisTurn || !state.Cards.TryGetValue(pwId, out var pw) || pw.CurrentZone != Zone.Battlefield || !CardFaceHelper.IsPlaneswalker(pw))
            return;
        var finalAmount = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, attacker, pw.ControllerId, amount, isCombatDamage: true);
        if (finalAmount <= 0) return;
        pw.Counters[CounterType.Loyalty] = Math.Max(0, pw.Counters.GetValueOrDefault(CounterType.Loyalty, 0) - finalAmount);
        events.Add(new DamageDealtEvent(attacker.InstanceId, pw.InstanceId, finalAmount, IsCombatDamage: true, IsCommanderDamage: false));
        ApplyLifelinkIfPresent(state, attacker, finalAmount, events);
    }

    private static int AssignDamageToBlockers(
        GameState state,
        CardInstance attacker,
        int totalPower,
        IReadOnlyList<int> blockerIds,
        List<GameEvent> events)
    {
        var remaining = totalPower;
        var hasDeathtouch = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Deathtouch");
        var assignments = new List<(CardInstance Blocker, int Amount)>(blockerIds.Count);

        foreach (var blockerId in blockerIds)
        {
            if (remaining <= 0) break;

            var blocker = state.GetCard(blockerId);
            if (blocker.CurrentZone != Zone.Battlefield) continue;

            var lethal = ComputeLethalDamageRequired(state, blocker, hasDeathtouch);
            var assigned = Math.Min(remaining, lethal);
            assignments.Add((blocker, assigned));
            remaining -= assigned;
        }

        if (remaining > 0 && assignments.Count > 0 && !CardCharacteristicEvaluator.HasKeyword(state, attacker, "Trample"))
        {
            var last = assignments[^1];
            assignments[^1] = (last.Blocker, last.Amount + remaining);
            remaining = 0;
        }

        foreach (var (blocker, amount) in assignments)
        {
            if (amount > 0) ApplyCreatureDamage(state, attacker, blocker, amount, hasDeathtouch, events);
        }

        return remaining;
    }

    private static int ComputeLethalDamageRequired(GameState state, CardInstance blocker, bool attackerHasDeathtouch)
    {
        var remainingToughness = Math.Max(0, CardCharacteristicEvaluator.GetEffectiveToughness(state, blocker) - blocker.DamageMarked);
        if (blocker.HasDeathtouchDamage || remainingToughness == 0) return 0;
        return attackerHasDeathtouch ? 1 : remainingToughness;
    }

    private static void DealBlockersDamage(
        GameState state,
        CardInstance attacker,
        IReadOnlyList<int> blockerIds,
        bool isFirstStrikePass,
        List<GameEvent> events)
    {
        foreach (var blockerId in blockerIds)
        {
            var blocker = state.GetCard(blockerId);
            if (blocker.CurrentZone != Zone.Battlefield || !ShouldDealDamageInPass(state, blocker, isFirstStrikePass))
            {
                continue;
            }

            var power = CardCharacteristicEvaluator.GetEffectivePower(state, blocker);
            if (power > 0)
            {
                ApplyCreatureDamage(state, blocker, attacker, power, CardCharacteristicEvaluator.HasKeyword(state, blocker, "Deathtouch"), events);
            }
        }
    }

    private static void ApplyCreatureDamage(
        GameState state,
        CardInstance source,
        CardInstance target,
        int amount,
        bool hasDeathtouch,
        List<GameEvent> events)
    {
        if (source.PreventAllCombatDamageThisTurn || target.PreventAllCombatDamageThisTurn) return;
        var finalAmount = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, source, target.ControllerId, amount, isCombatDamage: true);
        if (CardCharacteristicEvaluator.HasKeyword(state, source, "Infect"))
        {
            if (finalAmount > 0)
            {
                target.Counters[CounterType.MinusOneMinusOne] = target.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne) + finalAmount;
                events.Add(new CountersAddedEvent(target.InstanceId, target.ControllerId, CounterType.MinusOneMinusOne, finalAmount));
            }
        }
        else target.DamageMarked += finalAmount;
        if (hasDeathtouch) target.HasDeathtouchDamage = true;

        events.Add(new DamageDealtEvent(source.InstanceId, target.InstanceId, finalAmount, IsCombatDamage: true, IsCommanderDamage: false));
        ApplyLifelinkIfPresent(state, source, finalAmount, events);
    }

    private static void DealCombatDamageToPlayer(
        GameState state,
        CardInstance attacker,
        int defenderId,
        int amount,
        List<GameEvent> events)
    {
        if (attacker.PreventAllCombatDamageThisTurn) return;
        var defender = state.GetPlayer(defenderId);
        if (defender.HasProtectionFromEverythingUntilNextTurn) return;
        var finalAmount = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, attacker, defenderId, amount, isCombatDamage: true, targetIsPlayer: true);
        if (attacker.IsCommander)
        {
            defender.RecordCommanderDamage(attacker.InstanceId, finalAmount);
        }

        if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Infect"))
        {
            defender.PoisonCounters += finalAmount;
            events.Add(new DamageDealtEvent(attacker.InstanceId, defenderId, finalAmount, IsCombatDamage: true, attacker.IsCommander));
            ApplyLifelinkIfPresent(state, attacker, finalAmount, events);
            return;
        }

        events.Add(new DamageDealtEvent(attacker.InstanceId, defenderId, finalAmount, IsCombatDamage: true, attacker.IsCommander));
        Effects.ResourceEffectHandlers.ApplyDamageLifeLoss(defender, finalAmount, events);
        ApplyLifelinkIfPresent(state, attacker, finalAmount, events);
    }

    private static void ApplyLifelinkIfPresent(GameState state, CardInstance source, int amount, List<GameEvent> events)
    {
        if (amount <= 0 || !CardCharacteristicEvaluator.HasKeyword(state, source, "Lifelink")) return;
        Effects.ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(source.ControllerId), amount, events);
    }

    private static bool AnyCombatCreatureHasFirstOrDoubleStrike(GameState state) =>
        state.Combat.AttackerToDefender.Keys
            .Concat(state.Combat.BlockerToAttacker.Keys)
            .Select(state.GetCard)
            .Any(c => c.CurrentZone == Zone.Battlefield && ShouldDealDamageInPass(state, c, isFirstStrikePass: true));

    private static bool ShouldDealDamageInPass(GameState state, CardInstance creature, bool isFirstStrikePass)
    {
        var hasFirst = CardCharacteristicEvaluator.HasKeyword(state, creature, "First Strike");
        var hasDouble = CardCharacteristicEvaluator.HasKeyword(state, creature, "Double Strike");
        return isFirstStrikePass ? (hasFirst || hasDouble) : (!hasFirst || hasDouble);
    }
}
