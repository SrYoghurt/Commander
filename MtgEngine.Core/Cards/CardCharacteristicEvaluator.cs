using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evaluador puro (CQS) de características efectivas de un permanente en mesa.
/// </summary>
public static class CardCharacteristicEvaluator
{
    public static int GetEffectivePower(CardInstance card)
    {
        var basePower = ParseStat(card.Definition.BasePower);
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return basePower + plus - minus;
    }

    public static int GetEffectiveToughness(CardInstance card)
    {
        var baseToughness = ParseStat(card.Definition.BaseToughness);
        var plus = card.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
        var minus = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
        return baseToughness + plus - minus;
    }

    public static bool HasKeyword(CardInstance card, string keyword) =>
        CardTypeHelper.HasKeyword(card.Definition, keyword);

    private static int ParseStat(string? value) =>
        int.TryParse(value, out var parsed) ? parsed : 0;
}
