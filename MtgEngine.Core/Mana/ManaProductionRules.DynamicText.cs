using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

public static partial class ManaProductionRules
{
    private static bool TryGetAnyColorTapAmount(string clause, ManaColor choice, out int amount)
    {
        amount = 0;
        if (choice == ManaColor.Colorless) return false;
        if (clause.Contains("any one color", StringComparison.OrdinalIgnoreCase))
        {
            if (clause.Contains("three mana", StringComparison.OrdinalIgnoreCase)) { amount = 3; return true; }
            if (clause.Contains("two mana", StringComparison.OrdinalIgnoreCase)) { amount = 2; return true; }
            if (clause.Contains("one mana", StringComparison.OrdinalIgnoreCase)) { amount = 1; return true; }
            return false;
        }

        if (!clause.Contains("any color", StringComparison.OrdinalIgnoreCase)) return false;
        amount = 1;
        return true;
    }

    private static bool TryGetManaPerCreature(
        GameState state, CardInstance card, string oracleText, ManaColor choice, out int amount)
    {
        foreach (Match match in TapAddRegex().Matches(oracleText))
        {
            var clause = match.Groups[1].Value;
            if (!clause.Contains("for each creature you control", StringComparison.OrdinalIgnoreCase)) continue;
            var manaPerCreature = CountMatchingSymbols(clause, choice);
            var creatureCount = state.Battlefield.Count(id =>
            {
                var permanent = state.GetCard(id);
                return permanent.ControllerId == card.ControllerId && CardCharacteristicEvaluator.IsCreature(state, permanent);
            });
            amount = manaPerCreature * creatureCount;
            return true;
        }

        amount = 0;
        return false;
    }

    private static bool TryGetManaPerFood(
        GameState state, CardInstance card, string oracleText, ManaColor choice, out int amount)
    {
        foreach (Match match in TapAddRegex().Matches(oracleText))
        {
            var clause = match.Groups[1].Value;
            if (!clause.Contains("for each Food you control", StringComparison.OrdinalIgnoreCase)) continue;
            var manaPerFood = CountMatchingSymbols(clause, choice);
            var foodCount = state.Battlefield.Count(id =>
            {
                var permanent = state.GetCard(id);
                return permanent.ControllerId == card.ControllerId
                    && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, permanent)
                        .Contains("Food", StringComparer.OrdinalIgnoreCase);
            });
            amount = manaPerFood * foodCount;
            return true;
        }

        amount = 0;
        return false;
    }
}