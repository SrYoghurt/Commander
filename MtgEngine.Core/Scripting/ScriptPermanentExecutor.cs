using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Resuelve cantidades dinámicas, filtros de permanentes, buffs, contadores, tap/untap y control temporal.
/// </summary>
internal static class ScriptPermanentExecutor
{
    public static int ResolveAmount(GameState state, StackItem item, ScriptStep step) => step.DynamicAmount switch
    {
        ScriptDynamicAmount.Fixed => step.Amount,
        ScriptDynamicAmount.ControlledCreatures => state.Battlefield.Count(id =>
            state.GetCard(id).ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))),
        ScriptDynamicAmount.ControlledLands => state.Battlefield.Count(id =>
            state.GetCard(id).ControllerId == item.ControllerId && CardFaceHelper.IsLand(state.GetCard(id))),
        ScriptDynamicAmount.ControlledSubtype => state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId && c.Definition.Subtypes.Any(st => st.Equals(step.DynamicSubtype, StringComparison.OrdinalIgnoreCase));
        }),
        ScriptDynamicAmount.SourcePower => state.Cards.TryGetValue(item.SourceInstanceId, out var src)
            ? Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, src))
            : 0,
        ScriptDynamicAmount.SourceCounters => ResolveSourceCounterCount(state, item.SourceInstanceId, step.DynamicSubtype),
        ScriptDynamicAmount.TriggeredCardPower => item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var tc)
            ? Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, tc))
            : 0,
        ScriptDynamicAmount.TriggeredSpellManaValue or ScriptDynamicAmount.TriggeredAmount => Math.Max(0, item.TriggerValue),
        ScriptDynamicAmount.XPaid => Math.Max(0, item.XValue),
        ScriptDynamicAmount.TotalCommanderCastCount => state.GetPlayer(item.ControllerId).CommanderCastCount.Values.Sum(),
        _ => step.Amount
    };

    public static bool MatchesFilter(GameState state, CardInstance card, int controllerId, ScriptPermanentFilter filter) => filter switch
    {
        ScriptPermanentFilter.Creature => CardCharacteristicEvaluator.IsCreature(state, card),
        ScriptPermanentFilter.ControlledCreature => card.ControllerId == controllerId && CardCharacteristicEvaluator.IsCreature(state, card),
        ScriptPermanentFilter.NonElementalCreature => CardCharacteristicEvaluator.IsCreature(state, card)
            && !card.Definition.Subtypes.Any(st => st.Equals("Elemental", StringComparison.OrdinalIgnoreCase)),
        ScriptPermanentFilter.Artifact => CardFaceHelper.HasType(card, "Artifact"),
        ScriptPermanentFilter.Enchantment => CardFaceHelper.HasType(card, "Enchantment"),
        ScriptPermanentFilter.ArtifactOrEnchantment => CardFaceHelper.HasType(card, "Artifact") || CardFaceHelper.HasType(card, "Enchantment"),
        ScriptPermanentFilter.NonlandPermanent => !CardFaceHelper.IsLand(card),
        ScriptPermanentFilter.Land => CardFaceHelper.IsLand(card),
        ScriptPermanentFilter.ControlledLand => card.ControllerId == controllerId && CardFaceHelper.IsLand(card),
        ScriptPermanentFilter.ControlledPermanent => card.ControllerId == controllerId,
        _ => true
    };

    public static void ExecutePump(GameState state, StackItem item, ScriptStep step)
    {
        var target = ResolveBattlefieldTarget(state, item, step);
        if (target is null) return;

        var dyn = step.DynamicAmount == ScriptDynamicAmount.Fixed ? 0 : ResolveAmount(state, item, step);
        target.UntilEndOfTurnPowerBonus += step.DynamicAmount == ScriptDynamicAmount.Fixed ? step.PowerDelta : dyn;
        target.UntilEndOfTurnToughnessBonus += step.DynamicAmount == ScriptDynamicAmount.Fixed ? step.ToughnessDelta : dyn;
        foreach (var kw in step.Keywords) target.UntilEndOfTurnKeywords.Add(kw);
    }

    public static void ExecutePumpAll(GameState state, StackItem item, ScriptStep step)
    {
        var dyn = step.DynamicAmount is ScriptDynamicAmount.Fixed or ScriptDynamicAmount.DoubleCurrentStats
            ? 0
            : ResolveAmount(state, item, step);
        foreach (var id in state.Battlefield)
        {
            var card = state.GetCard(id);
            if (!MatchesFilter(state, card, item.ControllerId, step.PermanentFilter)) continue;
            if (step.MinToughnessFilter > 0 && CardCharacteristicEvaluator.GetEffectiveToughness(state, card) < step.MinToughnessFilter) continue;

            ApplyPumpAllStats(state, card, step, dyn);
            foreach (var kw in step.Keywords) card.UntilEndOfTurnKeywords.Add(kw);
        }
    }

    public static void ExecutePutCounter(GameState state, StackItem item, ScriptStep step)
    {
        var target = ResolveBattlefieldTarget(state, item, step, fallbackSelf: true);
        if (target is null) return;

        var amount = Math.Max(0, ResolveAmount(state, item, step));
        if (amount == 0) return;
        target.Counters[step.CounterType] = target.Counters.GetValueOrDefault(step.CounterType, 0) + amount;
    }

    public static void ExecuteTapOrUntap(GameState state, StackItem item, ScriptStep step, bool tap, List<GameEvent> events)
    {
        var target = ResolveBattlefieldTarget(state, item, step);
        if (target is null || target.IsTapped == tap) return;
        target.IsTapped = tap;
        events.Add(new PermanentTappedEvent(target.InstanceId, tap));
    }

    public static void ExecuteUntapAll(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield)
        {
            var card = state.GetCard(id);
            if (!card.IsTapped || !MatchesFilter(state, card, item.ControllerId, step.PermanentFilter)) continue;
            card.IsTapped = false;
            events.Add(new PermanentTappedEvent(id, false));
        }
    }

    public static void ExecuteDamageAllMatching(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        var amount = ResolveAmount(state, item, step);
        if (amount <= 0) return;
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (!MatchesFilter(state, card, item.ControllerId, step.PermanentFilter)) continue;
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, card.ControllerId, amount, false);
            card.DamageMarked += dmg;
            events.Add(new DamageDealtEvent(item.SourceInstanceId, id, dmg, false, false));
        }
    }

    public static void ExecuteGainControl(GameState state, StackItem item, ScriptStep step, List<GameEvent> events)
    {
        var target = ResolveBattlefieldTarget(state, item, step);
        if (target is null) return;
        if (step.LoseControlAtEndOfTurn && target.ReturnControlAtEndOfTurnToPlayerId is null)
            target.ReturnControlAtEndOfTurnToPlayerId = target.ControllerId;
        target.ControllerId = item.ControllerId;
        if (step.UntapOnGainControl && target.IsTapped)
        {
            target.IsTapped = false;
            events.Add(new PermanentTappedEvent(target.InstanceId, false));
        }
        foreach (var kw in step.Keywords) target.UntilEndOfTurnKeywords.Add(kw);
    }

    public static CardInstance? ResolveBattlefieldTarget(GameState state, StackItem item, ScriptStep step, bool fallbackSelf = false)
    {
        var id = step.TargetSelf
            ? item.SourceInstanceId
            : item.TargetIds.Count > 0
                ? item.TargetIds[0]
                : (fallbackSelf ? item.SourceInstanceId : 0);
        return id > 0 && state.Cards.TryGetValue(id, out var card) && card.CurrentZone == Zone.Battlefield ? card : null;
    }

    public static StackItem ResolveEffectiveTargetItem(GameState state, StackItem item, ScriptStep step)
    {
        if (item.TriggerKey is null || step.TargetSelf || step.TargetTriggeredObject || step.TargetTriggeredPlayer || step.TargetKind == TargetKind.None)
            return item;

        var chosenId = PickDefaultTriggerTarget(state, item.ControllerId, item.SourceInstanceId, step.TargetKind);
        return chosenId is int id ? item with { TargetIds = [id] } : item with { TargetIds = [] };
    }

    private static int? PickDefaultTriggerTarget(GameState state, int controllerId, int sourceId, TargetKind kind)
    {
        if (kind is TargetKind.CreatureOrPlayer or TargetKind.Player)
            return state.Players.FirstOrDefault(p => p.PlayerId != controllerId && !p.HasLost)?.PlayerId;
        if (kind == TargetKind.SpellOnStack)
            return state.Stack.LastOrDefault(s => s.IsSpell)?.StackItemId;
        if (kind == TargetKind.ControlledCreature)
            return state.Battlefield.FirstOrDefault(id => id != sourceId && state.GetCard(id).ControllerId == controllerId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))) is var cid && cid > 0 ? cid : null;

        var oppMatch = state.Battlefield.FirstOrDefault(id =>
            state.GetCard(id).ControllerId != controllerId
            && SpellTargetValidator.IsTargetStillLegal(state, controllerId, kind, id));
        return oppMatch > 0 ? oppMatch : null;
    }

    private static void ApplyPumpAllStats(GameState state, CardInstance card, ScriptStep step, int dyn)
    {
        if (step.DynamicAmount == ScriptDynamicAmount.DoubleCurrentStats)
        {
            card.UntilEndOfTurnPowerBonus += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, card));
            card.UntilEndOfTurnToughnessBonus += Math.Max(0, CardCharacteristicEvaluator.GetEffectiveToughness(state, card));
            return;
        }
        card.UntilEndOfTurnPowerBonus += step.DynamicAmount == ScriptDynamicAmount.Fixed ? step.PowerDelta : dyn;
        card.UntilEndOfTurnToughnessBonus += step.DynamicAmount == ScriptDynamicAmount.Fixed ? step.ToughnessDelta : dyn;
    }

    private static int ResolveSourceCounterCount(GameState state, int sourceId, string counterName)
    {
        if (!state.Cards.TryGetValue(sourceId, out var src)) return 0;
        if (Enum.TryParse<CounterType>(counterName, true, out var ct)) return src.Counters.GetValueOrDefault(ct, 0);
        return src.Counters.Values.Sum();
    }
}
