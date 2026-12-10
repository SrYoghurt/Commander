using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class ProsperManaAndArtifactsTests
{
    [Fact]
    public void P24_ArcaneSignet_ShouldProduceOnlyCommanderColorIdentity()
    {
        var (engine, state) = CreateMatch();
        var commander = state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"],
            colorIdentity: ["B", "R"]), 0, Zone.Command, isCommander: true);
        state.Players[0].CommanderIds.Add(commander.InstanceId);
        var signet = state.CreateCardInstance(Def("signet", "Arcane Signet", ["Artifact"],
            oracleText: "{T}: Add one mana of any color in your commander's color identity."), 0, Zone.Battlefield);

        Assert.Equal([ManaColor.Black, ManaColor.Red], ManaProductionRules.GetAvailableTapColors(state, signet));
        AssertRejected(engine, new TapPermanentForManaAction(0, signet.InstanceId, ManaColor.Blue), ActionErrorCode.CannotProduceMana);
        Run(engine, new TapPermanentForManaAction(0, signet.InstanceId, ManaColor.Red));
        Assert.Equal(1, state.Players[0].ManaPool.Red);
    }

    [Fact]
    public void P24_FellwarStone_ShouldProduceColorsOpponentLandsCanProduce()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("island", "Island", ["Land"], subtypes: ["Island"]), 1, Zone.Battlefield);
        var stone = state.CreateCardInstance(Def("fellwar", "Fellwar Stone", ["Artifact"],
            oracleText: "{T}: Add one mana of any color that a land an opponent controls could produce."), 0, Zone.Battlefield);

        Assert.Equal([ManaColor.Blue], ManaProductionRules.GetAvailableTapColors(state, stone));
        AssertRejected(engine, new TapPermanentForManaAction(0, stone.InstanceId, ManaColor.Red), ActionErrorCode.CannotProduceMana);
        Run(engine, new TapPermanentForManaAction(0, stone.InstanceId, ManaColor.Blue));
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
    }

    [Fact]
    public void P24_MoxAmber_ShouldProduceOnlyColorsOfControlledLegendaryCreaturesOrPlaneswalkers()
    {
        var (engine, state) = CreateMatch();
        var mox = state.CreateCardInstance(Def("mox", "Mox Amber", ["Artifact"], supertypes: ["Legendary"]), 0, Zone.Battlefield);

        Assert.Empty(ManaProductionRules.GetAvailableTapColors(state, mox));
        state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"],
            supertypes: ["Legendary"], colors: ["B", "R"], basePower: "1", baseToughness: "4"), 0, Zone.Battlefield);

        Assert.Equal([ManaColor.Black, ManaColor.Red], ManaProductionRules.GetAvailableTapColors(state, mox));
        Run(engine, new TapPermanentForManaAction(0, mox.InstanceId, ManaColor.Black));
        Assert.Equal(1, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void P24_TalismanOfIndulgence_ShouldDealOneDamageForColoredManaButNotColorless()
    {
        var (engine, state) = CreateMatch();
        var talisman = state.CreateCardInstance(Def("talisman", "Talisman of Indulgence", ["Artifact"],
            oracleText: "{T}: Add {C}.\n{T}: Add {B} or {R}. This artifact deals 1 damage to you."), 0, Zone.Battlefield);

        Run(engine, new TapPermanentForManaAction(0, talisman.InstanceId, ManaColor.Colorless));
        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Colorless);

        talisman.IsTapped = false;
        var events = Run(engine, new TapPermanentForManaAction(0, talisman.InstanceId, ManaColor.Red));
        Assert.Equal(39, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Red);
        Assert.Contains(events, e => e is DamageDealtEvent { Amount: 1, TargetId: 0 });
    }

    [Fact]
    public void P24_RubyMedallionAndHelmOfAwakening_ShouldReduceSpellCostsAppropriately()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("ruby", "Ruby Medallion", ["Artifact"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("helm", "Helm of Awakening", ["Artifact"]), 0, Zone.Battlefield);
        var redSpell = state.CreateCardInstance(Def("red", "Red Spell", ["Sorcery"], "{2}{R}", manaValue: 3, colors: ["R"]), 0, Zone.Hand);
        var oppSpell = state.CreateCardInstance(Def("opp", "Opp Spell", ["Instant"], "{1}{U}", manaValue: 2, colors: ["U"]), 1, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, redSpell.InstanceId));
        Assert.Equal(0, state.Players[0].ManaPool.Total);

        PassPriority(engine);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new CastSpellAction(1, oppSpell.InstanceId));
        Assert.Equal(0, state.Players[1].ManaPool.Total);
    }

    [Fact]
    public void P24_SpringleafDrum_ShouldTapAnUntappedCreatureWithSummoningSicknessForAnyColor()
    {
        var (engine, state) = CreateMatch();
        var drum = state.CreateCardInstance(Def("drum", "Springleaf Drum", ["Artifact"]), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("bear", "Bear", ["Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        creature.HasSummoningSickness = true;

        AssertRejected(engine, new ActivateAbilityAction(0, drum.InstanceId, 0, ManaChoice: ManaColor.Black), ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, drum.InstanceId, 0, ManaChoice: ManaColor.Black, CostCardIds: [creature.InstanceId]));

        Assert.True(drum.IsTapped);
        Assert.True(creature.IsTapped);
        Assert.Equal(1, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void P24_LiquimetalTorque_ShouldTurnNonlandPermanentIntoArtifactUntilEndOfTurn()
    {
        var (engine, state) = CreateMatch();
        var torque = state.CreateCardInstance(Def("torque", "Liquimetal Torque", ["Artifact"], oracleText: "{T}: Add {C}."), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("bear", "Bear", ["Creature"], basePower: "2", baseToughness: "2"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, torque.InstanceId, 0, [creature.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Contains("Artifact", LayerEvaluator.Evaluate(state, creature).Types);

        AdvanceToTurnStep(engine, 2, TurnStep.Upkeep);
        Assert.DoesNotContain("Artifact", LayerEvaluator.Evaluate(state, creature).Types);
    }

    [Fact]
    public void P24_SenseisDiviningTop_ShouldReorderTopThreeAndDrawThenPutSelfOnTop()
    {
        var (engine, state) = CreateMatch();
        state.Players[0].Library.Clear();
        var bottom = state.CreateCardInstance(Def("c1", "Card One", ["Sorcery"]), 0, Zone.Library);
        var middle = state.CreateCardInstance(Def("c2", "Card Two", ["Sorcery"]), 0, Zone.Library);
        var top = state.CreateCardInstance(Def("c3", "Card Three", ["Sorcery"]), 0, Zone.Library);
        var diviningTop = state.CreateCardInstance(Def("top", "Sensei's Divining Top", ["Artifact"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new ActivateAbilityAction(0, diviningTop.InstanceId, 0));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.ReorderTopOfLibrary, choice.Operation);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [bottom.InstanceId, top.InstanceId, middle.InstanceId]));
        Assert.Equal(bottom.InstanceId, state.Players[0].Library[^1]);

        Run(engine, new ActivateAbilityAction(0, diviningTop.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, bottom.CurrentZone);
        Assert.Equal(Zone.Library, diviningTop.CurrentZone);
        Assert.Equal(diviningTop.InstanceId, state.Players[0].Library[^1]);
    }

    [Fact]
    public void P24_BolasCitadel_ShouldCastTopPayingLifePlayTopLandAndDrainForTenNonlands()
    {
        var (engine, state) = CreateMatch(3);
        var citadel = state.CreateCardInstance(Def("citadel", "Bolas's Citadel", ["Artifact"], supertypes: ["Legendary"]), 0, Zone.Battlefield);
        var topLand = state.CreateCardInstance(Def("swamp", "Swamp", ["Land"], subtypes: ["Swamp"]), 0, Zone.Library);
        var topSpell = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], "{R}", manaValue: 1), 0, Zone.Library);

        Assert.True(StaticPermissionRules.CanLookAtTopOfLibrary(state, 0));
        Run(engine, new CastSpellAction(0, topSpell.InstanceId, TargetIds: [1]));
        Assert.Equal(39, state.Players[0].Life);
        ResolveTopOfStack(engine);
        Assert.Equal(37, state.Players[1].Life);

        Run(engine, new PlayLandAction(0, topLand.InstanceId));
        Assert.Equal(Zone.Battlefield, topLand.CurrentZone);

        var sacrifices = Enumerable.Range(0, 10)
            .Select(idx => state.CreateCardInstance(Def($"tok-{idx}", "Treasure", ["Artifact"], subtypes: ["Treasure"]), 0, Zone.Battlefield, isToken: true).InstanceId)
            .ToArray();
        Run(engine, new ActivateAbilityAction(0, citadel.InstanceId, 0, CostCardIds: sacrifices));
        ResolveTopOfStack(engine);
        Assert.Equal(27, state.Players[1].Life);
        Assert.Equal(30, state.Players[2].Life);
    }

    [Fact]
    public void P24_CabalCoffersAndShadowbloodRidge_ShouldProduceExpectedMana()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("urborg", "Urborg, Tomb of Yawgmoth", ["Land"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("mtn", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        var coffers = state.CreateCardInstance(Def("coffers", "Cabal Coffers", ["Land"]), 0, Zone.Battlefield);
        var ridge = state.CreateCardInstance(Def("ridge", "Shadowblood Ridge", ["Land"]), 0, Zone.Battlefield);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, coffers.InstanceId, 0));
        Assert.Equal(4, state.Players[0].ManaPool.Black);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new ActivateAbilityAction(0, ridge.InstanceId, 0));
        Assert.Equal(5, state.Players[0].ManaPool.Black);
        Assert.Equal(1, state.Players[0].ManaPool.Red);
    }

    [Fact]
    public void P24_CommandBeaconAndEmergenceZone_ShouldReturnCommanderAndGrantFlash()
    {
        var (engine, state) = CreateMatch();
        var commander = state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"]), 0, Zone.Command, isCommander: true);
        state.Players[0].CommanderIds.Add(commander.InstanceId);
        var beacon = state.CreateCardInstance(Def("beacon", "Command Beacon", ["Land"]), 0, Zone.Battlefield);
        var emergence = state.CreateCardInstance(Def("emergence", "Emergence Zone", ["Land"]), 0, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, beacon.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, commander.CurrentZone);
        Assert.Equal(Zone.Graveyard, beacon.CurrentZone);

        AdvanceToTurnStep(engine, 2, TurnStep.Main1);
        PassPriority(engine);
        var sorcery = state.CreateCardInstance(Def("sorc", "Test Sorcery", ["Sorcery"], "{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        AssertRejected(engine, new CastSpellAction(0, sorcery.InstanceId), ActionErrorCode.NotSorceryTiming);

        Run(engine, new ActivateAbilityAction(0, emergence.InstanceId, 0));
        ResolveTopOfStack(engine);
        PassPriority(engine);
        Run(engine, new CastSpellAction(0, sorcery.InstanceId));
        Assert.Equal(Zone.Stack, sorcery.CurrentZone);
    }

    [Fact]
    public void P24_ConditionalProsperLands_ShouldEnterTappedOrUntappedPerOracleConditions()
    {
        var (engine, state) = CreateMatch(3);
        var summit = state.CreateCardInstance(Def("summit", "Dragonskull Summit", ["Land"],
            oracleText: "This land enters tapped unless you control a Swamp or a Mountain.\n{T}: Add {B} or {R}."), 0, Zone.Hand);
        var ruins = state.CreateCardInstance(Def("ruins", "Foreboding Ruins", ["Land"],
            oracleText: "As this land enters, you may reveal a Swamp or Mountain card from your hand. If you don't, this land enters tapped."), 0, Zone.Hand);
        var ridge = state.CreateCardInstance(Def("hridge", "Haunted Ridge", ["Land"],
            oracleText: "This land enters tapped unless you control two or more other lands."), 0, Zone.Hand);
        var suite = state.CreateCardInstance(Def("suite", "Luxury Suite", ["Land"],
            oracleText: "This land enters tapped unless you have two or more opponents."), 0, Zone.Hand);
        var marsh = state.CreateCardInstance(Def("marsh", "Smoldering Marsh", ["Land"], subtypes: ["Swamp", "Mountain"],
            oracleText: "This land enters tapped unless you control two or more basic lands."), 0, Zone.Hand);

        Assert.True(LandEntryRules.ShouldEnterTapped(state, state.Players[0], summit, false));
        Assert.False(LandEntryRules.ShouldEnterTapped(state, state.Players[0], ruins, false)); // marsh in hand has Swamp/Mountain
        Assert.True(LandEntryRules.ShouldEnterTapped(state, state.Players[0], ridge, false));
        Assert.False(LandEntryRules.ShouldEnterTapped(state, state.Players[0], suite, false)); // 2 opponents in 3P
        Assert.True(LandEntryRules.ShouldEnterTapped(state, state.Players[0], marsh, false));

        state.CreateCardInstance(Def("b1", "Snow-Covered Swamp", ["Land"], supertypes: ["Basic", "Snow"], subtypes: ["Swamp"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("b2", "Snow-Covered Mountain", ["Land"], supertypes: ["Basic", "Snow"], subtypes: ["Mountain"]), 0, Zone.Battlefield);

        Assert.False(LandEntryRules.ShouldEnterTapped(state, state.Players[0], summit, false));
        Assert.False(LandEntryRules.ShouldEnterTapped(state, state.Players[0], ridge, false));
        Assert.False(LandEntryRules.ShouldEnterTapped(state, state.Players[0], marsh, false));
        Run(engine, new PlayLandAction(0, suite.InstanceId));
        Assert.False(suite.IsTapped);
    }

    [Fact]
    public void P24_LindblumMageSiege_ShouldCastAdventureForWizardTokenAndAllowPlayingLandFromExile()
    {
        var (engine, state) = CreateMatch();
        var lindblum = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "lindblum",
            ScryfallId = "lindblum",
            Name = "Lindblum, Industrial Regency // Mage Siege",
            TypeLine = "Land — Town",
            Types = ["Land"],
            Subtypes = ["Town"],
            OracleText = "This land enters tapped.\n{T}: Add {R}.",
            BackFace = new CardFaceDefinition
            {
                Name = "Mage Siege", ManaCost = "{2}{R}", TypeLine = "Instant — Adventure",
                Types = ["Instant"], Subtypes = ["Adventure"],
                OracleText = "Create a 0/1 black Wizard creature token."
            }
        }, 0, Zone.Hand);
        var noncreature = state.CreateCardInstance(Def("opt", "Test Instant", ["Instant"], "{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 4);

        Run(engine, new CastSpellAction(0, lindblum.InstanceId, CastOption: CastOptionKind.Adventure));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, lindblum.CurrentZone);
        Assert.NotNull(lindblum.ExilePlayPermission);
        Assert.Single(state.Battlefield.Select(state.GetCard), c => c.IsToken && c.Definition.Name == "Wizard");

        Run(engine, new CastSpellAction(0, noncreature.InstanceId));
        ResolveTopOfStack(engine); // wizard_ping
        Assert.Equal(39, state.Players[1].Life);
        ResolveTopOfStack(engine);

        Run(engine, new PlayLandAction(0, lindblum.InstanceId));
        Assert.Equal(Zone.Battlefield, lindblum.CurrentZone);
        Assert.True(lindblum.IsTapped);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 2)
    {
        var state = new GameState(Enumerable.Range(0, playerCount).Select(index => new PlayerState(index, $"J{index + 1}")).ToList());
        foreach (var player in state.Players)
        {
            for (var index = 0; index < 10; index++)
                state.CreateCardInstance(Def($"forest-{player.PlayerId}-{index}", "Forest", ["Land"], subtypes: ["Forest"]), player.PlayerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id, string name, string[] types, string manaCost = "",
        string[]? supertypes = null, string[]? subtypes = null, string oracleText = "",
        decimal manaValue = 0, string[]? colors = null, string[]? colorIdentity = null,
        string? basePower = null, string? baseToughness = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = manaValue,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types).Concat(subtypes ?? [])),
        Supertypes = supertypes ?? [], Types = types, Subtypes = subtypes ?? [],
        BasePower = basePower, BaseToughness = baseToughness,
        Colors = colors ?? [], ColorIdentity = colorIdentity ?? colors ?? [], OracleText = oracleText
    };
}
