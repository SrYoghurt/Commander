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
            .Where(id => IsEligible(state, id, chooserId, sourceZone, filter))
            .ToArray();

    private static bool IsEligible(GameState state, int cardId, int chooserId, Zone sourceZone, CardChoiceFilter filter)
    {
        if (filter.ExcludeCardIds?.Contains(cardId) == true) return false;
        if (filter.OnlyIncludedIds) return filter.IncludeCardIds?.Contains(cardId) == true;

        return filter.IncludeCardIds?.Contains(cardId) == true
            || Matches(state, state.GetCard(cardId), chooserId, sourceZone, filter);
    }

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

    private static IEnumerable<int> ZoneCards(PlayerState player, Zone zone) => zone == Zone.Library
        ? player.Library.AsEnumerable().Reverse()
        : player.GetOwnedZoneList(zone) ?? (IEnumerable<int>)Array.Empty<int>();

    private static bool IsInScope(int ownerOrControllerId, int chooserId, CardChoiceScope scope) => scope switch
    {
        CardChoiceScope.Own => ownerOrControllerId == chooserId,
        CardChoiceScope.Opponents => ownerOrControllerId != chooserId,
        _ => true
    };

    private static bool Matches(GameState state, CardInstance card, int chooserId, Zone sourceZone, CardChoiceFilter filter)
    {
        if (filter.MaxManaValue is decimal maxManaValue && card.Definition.ManaValue > maxManaValue) return false;
        if (filter.OnlyTapped && !card.IsTapped) return false;
        if (filter.OnlyUntapped && card.IsTapped) return false;
        if (filter.RequireTargetable && sourceZone == Zone.Battlefield
            && !CardCharacteristicEvaluator.CanBeTargetedBy(state, card, chooserId)) return false;
        if (filter.ExcludeTypes is { Count: > 0 } excluded && excluded.Any(t => MatchesType(state, card, sourceZone, t))) return false;

        return filter.Types is not { Count: > 0 } types
            || types.Any(type => MatchesType(state, card, sourceZone, type));
    }

    private static bool MatchesType(GameState state, CardInstance card, Zone sourceZone, string type) =>
        sourceZone == Zone.Battlefield && type.Equals("Creature", StringComparison.OrdinalIgnoreCase)
            ? CardCharacteristicEvaluator.IsCreature(state, card)
            : CardTypeHelper.HasType(card.Definition, type);
}
