using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona el paso de prioridad en orden horario (APNAP) entre jugadores activos.
/// </summary>
public sealed class PriorityManager
{
    public int CountAlivePlayers(GameState state) =>
        state.Players.Count(p => !p.HasLost);

    public int FindNextAlivePlayerIndex(GameState state, int fromIndex)
    {
        var count = state.Players.Count;
        for (var offset = 1; offset <= count; offset++)
        {
            var candidate = (fromIndex + offset) % count;
            if (!state.Players[candidate].HasLost)
            {
                return candidate;
            }
        }

        return fromIndex;
    }

    public void GrantPriorityToActivePlayer(GameState state, List<GameEvent> events)
    {
        var targetIndex = state.Players[state.ActivePlayerIndex].HasLost
            ? FindNextAlivePlayerIndex(state, state.ActivePlayerIndex)
            : state.ActivePlayerIndex;

        state.PriorityPlayerIndex = targetIndex;
        state.ConsecutivePasses = 0;
        events.Add(new PriorityChangedEvent(state.Players[targetIndex].PlayerId));
    }

    public void GrantPriorityToPlayer(GameState state, int playerId, List<GameEvent> events)
    {
        var index = FindPlayerIndex(state, playerId);
        state.PriorityPlayerIndex = index;
        state.ConsecutivePasses = 0;
        events.Add(new PriorityChangedEvent(playerId));
    }

    public void PassPriorityClockwise(GameState state, List<GameEvent> events)
    {
        state.ConsecutivePasses++;
        if (AllAlivePlayersPassed(state))
        {
            return;
        }

        state.PriorityPlayerIndex = FindNextAlivePlayerIndex(state, state.PriorityPlayerIndex);
        events.Add(new PriorityChangedEvent(state.Players[state.PriorityPlayerIndex].PlayerId));
    }

    public bool AllAlivePlayersPassed(GameState state) =>
        state.ConsecutivePasses >= Math.Max(1, CountAlivePlayers(state));

    private static int FindPlayerIndex(GameState state, int playerId)
    {
        for (var i = 0; i < state.Players.Count; i++)
        {
            if (state.Players[i].PlayerId == playerId)
            {
                return i;
            }
        }

        throw new KeyNotFoundException($"No existe jugador con ID {playerId}.");
    }
}
