namespace MtgEngine.Core.Scripting;

/// <summary>
/// Metadatos normalizados de un token parseado desde Forge tokenscripts/ o desde un slug TokenScript$.
/// </summary>
public sealed record CompiledTokenSpec(
    string Name,
    string TypeLine,
    int Power,
    int Toughness,
    IReadOnlyList<string> Keywords);

/// <summary>
/// Parsea archivos tokenscripts/*.txt de Forge o deduce tokens estándar desde su identificador TokenScript$
/// (ej. "g_4_4_beast", "u_2_2_drake_flying", "c_a_treasure_sac").
/// </summary>
public static class ForgeTokenScriptParser
{
    private static readonly Dictionary<string, string> KnownKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["flying"] = "Flying",
        ["haste"] = "Haste",
        ["vigilance"] = "Vigilance",
        ["trample"] = "Trample",
        ["lifelink"] = "Lifelink",
        ["deathtouch"] = "Deathtouch",
        ["menace"] = "Menace",
        ["reach"] = "Reach",
        ["firststrike"] = "First Strike",
        ["doublestrike"] = "Double Strike",
        ["indestructible"] = "Indestructible",
        ["hexproof"] = "Hexproof",
        ["defender"] = "Defender"
    };

    private static readonly HashSet<string> ColorPrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "w", "u", "b", "r", "g", "c", "gw", "wu", "ub", "br", "rg", "wb", "ur", "bg", "rw", "gu", "wubrg"
    };

    public static CompiledTokenSpec ParseScriptText(string rawText)
    {
        var name = "Token";
        var types = "Creature Token";
        var power = 1;
        var toughness = 1;
        var keywords = new List<string>();

        foreach (var line in rawText.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith("Name:", StringComparison.OrdinalIgnoreCase)) name = line[5..].Trim();
            else if (line.StartsWith("Types:", StringComparison.OrdinalIgnoreCase)) types = FormatTypes(line[6..].Trim());
            else if (line.StartsWith("PT:", StringComparison.OrdinalIgnoreCase)) ParsePt(line[3..].Trim(), out power, out toughness);
            else if (line.StartsWith("K:", StringComparison.OrdinalIgnoreCase)) TryAddKeyword(line[2..].Trim(), keywords);
        }

        return new CompiledTokenSpec(name, types, power, toughness, keywords.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    public static CompiledTokenSpec ParseFromSlug(string tokenSlug)
    {
        if (string.IsNullOrWhiteSpace(tokenSlug)) return new("Token", "Creature Token", 1, 1, []);
        var slug = tokenSlug.Trim();
        if (slug.Contains("treasure", StringComparison.OrdinalIgnoreCase)) return new("Treasure", "Artifact Token — Treasure", 0, 0, []);
        if (slug.Contains("clue", StringComparison.OrdinalIgnoreCase)) return new("Clue", "Artifact Token — Clue", 0, 0, []);
        if (slug.Contains("food", StringComparison.OrdinalIgnoreCase)) return new("Food", "Artifact Token — Food", 0, 0, []);
        if (slug.Contains("lander", StringComparison.OrdinalIgnoreCase)) return new("Lander", "Artifact Token — Lander", 0, 0, []);

        var parts = slug.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var idx = parts.Length > 0 && ColorPrefixes.Contains(parts[0]) ? 1 : 0;
        var isArtifact = idx < parts.Length && parts[idx].Equals("a", StringComparison.OrdinalIgnoreCase);
        if (isArtifact) idx++;

        var power = 1;
        var toughness = 1;
        if (idx + 1 < parts.Length && int.TryParse(parts[idx], out var p) && int.TryParse(parts[idx + 1], out var t))
        {
            power = p; toughness = t; idx += 2;
        }

        var nameTokens = new List<string>();
        var keywords = new List<string>();
        for (; idx < parts.Length; idx++)
        {
            var token = parts[idx];
            if (token.Equals("sac", StringComparison.OrdinalIgnoreCase) || token.Equals("e", StringComparison.OrdinalIgnoreCase)) continue;
            if (KnownKeywords.TryGetValue(token, out var kw)) { keywords.Add(kw); continue; }
            nameTokens.Add(char.ToUpperInvariant(token[0]) + token[1..].ToLowerInvariant());
        }

        var name = nameTokens.Count > 0 ? string.Join(' ', nameTokens) : "Token";
        var baseTypes = isArtifact ? "Artifact Creature Token" : "Creature Token";
        return new(name, $"{baseTypes} — {name}", power, toughness, keywords);
    }

    private static string FormatTypes(string rawTypes)
    {
        var parts = rawTypes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var core = parts.Where(p => p is "Artifact" or "Creature" or "Enchantment" or "Land" or "Legendary").ToArray();
        var subs = parts.Except(core).ToArray();
        var left = core.Length > 0 ? $"{string.Join(' ', core)} Token" : "Creature Token";
        return subs.Length > 0 ? $"{left} — {string.Join(' ', subs)}" : left;
    }

    private static void ParsePt(string raw, out int power, out int toughness)
    {
        power = 1; toughness = 1;
        var slash = raw.IndexOf('/');
        if (slash <= 0) return;
        int.TryParse(raw[..slash], out power);
        int.TryParse(raw[(slash + 1)..], out toughness);
    }

    private static void TryAddKeyword(string rawKw, List<string> target)
    {
        var normalized = rawKw.Replace(" ", "", StringComparison.Ordinal);
        if (KnownKeywords.TryGetValue(normalized, out var canonical)) target.Add(canonical);
    }
}
