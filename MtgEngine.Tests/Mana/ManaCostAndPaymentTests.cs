using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Mana;

public sealed class ManaCostAndPaymentTests
{
    [Fact]
    public void Parse_ShouldHandleStandardHybridColorlessAndXSymbols()
    {
        var cost = ManaCostParser.Parse("{2}{B}{B/G}{C}{X}");

        Assert.Equal(2, cost.Generic);
        Assert.Equal(1, cost.Black);
        Assert.Equal(1, cost.Colorless);
        Assert.Equal(1, cost.XCount);
        Assert.Single(cost.HybridRequirements);
        Assert.Equal([ManaColor.Black, ManaColor.Green], cost.HybridRequirements[0].Options);
        Assert.Equal(5, cost.ManaValue);
    }

    [Fact]
    public void Parse_ShouldReturnZeroForEmptyCostAndThrowForUnknownSymbol()
    {
        Assert.Equal(ManaCost.Zero, ManaCostParser.Parse(string.Empty));
        Assert.Throws<FormatException>(() => ManaCostParser.Parse("{Z}"));
    }

    [Fact]
    public void TryPay_ShouldSolveHybridAndPreservePoolOnFailure()
    {
        var cost = ManaCostParser.Parse("{B}{B/G}{1}");
        var pool = new ManaPool();
        pool.Add(ManaColor.Black, 1);
        pool.Add(ManaColor.Green, 1);
        pool.Add(ManaColor.Red, 1);

        Assert.True(ManaPaymentSolver.CanPay(pool, cost));
        Assert.Equal(3, pool.Total); // CanPay no muta el pool

        Assert.True(ManaPaymentSolver.TryPay(pool, cost));
        Assert.Equal(0, pool.Total);

        var insufficient = new ManaPool();
        insufficient.Add(ManaColor.Black, 1);
        insufficient.Add(ManaColor.Green, 1);

        Assert.False(ManaPaymentSolver.TryPay(insufficient, cost));
        Assert.Equal(2, insufficient.Total); // Fallo atómico: no consume maná
    }

    [Fact]
    public void TryPay_ShouldIncludeCommanderTaxAndXValueAndDrainColorlessFirst()
    {
        var cost = ManaCostParser.Parse("{X}{G}");
        var pool = new ManaPool();
        pool.Add(ManaColor.Colorless, 3);
        pool.Add(ManaColor.Green, 2);
        pool.Add(ManaColor.Blue, 1);

        // X=2 + Commander Tax +2 = 4 genérico + 1 verde (total 5)
        Assert.True(ManaPaymentSolver.TryPay(pool, cost, additionalGenericTax: 2, xValue: 2));
        Assert.Equal(0, pool.Colorless);
        Assert.Equal(0, pool.Blue);
        Assert.Equal(1, pool.Green);
    }

    [Fact]
    public void MysticGateAndCostedManaSources_ShouldNotGrantFreeTapMana_AndFilterExactPair()
    {
        var gate = new CardDefinition
        {
            OracleId = "mg",
            ScryfallId = "mg",
            Name = "Mystic Gate",
            TypeLine = "Land",
            Types = ["Land"],
            OracleText = "{T}: Add {C}.\n{W/U}, {T}: Add {W}{W}, {W}{U}, or {U}{U}."
        };
        var signet = new CardDefinition
        {
            OracleId = "rs",
            ScryfallId = "rs",
            Name = "Rakdos Signet",
            ManaCost = "{2}",
            TypeLine = "Artifact",
            Types = ["Artifact"],
            OracleText = "{1}, {T}: Add {B}{R}."
        };

        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(gate));
        Assert.Empty(ManaProductionRules.GetAvailableTapColors(signet));

        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = new CardDefinition { OracleId = "f", ScryfallId = "f", Name = "Island", TypeLine = "Land", Types = ["Land"], Subtypes = ["Island"], Supertypes = ["Basic"] };
        foreach (var p in players)
            for (var i = 0; i < 10; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var gateId = state.CreateCardInstance(gate, 0, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        while (engine.State.CurrentStep != TurnStep.Main1)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));

        Assert.False(engine.CanExecuteAction(new TapPermanentForManaAction(0, gateId, ManaColor.White)));
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, gateId, 1)));

        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, gateId, 1)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.White);
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
        Assert.Equal(2, state.Players[0].ManaPool.Total);
        Assert.True(state.GetCard(gateId).IsTapped);
    }
}
