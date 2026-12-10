using System.Linq;
using Godot;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

internal static class TurnActionMenuBuilder
{
    private const int ActionEndTurn = 101, ActionToggleAutoPass = 102, ActionPassBots = 103;

    public static void Populate(PopupMenu menu, PlayerViewState state, bool hasBots)
    {
        var isMyPriority = state.PriorityPlayerId == state.ViewerPlayerId;
        var canEndTurn = isMyPriority && state.ActivePlayerId == state.ViewerPlayerId && state.Stack.Count == 0;
        var autoPass = state.Players.FirstOrDefault(player => player.PlayerId == state.ViewerPlayerId)?.AutoPassTurn == true;

        menu.Clear();
        AddItem(menu, "Terminar turno", ActionEndTurn, !canEndTurn);
        menu.AddSeparator();
        menu.AddCheckItem("Auto-Pass turno (F6)", ActionToggleAutoPass);
        menu.SetItemChecked(menu.ItemCount - 1, autoPass);
        if (hasBots)
            AddItem(menu, isMyPriority ? "Pasar prioridad de bots (esperando a otro jugador)" : "Pasar prioridad de bots", ActionPassBots, isMyPriority);
    }

    private static void AddItem(PopupMenu menu, string text, int id, bool disabled)
    {
        menu.AddItem(text, id);
        menu.SetItemDisabled(menu.ItemCount - 1, disabled);
    }
}