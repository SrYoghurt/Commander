using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class YgraAdditionalCoverageTests
{
    [Fact]
    public void P21_CircleOfDreamsDruid_ShouldAddManaForEachCreatureItsControllerControls()
    {
        var (engine, state) = CreateMatch();
        var druid = state.CreateCardInstance(Def("circle", "Circle of Dreams Druid", ["Creature"], ["Elf", "Druid"],
            "{T}: Add {G} for each creature you control.", "2", "1"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("bear-1", "Bear One", ["Creature"], ["Bear"], "", "2", "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("bear-2", "Bear Two", ["Creature"], ["Bear"], "", "2", "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("opp-bear", "Opponent Bear", ["Creature"], ["Bear"], "", "2", "2"), 1, Zone.Battlefield);

        Assert.Equal(3, ManaProductionRules.GetTapManaAmount(state, druid, ManaColor.Green));
        Run(engine, new TapPermanentForManaAction(0, druid.InstanceId, ManaColor.Green));

        Assert.Equal(3, state.Players[0].ManaPool.Green);
        Assert.Equal(0, state.Players[0].ManaPool.Colorless);
    }

    [Fact]
    public void P21_BagEndBanquet_ShouldCreateThreeFoodsWhenItEnters()
    {
        var (engine, state) = CreateMatch();
        var banquet = state.CreateCardInstance(BagEndBanquetDefinition(), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 6);

        Run(engine, new CastSpellAction(0, banquet.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(3, state.Battlefield.Select(state.GetCard)
            .Count(card => card.IsToken && card.Definition.Name == "Food"));
    }

    [Fact]
    public void P21_BagEndBanquet_ShouldAddColorlessForEachFoodItsControllerControls()
    {
        var (engine, state) = CreateMatch();
        var banquet = state.CreateCardInstance(BagEndBanquetDefinition(), 0, Zone.Battlefield);
        CreateFood(state, 0);
        CreateFood(state, 0);
        CreateFood(state, 1);

        Assert.Equal(2, ManaProductionRules.GetTapManaAmount(state, banquet, ManaColor.Colorless));
        Run(engine, new TapPermanentForManaAction(0, banquet.InstanceId, ManaColor.Colorless));

        Assert.Equal(2, state.Players[0].ManaPool.Colorless);
        Assert.Equal(0, state.Players[1].ManaPool.Colorless);
    }

    [Fact]
    public void P21_ElvesOfDeepShadow_ShouldDealOneDamageWhenTappedForBlackMana()
    {
        var (engine, state) = CreateMatch();
        var elf = state.CreateCardInstance(Def("deep-shadow", "Elves of Deep Shadow", ["Creature"], ["Elf", "Druid"],
            "{T}: Add {B}. This creature deals 1 damage to you.", "1", "1"), 0, Zone.Battlefield);

        var events = Run(engine, new TapPermanentForManaAction(0, elf.InstanceId, ManaColor.Black));

        Assert.Equal(1, state.Players[0].ManaPool.Black);
        Assert.Equal(39, state.Players[0].Life);
        Assert.Contains(events, gameEvent => gameEvent is DamageDealtEvent
            { SourceId: var sourceId, TargetId: 0, Amount: 1, IsCombatDamage: false } && sourceId == elf.InstanceId);
    }

    [Fact]
    public void P21_GildedGoose_ShouldCreateFoodWhenItEnters()
    {
        var (engine, state) = CreateMatch();
        var goose = state.CreateCardInstance(GildedGooseDefinition(), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);

        Run(engine, new CastSpellAction(0, goose.InstanceId));
        PassUntil(engine, match => match.Stack.Any(item => item.TriggerKey == "gilded_goose_etb_food"),
            "disparador de entrada de Gilded Goose");

        Assert.Contains(state.Stack, item => item.TriggerKey == "gilded_goose_etb_food");
        ResolveTopOfStack(engine);

        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");
    }

    [Fact]
    public void P21_GildedGoose_ShouldCreateFoodByPayingManaAndTapping()
    {
        var (engine, state) = CreateMatch();
        var goose = state.CreateCardInstance(GildedGooseDefinition(), 0, Zone.Battlefield);
        goose.HasSummoningSickness = false;
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new ActivateAbilityAction(0, goose.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.True(goose.IsTapped);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");
    }

    [Fact]
    public void P21_GildedGoose_ShouldSacrificeAFoodForOneChosenColor()
    {
        var (engine, state) = CreateMatch();
        var goose = state.CreateCardInstance(GildedGooseDefinition(), 0, Zone.Battlefield);
        goose.HasSummoningSickness = false;
        var ownFood = CreateFood(state, 0);
        var opponentFood = CreateFood(state, 1);

        Run(engine, new ActivateAbilityAction(0, goose.InstanceId, 1,
            ManaChoice: ManaColor.Red, CostCardIds: [ownFood.InstanceId]));

        Assert.Equal(1, state.Players[0].ManaPool.Red);
        Assert.Equal(Zone.Graveyard, ownFood.CurrentZone);
        Assert.Equal(Zone.Battlefield, opponentFood.CurrentZone);
        Assert.True(goose.IsTapped);
    }

    [Theory]
    [InlineData("Birds of Paradise", "Flying\n{T}: Add one mana of any color.", "Bird", ManaColor.Red)]
    [InlineData("Fyndhorn Elves", "{T}: Add {G}.", "Elf", ManaColor.Green)]
    public void P21_ManaDorks_ShouldProduceColorsPrintedInTheirOracleText(
        string cardName, string oracleText, string subtype, ManaColor color)
    {
        var (engine, state) = CreateMatch();
        var dork = state.CreateCardInstance(Def(cardName, cardName, ["Creature"], [subtype], oracleText, "1", "1"), 0, Zone.Battlefield);

        if (cardName == "Birds of Paradise")
            Assert.Equal(5, ManaProductionRules.GetAvailableTapColors(state, dork).Count);

        Run(engine, new TapPermanentForManaAction(0, dork.InstanceId, color));

        Assert.Equal(1, state.Players[0].ManaPool.GetAmount(color));
    }

    [Fact]
    public void P21_SolRing_ShouldAddTwoColorlessMana()
    {
        var (engine, state) = CreateMatch();
        var ring = state.CreateCardInstance(Def("sol-ring", "Sol Ring", ["Artifact"], [], "{T}: Add {C}{C}."), 0, Zone.Battlefield);

        Run(engine, new TapPermanentForManaAction(0, ring.InstanceId, ManaColor.Colorless));

        Assert.Equal(2, state.Players[0].ManaPool.Colorless);
    }

    [Fact]
    public void P21_HeroicIntervention_ShouldProtectAllAndOnlyItsControllerPermanents()
    {
        var (engine, state) = CreateMatch();
        var spell = state.CreateCardInstance(Def("heroic", "Heroic Intervention", ["Instant"], [], "", manaCost: "{1}{G}", manaValue: 2), 0, Zone.Hand);
        var ownCreature = state.CreateCardInstance(Def("own", "Own Bear", ["Creature"], [], "", "2", "2"), 0, Zone.Battlefield);
        var ownLand = state.CreateCardInstance(Def("forest", "Forest", ["Land"], ["Forest"], ""), 0, Zone.Battlefield);
        var opposingCreature = state.CreateCardInstance(Def("opponent", "Opponent Bear", ["Creature"], [], "", "2", "2"), 1, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Contains("Hexproof", ownCreature.UntilEndOfTurnKeywords);
        Assert.Contains("Indestructible", ownCreature.UntilEndOfTurnKeywords);
        Assert.Contains("Hexproof", ownLand.UntilEndOfTurnKeywords);
        Assert.Contains("Indestructible", ownLand.UntilEndOfTurnKeywords);
        Assert.Empty(opposingCreature.UntilEndOfTurnKeywords);
    }

    [Fact]
    public void P21_CullingRitual_ShouldDestroyNonlandsAndLetItsControllerChooseEachManaColor()
    {
        var (engine, state) = CreateMatch();
        var spell = state.CreateCardInstance(Def("culling", "Culling Ritual", ["Sorcery"], [], "", manaCost: "{2}{B}{G}", manaValue: 4), 0, Zone.Hand);
        var ownFood = CreateFood(state, 0);
        var ownTwoDrop = state.CreateCardInstance(Def("own-two", "Own Two Drop", ["Creature"], [], "", "2", "2", manaValue: 2), 0, Zone.Battlefield);
        var opponentTwoDrop = state.CreateCardInstance(Def("opponent-two", "Opponent Two Drop", ["Artifact"], [], "", manaValue: 2), 1, Zone.Battlefield);
        var threeDrop = state.CreateCardInstance(Def("three", "Three Drop", ["Enchantment"], [], "", manaValue: 3), 0, Zone.Battlefield);
        var land = state.CreateCardInstance(Def("land", "Forest", ["Land"], ["Forest"], ""), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, ownFood.CurrentZone);
        Assert.Equal(Zone.Graveyard, ownTwoDrop.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponentTwoDrop.CurrentZone);
        Assert.Equal(Zone.Battlefield, threeDrop.CurrentZone);
        Assert.Equal(Zone.Battlefield, land.CurrentZone);
        var choice = Assert.Single(state.PendingOptionChoices);
        Assert.Equal(4, choice.Options.Count);
        Run(engine, new ResolveOptionChoiceAction(0, choice.ChoiceId, 2));

        Assert.Equal(2, state.Players[0].ManaPool.Black);
        Assert.Equal(1, state.Players[0].ManaPool.Green);
    }

    private static (GameEngine Engine, GameState State) CreateMatch()
    {
        var players = new[] { new PlayerState(0, "J1"), new PlayerState(1, "J2") };
        var state = new GameState(players);
        foreach (var player in players)
            for (var index = 0; index < 8; index++)
                state.CreateCardInstance(TestCards.Forest(), player.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition GildedGooseDefinition() => Def(
        "gilded-goose", "Gilded Goose", ["Creature"], ["Bird"],
        "Flying\nWhen this creature enters, create a Food token.\n{1}{G}, {T}: Create a Food token.\n{T}, Sacrifice a Food: Add one mana of any color.",
        "0", "2", manaCost: "{G}", keywords: ["Flying"]);

    private static CardDefinition BagEndBanquetDefinition() => Def(
        "bag-end-banquet", "Bag End Banquet", ["Artifact"], [],
        "When this artifact enters, create three Food tokens.\n{T}: Add {C} for each Food you control.",
        manaCost: "{6}", manaValue: 6);

    private static CardInstance CreateFood(GameState state, int controllerId) => state.CreateCardInstance(new CardDefinition
    {
        OracleId = $"food-{controllerId}-{state.Cards.Count}",
        ScryfallId = string.Empty,
        Name = "Food",
        TypeLine = "Artifact Token — Food",
        Types = ["Artifact"],
        Subtypes = ["Food"]
    }, controllerId, Zone.Battlefield, isToken: true);

    private static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string[] subtypes,
        string oracleText,
        string power = "",
        string toughness = "",
        string manaCost = "",
        decimal manaValue = 0,
        string[]? keywords = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = manaValue,
        TypeLine = string.Join(" ", types.Concat(subtypes)),
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        Keywords = keywords ?? [],
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness
    };
}