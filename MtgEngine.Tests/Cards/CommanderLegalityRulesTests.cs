using System.Text.Json;
using MtgEngine.Core.Cards;
using ScryfallImporter;

namespace MtgEngine.Tests.Cards;

public sealed class CommanderLegalityRulesTests
{
    [Fact]
    public void CanBeCommander_And_PartnerPairs_ShouldFollowOfficialRules()
    {
        var korvold = Def("k", "Korvold", ["Legendary"], ["Creature"], ["Dragon"], "", ["B", "R", "G"]);
        var windgrace = Def("lw", "Lord Windgrace", ["Legendary"], ["Planeswalker"], ["Windgrace"], "Lord Windgrace can be your commander.", ["B", "R", "G"]);
        var bear = Def("b", "Grizzly Bears", [], ["Creature"], ["Bear"], "", ["G"]);

        var tymna = Def("t", "Tymna", ["Legendary"], ["Creature"], ["Human"], "", ["W", "B"], ["Partner"]);
        var thrasios = Def("th", "Thrasios", ["Legendary"], ["Creature"], ["Merfolk"], "", ["G", "U"], ["Partner"]);
        var karlach = Def("ka", "Karlach", ["Legendary"], ["Creature"], ["Tiefling"], "Choose a Background", ["R"], ["Choose a Background"]);
        var hardy = Def("ho", "Hardy Outlander", ["Legendary"], ["Enchantment"], ["Background"], "", ["G"]);

        Assert.True(CommanderLegalityRules.CanBeCommander(korvold));
        Assert.True(CommanderLegalityRules.CanBeCommander(windgrace));
        Assert.False(CommanderLegalityRules.CanBeCommander(bear));

        Assert.True(CommanderLegalityRules.CanBePartnerPair(tymna, thrasios));
        Assert.True(CommanderLegalityRules.CanBePartnerPair(karlach, hardy));
        Assert.False(CommanderLegalityRules.CanBePartnerPair(korvold, tymna));
    }

    [Fact]
    public void ValidateDeckLegality_ShouldCatchBannedColorIdentityAndSingletonViolations()
    {
        var cmdr = Def("c", "Bello", ["Legendary"], ["Creature"], ["Raccoon"], "", ["R", "G"]);
        var forest = Def("f", "Forest", ["Basic"], ["Land"], ["Forest"], "", ["G"]);
        var island = Def("i", "Island", ["Basic"], ["Land"], ["Island"], "", ["U"]);
        var crypt = Def("mc", "Mana Crypt", [], ["Artifact"], [], "", [], legality: "banned");
        var bolt = Def("lb", "Lightning Bolt", [], ["Instant"], [], "", ["R"]);
        var rats = Def("rr", "Relentless Rats", [], ["Creature"], ["Rat"], "A deck can have any number of cards named Relentless Rats.", ["R"]);

        var catalog = new CardCatalog([cmdr, forest, island, crypt, bolt, rats]);
        var deck = new DeckList(
            "test.txt",
            [new DeckEntry(1, "Bello", true)],
            [
                new DeckEntry(20, "Forest"),
                new DeckEntry(1, "Island"),
                new DeckEntry(1, "Mana Crypt"),
                new DeckEntry(2, "Lightning Bolt"),
                new DeckEntry(5, "Relentless Rats")
            ],
            [],
            []);

        var issues = CommanderLegalityRules.ValidateDeckLegality(deck, catalog);
        Assert.Contains(issues, i => i.Contains("Mana Crypt"));
        Assert.Contains(issues, i => i.Contains("Island"));
        Assert.Contains(issues, i => i.Contains("Lightning Bolt"));
        Assert.DoesNotContain(issues, i => i.Contains("Forest"));
        Assert.DoesNotContain(issues, i => i.Contains("Relentless Rats"));

        var parsedBanlist = CommanderLegalityRules.ParseBanlistJson("""{"banned":["Jeweled Lotus","Dockside Extortionist"]}""");
        Assert.Contains("Jeweled Lotus", parsedBanlist);
    }

