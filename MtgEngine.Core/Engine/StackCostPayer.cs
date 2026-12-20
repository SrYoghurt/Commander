using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Ejecuta el pago de costes de hechizos y habilidades activadas (maná, Convoke, Escape, vida, lealtad,
/// sacrificios y descartes) al poner elementos en la pila.
/// </summary>
internal static class StackCostPayer
{
    public static void PaySpellCost(
        GameState state, PlayerState player, CardInstance card, Zone sourceZone, CastSpellAction action, List<GameEvent> events)
    {
        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var alternativeCost = action.CastOption == CastOptionKind.Alternative ? spellDef?.AlternativeCost : null;
        var xLifeCost = GetXLifeCost(spellDef, action.XValue);
        var lifeCosts = (alternativeCost?.LifeCost ?? 0) + xLifeCost;
        var cost = SpellCastOptionResolver.ResolveEffectiveCost(card, spellDef, action.CastOption, action.KickerCount, action.SelectedModes);
        if (sourceZone == Zone.Exile && card.ExilePlayPermission is { FreeCast: true })
        {
            if (lifeCosts > 0) ResourceEffectHandlers.AdjustLife(player, -lifeCosts, events);
            PayAlternativeCostCard(state, action, alternativeCost, events);
            return;
        }

        if (sourceZone == Zone.Exile && card.ExilePlayPermission is { } ep)
        {
            if (!string.IsNullOrWhiteSpace(ep.AlternativeManaCost)) cost = ManaCostParser.Parse(ep.AlternativeManaCost);
            if (ep.SpendManaAsAnyColor) cost = new ManaCost { Generic = cost.ManaValue, XCount = cost.XCount };
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, sourceZone, action.CastOption);
        if (sourceZone == Zone.Library && StaticPermissionRules.CanCastTopLibraryPayingLife(state, player, card))
        {
            var citadelLife = Math.Max(0, (int)card.Definition.ManaValue) + lifeCosts;
            if (citadelLife > 0) ResourceEffectHandlers.AdjustLife(player, -citadelLife, events);
            if (additionalTax > genericReduction && !ManaPaymentSolver.TryPay(player.ManaPool, ManaCost.Zero, additionalTax, 0, genericReduction))
                throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
            return;
        }
        if (spellDef?.AdditionalCost is SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.Delve)
            genericReduction += (spellDef.AdditionalCost == SpellAdditionalCostKind.Delve ? 1 : 2) * (action.AdditionalCostCardIds?.Count ?? 0);
        if (action.CastOption == CastOptionKind.Harmonize && action.AdditionalCostCardId is int harmId)
        {
            var harmCreature = state.GetCard(harmId);
            genericReduction += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, harmCreature));
            harmCreature.IsTapped = true;
            events.Add(new PermanentTappedEvent(harmId, true));
        }
        (cost, genericReduction) = ConvokeRules.ApplyToCost(state, cost, genericReduction, action.ConvokeCreatureIds);
        ConvokeRules.TapConvokedCreatures(state, action.ConvokeCreatureIds, events);
        var restrictedPool = ResolveRestrictedSpellPool(player, card, action.CastOption);
        var availableLife = player.Life - lifeCosts;
        if (action.AutoTap)
            LandAndManaActionExecutor.TryAutoTapForSpell(state, player, cost, additionalTax, action, genericReduction, restrictedPool, availableLife, events);
        var paid = restrictedPool is not null
            ? ManaPaymentSolver.TryPay(player.ManaPool, restrictedPool, cost,
                additionalTax, action.XValue, genericReduction, availableLife, out var lifePaid)
            : ManaPaymentSolver.TryPay(player.ManaPool, cost, additionalTax, action.XValue, genericReduction,
                availableLife, out lifePaid);
        if (!paid)
            throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        var totalLifePaid = lifePaid + lifeCosts;
        if (totalLifePaid > 0) ResourceEffectHandlers.AdjustLife(player, -totalLifePaid, events);
        PayAlternativeCostCard(state, action, alternativeCost, events);
        if (action.CastOption == CastOptionKind.AsForetold) player.UsedAsForetoldThisTurn = true;
        if (action.CastOption == CastOptionKind.OneWithMultiverse) player.UsedOneWithMultiverseThisTurn = true;
        if (sourceZone == Zone.Command) player.IncrementCommanderCastCount(card.InstanceId);
    }

    public static (bool NonlandDiscard, int SacrificedManaValue) PaySpellAdditionalCost(
        GameState state, int? additionalCostCardId, List<GameEvent> events)
    {
        if (additionalCostCardId is not int id || !state.Cards.TryGetValue(id, out var costCard))
            return (false, 0);

        if (costCard.CurrentZone == Zone.Battlefield)
        {
            var mv = (int)costCard.Definition.ManaValue;
            PermanentLifecycleHelper.SacrificePermanent(state, id, events);
            return (false, mv);
        }

        var isNonland = !CardTypeHelper.IsLand(costCard.Definition);
        MoveToGraveyardAsCost(state, id, events);
        return (isNonland, 0);
    }

    public static void PayEscapeCostCards(GameState state, IReadOnlyList<int>? costCardIds, List<GameEvent> events)
    {
        if (costCardIds is null) return;
        foreach (var id in costCardIds)
        {
            var fromZone = state.GetCard(id).CurrentZone;
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, fromZone, Zone.Exile));
        }
    }

    public static void ExileAdditionalCostCards(GameState state, IReadOnlyList<int>? costCardIds, List<GameEvent> events)
    {
        if (costCardIds is null) return;
        foreach (var id in costCardIds)
        {
            var fromZone = state.GetCard(id).CurrentZone;
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, fromZone, Zone.Exile));
        }
    }

    private static void PayAlternativeCostCard(
        GameState state, CastSpellAction action,
        SpellAlternativeCostDefinition? cost, List<GameEvent> events)
    {
        if (cost is null) return;
        var cardIds = action.AlternativeCostCardIds
            ?? (action.AlternativeCostCardId is int singleId ? [singleId] : []);
        foreach (var id in cardIds)
        {
            if (cost.CardPaymentKind == SpellAlternativeCostCardPaymentKind.SacrificeCreature)
            {
                PermanentLifecycleHelper.SacrificePermanent(state, id, events);
                continue;
            }

            var destination = cost.CardPaymentKind switch
            {
                SpellAlternativeCostCardPaymentKind.ExileFromHand => Zone.Exile,
                SpellAlternativeCostCardPaymentKind.ReturnToHand => Zone.Hand,
                _ => (Zone?)null
            };
            if (destination is not Zone toZone) continue;
            var fromZone = state.GetCard(id).CurrentZone;
            state.MoveCardZone(id, toZone);
            events.Add(new ZoneChangedEvent(id, fromZone, toZone));
        }
    }

    private static int GetXLifeCost(SpellEffectDefinition? spellDef, int xValue) =>
        (int)Math.Min(int.MaxValue, (long)Math.Max(0, spellDef?.LifeCostPerX ?? 0) * Math.Max(0, xValue));

    public static void PayAbilityCosts(
        GameState state, PlayerState player, CardInstance card, ActivatedAbilityDefinition ability,
        IReadOnlyList<int>? costCardIds, int xValue, List<GameEvent> events)
    {
        if (!string.IsNullOrWhiteSpace(ability.ManaCost))
        {
            var cost = ManaCostParser.Parse(ability.ManaCost);
            if (!ManaPaymentSolver.TryPay(player.ManaPool, cost))
                throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        }

        if (ability.CounterCostType is { } counterType && ability.CounterCostAmount > 0)
        {
            var remaining = card.Counters.GetValueOrDefault(counterType) - ability.CounterCostAmount;
            if (remaining > 0) card.Counters[counterType] = remaining;
            else card.Counters.Remove(counterType);
        }

        if (ability.RequiresTap) { card.IsTapped = true; events.Add(new PermanentTappedEvent(card.InstanceId, true)); }
        if (ability.LifeCost > 0) ResourceEffectHandlers.AdjustLife(player, -ability.LifeCost, events);
        if (ability.OncePerTurn) card.HasActivatedOncePerTurnAbility = true;
        if (CardFaceHelper.IsPlaneswalker(card))
        {
            var delta = ability.IsVariableLoyaltyX ? -xValue : ability.LoyaltyDelta;
            card.LoyaltyActivationsThisTurn++;
            card.Counters[CounterType.Loyalty] = Math.Max(0, card.Counters.GetValueOrDefault(CounterType.Loyalty, 0) + delta);
            if (delta > 0) events.Add(new CountersAddedEvent(card.InstanceId, player.PlayerId, CounterType.Loyalty, delta));
        }

        if (ability.SacrificeSelf)
            PermanentLifecycleHelper.SacrificePermanent(state, card.InstanceId, events);
        else if (ability.ExileSelf)
        {
            state.MoveCardZone(card.InstanceId, Zone.Exile);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Battlefield, Zone.Exile));
        }
        else if (ability.ReturnSelfToHand)
        {
            state.MoveCardZone(card.InstanceId, Zone.Hand);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Battlefield, Zone.Hand));
        }

        if (costCardIds is null) return;
        if (ability.TapControlledCreatureCost || ability.TapControlledTypeCost is not null)
        {
            foreach (var costId in costCardIds)
            {
                state.GetCard(costId).IsTapped = true;
                events.Add(new PermanentTappedEvent(costId, true));
            }
            return;
        }
        if (ability.ForageCost)
        {
            if (costCardIds.Count == 1)
                PermanentLifecycleHelper.SacrificePermanent(state, costCardIds[0], events);
            else
                foreach (var costId in costCardIds)
                {
                    state.MoveCardZone(costId, Zone.Exile);
                    events.Add(new ZoneChangedEvent(costId, Zone.Graveyard, Zone.Exile));
                }
            return;
        }

        if (!string.IsNullOrWhiteSpace(ability.SacrificeControlledType))
        {
            PermanentLifecycleHelper.SacrificePermanents(state, costCardIds, events);
            return;
        }

        if (ability.ExileFromOwnGraveyardTypes is { Length: > 0 })
        {
            foreach (var costId in costCardIds)
            {
                state.MoveCardZone(costId, Zone.Exile);
                events.Add(new ZoneChangedEvent(costId, Zone.Graveyard, Zone.Exile));
            }
            return;
        }

        foreach (var costId in costCardIds) MoveToGraveyardAsCost(state, costId, events);
    }

    private static ManaPool? ResolveRestrictedSpellPool(PlayerState player, CardInstance card, CastOptionKind option)
    {
        if (option is CastOptionKind.Adventure or CastOptionKind.RoomBackHalf or CastOptionKind.BackFace) return null;
        if (CardTypeHelper.HasType(card.Definition, "Planeswalker") && player.PlaneswalkerSpellManaPool.Total > 0)
            return player.PlaneswalkerSpellManaPool;
        if (CardTypeHelper.IsLegendary(card.Definition) && player.LegendarySpellManaPool.Total > 0)
            return player.LegendarySpellManaPool;
        if (CardTypeHelper.HasType(card.Definition, "Artifact") && player.ArtifactSpellManaPool.Total > 0)
            return player.ArtifactSpellManaPool;
        return CardTypeHelper.IsCreature(card.Definition) ? player.CreatureSpellManaPool : null;
    }

    public static void MoveToGraveyardAsCost(GameState state, int cardId, List<GameEvent> events)
    {
        var fromZone = state.GetCard(cardId).CurrentZone;
        state.MoveCardZone(cardId, Zone.Graveyard);
        events.Add(new ZoneChangedEvent(cardId, fromZone, Zone.Graveyard));
    }
}
