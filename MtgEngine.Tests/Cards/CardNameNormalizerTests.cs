using System.Text;
using MtgEngine.Core.Cards;
using ScryfallImporter;

namespace MtgEngine.Tests.Cards;

public sealed class CardNameNormalizerTests
{
    [Fact]
    public void Fold_ShouldStripDiacriticsPunctuationAndNormalizeSplitSeparator()
    {
        Assert.Equal("lorienrevealed", CardNameNormalizer.Fold("Lórien Revealed"));
        Assert.Equal("lorienrevealed", CardNameNormalizer.Fold("Lorien Revealed"));
        Assert.Equal("urzas-saga".Replace("-", ""), CardNameNormalizer.Fold("Urza’s Saga"));
        Assert.Equal("fire//ice", CardNameNormalizer.Fold("Fire /// Ice"));
        Assert.Equal("fire//ice", CardNameNormalizer.Fold("Fire // Ice"));
    }

    [Fact]
    public void CardCatalog_ShouldResolveAccentsArenaPrefixAndFrontFace()
    {
        var lorien = Def("1", "Lórien Revealed");
        var bowmasters = Def("2", "Orcish Bowmasters");
        var pathway = Def("3", "Clearwater Pathway // Murkwater Pathway");
        var split = Def("4", "Fire // Ice");

        var catalog = new CardCatalog([lorien, bowmasters, pathway, split]);

        Assert.True(catalog.TryGetByName("Lorien Revealed", out var foundLorien));
        Assert.Equal("Lórien Revealed", foundLorien.Name);

        Assert.True(catalog.TryGetByName("A-Orcish Bowmasters", out var foundBow));
        Assert.Equal("Orcish Bowmasters", foundBow.Name);

        Assert.True(catalog.TryGetByName("Clearwater Pathway", out var foundPathway));
        Assert.Equal("Clearwater Pathway // Murkwater Pathway", foundPathway.Name);

        Assert.True(catalog.TryGetByName("Fire /// Ice", out var foundSplit));
        Assert.Equal("Fire // Ice", foundSplit.Name);
    }

    [Fact]
    public void CardCatalog_Fingerprint_ShouldBeOrderIndependentAndSensitiveToChanges()
    {
        var a = Def("oracle-a", "Sol Ring");
        var b = Def("oracle-b", "Arcane Signet");
        var c = Def("oracle-c", "Command Tower");

        var cat1 = new CardCatalog([a, b]);
        var cat2 = new CardCatalog([b, a]);
        var cat3 = new CardCatalog([a, b, c]);

        Assert.Equal(12, cat1.Fingerprint.Length);
        Assert.Equal(cat1.Fingerprint, cat2.Fingerprint);
        Assert.NotEqual(cat1.Fingerprint, cat3.Fingerprint);
        Assert.Equal("empty", new CardCatalog([]).Fingerprint);
    }

    [Fact]
    public async Task BulkCardsFilter_ShouldMatchAccentedAndTripleSlashNames()
    {
        const string json = """
        [
          {"oracle_id":"o1","id":"s1","name":"Lórien Revealed","layout":"normal","type_line":"Sorcery","mana_cost":"{3}{U}{U}","cmc":5},
          {"oracle_id":"o2","id":"s2","name":"Fire // Ice","layout":"split","type_line":"Instant // Instant","mana_cost":"{1}{R} // {1}{U}","cmc":4}
        ]
        """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var filter = new BulkCardsFilter();
        var result = await filter.FilterAsync(stream, ["Lorien Revealed", "Fire /// Ice"]);

        Assert.Empty(result.MissingCardNames);
        Assert.Equal(2, result.MatchedCards.Count);
        Assert.Contains(result.MatchedCards, c => c.Definition.Name == "Lórien Revealed");
        Assert.Contains(result.MatchedCards, c => c.Definition.Name == "Fire // Ice");
    }

    private static CardDefinition Def(string id, string name) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = "Instant"
    };
}
