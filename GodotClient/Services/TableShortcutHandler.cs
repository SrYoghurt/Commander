using System.Linq;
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
        if (@event is not InputEventKey key)
        {
            return null;
        }

        return TryBuildActionForKey(
            key.Keycode,
            key.Pressed,
            key.Echo,
            hasModifiers: key.CtrlPressed || key.AltPressed || key.MetaPressed || key.ShiftPressed,
            tableVisible,
            state,
            focusOwner is LineEdit or TextEdit,
            hasPendingPrompt);
    }

    public static PlayerAction? TryBuildActionForKey(
        Key key,
        bool pressed,
        bool echo,
        bool hasModifiers,
        bool tableVisible,
        PlayerViewState? state,
        bool focusIsTextInput,
        bool hasPendingPrompt = false)
    {
        if (!tableVisible || state is null || state.IsInMulliganPhase)
        {
            return null;
        }

        if (focusIsTextInput || !pressed || echo || hasModifiers)
        {
            return null;
        }

        if (key == Key.F6)
        {
            var isEnabled = state.Players.FirstOrDefault(player => player.PlayerId == state.ViewerPlayerId)?.AutoPassTurn == true;
            return new ToggleAutoPassTurnAction(state.ViewerPlayerId, !isEnabled);
        }

        if (state.PendingLibrarySearch is not null || state.PendingCardChoice is not null
            || state.PendingOptionChoice is not null || state.PendingTargetChoice is not null
            || state.PriorityPlayerId != state.ViewerPlayerId)
        {
            return null;
        }

        return key switch
        {
            Key.Z => new UndoManaAction(state.ViewerPlayerId),
            Key.Space when !hasPendingPrompt => new PassPriorityAction(state.ViewerPlayerId),
            _ => null
        };
    }
}
