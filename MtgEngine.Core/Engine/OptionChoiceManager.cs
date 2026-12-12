using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static class OptionChoiceManager
{
    public static void Queue(
        GameState state,
        int chooserId,
        string sourceName,
        string promptText,
        IReadOnlyList<string> options,
        OptionChoiceContinuation continuation,
        List<GameEvent> events)
    {
        if (options.Count == 0) return;
        if (options.Count == 1)
        {
            OptionChoiceContinuations.Run(state, continuation, options, 0, events);
            return;
        }

        state.PendingOptionChoices.Add(new PendingOptionChoice(
            state.AllocateChoiceId(), chooserId, sourceName, promptText, options.ToArray(), continuation));
    }

    public static string? Validate(GameState state, ResolveOptionChoiceAction action)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId);
        if (pending is null) return "No existe una elección de opciones pendiente para este jugador.";
        return action.SelectedOptionIndex >= 0 && action.SelectedOptionIndex < pending.Options.Count
            ? null
            : "La opción seleccionada no es válida.";
    }

    public static void Execute(GameState state, ResolveOptionChoiceAction action, List<GameEvent> events)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId)
            ?? throw new InvalidOperationException("Elección de opciones pendiente inexistente.");
        state.PendingOptionChoices.Remove(pending);
        OptionChoiceContinuations.Run(state, pending.Continuation, pending.Options, action.SelectedOptionIndex, events);
    }

    private static PendingOptionChoice? Find(GameState state, int choiceId, int playerId) =>
        state.PendingOptionChoices.FirstOrDefault(choice => choice.ChoiceId == choiceId && choice.PlayerId == playerId);
}