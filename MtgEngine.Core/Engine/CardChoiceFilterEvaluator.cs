using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Calcula las cartas elegibles de una elección pendiente (consulta pura, CQS).
/// </summary>
public static class CardChoiceFilterEvaluator
{
    public static IReadOnlyList<int> GetEligibleCardIds(
        GameState state, int chooserId, Zone sourceZone, CardChoiceScope scope, CardChoiceFilter filter) =>
        CandidateIds(state, chooserId, sourceZone, scope)
            .Where(id => Matches(state.GetCard(id), filter))
            .ToArray();

    private static IEnumerable<int> CandidateIds(GameState state, int chooserId, Zone zone, CardChoiceScope scope)
    {
        if (zone == Zone.Battlefield)
        {
            return state.Battlefield.Where(id => IsInScope(state.GetCard(id).ControllerId, chooserId, scope));
        }

        return state.Players
            .Where(player => IsInScope(player.PlayerId, chooserId, scope))
            .SelectMany(player => ZoneCards(player, zone));
    }

    private static IEnumerable<int> ZoneCards(PlayerState player, Zone zone) =>
        player.GetOwnedZoneList(zone) ?? (IEnumerable<int>)Array.Empty<int>();

    private static bool IsInScope(int ownerOrControllerId, int chooserId, CardChoiceScope scope) => scope switch
    {
        CardChoiceScope.Own => ownerOrControllerId == chooserId,
        CardChoiceScope.Opponents => ownerOrControllerId != chooserId,
        _ => true
    };

    private static bool Matches(CardInstance card, CardChoiceFilter filter)
    {
        if (filter.MaxManaValue is decimal maxManaValue && card.Definition.ManaValue > maxManaValue)
        {
            return false;
        }

        return filter.Types is not { Count: > 0 } types
            || types.Any(type => CardTypeHelper.HasType(card.Definition, type));
    }
}
