using MtgEngine.Core.Cards;

namespace MtgEngine.Tests.Support;

/// <summary>
/// Factoría de <see cref="CardDefinition"/> mínimas para construir estados de prueba en código.
/// </summary>
internal static class TestCards
{
    public static CardDefinition Creature(
        string id,
        string name,
        string power,
        string toughness,
        string[]? keywords = null,
        string[]? supertypes = null,
        string manaCost = "") => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = supertypes is { Length: > 0 } ? $"{string.Join(" ", supertypes)} Creature" : "Creature",
        Types = ["Creature"],
        Supertypes = supertypes ?? [],
        BasePower = power,
        BaseToughness = toughness,
        Keywords = keywords ?? []
    };

    public static CardDefinition Forest() => new()
    {
        OracleId = "forest",
        ScryfallId = "forest",
        Name = "Forest",
        TypeLine = "Basic Land — Forest",
        Types = ["Land"],
        Subtypes = ["Forest"]
    };

    public static CardDefinition Spell(string id, string name, string manaCost, string type) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = type,
        Types = [type]
    };
}