    [Fact]
    public void ScryfallCardMapper_ShouldExtractCommanderLegalityAndTokenAllParts()
    {
        const string json = """
        {
          "id": "abc-123",
          "oracle_id": "ora-123",
          "name": "Talrand, Sky Summoner",
          "mana_cost": "{2}{U}{U}",
          "colors": ["U"],
          "cmc": 4,
          "type_line": "Legendary Creature — Merfolk Wizard",
          "oracle_text": "Whenever you cast an instant or sorcery spell, create a 2/2 blue Drake creature token with flying.",
          "legalities": { "commander": "legal" },
          "all_parts": [
            { "component": "combo_piece", "name": "Talrand, Sky Summoner", "uri": "https://api.scryfall.com/cards/abc-123" },
            { "component": "token", "name": "Drake", "uri": "https://api.scryfall.com/cards/tok-drake" }
          ]
        }
        """;

        using var doc = JsonDocument.Parse(json);
        var mapped = ScryfallCardMapper.Map(doc.RootElement);
        Assert.Equal("legal", mapped.Definition.CommanderLegality);
        Assert.Equal(["U"], mapped.Definition.Colors);
        Assert.NotNull(mapped.TokenParts);
        var token = Assert.Single(mapped.TokenParts);
        Assert.Equal("Drake", token.Name);
        Assert.Equal("images/tokens/drake.jpg", token.RelativeImagePath);
    }

    [Fact]
    public void OnlineDeckFetcher_ShouldFormatArchidektAndMoxfieldJsonToDeckTxt()
    {
        const string archJson = """
        {
          "name": "Korvold Test",
          "cards": [
            { "quantity": 1, "categories": ["Commander"], "card": { "oracleCard": { "name": "Korvold, Fae-Cursed King" } } },
            { "quantity": 1, "categories": ["Ramp"], "card": { "oracleCard": { "name": "Sol Ring" } } },
            { "quantity": 1, "categories": ["Maybeboard"], "card": { "oracleCard": { "name": "Black Lotus" } } }
          ]
        }
        """;

        var (archName, archTxt) = OnlineDeckFetcher.FormatArchidektJsonToTxt(archJson);
        Assert.Equal("Korvold Test", archName);
        var parsedArch = new DeckTxtParser().Parse(archTxt);
        Assert.Single(parsedArch.Commanders);
        Assert.Equal("Korvold, Fae-Cursed King", parsedArch.Commanders[0].CardName);
        Assert.Single(parsedArch.Mainboard);
        Assert.Equal("Sol Ring", parsedArch.Mainboard[0].CardName);

        const string moxJson = """
        {
          "name": "Kuja Burn",
          "boards": {
            "commanders": { "k": { "quantity": 1, "card": { "name": "Kuja, Genome Sorcerer" } } },
            "mainboard": { "b": { "quantity": 1, "card": { "name": "Lightning Bolt" } } }
          }
        }
        """;

        var (moxName, moxTxt) = OnlineDeckFetcher.FormatMoxfieldJsonToTxt(moxJson);
        Assert.Equal("Kuja Burn", moxName);
        var parsedMox = new DeckTxtParser().Parse(moxTxt);
        Assert.Equal("Kuja, Genome Sorcerer", parsedMox.Commanders[0].CardName);
        Assert.Equal("Lightning Bolt", parsedMox.Mainboard[0].CardName);
    }

    private static CardDefinition Def(
        string id, string name, string[] supertypes, string[] types, string[] subtypes,
        string oracle, string[] colorIdentity, string[]? keywords = null, string legality = "legal") => new()
    {
        OracleId = id, ScryfallId = id, Name = name,
        TypeLine = string.Join(" ", supertypes.Concat(types)),
        Supertypes = supertypes, Types = types, Subtypes = subtypes,
        OracleText = oracle, ColorIdentity = colorIdentity,
        Keywords = keywords ?? [], CommanderLegality = legality
    };
}
