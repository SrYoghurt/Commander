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

    public StackResolver(PriorityManager priority)
    {
        _priority = priority ?? throw new ArgumentNullException(nameof(priority));
    }

    public void PutSpellOnStack(GameState state, CastSpellAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.CardInstanceId);
        var sourceZone = card.CurrentZone;

        PaySpellCost(player, card, sourceZone, action.XValue);
        state.MoveCardZone(card.InstanceId, Zone.Stack);
        events.Add(new ZoneChangedEvent(card.InstanceId, sourceZone, Zone.Stack));

        var targets = action.TargetIds ?? [];
        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = player.PlayerId,
            IsSpell = true,
            TargetIds = targets,
            SelectedModes = action.SelectedModes ?? [],
            XValue = action.XValue
        };

        state.Stack.Add(stackItem);
        events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, card.InstanceId, player.PlayerId, targets));
        _priority.GrantPriorityToPlayer(state, player.PlayerId, events);
    }

    public void ResolveTopOfStack(GameState state, List<GameEvent> events)
    {
        if (state.Stack.Count == 0)
        {
            return;
        }

        var topItem = state.Stack[^1];
        state.Stack.RemoveAt(state.Stack.Count - 1);

        if (topItem.IsSpell)
        {
            ResolveSpellCard(state, topItem, events);
        }

        events.Add(new StackItemResolvedEvent(topItem.StackItemId, topItem.SourceInstanceId));
        _priority.GrantPriorityToActivePlayer(state, events);
    }

    private static void PaySpellCost(PlayerState player, CardInstance card, Zone sourceZone, int xValue)
    {
        var cost = ManaCostParser.Parse(card.Definition.ManaCost);
        var tax = sourceZone == Zone.Command ? player.GetCommanderTax(card.InstanceId) : 0;
        if (!ManaPaymentSolver.TryPay(player.ManaPool, cost, tax, xValue))
        {
            throw new InvalidOperationException("El maná validado no pudo descontarse del pool.");
        }

        if (sourceZone == Zone.Command)
        {
            player.IncrementCommanderCastCount(card.InstanceId);
        }
    }

    private static void ResolveSpellCard(GameState state, StackItem topItem, List<GameEvent> events)
    {
        var card = state.GetCard(topItem.SourceInstanceId);
        var entersBattlefield = !CardTypeHelper.IsInstantOrSorcery(card.Definition);
        var destination = entersBattlefield ? Zone.Battlefield : Zone.Graveyard;

        state.MoveCardZone(card.InstanceId, destination);
        if (entersBattlefield)
        {
            card.ControllerId = topItem.ControllerId;
            card.HasSummoningSickness = CardTypeHelper.IsCreature(card.Definition)
                && !CardTypeHelper.HasKeyword(card.Definition, "Haste");
        }

        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Stack, destination));
        if (entersBattlefield)
        {
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, card.Definition.Name, card.ControllerId, card.IsTapped));
        }

        SpellEffectRegistry.TryResolve(state, topItem, card.Definition.Name, events);
    }
}
