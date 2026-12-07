using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Views;

/// <summary>
/// Proyecta vistas filtradas de decisiones pendientes (búsqueda, elección de cartas y elección de objetivo).
/// </summary>
internal static class PendingChoiceViewBuilder
{
    public static PendingLibrarySearchView? BuildLibrarySearch(
        GameState state, int viewerPlayerId, BattlefieldLayerContext layerCtx, Func<GameState, CardInstance, BattlefieldLayerContext, CardView> buildCard)
    {
        var pending = state.PendingLibrarySearches.FirstOrDefault(s => s.PlayerId == viewerPlayerId);
        if (pending is null) return null;

        // Ordenar alfabéticamente para NO filtrar el orden real de la biblioteca antes de barajar.
        var options = pending.EligibleCardInstanceIds
            .Where(id => state.Cards.TryGetValue(id, out var c) && c.CurrentZone == Zone.Library)
            .Select(id => buildCard(state, state.GetCard(id), layerCtx))
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new PendingLibrarySearchView(
            pending.SearchId, pending.SourceName, pending.PromptText, pending.MinSelect, pending.MaxSelect,
            pending.Destination == LibrarySearchDestination.BattlefieldUntapped,
            pending.RequireDifferentNames, options,
            pending.Destination == LibrarySearchDestination.SplitBattlefieldTappedAndHand);
    }

    public static PendingCardChoiceView? BuildCardChoice(
        GameState state, int viewerPlayerId, BattlefieldLayerContext layerCtx, Func<GameState, CardInstance, BattlefieldLayerContext, CardView> buildCard)
    {
        var pending = state.PendingCardChoices.FirstOrDefault(c => c.PlayerId == viewerPlayerId);
        if (pending is null) return null;

        var options = pending.EligibleCardInstanceIds
            .Where(id => state.Cards.TryGetValue(id, out var c) && c.CurrentZone == pending.SourceZone)
            .Select(id => buildCard(state, state.GetCard(id), layerCtx))
            .ToArray();

        return new PendingCardChoiceView(
            pending.ChoiceId, pending.SourceName, pending.PromptText,
            GetZoneLabel(pending.SourceZone), pending.MinSelect, pending.MaxSelect, options);
    }

    public static PendingTargetChoiceView? BuildTargetChoice(GameState state, int viewerPlayerId)
    {
        var pending = state.PendingTargetChoices.FirstOrDefault(t => t.PlayerId == viewerPlayerId);
        if (pending is null) return null;

        var players = pending.EligiblePlayerIds
            .Where(id => state.Players.Any(p => p.PlayerId == id && !p.HasLost))
            .ToArray();
        var cards = pending.EligibleCardIds
            .Where(id => IsEligibleNonPlayerTargetVisible(state, pending.TargetKind, id))
            .ToArray();

        return new PendingTargetChoiceView(
            pending.ChoiceId, pending.SourceName, pending.PromptText,
            pending.TargetKind, pending.IsOptional, players, cards);
    }

    public static PendingOptionChoiceView? BuildOptionChoice(GameState state, int viewerPlayerId)
    {
        var pending = state.PendingOptionChoices.FirstOrDefault(choice => choice.PlayerId == viewerPlayerId);
        return pending is null
            ? null
            : new PendingOptionChoiceView(pending.ChoiceId, pending.SourceName, pending.PromptText, pending.Options);
    }

    private static bool IsEligibleNonPlayerTargetVisible(GameState state, Effects.TargetKind kind, int id) => kind switch
    {
        Effects.TargetKind.SpellOnStack => state.Stack.Any(s => s.StackItemId == id),
        Effects.TargetKind.LandInOwnGraveyard or Effects.TargetKind.CreatureInGraveyard or Effects.TargetKind.CardInGraveyard =>
            state.Cards.TryGetValue(id, out var gy) && gy.CurrentZone == Zone.Graveyard,
        _ => state.Cards.TryGetValue(id, out var bf) && bf.CurrentZone == Zone.Battlefield
    };

    private static string GetZoneLabel(Zone zone) => zone switch
    {
        Zone.Library => "Tope de biblioteca",
        Zone.Graveyard => "Cementerio",
        Zone.Hand => "Mano",
        Zone.Exile => "Exilio",
        Zone.Battlefield => "Campo de batalla",
        _ => zone.ToString()
    };
}
