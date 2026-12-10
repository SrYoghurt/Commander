using MtgEngine.Core.Cards;

namespace MtgEngine.Tests.Cards;

public sealed class CardAbilityClassifierTests
{
    [Theory]
    [InlineData("Creatures you control get +1/+1.", true)]
    [InlineData("Whenever another creature enters, draw a card.", false)]
    [InlineData("{T}: Add {G}.", false)]
    [InlineData("", false)]
    public void P27_StaticAbilityIndicator_ShouldExcludeActivatedAndTriggeredLines(string oracleText, bool expected)
    {
        Assert.Equal(expected, CardAbilityClassifier.HasStaticAbilities(oracleText, []));
    }

    [Fact]
    public void P27_StaticAbilityIndicator_ShouldRecognizeKeywordAbilities()
    {
        Assert.True(CardAbilityClassifier.HasStaticAbilities(string.Empty, ["Flying"]));
    }

    [Fact]
    public void P27_StaticAbilityIndicator_ShouldNotClassifyCyclingAsStatic()
    {
        Assert.False(CardAbilityClassifier.HasStaticAbilities(string.Empty, ["Cycling {2}"]));
        Assert.False(CardAbilityClassifier.HasStaticAbilities(string.Empty, ["Ward {2}"]));
    }
}