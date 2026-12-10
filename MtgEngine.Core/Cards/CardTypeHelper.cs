namespace MtgEngine.Core.Cards;

/// <summary>
/// Consultas puras sobre tipos, subtipos y keywords de una <see cref="CardDefinition"/>.
/// </summary>
public static class CardTypeHelper
{
    public static bool HasType(CardDefinition definition, string typeName) =>
        definition.Types.Count > 0
            ? definition.Types.Any(t => t.Equals(typeName, StringComparison.OrdinalIgnoreCase))
            : CardFaceHelper.GetFrontFaceTypeLine(definition).Contains(typeName, StringComparison.OrdinalIgnoreCase);

    public static bool HasType(CardFaceDefinition face, string typeName) =>
        face.Types.Any(t => t.Equals(typeName, StringComparison.OrdinalIgnoreCase))
        || face.TypeLine.Contains(typeName, StringComparison.OrdinalIgnoreCase);

    public static bool HasKeyword(CardDefinition definition, string keyword) =>
        definition.Keywords.Any(k => k.Equals(keyword, StringComparison.OrdinalIgnoreCase));

    public static bool IsLand(CardDefinition definition) => HasType(definition, "Land");

    public static bool IsCreature(CardDefinition definition) => HasType(definition, "Creature");

    public static bool IsInstantOrSorcery(CardDefinition definition) =>
        HasType(definition, "Instant") || HasType(definition, "Sorcery");

    public static bool CanCastAtInstantSpeed(CardDefinition definition) =>
        HasType(definition, "Instant") || HasKeyword(definition, "Flash")
        || definition.OracleText.Contains("as though it had flash", StringComparison.OrdinalIgnoreCase);

    public static bool RequiresSacrificeAtNextCleanupIfCastOutsideSorceryTiming(CardDefinition definition) =>
        definition.OracleText.Contains(
            "controller of the permanent it becomes sacrifices it at the beginning of the next cleanup step",
            StringComparison.OrdinalIgnoreCase);

    public static bool IsLegendary(CardDefinition definition) =>
        definition.Supertypes.Any(s => s.Equals("Legendary", StringComparison.OrdinalIgnoreCase))
        || definition.TypeLine.Contains("Legendary", StringComparison.OrdinalIgnoreCase);

    public static bool IsBasicLand(CardDefinition definition) =>
        IsLand(definition)
        && definition.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));

    public static bool IsColored(CardDefinition definition) => GetColors(definition).Count > 0;

    public static bool IsColorless(CardDefinition definition) => !IsColored(definition);

    public static bool HasColor(CardDefinition definition, string colorCode) => definition.Colors is { } colors
        ? colors.Any(c => c.Equals(colorCode, StringComparison.OrdinalIgnoreCase))
        : !HasKeyword(definition, "Devoid")
            && (ManaCostContainsColor(definition.ManaCost, colorCode)
                || definition.ColorIdentity.Any(c => c.Equals(colorCode, StringComparison.OrdinalIgnoreCase)));

    private static IReadOnlyList<string> GetColors(CardDefinition definition) => definition.Colors
        ?? (HasKeyword(definition, "Devoid")
            ? []
            : new[] { "W", "U", "B", "R", "G" }.Where(color => ManaCostContainsColor(definition.ManaCost, color)).ToArray());

    private static bool ManaCostContainsColor(string manaCost, string colorCode) =>
        manaCost.Split(['{', '}', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Any(symbol => symbol.Equals(colorCode, StringComparison.OrdinalIgnoreCase));
}
