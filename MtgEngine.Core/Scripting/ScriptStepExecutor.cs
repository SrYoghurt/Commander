using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Ejecuta <see cref="ScriptStep"/> declarativos usando los primitivos nativos de <see cref="MtgEngine.Core"/>.
/// </summary>
public static class ScriptStepExecutor
{
    public static void ExecuteSteps(
        GameState state,
        StackItem item,
        string sourceName,
        IReadOnlyList<ScriptStep> steps,
        List<GameEvent> events)
    {
        foreach (var step in steps)
        {
            if (NeedsInteractiveTriggerTarget(item, step))
            {
                TargetChoiceManager.QueueScriptStep(state, item, sourceName, step, events);
                continue;
            }

            ExecuteStepWithResolvedTarget(state, item, sourceName, step, events);
        }
    }

    internal static void ExecuteStepWithResolvedTarget(
        GameState state,
        StackItem item,
        string sourceName,
        ScriptStep step,
        List<GameEvent> events)
    {
        ExecuteSingle(state, item, sourceName, step, events);
        if (step.SubSteps.Count > 0)
            ExecuteSteps(state, item, sourceName, step.SubSteps, events);
    }

    private static bool NeedsInteractiveTriggerTarget(StackItem item, ScriptStep step) =>
        item.TriggerKey is not null
        && step.TargetKind != TargetKind.None
        && !step.TargetSelf
        && !step.TargetTriggeredObject
        && !step.TargetTriggeredPlayer;

