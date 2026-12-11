using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class TokenReplacementRegistry
{
    // P-24: model the Treasure replacement per controlled Xorn and per creation event.
    private static readonly TokenReplacementRule[] Rules =
    [
        new("Xorn", "Treasure", 1)
    ];

    // P-21: multiplicadores de fichas (Parallel Lives, Elspeth, Storm Slayer) y reemplazo Food -> Food + Treasure (Bilbo).
    private static readonly HashSet<string> TokenDoublerCards = new(StringComparer.OrdinalIgnoreCase)
    {
        "Parallel Lives",
        "Elspeth, Storm Slayer"
    };

    private static readonly HashSet<string> FoodBonusTreasureCards = new(StringComparer.OrdinalIgnoreCase)
    {
        "Bilbo, Fellow Conspirator"
    };

    public static int GetAdditionalTokenCount(GameState state, int controllerId, string tokenName)
    {
        var additionalCount = 0;
        foreach (var rule in Rules)
        {
            if (!string.Equals(tokenName, rule.TokenName, StringComparison.OrdinalIgnoreCase)) continue;
            additionalCount += CountControlledSources(state, controllerId, rule.SourceCardName) * rule.TokensPerSource;
        }

        return additionalCount;
    }

    public static int GetTokenMultiplier(GameState state, int controllerId)
    {
        var doublers = state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == controllerId && TokenDoublerCards.Contains(CardFaceHelper.GetName(card));
        });
        return doublers <= 0 ? 1 : Math.Min(64, 1 << Math.Min(doublers, 6));
    }

    public static int GetBonusTreasuresForFood(GameState state, int controllerId, string tokenName, int foodCount)
    {
        if (foodCount <= 0 || !tokenName.Equals("Food", StringComparison.OrdinalIgnoreCase)) return 0;
        var bilbos = state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == controllerId && FoodBonusTreasureCards.Contains(CardFaceHelper.GetName(card));
        });
        return bilbos * foodCount;
    }

    private static int CountControlledSources(GameState state, int controllerId, string sourceName) =>
        state.Battlefield.Count(instanceId =>
        {
            var card = state.GetCard(instanceId);
            return card.ControllerId == controllerId
                && string.Equals(CardFaceHelper.GetName(card), sourceName, StringComparison.OrdinalIgnoreCase);
        });

    private sealed record TokenReplacementRule(string SourceCardName, string TokenName, int TokensPerSource);
}
