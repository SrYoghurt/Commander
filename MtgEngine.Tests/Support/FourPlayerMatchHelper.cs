using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Support;

/// <summary>
/// Helpers reutilizables para montar partidas 4P en Main1 y construir definiciones de cartas sintéticas.
/// </summary>
internal static class FourPlayerMatchHelper
{
    public static (GameEngine Engine, GameState State) CreateMain1()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Wastes", ["Land"]);
        foreach (var p in players)
            for (var i = 0; i < 10; i++)
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);

        var engine = new GameEngine(state);
        engine.StartMatch();
        PassRound(engine);
        PassRound(engine);
        return (engine, state);
    }

    public static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    public static CardDefinition Def(
        string id, string name, string[] types, string? power = null, string? toughness = null,
        string manaCost = "", decimal mv = 0, string[]? subtypes = null, string[]? supertypes = null,
        string[]? keywords = null, string[]? colors = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = mv,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types,
        Subtypes = subtypes ?? [],
        Supertypes = supertypes ?? [],
        ColorIdentity = colors ?? [],
        Keywords = keywords ?? [],
        BasePower = power,
        BaseToughness = toughness
    };
}
