using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evaluador puro (CQS) de características efectivas de un permanente en mesa.
/// </summary>
public static class CardCharacteristicEvaluator
{
    public static int GetEffectivePower(CardInstance card)
    {
        var basePower = ParseStat(CardFaceHelper.GetBasePower(card));
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return basePower + plus - minus + card.UntilEndOfTurnPowerBonus;
    }

    public static int GetEffectiveToughness(CardInstance card)
    {
        var baseToughness = ParseStat(CardFaceHelper.GetBaseToughness(card));
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return baseToughness + plus - minus + card.UntilEndOfTurnToughnessBonus;
    }

    public static int GetEffectivePower(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).Power;

    public static int GetEffectiveToughness(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).Toughness;

    public static bool IsCreature(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).IsCreature;

    public static bool HasType(GameState state, CardInstance card, string type) =>
        LayerEvaluator.Evaluate(state, card).Types.Any(t => t.Equals(type, StringComparison.OrdinalIgnoreCase));

    public static bool CanBeTargetedBy(GameState state, CardInstance card, int chooserPlayerId) =>
        !HasKeyword(state, card, "Shroud")
        && (card.ControllerId == chooserPlayerId || !HasKeyword(state, card, "Hexproof"));

    public static bool HasKeyword(CardInstance card, string keyword) =>
        CardFaceHelper.GetKeywords(card).Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase))
        || card.UntilEndOfTurnKeywords.Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));

    public static bool HasKeyword(GameState state, CardInstance card, string keyword) =>
        LayerEvaluator.Evaluate(state, card).Keywords.Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<string> GetEffectiveKeywords(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).Keywords;

    public static IReadOnlyList<string> GetEffectiveSubtypes(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).Subtypes;

    public static string GetEffectiveTypeLine(GameState state, CardInstance card) =>
        LayerEvaluator.Evaluate(state, card).TypeLine;

    private static int ParseStat(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : 0;
}
