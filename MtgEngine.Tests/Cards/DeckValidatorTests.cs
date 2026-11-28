using MtgEngine.Core.Cards;

namespace MtgEngine.Tests.Cards;

public sealed class DeckValidatorTests
{
    [Fact]
    public void CardCatalog_ShouldResolveExactAndDoubleFacedFrontNamesCaseInsensitively()
    {
        var catalog = new CardCatalog(
        [
            CreateCard("Sol Ring", "images/sol.jpg"),
            CreateCard("Primal Amulet // Primal Wellspring", "images/primal.jpg")
        ]);

        Assert.True(catalog.TryGetByName("sol ring", out var solRing));
        Assert.Equal("Sol Ring", solRing.Name);

        Assert.True(catalog.TryGetByName("Primal Amulet", out var frontMatch));
        Assert.Equal("Primal Amulet // Primal Wellspring", frontMatch.Name);

        Assert.True(catalog.TryGetByName("primal amulet // primal wellspring", out var fullMatch));
        Assert.Equal("Primal Amulet // Primal Wellspring", fullMatch.Name);
    }

    [Fact]
    public void Validate_ShouldReportReadyForValid100CardCommanderDeck()
    {
        var catalog = new CardCatalog(
        [
            CreateCard("Korvold, Fae-Cursed King", "images/korvold.jpg"),
            CreateCard("Sol Ring", "images/sol.jpg"),
            CreateCard("Swamp", "images/swamp.jpg")
        ]);
        var validator = new DeckValidator(catalog, _ => true);

        var deck = new DeckList(
            "Korvold.txt",
            [new DeckEntry(1, "Korvold, Fae-Cursed King", IsCommander: true)],
            [
                new DeckEntry(1, "Sol Ring"),
                new DeckEntry(98, "Swamp")
            ],
            [],
            []);

        var result = validator.Validate(deck);

        Assert.True(result.IsCatalogComplete);
        Assert.True(result.IsReady);
        Assert.Equal(100, result.TotalMainAndCommanders);
        Assert.Single(result.Commanders);
        Assert.Equal("images/korvold.jpg", result.Commanders[0].ImagePath);
        Assert.Empty(result.MissingDefinitions);
        Assert.Empty(result.MissingImages);
    }

    [Fact]
    public void Validate_ShouldReportMissingDefinitionsAndMissingImages()
    {
        var catalog = new CardCatalog(
        [
            CreateCard("Kuja, Genome Sorcerer", "images/kuja.jpg"),
            CreateCard("Mountain", "images/mountain.jpg")
        ]);
        var validator = new DeckValidator(catalog, path => path == "images/kuja.jpg");

        var deck = new DeckList(
            "Kuja.txt",
            [new DeckEntry(1, "Kuja, Genome Sorcerer", IsCommander: true)],
            [
                new DeckEntry(1, "Unknown Card"),
                new DeckEntry(98, "Mountain")
            ],
            [],
            []);

        var result = validator.Validate(deck);

        Assert.False(result.IsCatalogComplete);
        Assert.False(result.IsReady);
        Assert.Equal(["Unknown Card"], result.MissingDefinitions);
        Assert.Equal(["Mountain"], result.MissingImages);
    }

    private static CardDefinition CreateCard(string name, string imagePath)
    {
        return new CardDefinition
        {
            OracleId = Guid.NewGuid().ToString("N"),
            ScryfallId = Guid.NewGuid().ToString("N"),
            Name = name,
            ImagePath = imagePath
        };
    }
}
