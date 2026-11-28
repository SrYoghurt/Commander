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

    [Fact]
    public void Parse_ShouldResetToMainboardAfterBlankLineAndParseAlphanumericCollectorNumbers()
    {
        const string content = """
            // COMMANDER
            1 Kuja, Genome Sorcerer (FIN) 399 *F*

            1 Act on Impulse (PLST) M15-126
            1 Swamp (PRW2) B04 *F*
            1 Dreadhorde Arcanist (PWAR) 125s *F*
            """;

        var deck = _parser.Parse(content, "Kuja.txt");

        Assert.Empty(deck.Warnings);
        Assert.Single(deck.Commanders);
        Assert.Equal("Kuja, Genome Sorcerer", deck.Commanders[0].CardName);

        Assert.Equal(3, deck.Mainboard.Count);
        Assert.Equal("Act on Impulse", deck.Mainboard[0].CardName);
        Assert.Equal("PLST", deck.Mainboard[0].SetCode);
        Assert.Equal("M15-126", deck.Mainboard[0].CollectorNumber);
        Assert.Equal("Swamp", deck.Mainboard[1].CardName);
        Assert.Equal("B04", deck.Mainboard[1].CollectorNumber);
        Assert.Equal("Dreadhorde Arcanist", deck.Mainboard[2].CardName);
        Assert.Equal("125s", deck.Mainboard[2].CollectorNumber);
    }

    [Fact]
    public void Parse_ShouldParseLowercaseSetCodesDoubleFacedNamesAndEtchedTags()
    {
        const string content = """
            // COMMANDER
            1x Zethi, Arcane Blademaster (sld) 432

            1x Primal Amulet // Primal Wellspring (xln) 243
            1x Nissa, Vastwood Seer // Nissa, Sage Animist (plst) ORI-189
            1 Yavimaya, Cradle of Growth (MH2) 441 *E*
            """;

        var deck = _parser.Parse(content, "chunli.txt");

        Assert.Empty(deck.Warnings);
        Assert.Single(deck.Commanders);
        Assert.Equal("Zethi, Arcane Blademaster", deck.Commanders[0].CardName);
        Assert.Equal("SLD", deck.Commanders[0].SetCode);
        Assert.Equal("432", deck.Commanders[0].CollectorNumber);

        Assert.Equal(3, deck.Mainboard.Count);
        Assert.Equal("Primal Amulet // Primal Wellspring", deck.Mainboard[0].CardName);
        Assert.Equal("XLN", deck.Mainboard[0].SetCode);
        Assert.Equal("Nissa, Vastwood Seer // Nissa, Sage Animist", deck.Mainboard[1].CardName);
        Assert.Equal("PLST", deck.Mainboard[1].SetCode);
        Assert.Equal("ORI-189", deck.Mainboard[1].CollectorNumber);
        Assert.Equal("Yavimaya, Cradle of Growth", deck.Mainboard[2].CardName);
        Assert.Equal("MH2", deck.Mainboard[2].SetCode);
        Assert.Equal("441", deck.Mainboard[2].CollectorNumber);
    }
}
