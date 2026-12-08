using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal static class DelayedEffectRules
{
    public static IEnumerable<int> GetEndStepSourceIds(GameState state, GameEvent gameEvent)
    {
        if (gameEvent is not PhaseChangedEvent { Step: TurnStep.EndStep }) yield break;
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        foreach (var sourceId in state.PendingDelayedEffects.Where(effect =>
                     effect.ControllerId == activePlayerId && effect.CreatedOnTurnNumber <= state.TurnNumber)
                     .Select(effect => effect.SourceInstanceId).Distinct())
            yield return sourceId;
    }

    public static void ConsumeAtEndStep(GameState state, GameEvent gameEvent)
    {
        if (gameEvent is not PhaseChangedEvent { Step: TurnStep.EndStep }) return;
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        state.PendingDelayedEffects.RemoveAll(effect =>
            effect.ControllerId == activePlayerId && effect.CreatedOnTurnNumber <= state.TurnNumber);
    }
}