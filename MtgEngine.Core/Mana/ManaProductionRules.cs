using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Determina qué maná y en qué cantidad produce un permanente al girarse según sus tipos y texto Oracle.
/// </summary>
public static partial class ManaProductionRules
{
    private static readonly Dictionary<string, ManaColor> BasicLandColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Plains"] = ManaColor.White,
        ["Island"] = ManaColor.Blue,
        ["Swamp"] = ManaColor.Black,
        ["Mountain"] = ManaColor.Red,
        ["Forest"] = ManaColor.Green
    };

    private static readonly Dictionary<string, Func<ManaColor, int>> TapLifeCostRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Nurturing Peatland"] = choice => choice is ManaColor.Black or ManaColor.Green ? 1 : 0,
        ["Spire of Industry"] = choice => choice != ManaColor.Colorless ? 1 : 0,
        ["Starting Town"] = choice => choice != ManaColor.Colorless ? 1 : 0,
        ["Great Hall of the Biblioplex"] = choice => choice != ManaColor.Colorless ? 1 : 0
    };

    private static readonly Dictionary<string, int> AnyChoiceTapSelfDamageRules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["City of Brass"] = 1
    };

    private static readonly ManaColor[] AllManaColors =
    [
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green,
        ManaColor.Colorless
    ];

    [GeneratedRegex(@"(?:^|\r?\n|\()\s*\{T\}(?:\s*,\s*Pay\s+\d+\s+life)?\s*:\s*Add\s+([^\.\r\n\)]+)", RegexOptions.IgnoreCase)]
    private static partial Regex TapAddRegex();

    [GeneratedRegex(@"\{([WUBRGC])\}", RegexOptions.IgnoreCase)]
    private static partial Regex ManaSymbolRegex();

    public static IReadOnlyList<ManaColor> GetAvailableTapColors(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return AllManaColors.Where(color => GetTapManaAmount(definition, color) > 0).ToArray();
    }

    public static IReadOnlyList<ManaColor> GetAvailableTapColors(GameState state, CardInstance card)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);
        return AllManaColors.Where(color => GetTapManaAmount(state, card, color) > 0).ToArray();
    }

    public static int GetTapManaAmount(CardDefinition definition, ManaColor choice)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return GetTapManaAmount(CardFaceHelper.GetFrontFaceOracleText(definition), definition.Types, definition.Subtypes, choice);
    }

    public static int GetTapManaAmount(GameState state, CardInstance card, ManaColor choice, bool allowExoticOrchardRecursion = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);
        var effectiveSubtypes = CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card);
        if (card.UntilEndOfTurnTripleGreenMana && choice == ManaColor.Green) return 3;
        if (HasMatchingBasicSubtype(effectiveSubtypes, choice)) return 1;
        if (choice != ManaColor.Colorless && CardFaceHelper.IsLand(card)
            && LandManaConditionRules.ControlsAnyColorLandFixer(state, card.ControllerId))
            return 1;
        if (LandManaConditionRules.TryGetContextualTapAmount(state, card, choice, allowExoticOrchardRecursion, out var contextual))
            return contextual;

        var oracleText = CardFaceHelper.GetOracleText(card);
        if (TryGetManaPerCreature(state, card, oracleText, choice, out var amount)) return amount;
        if (TryGetManaPerFood(state, card, oracleText, choice, out amount)) return amount;
        if (choice == ManaColor.Green && Effects.YgraCompletionPermanentRules.GrantsFoodGreenMana(state, card, effectiveSubtypes))
            return 1;

        return GetTapManaAmount(oracleText, CardFaceHelper.GetTypes(card), effectiveSubtypes, choice);
    }

    public static IReadOnlyList<(ManaColor Color, int Amount)> GetTapManaBundle(
        GameState state,
        CardInstance card,
        ManaColor choice)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);
        var single = GetTapManaAmount(state, card, choice);
        if (single <= 0) return [];

        var oracle = CardFaceHelper.GetOracleText(card);
        if (!string.IsNullOrWhiteSpace(oracle))
        {
            foreach (Match match in TapAddRegex().Matches(oracle))
            {
                var clause = match.Groups[1].Value;
                if (clause.Contains(" or ", StringComparison.OrdinalIgnoreCase)
                    || clause.Contains("any color", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var symbols = ManaSymbolRegex().Matches(clause);
                if (symbols.Count > 1 && symbols.Any(m => MapSymbol(m.Groups[1].Value) == choice))
                {
                    return symbols
                        .Select(m => MapSymbol(m.Groups[1].Value))
                        .Where(c => c.HasValue)
                        .GroupBy(c => c!.Value)
                        .Select(g => (g.Key, g.Count()))
                        .ToArray();
                }
            }
        }

        return [(choice, single)];
    }

    public static int GetTapLifeCost(CardDefinition definition, ManaColor choice) =>
        !string.IsNullOrWhiteSpace(definition.OracleText) && TapLifeCostRules.TryGetValue(definition.Name, out var rule)
            ? rule(choice)
            : 0;

    public static int GetTapSelfDamage(CardDefinition definition, ManaColor choice)
    {
        if (string.IsNullOrWhiteSpace(definition.OracleText)) return 0;
        if (definition.OracleText.Contains("This land deals 2 damage to you.", StringComparison.OrdinalIgnoreCase)) return 2;
        if (AnyChoiceTapSelfDamageRules.TryGetValue(definition.Name, out var fixedDamage)) return fixedDamage;

        return choice != ManaColor.Colorless
            && (definition.OracleText.Contains("This land deals 1 damage to you.", StringComparison.OrdinalIgnoreCase)
                || definition.OracleText.Contains("This artifact deals 1 damage to you.", StringComparison.OrdinalIgnoreCase)
                || definition.OracleText.Contains("This creature deals 1 damage to you.", StringComparison.OrdinalIgnoreCase))
            ? 1
            : 0;
    }


    private static ManaColor? MapSymbol(string symbol) => symbol.ToUpperInvariant() switch
    {
        "W" => ManaColor.White,
        "U" => ManaColor.Blue,
        "B" => ManaColor.Black,
        "R" => ManaColor.Red,
        "G" => ManaColor.Green,
        "C" => ManaColor.Colorless,
        _ => null
    };

    private static int GetTapManaAmount(
        string oracleText,
        IReadOnlyList<string> types,
        IReadOnlyList<string> effectiveSubtypes,
        ManaColor choice)
    {
        if (HasMatchingBasicSubtype(effectiveSubtypes, choice))
        {
            return 1;
        }

        var oracleAmount = GetOracleTapAddAmount(oracleText, choice);
        if (oracleAmount > 0)
        {
            return oracleAmount;
        }

        var isGenericLand = types.Any(t => t.Equals("Land", StringComparison.OrdinalIgnoreCase))
            && string.IsNullOrWhiteSpace(oracleText)
            && effectiveSubtypes.Count == 0;
        return isGenericLand && choice == ManaColor.Colorless ? 1 : 0;
    }

    private static bool HasMatchingBasicSubtype(IReadOnlyList<string> subtypes, ManaColor choice)
    {
        foreach (var subtype in subtypes)
        {
            if (BasicLandColors.TryGetValue(subtype, out var color) && color == choice)
            {
                return true;
            }
        }

        return false;
    }

    private static int GetOracleTapAddAmount(string oracleText, ManaColor choice)
    {
        if (string.IsNullOrWhiteSpace(oracleText))
        {
            return 0;
        }

        foreach (Match match in TapAddRegex().Matches(oracleText))
        {
            var clause = match.Groups[1].Value;
            if (TryGetAnyColorTapAmount(clause, choice, out var anyColorAmount))
            {
                return anyColorAmount;
            }

            var count = CountMatchingSymbols(clause, choice);
            if (count > 0)
            {
                return count;
            }
        }

        return 0;
    }

    private static int CountMatchingSymbols(string clause, ManaColor choice)
    {
        var symbol = choice switch
        {
            ManaColor.White => "W",
            ManaColor.Blue => "U",
            ManaColor.Black => "B",
            ManaColor.Red => "R",
            ManaColor.Green => "G",
            ManaColor.Colorless => "C",
            _ => string.Empty
        };

        var alternatives = clause.Split([" or ", ","], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return alternatives.Length == 0
            ? 0
            : alternatives.Max(part => ManaSymbolRegex().Matches(part).Count(m => m.Groups[1].Value.Equals(symbol, StringComparison.OrdinalIgnoreCase)));
    }
}
