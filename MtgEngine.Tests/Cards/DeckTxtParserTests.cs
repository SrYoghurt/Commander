using MtgEngine.Core.Cards;

namespace MtgEngine.Tests.Cards;

public sealed class DeckTxtParserTests
{
    private readonly DeckTxtParser _parser = new();

    [Fact]
    public void Parse_ShouldExtractCommandersMainboardAndSideboardAcrossFormats()
    {
        const string content = """
            // Commander
            1 Atraxa, Praetors' Voice (CM2) 10 *F*

            Deck
            1x Sol Ring (CMM) 410
            1 Arcane Signet
            10 Forest

            SIDEBOARD:
            1 Swords to Plowshares

            MAYBEBOARD:
            1 Mana Crypt
            """;

        var deck = _parser.Parse(content, "jugador1_mazo1.txt");

        Assert.Equal("jugador1_mazo1.txt", deck.SourceName);
        Assert.Empty(deck.Warnings);
        Assert.Single(deck.Commanders);
        Assert.Equal("Atraxa, Praetors' Voice", deck.Commanders[0].CardName);
        Assert.Equal("CM2", deck.Commanders[0].SetCode);
        Assert.Equal("10", deck.Commanders[0].CollectorNumber);

        Assert.Equal(3, deck.Mainboard.Count);
        Assert.Equal("Sol Ring", deck.Mainboard[0].CardName);
        Assert.Equal(10, deck.Mainboard[2].Quantity);

        Assert.Single(deck.Sideboard);
        Assert.Equal("Swords to Plowshares", deck.Sideboard[0].CardName);
        Assert.DoesNotContain("Mana Crypt", deck.GetUniqueCardNames());
    }

    [Fact]
    public void Parse_ShouldDetectArchidektCommanderTagAndDeduplicateNames()
    {
        const string content = """
            1 Lathril, Blade of the Elves *CMDR*
            1 Sol Ring
            1 sol ring
            linea invalida sin cantidad
            """;

        var deck = _parser.Parse(content);

        Assert.Single(deck.Commanders);
        Assert.Equal("Lathril, Blade of the Elves", deck.Commanders[0].CardName);
        Assert.Equal(2, deck.GetUniqueCardNames().Count);
        Assert.Single(deck.Warnings);
    }
}
