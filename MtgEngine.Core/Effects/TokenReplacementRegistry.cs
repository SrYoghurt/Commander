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

    public static int GetAdditionalTokenCount(GameState state, int controllerId, string tokenName)
    {
        var additionalCount = 0;
        foreach (var rule in Rules)
        {
            if (!string.Equals(tokenName, rule.TokenName, StringComparison.OrdinalIgnoreCase)) continue;
            var sourceCount = state.Battlefield.Count(instanceId =>
            {
                var card = state.GetCard(instanceId);
                return card.ControllerId == controllerId
                    && string.Equals(CardFaceHelper.GetName(card), rule.SourceCardName, StringComparison.OrdinalIgnoreCase);
            });
            additionalCount += sourceCount * rule.TokensPerSource;
        }

        return additionalCount;
    }

    private sealed record TokenReplacementRule(string SourceCardName, string TokenName, int TokensPerSource);
}