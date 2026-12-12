using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Support;

internal static class BelloTestSupport
{
    public static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 4)
    {
        var state = new GameState(Enumerable.Range(0, playerCount)
            .Select(index => new PlayerState(index, $"J{index + 1}")).ToList());
        foreach (var player in state.Players)
        {
            for (var index = 0; index < 10; index++)
                state.CreateCardInstance(Def($"lib-{player.PlayerId}-{index}", "Wastes", ["Land"]), player.PlayerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        foreach (var player in state.Players)
        {
            player.Hand.Clear();
            player.CardsDrawnThisTurn = 0;
            player.CardsDrawnThisTurnIds.Clear();
        }
        return (engine, state);
    }

    public static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string manaCost = "",
        string[]? supertypes = null,
        string[]? subtypes = null,
        string oracleText = "",
        decimal mv = 0,
        string[]? colors = null,
        string[]? colorIdentity = null,
        string? basePower = null,
        string? baseToughness = null,
        string[]? keywords = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = mv,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types).Concat(subtypes ?? [])),
        Supertypes = supertypes ?? [],
        Types = types,
        Subtypes = subtypes ?? [],
        Keywords = keywords ?? [],
        BasePower = basePower,
        BaseToughness = baseToughness,
        Colors = colors ?? [],
        ColorIdentity = colorIdentity ?? colors ?? [],
        OracleText = oracleText
    };
}
