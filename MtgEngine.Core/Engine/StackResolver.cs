using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona la entrada y resolución LIFO de hechizos/habilidades en la pila.
/// </summary>
public sealed class StackResolver
{
    private readonly PriorityManager _priority;

    public StackResolver(PriorityManager priority) =>
        _priority = priority ?? throw new ArgumentNullException(nameof(priority));

    public void PutSpellOnStack(GameState state, CastSpellAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.CardInstanceId);
        var sourceZone = card.CurrentZone;

        var manaBefore = player.ManaPool.Total;
        PaySpellCost(state, player, card, sourceZone, action, events);
        var noManaSpent = player.ManaPool.Total == manaBefore;
        var (nonlandDiscard, sacMv) = action.CastOption == CastOptionKind.Escape
            ? (false, 0)
            : PaySpellAdditionalCost(state, action.AdditionalCostCardId, events);
        if (action.CastOption == CastOptionKind.Escape)
            PayEscapeCostCards(state, action.AdditionalCostCardIds, events);
        player.SpellsCastThisTurn++;
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition)) player.InstantSorceryCastThisTurn++;
        if (CardTypeHelper.HasColor(card.Definition, "U") || CardTypeHelper.HasColor(card.Definition, "B"))
            player.CastBlueOrBlackSpellThisTurn = true;

        state.MoveCardZone(card.InstanceId, Zone.Stack);
        events.Add(new ZoneChangedEvent(card.InstanceId, sourceZone, Zone.Stack));

        var targets = action.TargetIds ?? [];
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = player.PlayerId,
            IsSpell = true,
            SacrificedManaValue = sacMv,
            DiscardedNonlandCard = nonlandDiscard,
            TargetIds = targets,
            SelectedModes = action.SelectedModes ?? [],
            XValue = action.XValue,
            CastOption = action.CastOption,
            KickerCount = action.KickerCount,
            ConvokedCreatureIds = action.ConvokeCreatureIds ?? [],
            GiftRecipientPlayerId = action.CastOption == CastOptionKind.Gift ? action.GiftRecipientPlayerId : null
        };

        state.Stack.Add(stackItem);
        events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, targets, sourceZone, noManaSpent));
        _priority.GrantPriorityToPlayer(state, player.PlayerId, events);
    }

    public void PutAbilityOnStack(GameState state, ActivateAbilityAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.PermanentId);
        var ability = ActivatedAbilityRegistry.GetAbility(card, action.AbilityIndex)
            ?? throw new InvalidOperationException("Habilidad activada no encontrada.");

        PayAbilityCosts(state, player, card, ability, action.CostCardIds, action.XValue, events);

        var targets = action.TargetIds ?? [];
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = player.PlayerId,
            IsSpell = false,
            AbilityIndex = ability.Index,
            DisplayLabel = $"{CardFaceHelper.GetName(card)}: {ability.Label}",
            TargetIds = targets,
            XValue = action.XValue
        };

        if (ability.IsManaAbility) { ability.Resolve?.Invoke(state, stackItem, action.ManaChoice, events); state.ConsecutivePasses = 0; return; }

        state.Stack.Add(stackItem);
        events.Add(new AbilityActivatedEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, ability.Label, targets));
        _priority.GrantPriorityToPlayer(state, player.PlayerId, events);
    }

    public void PutHandAbilityOnStack(GameState state, ActivateHandAbilityAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.CardInstanceId);
        var ability = HandAbilityRegistry.GetAbility(card.Definition, action.AbilityIndex)
            ?? throw new InvalidOperationException("Habilidad de mano no encontrada.");

        if (!string.IsNullOrWhiteSpace(ability.ManaCost))
        {
            var reduction = HandAbilityRegistry.GetGenericCostReduction(state, player.PlayerId, card.Definition);
            if (!ManaPaymentSolver.TryPay(player.ManaPool, ManaCostParser.Parse(ability.ManaCost), genericReduction: reduction))
                throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        }

        var destZone = ability.ExileSelf ? Zone.Exile : Zone.Graveyard;
        state.MoveCardZone(card.InstanceId, destZone);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Hand, destZone));

        var targets = action.TargetIds ?? [];
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = player.PlayerId,
            IsSpell = false,
            IsHandAbility = true,
            AbilityIndex = ability.Index,
            DisplayLabel = $"{card.Definition.Name}: {ability.Label}",
            TargetIds = targets
        };
        if (ability.IsManaAbility) { ability.Resolve?.Invoke(state, stackItem, null, events); state.ConsecutivePasses = 0; return; }

        state.Stack.Add(stackItem);
        events.Add(new AbilityActivatedEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, ability.Label, targets));
        _priority.GrantPriorityToPlayer(state, player.PlayerId, events);
    }

    public void ResolveTopOfStack(GameState state, List<GameEvent> events)
    {
        if (state.Stack.Count == 0) return;
        var topItem = state.Stack[^1];
        state.Stack.RemoveAt(state.Stack.Count - 1);

        if (topItem.IsSpell) ResolveSpellCard(state, topItem, events);
        else if (topItem.TriggerKey is string triggerKey && !EmblemRules.TryResolveTrigger(state, topItem, events))
            TriggerRegistry.FindByKey(triggerKey)?.Resolve(state, topItem, events);
        else if (topItem.IsHandAbility) HandAbilityRegistry.TryResolve(state, topItem, state.GetCard(topItem.SourceInstanceId).Definition, events);
        else if (topItem.AbilityIndex is not null) ActivatedAbilityRegistry.TryResolve(state, topItem, state.GetCard(topItem.SourceInstanceId), null, events);

        events.Add(new StackItemResolvedEvent(topItem.StackItemId, topItem.SourceInstanceId));
        _priority.GrantPriorityToActivePlayer(state, events);
    }

    private static (bool NonlandDiscard, int SacrificedManaValue) PaySpellAdditionalCost(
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

    private static void PayEscapeCostCards(GameState state, IReadOnlyList<int>? costCardIds, List<GameEvent> events)
    {
        if (costCardIds is null) return;
        foreach (var id in costCardIds)
        {
            var fromZone = state.GetCard(id).CurrentZone;
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, fromZone, Zone.Exile));
        }
    }

    /// <summary>
    /// Descarta/mueve al cementerio una carta pagada como coste, emitiendo su zona de origen real.
    /// </summary>
    private static void MoveToGraveyardAsCost(GameState state, int cardId, List<GameEvent> events)
    {
        var fromZone = state.GetCard(cardId).CurrentZone;
        state.MoveCardZone(cardId, Zone.Graveyard);
        events.Add(new ZoneChangedEvent(cardId, fromZone, Zone.Graveyard));
    }

    private static void PayAbilityCosts(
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

        if (ability.SacrificeSelf) PermanentLifecycleHelper.SacrificePermanent(state, card.InstanceId, events);
        if (costCardIds is null) return;
        foreach (var costId in costCardIds)
        {
            if (!string.IsNullOrWhiteSpace(ability.SacrificeControlledType)) PermanentLifecycleHelper.SacrificePermanent(state, costId, events);
            else MoveToGraveyardAsCost(state, costId, events);
        }
    }

    private static void PaySpellCost(GameState state, PlayerState player, CardInstance card, Zone sourceZone, CastSpellAction action, List<GameEvent> events)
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
        if (!ManaPaymentSolver.TryPay(player.ManaPool, cost, additionalTax, action.XValue, genericReduction, player.Life, out var lifePaid))
            throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        if (lifePaid > 0) ResourceEffectHandlers.AdjustLife(player, -lifePaid, events);
        if (sourceZone == Zone.Command) player.IncrementCommanderCastCount(card.InstanceId);
    }

    private static void ResolveSpellCard(GameState state, StackItem topItem, List<GameEvent> events)
    {
        var card = state.GetCard(topItem.SourceInstanceId);
        if (topItem.IsCopy) { SpellEffectRegistry.TryResolve(state, topItem, card.Definition.Name, events); return; }
        if (AuraRules.IsAura(card.Definition)) { AuraRules.ResolveAuraSpell(state, topItem, card, events); return; }

        var entersBattlefield = !CardTypeHelper.IsInstantOrSorcery(card.Definition);
        var exilesSelf = topItem.CastOption is CastOptionKind.Flashback or CastOptionKind.Escape
            || SpellEffectRegistry.GetDefinition(card.Definition.Name)?.ExileOnResolve == true;
        var destination = entersBattlefield ? Zone.Battlefield : (exilesSelf ? Zone.Exile : Zone.Graveyard);

        state.MoveCardZone(card.InstanceId, destination);
        if (entersBattlefield)
        {
            card.ControllerId = topItem.ControllerId;
            card.KickedTimes = topItem.CastOption == CastOptionKind.Kicker ? topItem.KickerCount : 0;
            card.PromisedGiftRecipientPlayerId = topItem.GiftRecipientPlayerId;
            card.HasSummoningSickness = CardTypeHelper.IsCreature(card.Definition) && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
            PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, topItem.XValue, state);
        }

        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Stack, destination));
        if (entersBattlefield) events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, card.Definition.Name, card.ControllerId, card.IsTapped));
        SpellEffectRegistry.TryResolve(state, topItem, card.Definition.Name, events);
    }
}
