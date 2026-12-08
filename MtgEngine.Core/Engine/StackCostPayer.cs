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
        var cost = SpellCastOptionResolver.ResolveEffectiveCost(card, spellDef, action.CastOption, action.KickerCount, action.SelectedModes);
        if (sourceZone == Zone.Exile && card.ExilePlayPermission is { } ep)
        {
            if (ep.FreeCast) return;
            if (ep.SpendManaAsAnyColor) cost = new ManaCost { Generic = cost.ManaValue, XCount = cost.XCount };
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, sourceZone);
        (cost, genericReduction) = ConvokeRules.ApplyToCost(state, cost, genericReduction, action.ConvokeCreatureIds);
        ConvokeRules.TapConvokedCreatures(state, action.ConvokeCreatureIds, events);
        var paid = action.CastOption is not (CastOptionKind.Adventure or CastOptionKind.RoomBackHalf)
            && CardTypeHelper.IsCreature(card.Definition)
                ? ManaPaymentSolver.TryPay(player.ManaPool, player.CreatureSpellManaPool, cost,
                    additionalTax, action.XValue, genericReduction, player.Life, out var lifePaid)
                : ManaPaymentSolver.TryPay(player.ManaPool, cost, additionalTax, action.XValue, genericReduction, player.Life, out lifePaid);
        if (!paid)
            throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        if (lifePaid > 0) ResourceEffectHandlers.AdjustLife(player, -lifePaid, events);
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

        if (ability.RequiresTap) { card.IsTapped = true; events.Add(new PermanentTappedEvent(card.InstanceId, true)); }
        if (ability.LifeCost > 0) ResourceEffectHandlers.AdjustLife(player, -ability.LifeCost, events);
        if (ability.OncePerTurn) card.HasActivatedOncePerTurnAbility = true;
        if (CardFaceHelper.IsPlaneswalker(card))
        {
            var delta = ability.IsVariableLoyaltyX ? -xValue : ability.LoyaltyDelta;
            card.HasActivatedLoyaltyAbilityThisTurn = true;
            card.Counters[CounterType.Loyalty] = Math.Max(0, card.Counters.GetValueOrDefault(CounterType.Loyalty, 0) + delta);
            if (delta > 0) events.Add(new CountersAddedEvent(card.InstanceId, player.PlayerId, CounterType.Loyalty, delta));
        }

        if (ability.SacrificeSelf)
        {
            PermanentLifecycleHelper.SacrificePermanent(state, card.InstanceId, events);
        }

        if (costCardIds is null) return;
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

        foreach (var costId in costCardIds) MoveToGraveyardAsCost(state, costId, events);
    }

    public static void MoveToGraveyardAsCost(GameState state, int cardId, List<GameEvent> events)
    {
        var fromZone = state.GetCard(cardId).CurrentZone;
        state.MoveCardZone(cardId, Zone.Graveyard);
        events.Add(new ZoneChangedEvent(cardId, fromZone, Zone.Graveyard));
    }
}
