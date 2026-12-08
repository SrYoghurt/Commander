using System.Text;
using MtgEngine.Core.Cards;
using ScryfallImporter;

namespace MtgEngine.Tests.Cards;

public sealed class BulkCardsFilterTests
{
    [Fact]
    public async Task FilterAsync_ShouldMatchRegularAndDoubleFacedCardsAndExcludeTokens()
    {
        const string bulkJson = """
            [
              {
                "id": "art-1",
                "oracle_id": "oracle-art",
                "name": "Sol Ring // Sol Ring",
                "layout": "art_series"
              },
              {
                "id": "sol-1",
                "oracle_id": "oracle-sol",
                "name": "Sol Ring",
                "layout": "normal",
                "mana_cost": "{1}",
                "cmc": 1.0,
                "type_line": "Artifact",
                "color_identity": [],
                "oracle_text": "{T}: Add {C}{C}.",
                "keywords": [],
                "image_uris": { "normal": "https://img.example/sol.jpg" }
              },
              {
                "id": "atraxa-1",
                "oracle_id": "oracle-atraxa",
                "name": "Atraxa, Praetors' Voice",
                "layout": "normal",
                "mana_cost": "{G}{W}{U}{B}",
                "cmc": 4.0,
                "type_line": "Legendary Creature — Phyrexian Angel Horror",
                "power": "4",
                "toughness": "4",
                "color_identity": ["B", "G", "U", "W"],
                "oracle_text": "Flying, vigilance, deathtouch, lifelink",
                "keywords": ["Flying", "Vigilance", "Deathtouch", "Lifelink"],
                "image_uris": { "normal": "https://img.example/atraxa.jpg" }
              },
              {
                "id": "bala-1",
                "oracle_id": "oracle-bala",
                "name": "Bala Ged Recovery // Bala Ged Sanctuary",
                "layout": "modal_dfc",
                "cmc": 3.0,
                "color_identity": ["G"],
                "keywords": [],
                "card_faces": [
                  {
                    "name": "Bala Ged Recovery",
                    "mana_cost": "{2}{G}",
                    "type_line": "Sorcery",
                    "oracle_text": "Return target card from your graveyard to your hand.",
                    "image_uris": { "normal": "https://img.example/bala.jpg" }
                  },
                  {
                    "name": "Bala Ged Sanctuary",
                    "type_line": "Land",
                    "oracle_text": "Bala Ged Sanctuary enters the battlefield tapped."
                  }
                ]
              }
            ]
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(bulkJson));
        var filter = new BulkCardsFilter();

        var result = await filter.FilterAsync(
            stream,
            ["Sol Ring", "Atraxa, Praetors' Voice", "Bala Ged Recovery", "Nonexistent Card"]);

        Assert.Equal(3, result.MatchedCards.Count);
        Assert.Equal(["Nonexistent Card"], result.MissingCardNames);

        var atraxa = result.MatchedCards.Single(c => c.Definition.Name == "Atraxa, Praetors' Voice").Definition;
        Assert.Equal(["Legendary"], atraxa.Supertypes);
        Assert.Equal(["Creature"], atraxa.Types);
        Assert.Equal(["Phyrexian", "Angel", "Horror"], atraxa.Subtypes);
        Assert.Equal("4", atraxa.BasePower);
        Assert.Equal("images/atraxa-1.jpg", atraxa.ImagePath);

        var bala = result.MatchedCards.Single(c => c.Definition.Name.StartsWith("Bala Ged", StringComparison.Ordinal));
        Assert.Equal("https://img.example/bala.jpg", bala.ImageUrl);
        Assert.Equal("{2}{G}", bala.Definition.ManaCost);
    }

    [Fact]
    public async Task FilterAsync_ShouldNotReportFrontAndFullNamesAsSeparateCards()
    {
        const string bulkJson = """
            [
              {
                "id": "primal-1",
                "oracle_id": "oracle-primal",
                "name": "Primal Amulet // Primal Wellspring",
                "layout": "transform",
                "cmc": 4.0,
                "card_faces": [
                  {
                    "name": "Primal Amulet",
                    "mana_cost": "{4}",
                    "type_line": "Artifact",
                    "oracle_text": "Transforms after four counters.",
                    "image_uris": { "normal": "https://img.example/primal.jpg" }
                  },
                  {
                    "name": "Primal Wellspring",
                    "type_line": "Land",
                    "oracle_text": "Add one mana.",
                    "image_uris": { "normal": "https://img.example/wellspring.jpg" }
                  }
                ]
              }
            ]
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(bulkJson));
        var result = await new BulkCardsFilter().FilterAsync(
            stream,
            ["Primal Amulet", "Primal Amulet // Primal Wellspring"]);

        Assert.Single(result.MatchedCards);
        Assert.Empty(result.MissingCardNames);
    }

    [Fact]
    public async Task CardsPoolSerializer_ShouldRoundTripCardDefinitions()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"cards_pool_{Guid.NewGuid():N}.json");
        try
        {
            var expected = new[]
            {
                new CardDefinition
                {
                    OracleId = "o-1",
                    ScryfallId = "s-1",
                    Name = "Sol Ring",
                    ManaCost = "{1}",
                    ManaValue = 1m,
                    TypeLine = "Artifact",
                    Types = ["Artifact"],
                    Colors = [],
                    ImagePath = "images/s-1.jpg"
                }
            };

            await CardsPoolSerializer.SaveAsync(tempFile, expected);
            var loaded = await CardsPoolSerializer.LoadAsync(tempFile);

            Assert.Single(loaded);
            Assert.Equal("Sol Ring", loaded[0].Name);
            Assert.Empty(loaded[0].Colors!);
            Assert.Equal("images/s-1.jpg", loaded[0].ImagePath);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public async Task FilterAsync_ShouldSupportJsonLinesFormat()
    {
        const string jsonl = """
            {"id":"sol-1","oracle_id":"o-sol","name":"Sol Ring","layout":"normal","mana_cost":"{1}","cmc":1.0,"type_line":"Artifact"}
            {"id":"cmd-1","oracle_id":"o-cmd","name":"Command Tower","layout":"normal","mana_cost":"","cmc":0.0,"type_line":"Land"}
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(jsonl));
        var filter = new BulkCardsFilter();

        var result = await filter.FilterAsync(stream, ["Command Tower"]);

        Assert.Single(result.MatchedCards);
        Assert.Equal("Command Tower", result.MatchedCards[0].Definition.Name);
        Assert.Empty(result.MissingCardNames);
    }
}
