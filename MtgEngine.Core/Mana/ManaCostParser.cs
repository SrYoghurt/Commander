using System.Text.RegularExpressions;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Parsea cadenas de coste de maná estilo Scryfall (ej. "{2}{B}{B/G}{X}") a <see cref="ManaCost"/>.
/// </summary>
public static partial class ManaCostParser
{
    [GeneratedRegex(@"\{([^}]+)\}")]
    private static partial Regex SymbolRegex();

    public static ManaCost Parse(string? manaCostText)
    {
        if (string.IsNullOrWhiteSpace(manaCostText))
        {
            return ManaCost.Zero;
        }

        var builder = new CostAccumulator();
        foreach (Match match in SymbolRegex().Matches(manaCostText))
        {
            var token = match.Groups[1].Value.Trim().ToUpperInvariant();
            ApplyToken(token, builder);
        }

        return builder.Build();
    }

    private static void ApplyToken(string token, CostAccumulator builder)
    {
        if (int.TryParse(token, out var genericAmount) && genericAmount >= 0)
        {
            builder.Generic += genericAmount;
            return;
        }

        if (token == "X")
        {
            builder.XCount++;
            return;
        }

        if (TryParseColor(token, out var singleColor))
        {
            builder.AddFixed(singleColor);
            return;
        }

        if (token.Contains('/', StringComparison.Ordinal))
        {
            var parts = token.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && parts[1] == "P" && TryParseColor(parts[0], out var phyColor))
            {
                builder.Phyrexian.Add(phyColor);
                return;
            }

            builder.Hybrid.Add(ParseHybrid(token));
            return;
        }

        throw new FormatException($"Símbolo de maná no soportado: '{{{token}}}'.");
    }

    private static HybridManaRequirement ParseHybrid(string token)
    {
        var parts = token.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var options = new List<ManaColor>(parts.Length);

        foreach (var part in parts)
        {
            if (!TryParseColor(part, out var color))
            {
                throw new FormatException($"Símbolo híbrido no soportado: '{{{token}}}'.");
            }

            options.Add(color);
        }

        return new HybridManaRequirement(options);
    }

    private static bool TryParseColor(string symbol, out ManaColor color)
    {
        switch (symbol)
        {
            case "W": color = ManaColor.White; return true;
            case "U": color = ManaColor.Blue; return true;
            case "B": color = ManaColor.Black; return true;
            case "R": color = ManaColor.Red; return true;
            case "G": color = ManaColor.Green; return true;
            case "C": color = ManaColor.Colorless; return true;
            default: color = default; return false;
        }
    }

    private sealed class CostAccumulator
    {
        public int Generic;
        public int White;
        public int Blue;
        public int Black;
        public int Red;
        public int Green;
        public int Colorless;
        public int XCount;
        public readonly List<HybridManaRequirement> Hybrid = [];
        public readonly List<ManaColor> Phyrexian = [];

        public void AddFixed(ManaColor color)
        {
            switch (color)
            {
                case ManaColor.White: White++; break;
                case ManaColor.Blue: Blue++; break;
                case ManaColor.Black: Black++; break;
                case ManaColor.Red: Red++; break;
                case ManaColor.Green: Green++; break;
                case ManaColor.Colorless: Colorless++; break;
            }
        }

        public ManaCost Build() => new()
        {
            Generic = Generic,
            White = White,
            Blue = Blue,
            Black = Black,
            Red = Red,
            Green = Green,
            Colorless = Colorless,
            XCount = XCount,
            HybridRequirements = Hybrid.ToArray(),
            PhyrexianRequirements = Phyrexian.ToArray()
        };
    }
}
