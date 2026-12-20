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
        var wasCastOutsideSorceryWindow = !ActionValidator.IsSorceryWindow(state, player.PlayerId);

        var manaBefore = player.ManaPool.Total + player.CreatureSpellManaPool.Total + player.ArtifactSpellManaPool.Total;
        StackCostPayer.PaySpellCost(state, player, card, sourceZone, action, events);
        var manaSpent = Math.Max(0, manaBefore - (player.ManaPool.Total + player.CreatureSpellManaPool.Total + player.ArtifactSpellManaPool.Total));
        var noManaSpent = manaSpent == 0;
        if (manaSpent > 0)
        {
            var prevSpent = player.ManaSpentOnSpellsThisTurn;
            player.ManaSpentOnSpellsThisTurn = prevSpent + manaSpent;
            events.Add(new ManaExpendedEvent(player.PlayerId, prevSpent, player.ManaSpentOnSpellsThisTurn));
            TryTriggerPathOfAncestryScry(state, player, card, events);
        }
        if (action.CastOption == CastOptionKind.ExplorationBroodship)
            StaticPermissionRules.MarkExplorationBroodshipCastUsed(state, player.PlayerId);
        var (nonlandDiscard, sacMv) = action.CastOption is CastOptionKind.Escape or CastOptionKind.Harmonize
            ? (false, 0)
            : StackCostPayer.PaySpellAdditionalCost(state, action.AdditionalCostCardId, events);
        if (action.CastOption == CastOptionKind.Escape)
            StackCostPayer.PayEscapeCostCards(state, action.AdditionalCostCardIds, events);
        else if (SpellEffectRegistry.GetDefinition(card.Definition.Name)?.AdditionalCost
            is SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.ExileSixFromGraveyard or SpellAdditionalCostKind.Delve)
            StackCostPayer.ExileAdditionalCostCards(state, action.AdditionalCostCardIds, events);
        player.SpellsCastThisTurn++;
        if (!CardTypeHelper.IsCreature(card.Definition)) { player.NoncreatureSpellsCastThisTurn++; foreach (var t in card.Definition.Types) if (!player.NoncreatureSpellTypesCastThisTurn.Contains(t, StringComparer.OrdinalIgnoreCase)) player.NoncreatureSpellTypesCastThisTurn.Add(t); }
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition)) { player.InstantSorceryCastThisTurn++; state.TotalInstantSorceryCastThisTurn++; }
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
            WasCastOutsideSorceryWindow = wasCastOutsideSorceryWindow,
            SacrificedManaValue = sacMv,
            DiscardedNonlandCard = nonlandDiscard,
            TargetIds = targets,
            SelectedModes = action.SelectedModes ?? [],
            XValue = action.XValue,
            ManaSpent = manaSpent,
            CastOption = action.CastOption,
            KickerCount = action.KickerCount,
            ConvokedCreatureIds = action.ConvokeCreatureIds ?? [],
            GiftRecipientPlayerId = action.CastOption == CastOptionKind.Gift ? action.GiftRecipientPlayerId : null,
            CastFromZone = sourceZone
        };
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition))
            player.MaxInstantSorceryManaValueThisTurn = Math.Max(player.MaxInstantSorceryManaValueThisTurn,
                (int)card.Definition.ManaValue + action.XValue);

        state.Stack.Add(stackItem);
        events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, targets, sourceZone, noManaSpent));
        StackManipulationRules.ConsumePendingSpellCopies(state, stackItem, events);
        _priority.GrantPriorityToPlayer(state, player.PlayerId, events);
    }

    public void PutAbilityOnStack(GameState state, ActivateAbilityAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.PermanentId);
        var ability = ActivatedAbilityRegistry.GetAbility(state, card, action.AbilityIndex)
            ?? throw new InvalidOperationException("Habilidad activada no encontrada.");

        var sacrificedPower = CaptureSacrificedPower(state, ability, action.CostCardIds);
        StackCostPayer.PayAbilityCosts(state, player, card, ability, action.CostCardIds, action.XValue, events);

        var targets = action.TargetIds ?? [];
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = player.PlayerId,
            IsSpell = false,
            AbilityIndex = ability.Index,
            IsGrantedFoodAbility = ability.IsGrantedFoodAbility,
            DisplayLabel = $"{CardFaceHelper.GetName(card)}: {ability.Label}",
            TargetIds = targets,
            XValue = action.XValue,
            ManaChoice = action.ManaChoice,
            SacrificedPower = sacrificedPower
        };

        if (ability.IsManaAbility)
        {
            if (ability.ResolveManaChoices is not null)
                ability.ResolveManaChoices(state, stackItem, action.ManaChoices ?? [], events);
            else
                ability.Resolve?.Invoke(state, stackItem, action.ManaChoice, events);
            state.ConsecutivePasses = 0;
            return;
        }

        state.Stack.Add(stackItem);
        events.Add(new AbilityActivatedEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, ability.Label, targets));
        StackManipulationRules.ConsumePendingLoyaltyCopies(state, stackItem, events);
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

        var sourceZone = card.CurrentZone;
        var destZone = ability.ExileSelf ? Zone.Exile : Zone.Graveyard;
        state.MoveCardZone(card.InstanceId, destZone);
        events.Add(new ZoneChangedEvent(card.InstanceId, sourceZone, destZone));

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
        StackManipulationRules.ConsumePendingLoyaltyCopies(state, stackItem, events);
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
        else if (topItem.AbilityIndex is not null) ActivatedAbilityRegistry.TryResolve(state, topItem, state.GetCard(topItem.SourceInstanceId), topItem.ManaChoice, events);

        events.Add(new StackItemResolvedEvent(topItem.StackItemId, topItem.SourceInstanceId));
        _priority.GrantPriorityToActivePlayer(state, events);
    }

    private static void ResolveSpellCard(GameState state, StackItem topItem, List<GameEvent> events)
    {
        var card = state.GetCard(topItem.SourceInstanceId);
        if (topItem.IsCopy) { SpellEffectRegistry.TryResolve(state, topItem, card.Definition.Name, events); return; }
        if (topItem.CastOption == CastOptionKind.Adventure) { SplitAndSpecialMechanicsRules.ResolveAdventureSpell(state, topItem, card, events); return; }
        if (AuraRules.IsAura(card.Definition)) { AuraRules.ResolveAuraSpell(state, topItem, card, events); return; }

        var isBackFaceSpell = topItem.CastOption == CastOptionKind.BackFace && card.Definition.BackFace is not null;
        var entersBattlefield = isBackFaceSpell
            ? !card.Definition.BackFace!.Types.Any(t => t.Equals("Instant", StringComparison.OrdinalIgnoreCase) || t.Equals("Sorcery", StringComparison.OrdinalIgnoreCase))
            : !CardTypeHelper.IsInstantOrSorcery(card.Definition);
        var goliathExile = !entersBattlefield && topItem.CastFromZone == Zone.Hand && CardTypeHelper.IsInstantOrSorcery(card.Definition)
            && MultiverseCompletionPermanentRules.ControlsCard(state, topItem.ControllerId, "Goliath Daydreamer");
        var exilesSelf = goliathExile || topItem.CastOption is CastOptionKind.Flashback or CastOptionKind.Escape or CastOptionKind.Harmonize
            || SpellEffectRegistry.GetDefinition(card.Definition.Name)?.ExileOnResolve == true;
        var destination = entersBattlefield ? Zone.Battlefield : (exilesSelf ? Zone.Exile : Zone.Graveyard);

        state.MoveCardZone(card.InstanceId, destination);
        if (goliathExile) PermanentLifecycleHelper.AddCounters(card, topItem.ControllerId, CounterType.Dream, 1, events);
        if (entersBattlefield)
        {
            card.ControllerId = topItem.ControllerId;
            card.IsTransformed = isBackFaceSpell;
            card.SacrificeAtNextCleanup = topItem.WasCastOutsideSorceryWindow
                && CardTypeHelper.RequiresSacrificeAtNextCleanupIfCastOutsideSorceryTiming(card.Definition);
            card.KickedTimes = topItem.CastOption == CastOptionKind.Kicker ? topItem.KickerCount : 0;
            card.PromisedGiftRecipientPlayerId = topItem.GiftRecipientPlayerId;
            BelloCastOptionRules.ApplyOnSpellEnterBattlefield(card, topItem.CastOption);
            card.HasSummoningSickness = CardFaceHelper.IsCreature(card) && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
            PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, topItem.XValue, state);
        }

        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Stack, destination));
        if (entersBattlefield)
        {
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped));
            SplitAndSpecialMechanicsRules.OnRoomEnteredBattlefield(state, card, topItem.CastOption, events);
        }
        SpellEffectRegistry.TryResolve(state, topItem, card.Definition.Name, events);
    }

    private static void TryTriggerPathOfAncestryScry(
        GameState state, PlayerState player, CardInstance spell, List<GameEvent> events)
    {
        if (!player.PathOfAncestryManaActive) return;
        player.PathOfAncestryManaActive = false;
        if (!CardTypeHelper.IsCreature(spell.Definition)) return;
        var sharesType = player.CommanderIds.Any(cmdId =>
            state.Cards.TryGetValue(cmdId, out var cmd)
            && cmd.Definition.Subtypes.Any(st => spell.Definition.Subtypes.Contains(st, StringComparer.OrdinalIgnoreCase)));
        if (sharesType)
            CardChoiceManager.QueueScry(state, player.PlayerId, "Path of Ancestry", 1, events);
    }

    private static int CaptureSacrificedPower(
        GameState state, ActivatedAbilityDefinition ability, IReadOnlyList<int>? costCardIds)
    {
        if (costCardIds is null || costCardIds.Count == 0 || string.IsNullOrWhiteSpace(ability.SacrificeControlledType))
            return 0;
        if (!state.Cards.TryGetValue(costCardIds[0], out var card) || card.CurrentZone != Zone.Battlefield)
            return 0;
        return Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, card));
    }
}
