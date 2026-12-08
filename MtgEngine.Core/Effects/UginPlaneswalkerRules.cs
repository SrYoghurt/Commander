using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class UginPlaneswalkerRules
{
    public static void ResolvePlusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 3, events);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
    }

    public static void ResolveZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Colorless, 3, events);

    public static void ResolveMinusEleven(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var sourceName = state.GetCard(item.SourceInstanceId).Definition.Name;
        LibrarySearchManager.QueueSearch(
            state, player.PlayerId, sourceName,
            "Elige cualquier número de cartas no-tierra incoloras para exiliarlas y lanzarlas gratis este turno",
            LibrarySearchFilterKind.ColorlessNonland, LibrarySearchDestination.Exile, player.Library.Count, events,
            grantedExilePlayPermission: new PlayFromExilePermission(
                player.PlayerId, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber, FreeCast: true));
    }
}