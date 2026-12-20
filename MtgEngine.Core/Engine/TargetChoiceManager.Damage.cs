using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class TargetChoiceManager
{
    private static void DealDamage(
        GameState state, int sourceInstanceId, int targetId, bool isPlayer, int baseAmount, List<GameEvent> events)
    {
        if (baseAmount <= 0) return;
        state.Cards.TryGetValue(sourceInstanceId, out var source);

        if (isPlayer)
        {
            var player = state.GetPlayer(targetId);
            if (player.HasLost) return;
            var damage = source is not null
                ? DamageReplacementCalculator.ComputeModifiedDamage(state, source, player.PlayerId, baseAmount, isCombatDamage: false, targetIsPlayer: true)
                : baseAmount;
            if (damage <= 0) return;
            ResourceEffectHandlers.ApplyDamageLifeLoss(player, damage, events);
            events.Add(new DamageDealtEvent(sourceInstanceId, player.PlayerId, damage, IsCombatDamage: false, IsCommanderDamage: false));
            return;
        }

        if (!state.Cards.TryGetValue(targetId, out var permanent) || permanent.CurrentZone != Zone.Battlefield) return;
        var permanentDamage = source is not null
            ? DamageReplacementCalculator.ComputeModifiedDamage(state, source, permanent.ControllerId, baseAmount, isCombatDamage: false)
            : baseAmount;
        if (permanentDamage <= 0) return;
        if (CardFaceHelper.IsPlaneswalker(permanent))
            permanent.Counters[CounterType.Loyalty] = Math.Max(0, permanent.Counters.GetValueOrDefault(CounterType.Loyalty, 0) - permanentDamage);
        if (CardCharacteristicEvaluator.IsCreature(state, permanent))
            permanent.DamageMarked += permanentDamage;
        events.Add(new DamageDealtEvent(sourceInstanceId, permanent.InstanceId, permanentDamage, IsCombatDamage: false, IsCommanderDamage: false));
    }

    private static void ApplyElectroDischarge(
        GameState state, PendingTargetChoice choice, int targetPlayerId, List<GameEvent> events)
    {
        var controller = state.GetPlayer(choice.PlayerId);
        var x = controller.ManaPool.Total;
        if (x <= 0) return;
        controller.ManaPool.Empty();
        DealDamage(state, choice.SourceInstanceId, targetPlayerId, isPlayer: true, x, events);
    }
}