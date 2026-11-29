using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Administra la selección temporal de atacantes y bloqueadores en la UI antes de enviar la acción al Host.
/// </summary>
public sealed class TableCombatSelection
{
    private readonly Dictionary<int, int> _pendingAttackers = [];
    private readonly Dictionary<int, int> _pendingBlockers = [];
    private int? _selectedBlockerId;

    public void SyncStep(TurnStep step)
    {
        if (step != TurnStep.DeclareAttackers) _pendingAttackers.Clear();
        if (step != TurnStep.DeclareBlockers) { _pendingBlockers.Clear(); _selectedBlockerId = null; }
    }

    public int GetPendingCount(TurnStep step) =>
        step == TurnStep.DeclareAttackers ? _pendingAttackers.Count : _pendingBlockers.Count;

    public IReadOnlySet<int> GetSelectedIds()
    {
        var ids = _pendingAttackers.Keys.Concat(_pendingBlockers.Keys).ToHashSet();
        if (_selectedBlockerId is int blockerId) ids.Add(blockerId);
        return ids;
    }

    public bool TryHandleLocalClick(PlayerViewState state, CardView card)
    {
        if (card.CurrentZone != Zone.Battlefield || !card.TypeLine.Contains("Creature", System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var isMyPriority = state.PriorityPlayerId == state.ViewerPlayerId;
        var isActivePlayer = state.ActivePlayerId == state.ViewerPlayerId;

        if (state.CurrentStep == TurnStep.DeclareAttackers && isMyPriority && isActivePlayer && !state.AttackersDeclared)
        {
            if (!_pendingAttackers.Remove(card.InstanceId))
            {
                _pendingAttackers[card.InstanceId] = TableCardActionResolver.PickDefaultDefenderId(state);
            }

            return true;
        }

        if (state.CurrentStep == TurnStep.DeclareBlockers && isMyPriority && !isActivePlayer)
        {
            _selectedBlockerId = card.InstanceId;
            return true;
        }

        return false;
    }

    public bool TryAssignBlockerTarget(PlayerViewState state, CardView attackerCard)
    {
        if (state.CurrentStep != TurnStep.DeclareBlockers || _selectedBlockerId is not int blockerId)
        {
            return false;
        }

        _pendingBlockers[blockerId] = attackerCard.InstanceId;
        _selectedBlockerId = null;
        return true;
    }

    public PlayerAction? BuildConfirmAction(PlayerViewState state) => state.CurrentStep switch
    {
        TurnStep.DeclareAttackers => new DeclareAttackersAction(state.ViewerPlayerId, new Dictionary<int, int>(_pendingAttackers)),
        TurnStep.DeclareBlockers => new DeclareBlockersAction(state.ViewerPlayerId, new Dictionary<int, int>(_pendingBlockers)),
        _ => null
    };
}
