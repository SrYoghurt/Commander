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
        if (state.Combat.AttackerToDefender.Count == 0)
        {
            return;
        }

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
        var power = CardCharacteristicEvaluator.GetEffectivePower(state, attacker);
        if (power <= 0)
        {
            return;
        }

        if (!wasBlocked)
        {
            DealCombatDamageToPlayer(state, attacker, defenderId, power, events);
            return;
        }

        var remaining = AssignDamageToBlockers(state, attacker, power, blockerIds, events);
        if (remaining > 0 && CardCharacteristicEvaluator.HasKeyword(state, attacker, "Trample"))
        {
            DealCombatDamageToPlayer(state, attacker, defenderId, remaining, events);
        }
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
        CardInstance? lastLivingBlocker = null;

        foreach (var blockerId in blockerIds)
        {
            if (remaining <= 0)
            {
                break;
            }

            var blocker = state.GetCard(blockerId);
            if (blocker.CurrentZone != Zone.Battlefield)
            {
                continue;
            }

            lastLivingBlocker = blocker;
            var lethal = ComputeLethalDamageRequired(state, blocker, hasDeathtouch);
            var assigned = Math.Min(remaining, lethal);
            if (assigned > 0)
            {
                ApplyCreatureDamage(state, attacker, blocker, assigned, hasDeathtouch, events);
                remaining -= assigned;
            }
        }

        if (remaining > 0 && lastLivingBlocker is not null && !CardCharacteristicEvaluator.HasKeyword(state, attacker, "Trample"))
        {
            ApplyCreatureDamage(state, attacker, lastLivingBlocker, remaining, hasDeathtouch, events);
            return 0;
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
        var finalAmount = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, source, target.ControllerId, amount, isCombatDamage: true);
        target.DamageMarked += finalAmount;
        if (hasDeathtouch)
        {
            target.HasDeathtouchDamage = true;
        }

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
        var finalAmount = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, attacker, defenderId, amount, isCombatDamage: true);
        var defender = state.GetPlayer(defenderId);
        var oldLife = defender.Life;
        defender.Life -= finalAmount;
        if (attacker.IsCommander)
        {
            defender.RecordCommanderDamage(attacker.InstanceId, finalAmount);
        }

        events.Add(new DamageDealtEvent(attacker.InstanceId, defenderId, finalAmount, IsCombatDamage: true, attacker.IsCommander));
        events.Add(new LifeChangedEvent(defenderId, oldLife, defender.Life));
        ApplyLifelinkIfPresent(state, attacker, finalAmount, events);
    }

    private static void ApplyLifelinkIfPresent(GameState state, CardInstance source, int amount, List<GameEvent> events)
    {
        if (amount <= 0 || !CardCharacteristicEvaluator.HasKeyword(state, source, "Lifelink"))
        {
            return;
        }

        var controller = state.GetPlayer(source.ControllerId);
        var oldLife = controller.Life;
        controller.Life += amount;
        events.Add(new LifeChangedEvent(controller.PlayerId, oldLife, controller.Life));
    }

    private static bool AnyCombatCreatureHasFirstOrDoubleStrike(GameState state)
    {
        var ids = state.Combat.AttackerToDefender.Keys.Concat(state.Combat.BlockerToAttacker.Keys);
        return ids.Select(state.GetCard)
            .Where(c => c.CurrentZone == Zone.Battlefield)
            .Any(c => CardCharacteristicEvaluator.HasKeyword(state, c, "First Strike")
                || CardCharacteristicEvaluator.HasKeyword(state, c, "Double Strike"));
    }

    private static bool ShouldDealDamageInPass(GameState state, CardInstance creature, bool isFirstStrikePass)
    {
        var hasFirst = CardCharacteristicEvaluator.HasKeyword(state, creature, "First Strike");
        var hasDouble = CardCharacteristicEvaluator.HasKeyword(state, creature, "Double Strike");
        return isFirstStrikePass ? (hasFirst || hasDouble) : (!hasFirst || hasDouble);
    }
}
