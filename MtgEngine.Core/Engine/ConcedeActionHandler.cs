using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Ejecuta la concesión inmediata de un jugador (CR 104.3a) limpiando sus objetos de mesa y pila.
/// </summary>
public static class ConcedeActionHandler
{
    public static void Execute(GameState state, PriorityManager priority, ConcedeAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        if (player.HasLost)
        {
            return;
        }

        player.HasLost = true;
        events.Add(new PlayerLostEvent(player.PlayerId, "Concedió la partida"));

        state.PendingCommanderReplacements.RemoveAll(p => p.PlayerId == player.PlayerId);
        state.PendingLibrarySearches.RemoveAll(s => s.PlayerId == player.PlayerId);
        state.PendingCardChoices.RemoveAll(c => c.PlayerId == player.PlayerId);
        state.PendingTargetChoices.RemoveAll(t => t.PlayerId == player.PlayerId);
        state.Stack.RemoveAll(item => item.ControllerId == player.PlayerId);

        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var card = state.GetCard(permanentId);
            if (card.OwnerId == player.PlayerId)
            {
                state.MoveCardZone(permanentId, Zone.Exile);
                events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Exile));
            }
            else if (card.ControllerId == player.PlayerId)
            {
                card.ControllerId = card.OwnerId;
            }
        }

        if (priority.CountAlivePlayers(state) <= 1)
        {
            return;
        }

        if (state.Players[state.PriorityPlayerIndex].PlayerId == player.PlayerId)
        {
            state.PriorityPlayerIndex = priority.FindNextAlivePlayerIndex(state, state.PriorityPlayerIndex);
            events.Add(new PriorityChangedEvent(state.Players[state.PriorityPlayerIndex].PlayerId));
        }

        if (state.Players[state.ActivePlayerIndex].PlayerId == player.PlayerId)
        {
            state.ActivePlayerIndex = priority.FindNextAlivePlayerIndex(state, state.ActivePlayerIndex);
        }
    }
}
