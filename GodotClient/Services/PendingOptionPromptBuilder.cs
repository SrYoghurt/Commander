using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class PendingOptionPromptBuilder
{
    public static ActionPromptContent Build(PlayerViewState state, PendingOptionChoiceView choice) =>
        new($"{choice.SourceName}: {choice.PromptText}", choice.Options
            .Select((option, index) => new PromptOption(
                option,
                () => new ResolveOptionChoiceAction(state.ViewerPlayerId, choice.ChoiceId, index)))
            .ToArray());
}