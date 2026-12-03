using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evalúa estadísticas base definitorias de características (*/*, CR 604.3 / Capa 7a) en consulta pura (CQS).
/// </summary>
public static class CharacteristicStatEvaluator
{
    private static readonly HashSet<string> LandsControlledStatCards = new(StringComparer.OrdinalIgnoreCase)
    {
        "Lumra, Bellow of the Woods",
        "Cultivator Colossus"
    };

    private static readonly HashSet<string> CardsInHandStatCards = new(StringComparer.OrdinalIgnoreCase)
    {
        "Psychosis Crawler"
    };

    public static int ResolveBaseStat(GameState state, CardInstance card, string? rawStat)
    {
        if (string.IsNullOrWhiteSpace(rawStat)) return 0;
        if (int.TryParse(rawStat, out var fixedValue)) return fixedValue;
        if (!rawStat.Contains('*')) return 0;

        var playerId = card.CurrentZone == Zone.Battlefield ? card.ControllerId : card.OwnerId;
        var name = CardFaceHelper.GetName(card);
        var oracle = card.Definition.OracleText;

        if (LandsControlledStatCards.Contains(name)
            || oracle.Contains("equal to the number of lands you control", StringComparison.OrdinalIgnoreCase))
        {
            return state.Battlefield.Count(id =>
                state.GetCard(id).ControllerId == playerId && CardFaceHelper.IsLand(state.GetCard(id)));
        }

        if (CardsInHandStatCards.Contains(name)
            || oracle.Contains("equal to the number of cards in your hand", StringComparison.OrdinalIgnoreCase))
        {
            return state.GetPlayer(playerId).Hand.Count;
        }

        return 0;
    }
}
