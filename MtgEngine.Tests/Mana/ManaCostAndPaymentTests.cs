using MtgEngine.Core.Mana;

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
}