    private static void ExecuteSingle(
        GameState state, StackItem item, string sourceName, ScriptStep step, List<GameEvent> events)
    {
        var amount = ScriptPermanentExecutor.ResolveAmount(state, item, step);
        switch (step.Verb)
        {
            case ScriptVerb.DealDamage: ExecuteDealDamage(state, item, step, amount, events); break;
            case ScriptVerb.DamageAllCreatures: InteractionEffectHandlers.DamageAllCreatures(state, item.SourceInstanceId, amount, events); break;
            case ScriptVerb.DamageAllMatching: ScriptPermanentExecutor.ExecuteDamageAllMatching(state, item, step, events); break;
            case ScriptVerb.DestroyTarget: InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events); break;
            case ScriptVerb.DestroyAllCreatures: InteractionEffectHandlers.DestroyAllMatching(state, c => CardCharacteristicEvaluator.IsCreature(state, c), events); break;
            case ScriptVerb.DestroyAllMatching: InteractionEffectHandlers.DestroyAllMatching(state, c => ScriptPermanentExecutor.MatchesFilter(state, c, item.ControllerId, step.PermanentFilter), events); break;
            case ScriptVerb.ExileTarget: InteractionEffectHandlers.ExileTarget(state, item, false, false, events); break;
            case ScriptVerb.ExileFromGraveyard: ScriptZoneExecutor.ExecuteExileFromGraveyard(state, item, events); break;
            case ScriptVerb.ExilePlayerGraveyard: ScriptZoneExecutor.ExecuteExilePlayerGraveyard(state, item, events); break;
            case ScriptVerb.ExileAllMatching: ScriptZoneExecutor.ExecuteMoveAllMatching(state, item, step, Zone.Exile, events); break;
            case ScriptVerb.BounceTarget: ScriptZoneExecutor.ExecuteBounceOrTuck(state, item, step, toLibrary: false, events); break;
            case ScriptVerb.BounceSpellOnStack: ScriptZoneExecutor.ExecuteBounceSpellOnStack(state, item, events); break;
            case ScriptVerb.BounceAllMatching: ScriptZoneExecutor.ExecuteMoveAllMatching(state, item, step, Zone.Hand, events); break;
            case ScriptVerb.TuckTarget: ScriptZoneExecutor.ExecuteBounceOrTuck(state, item, step, toLibrary: true, events); break;
            case ScriptVerb.CounterSpell: InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events); break;
            case ScriptVerb.DrawCards: ResourceEffectHandlers.DrawCards(state, ResolvePlayerTarget(item, step), amount, 0, events); break;
            case ScriptVerb.GainLife: ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(ResolvePlayerTarget(item, step)), amount, events); break;
            case ScriptVerb.LoseLife: ExecuteLoseLife(state, item, step, amount, events); break;
            case ScriptVerb.AddMana: if (amount > 0) ResourceEffectHandlers.AddMana(state, item.ControllerId, step.ManaColor, amount, events); break;
            case ScriptVerb.MillCards: PermanentLifecycleHelper.MillCards(state, ResolvePlayerTarget(item, step), amount, events); break;
            case ScriptVerb.PumpTarget: ScriptPermanentExecutor.ExecutePump(state, item, step); break;
            case ScriptVerb.PumpAll: ScriptPermanentExecutor.ExecutePumpAll(state, item, step); break;
            case ScriptVerb.PutPlusOneCounter or ScriptVerb.PutCounter: ScriptPermanentExecutor.ExecutePutCounter(state, item, step, events); break;
            case ScriptVerb.CreateToken: ExecuteCreateTokens(state, item, step, amount, events); break;
            case ScriptVerb.SearchLibrary: QueueSearch(state, item, sourceName, step, events); break;
            case ScriptVerb.UntapLands: DeckSpellHandlers.UntapControlledLands(state, item.ControllerId, amount, events); break;
            case ScriptVerb.UntapPermanent: ScriptPermanentExecutor.ExecuteTapOrUntap(state, item, step, tap: false, events); break;
            case ScriptVerb.TapPermanent: ScriptPermanentExecutor.ExecuteTapOrUntap(state, item, step, tap: true, events); break;
            case ScriptVerb.UntapAll: ScriptPermanentExecutor.ExecuteUntapAll(state, item, step, events); break;
            case ScriptVerb.DiscardCards:
                CardChoiceManager.Queue(state, ResolvePlayerTarget(item, step), sourceName, $"Elige {amount} carta(s) para descartar",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, amount, amount, events);
                break;
            case ScriptVerb.ReanimateTarget: DeckSpellHandlers.ReanimateCreature(state, item, loseLifeEqualToMv: false, events); break;
            case ScriptVerb.RegrowthTarget: ExecuteRegrowth(state, item, events); break;
            case ScriptVerb.ReturnAllLandsFromGraveyard: DeckSpellHandlers.ReturnAllLandsFromGraveyard(state, item.ControllerId, events); break;
            case ScriptVerb.PutLandFromHand:
                CardChoiceManager.Queue(state, item.ControllerId, sourceName, "Elige hasta 1 tierra de tu mano para ponerla en el campo de batalla",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                    step.EntersTapped ? CardChoiceOperation.ReturnToBattlefieldTapped : CardChoiceOperation.ReturnToBattlefield, 0, 1, events);
                break;
            case ScriptVerb.FightTarget: ExecuteFight(state, item, events); break;
            case ScriptVerb.DigTopToHand: ResourceEffectHandlers.DrawCards(state, item.ControllerId, Math.Max(1, step.SearchMaxSelect), 0, events); break;
            case ScriptVerb.DigUntil: ScriptZoneExecutor.ExecuteDigUntil(state, item, step, events); break;
            case ScriptVerb.SacrificeSelf: if (state.Cards.TryGetValue(item.SourceInstanceId, out var selfCard) && selfCard.CurrentZone == Zone.Battlefield) PermanentLifecycleHelper.SacrificePermanent(state, selfCard.InstanceId, events); break;
            case ScriptVerb.GainControlTarget: ScriptPermanentExecutor.ExecuteGainControl(state, item, step, events); break;
            case ScriptVerb.CopyPermanent: ScriptZoneExecutor.ExecuteCopyPermanent(state, item, step, events); break;
            case ScriptVerb.CopySpell: ScriptZoneExecutor.ExecuteCopySpell(state, item, step, events); break;
            case ScriptVerb.Surveil: CardChoiceManager.QueueSurveil(state, item.ControllerId, sourceName, amount, events); break;
            case ScriptVerb.RegenerateTarget: ScriptPermanentExecutor.ExecutePump(state, item, step with { Keywords = ["Indestructible"] }); break;
            case ScriptVerb.AddExtraTurn: for (var i = 0; i < Math.Max(1, amount); i++) state.ExtraTurnPlayerIds.Add(item.ControllerId); break;
            case ScriptVerb.AnimateSelf:
                if (state.Cards.TryGetValue(item.SourceInstanceId, out var animSelf) && animSelf.CurrentZone == Zone.Battlefield)
                    animSelf.AnimationEffect = new PermanentAnimationEffect(Math.Max(1, step.PowerDelta), Math.Max(1, step.ToughnessDelta), [], [.. step.Keywords], ExpiresAtEndOfTurn: true);
                break;
        }
    }

    private static void ExecuteDealDamage(GameState state, StackItem item, ScriptStep step, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;
        if (step.AffectsEachOpponent)
        {
            TriggerHandlers.DamageEachOpponent(state, item.SourceInstanceId, item.ControllerId, amount, events);
            return;
        }
        if (step.TargetTriggeredPlayer && item.TriggeredPlayerId is int trigPlayerId)
        {
            var dmgItem = item with { TargetIds = [trigPlayerId] };
            InteractionEffectHandlers.DamageTarget(state, dmgItem, amount, events);
            return;
        }
        InteractionEffectHandlers.DamageTarget(state, item, amount, events);
    }

    private static void ExecuteLoseLife(GameState state, StackItem item, ScriptStep step, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;
        if (step.AffectsEachOpponent)
        {
            foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
                ResourceEffectHandlers.AdjustLife(opp, -amount, events);
            return;
        }
        ResourceEffectHandlers.AdjustLife(state.GetPlayer(ResolvePlayerTarget(item, step)), -amount, events);
    }

    private static void ExecuteCreateTokens(GameState state, StackItem item, ScriptStep step, int amount, List<GameEvent> events)
    {
        var name = string.IsNullOrWhiteSpace(step.TokenName) ? "Token" : step.TokenName;
        var kws = step.Keywords.Count > 0 ? step.Keywords.ToArray() : null;
        for (var i = 0; i < amount; i++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, name, step.PowerDelta, step.ToughnessDelta, events, step.TokenTypeLine, kws);
    }

    private static void QueueSearch(GameState state, StackItem item, string sourceName, ScriptStep step, List<GameEvent> events) =>
        LibrarySearchManager.QueueSearch(
            state, item.ControllerId, sourceName, step.TargetPrompt,
            step.SearchFilterKind, step.SearchDestination, step.SearchMaxSelect, events,
            allowedSubtypes: step.SearchSubtypes.Count > 0 ? step.SearchSubtypes : null,
            maxNumericValue: step.SearchMaxNumericValue,
            requireDifferentNames: step.SearchRequireDifferentNames);

    private static void ExecuteRegrowth(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var card) || card.CurrentZone != Zone.Graveyard) return;
        state.MoveCardZone(card.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Graveyard, Zone.Hand));
    }

    private static void ExecuteFight(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var defender) || defender.CurrentZone != Zone.Battlefield) return;
        var attacker = state.Cards.TryGetValue(item.SourceInstanceId, out var src) && src.CurrentZone == Zone.Battlefield && CardCharacteristicEvaluator.IsCreature(state, src)
            ? src
            : state.Battlefield.Select(state.GetCard).FirstOrDefault(c => c.ControllerId == item.ControllerId && c.InstanceId != defender.InstanceId && CardCharacteristicEvaluator.IsCreature(state, c));
        if (attacker is null) return;

        var atkPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, attacker));
        var defPow = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, defender));
        if (atkPow > 0)
        {
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, attacker, defender.ControllerId, atkPow, isCombatDamage: false);
            defender.DamageMarked += dmg;
            events.Add(new DamageDealtEvent(attacker.InstanceId, defender.InstanceId, dmg, false, false));
        }

        if (defPow > 0)
        {
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, defender, attacker.ControllerId, defPow, isCombatDamage: false);
            attacker.DamageMarked += dmg;
            events.Add(new DamageDealtEvent(defender.InstanceId, attacker.InstanceId, dmg, false, false));
        }
    }

    private static int ResolvePlayerTarget(StackItem item, ScriptStep step)
    {
        if (step.TargetTriggeredPlayer && item.TriggeredPlayerId is int trigPlayer) return trigPlayer;
        return step.TargetKind == TargetKind.Player && item.TargetIds.Count > 0 ? item.TargetIds[0] : item.ControllerId;
    }
}
