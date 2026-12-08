using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Coordina selecciones locales temporales (combate, mulligan, color de maná y objetivos).
/// </summary>
public sealed class TableInteractionController
{
    public TableCombatSelection Combat { get; } = new();
    public TableMulliganSelection Mulligan { get; } = new();
    public TableActionPromptState Prompts { get; } = new();

    public void Sync(PlayerViewState state)
    {
        Combat.SyncStep(state.CurrentStep);
        Mulligan.Sync(state);
        Prompts.Sync(state);
    }

    public IReadOnlySet<int> GetBattlefieldSelectedIds() => Combat.GetSelectedIds();
    public IReadOnlySet<int> GetHandSelectedIds() => Mulligan.GetSelectedIds();

    public bool TryHandleLocalCardClick(PlayerViewState state, CardView card, out PlayerAction? action)
    {
        action = null;
        if (TryHandlePendingTargetChoice(state, card, out action)) return true;
        if (Mulligan.TryHandleLocalClick(state, card)) return true;
        if (Prompts.IsWaitingForCardTarget
            && Prompts.TryResolveCardClick(state, card, out action)) return true;
        if (Combat.TryHandleLocalClick(state, card)) return true;
        if (Prompts.TryResolveCardClick(state, card, out action)) return true;
        action = TableCardActionResolver.ResolveCardClick(state, card);
        return false;
    }

    public bool TryHandleOpponentCardClick(PlayerViewState state, CardView card, out PlayerAction? action)
    {
        action = null;
        if (TryHandlePendingTargetChoice(state, card, out action)) return true;
        if (Combat.TryAssignAttackerPlaneswalker(state, card)) return true;
        if (Combat.TryAssignBlockerTarget(state, card)) return true;

        return Prompts.IsWaitingForCardTarget
            && Prompts.TryResolveCardClick(state, card, out action);
    }

    private static bool TryHandlePendingTargetChoice(PlayerViewState state, CardView card, out PlayerAction? action)
    {
        action = null;
        if (state.PendingTargetChoice is not { } tc) return false;
        if (tc.EligibleCardIds.Contains(card.InstanceId))
            action = new ResolveTargetChoiceAction(state.ViewerPlayerId, tc.ChoiceId, card.InstanceId, TargetIsPlayer: false);
        return true;
    }
}
