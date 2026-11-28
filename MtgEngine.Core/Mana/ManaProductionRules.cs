using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;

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

    [GeneratedRegex(@"\{T\}\s*:\s*Add\s+([^\.\r\n]+)", RegexOptions.IgnoreCase)]
    private static partial Regex TapAddRegex();

    [GeneratedRegex(@"\{([WUBRGC])\}", RegexOptions.IgnoreCase)]
    private static partial Regex ManaSymbolRegex();

    public static int GetTapManaAmount(CardDefinition definition, ManaColor choice)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (HasMatchingBasicSubtype(definition, choice))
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
            && definition.Subtypes.Count == 0;
        return isGenericLand && choice == ManaColor.Colorless ? 1 : 0;
    }

    private static bool HasMatchingBasicSubtype(CardDefinition definition, ManaColor choice)
    {
        foreach (var subtype in definition.Subtypes)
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
