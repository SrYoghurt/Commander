using GodotClient.Services;

namespace GodotClient.Tests.Services;

public sealed class PromptOptionTextFormatterTests
{
    [Fact]
    public void P27_ShortOption_ShouldRemainUnchanged()
    {
        Assert.Equal("Elegir modo", PromptOptionTextFormatter.FormatForButton(" Elegir   modo "));
    }

    [Fact]
    public void P27_LongOption_ShouldWrapToTwoLinesAndKeepBothEnds()
    {
        const string text = "Exilia todas las cartas de criatura del cementerio de cada oponente y devuelve a tu mano una carta legendaria";

        var formatted = PromptOptionTextFormatter.FormatForButton(text);
        var lines = formatted.Split('\n');

        Assert.Equal(2, lines.Length);
        Assert.Contains("Exilia", lines[0]);
        Assert.Contains("legendaria", lines[1]);
        Assert.Contains('…', formatted);
    }
}