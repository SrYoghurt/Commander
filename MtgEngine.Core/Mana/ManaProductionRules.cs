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

    private static readonly ManaColor[] AllManaColors =
    [
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green,
        ManaColor.Colorless
    ];

    [GeneratedRegex(@"\{T\}\s*:\s*Add\s+([^\.\r\n]+)", RegexOptions.IgnoreCase)]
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
        return GetTapManaAmount(definition, definition.Subtypes, choice);
    }

    public static int GetTapManaAmount(GameState state, CardInstance card, ManaColor choice)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(card);
        var effectiveSubtypes = CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card);
        return GetTapManaAmount(card.Definition, effectiveSubtypes, choice);
    }

    private static int GetTapManaAmount(
        CardDefinition definition,
        IReadOnlyList<string> effectiveSubtypes,
        ManaColor choice)
    {
        if (HasMatchingBasicSubtype(effectiveSubtypes, choice))
        {
            return 1;
        }

        var oracleAmount = GetOracleTapAddAmount(definition.OracleText, choice);
        if (oracleAmount > 0)
        {
            return oracleAmount;
        }

        var isGenericLand = definition.Types.Any(t => t.Equals("Land", StringComparison.OrdinalIgnoreCase))
            && string.IsNullOrWhiteSpace(definition.OracleText)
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
            if (choice != ManaColor.Colorless && clause.Contains("any color", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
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

        return ManaSymbolRegex()
            .Matches(clause)
            .Count(m => m.Groups[1].Value.Equals(symbol, StringComparison.OrdinalIgnoreCase));
    }
}
