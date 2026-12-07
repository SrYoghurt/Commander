using Godot;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Traduce atajos de teclado de la mesa en PlayerAction válidos para el jugador local.
/// </summary>
public static class TableShortcutHandler
{
    public static PlayerAction? TryBuildAction(
        InputEvent @event,
        bool tableVisible,
        PlayerViewState? state,
        Control? focusOwner,
        bool hasPendingPrompt = false)
    {
        if (!tableVisible || state is null || state.IsInMulliganPhase
            || state.PendingLibrarySearch is not null || state.PendingCardChoice is not null
            || state.PendingTargetChoice is not null || state.PriorityPlayerId != state.ViewerPlayerId)
        {
            return null;
        }

        if (focusOwner is LineEdit or TextEdit)
        {
            return null;
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return null;
        }

        if (key.CtrlPressed || key.AltPressed || key.MetaPressed || key.ShiftPressed)
        {
            return null;
        }

        return key.Keycode switch
        {
            Key.Z => new UndoManaAction(state.ViewerPlayerId),
            Key.Space when !hasPendingPrompt => new PassPriorityAction(state.ViewerPlayerId),
            _ => null
        };
    }
}
