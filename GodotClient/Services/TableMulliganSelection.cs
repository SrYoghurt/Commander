using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Administra la selección de cartas a enviar al fondo durante la fase de Mulligan.
/// </summary>
public sealed class TableMulliganSelection
{
    private readonly List<int> _selectedBottomIds = [];

    public int SelectedCount => _selectedBottomIds.Count;

    public void Sync(PlayerViewState state)
    {
        if (!state.IsInMulliganPhase || state.ViewerHasKeptOpeningHand || state.ViewerRequiredBottomCount <= 0)
        {
            _selectedBottomIds.Clear();
            return;
        }

        var handIds = state.ViewerHand.Select(c => c.InstanceId).ToHashSet();
        _selectedBottomIds.RemoveAll(id => !handIds.Contains(id));
        while (_selectedBottomIds.Count > state.ViewerRequiredBottomCount)
        {
            _selectedBottomIds.RemoveAt(_selectedBottomIds.Count - 1);
        }
    }

    public IReadOnlySet<int> GetSelectedIds() => _selectedBottomIds.ToHashSet();

    public bool TryHandleLocalClick(PlayerViewState state, CardView card)
    {
        if (!state.IsInMulliganPhase)
        {
            return false;
        }

        if (state.ViewerHasKeptOpeningHand || state.ViewerRequiredBottomCount <= 0)
        {
            return true;
        }

        if (card.CurrentZone != Zone.Hand || card.OwnerId != state.ViewerPlayerId)
        {
            return true;
        }

        if (_selectedBottomIds.Remove(card.InstanceId))
        {
            return true;
        }

        if (_selectedBottomIds.Count < state.ViewerRequiredBottomCount)
        {
            _selectedBottomIds.Add(card.InstanceId);
        }

        return true;
    }

    public KeepOpeningHandAction BuildKeepAction(PlayerViewState state) =>
        new(state.ViewerPlayerId, _selectedBottomIds.ToArray());
}
