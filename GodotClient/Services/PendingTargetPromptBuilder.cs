using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Construye el título y botones de acción para elecciones de objetivo pendientes (jugadores, pila o cementerio).
/// </summary>
public static class PendingTargetPromptBuilder
{
    public static ActionPromptContent Build(PlayerViewState state, PendingTargetChoiceView tc)
    {
        var isNonBoardTarget = tc.TargetKind is TargetKind.SpellOnStack
            or TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard;
        var cardHint = !isNonBoardTarget && tc.EligibleCardIds.Count > 0
            ? " (o haz clic en un objetivo en mesa)"
            : string.Empty;

        var options = new List<PromptOption>();
        foreach (var playerId in tc.EligiblePlayerIds)
        {
            var player = state.Players.FirstOrDefault(p => p.PlayerId == playerId);
            if (player is null) continue;
            var label = player.PlayerId == state.ViewerPlayerId ? $"Yo ({player.Name})" : player.Name;
            var captured = player.PlayerId;
            options.Add(new PromptOption(label, () => new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, captured, TargetIsPlayer: true)));
        }

        if (isNonBoardTarget)
        {
            foreach (var id in tc.EligibleCardIds)
            {
                var captured = id;
                var label = tc.TargetKind == TargetKind.SpellOnStack
                    ? state.Stack.FirstOrDefault(s => s.StackItemId == id)?.CardName ?? $"Hechizo #{id}"
                    : state.Players.SelectMany(p => p.Graveyard).FirstOrDefault(c => c.InstanceId == id)?.Name ?? $"Carta #{id}";
                options.Add(new PromptOption(label, () => new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, captured, TargetIsPlayer: false)));
            }
        }

        if (tc.IsOptional)
            options.Add(new PromptOption("No elegir", () => new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, null, TargetIsPlayer: true)));

        return new ActionPromptContent($"{tc.SourceName}: {tc.PromptText}{cardHint}", options);
    }
}
