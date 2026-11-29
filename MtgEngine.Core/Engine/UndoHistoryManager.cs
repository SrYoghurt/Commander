using System.Diagnostics.CodeAnalysis;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Administra los snapshots de deshacer y distingue acciones recientes de maná por jugador.
/// </summary>
internal sealed class UndoHistoryManager
{
    private readonly record struct Entry(GameState Snapshot, int ActorPlayerId, bool IsManaAction);

    private readonly List<Entry> _entries = [];

    public int Count => _entries.Count;

    public void Push(GameState state, PlayerAction action, int maxSnapshots)
    {
        var isManaAction = IsManaAddingAction(state, action);
        _entries.Add(new Entry(state.Clone(), action.PlayerId, isManaAction));
        if (_entries.Count > maxSnapshots)
        {
            _entries.RemoveAt(0);
        }
    }

    public bool TryUndoAny([NotNullWhen(true)] out GameState? restoredState)
    {
        if (_entries.Count == 0)
        {
            restoredState = null;
            return false;
        }

        restoredState = _entries[^1].Snapshot;
        _entries.RemoveAt(_entries.Count - 1);
        return true;
    }

    public bool CanUndoMana(int playerId) =>
        _entries.Count > 0 && _entries[^1] is { IsManaAction: true } top && top.ActorPlayerId == playerId;

    public bool TryUndoMana(int playerId, [NotNullWhen(true)] out GameState? restoredState)
    {
        if (!CanUndoMana(playerId))
        {
            restoredState = null;
            return false;
        }

        restoredState = _entries[^1].Snapshot;
        _entries.RemoveAt(_entries.Count - 1);
        return true;
    }

    private static bool IsManaAddingAction(GameState state, PlayerAction action) => action switch
    {
        TapPermanentForManaAction => true,
        ActivateAbilityAction aa => ActivatedAbilityRegistry.GetAbility(state.GetCard(aa.PermanentId), aa.AbilityIndex)?.IsManaAbility == true,
        ActivateHandAbilityAction ha => HandAbilityRegistry.GetAbility(state.GetCard(ha.CardInstanceId).Definition, ha.AbilityIndex)?.IsManaAbility == true,
        _ => false
    };
}
