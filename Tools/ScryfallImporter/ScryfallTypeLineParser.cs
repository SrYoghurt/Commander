namespace ScryfallImporter;

/// <summary>
/// Separa una línea de tipo de Magic (ej. "Legendary Creature — Elf Druid") en supertipos, tipos y subtipos.
/// </summary>
public static class ScryfallTypeLineParser
{
    private static readonly HashSet<string> KnownSupertypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Basic", "Legendary", "Ongoing", "Snow", "World"
    };

    private static readonly HashSet<string> KnownTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Artifact", "Battle", "Creature", "Enchantment", "Instant",
        "Kindred", "Land", "Planeswalker", "Sorcery", "Tribal"
    };

    /// <summary>
    /// Parsea el texto de type_line (toma la cara frontal si es carta doble).
    /// </summary>
    public static (IReadOnlyList<string> Supertypes, IReadOnlyList<string> Types, IReadOnlyList<string> Subtypes) Parse(string? typeLine)
    {
        if (string.IsNullOrWhiteSpace(typeLine))
        {
            return ([], [], []);
        }

        var frontTypeLine = typeLine.Split(" // ", 2, StringSplitOptions.TrimEntries)[0];
        var parts = frontTypeLine.Split(['—', '-'], 2, StringSplitOptions.TrimEntries);

        var (supertypes, types) = ParseLeftSide(parts[0]);
        var subtypes = parts.Length > 1 ? SplitWords(parts[1]) : [];

        return (supertypes, types, subtypes);
    }

    private static (IReadOnlyList<string> Supertypes, IReadOnlyList<string> Types) ParseLeftSide(string leftSide)
    {
        var supertypes = new List<string>();
        var types = new List<string>();

        foreach (var token in SplitWords(leftSide))
        {
            if (KnownSupertypes.Contains(token))
            {
                supertypes.Add(token);
                continue;
            }

            if (KnownTypes.Contains(token))
            {
                types.Add(token);
            }
        }

        return (supertypes, types);
    }

    private static IReadOnlyList<string> SplitWords(string text)
    {
        return text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
