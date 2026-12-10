namespace MtgEngine.Core.Cards;

/// <summary>
/// Clasifica texto de reglas para indicadores visuales sin atribuir nombres de cartas al motor.
/// </summary>
public static class CardAbilityClassifier
{
    private static readonly HashSet<string> StaticKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "Changeling", "Deathtouch", "Defender", "Devoid", "Double strike", "First strike", "Flash", "Flying",
        "Haste", "Hexproof", "Indestructible", "Intimidate", "Lifelink", "Menace", "Protection",
        "Reach", "Shroud", "Trample", "Vigilance"
    };

    public static bool HasStaticAbilities(string oracleText, IReadOnlyList<string> keywords)
    {
        ArgumentNullException.ThrowIfNull(oracleText);
        ArgumentNullException.ThrowIfNull(keywords);
        if (keywords.Any(IsStaticKeyword)) return true;

        return oracleText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(line => !line.Contains(':') && !IsTriggeredAbilityLine(line));
    }

    private static bool IsStaticKeyword(string keyword)
    {
        var keywordName = keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
        return StaticKeywords.Contains(keyword)
            || keywordName is not null
            && (StaticKeywords.Contains(keywordName) || keywordName.EndsWith("walk", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsTriggeredAbilityLine(string line) =>
        line.StartsWith("When ", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("Whenever ", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("At the beginning", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("At end of", StringComparison.OrdinalIgnoreCase)
        || line.StartsWith("At the end", StringComparison.OrdinalIgnoreCase);
}