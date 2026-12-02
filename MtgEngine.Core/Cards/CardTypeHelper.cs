namespace MtgEngine.Core.Cards;

/// <summary>
/// Consultas puras sobre tipos, subtipos y keywords de una <see cref="CardDefinition"/>.
/// </summary>
public static class CardTypeHelper
{
    public static bool HasType(CardDefinition definition, string typeName) =>
        definition.Types.Any(t => t.Equals(typeName, StringComparison.OrdinalIgnoreCase))
        || definition.TypeLine.Contains(typeName, StringComparison.OrdinalIgnoreCase);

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
        HasType(definition, "Instant") || HasKeyword(definition, "Flash");

    public static bool IsLegendary(CardDefinition definition) =>
        definition.Supertypes.Any(s => s.Equals("Legendary", StringComparison.OrdinalIgnoreCase))
        || definition.TypeLine.Contains("Legendary", StringComparison.OrdinalIgnoreCase);

    public static bool IsBasicLand(CardDefinition definition) =>
        IsLand(definition)
        && definition.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));

    public static bool HasColor(CardDefinition definition, string colorCode) =>
        definition.ManaCost.Contains($"{{{colorCode}}}", StringComparison.OrdinalIgnoreCase)
        || definition.ManaCost.Contains($"{colorCode}}}", StringComparison.OrdinalIgnoreCase)
        || definition.ColorIdentity.Any(c => c.Equals(colorCode, StringComparison.OrdinalIgnoreCase));
}
