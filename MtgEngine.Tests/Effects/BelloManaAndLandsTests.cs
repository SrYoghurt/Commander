using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.BelloTestSupport;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class BelloManaAndLandsTests
{
    [Fact]
    public void P21_CinderGladeAndRockfallVale_ShouldRespectBasicAndOtherLandCounts()
    {
        var (engine, state) = CreateMatch();
        var glade = state.CreateCardInstance(Def("cg", "Cinder Glade", ["Land"], subtypes: ["Mountain", "Forest"],
            oracleText: "({T}: Add {R} or {G}.)\nThis land enters tapped unless you control two or more basic lands."), 0, Zone.Hand);
        var vale = state.CreateCardInstance(Def("rv", "Rockfall Vale", ["Land"],
            oracleText: "This land enters tapped unless you control two or more other lands.\n{T}: Add {R} or {G}."), 0, Zone.Hand);

        state.Players[0].BonusLandsThisTurn = 5;
        state.CreateCardInstance(Def("f1", "Forest", ["Land"], supertypes: ["Basic"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        Run(engine, new PlayLandAction(0, glade.InstanceId));
        Assert.True(glade.IsTapped);

        state.MoveCardZone(glade.InstanceId, Zone.Hand);
        state.CreateCardInstance(Def("m1", "Mountain", ["Land"], supertypes: ["Basic"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        Run(engine, new PlayLandAction(0, glade.InstanceId));
        Assert.False(glade.IsTapped);
        Run(engine, new TapPermanentForManaAction(0, glade.InstanceId, ManaColor.Red));
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        Run(engine, new PlayLandAction(0, vale.InstanceId));
        Assert.False(vale.IsTapped);
        Run(engine, new TapPermanentForManaAction(0, vale.InstanceId, ManaColor.Green));
        Assert.Equal(1, state.Players[0].ManaPool.Green);
    }

    [Fact]
    public void P21_CopperlineGorgeAndGameTrail_ShouldCheckFastlandAndRevealConditions()
    {
        var (engine, state) = CreateMatch();
        state.Players[0].BonusLandsThisTurn = 5;
        var gorge = state.CreateCardInstance(Def("gorge", "Copperline Gorge", ["Land"],
            oracleText: "This land enters tapped unless you control two or fewer other lands.\n{T}: Add {R} or {G}."), 0, Zone.Hand);
        var trail = state.CreateCardInstance(Def("trail", "Game Trail", ["Land"],
            oracleText: "As this land enters, you may reveal a Mountain or Forest card from your hand. If you don't, this land enters tapped.\n{T}: Add {R} or {G}."), 0, Zone.Hand);

        Run(engine, new PlayLandAction(0, gorge.InstanceId));
        Assert.False(gorge.IsTapped);

        Run(engine, new PlayLandAction(0, trail.InstanceId));
        Assert.True(trail.IsTapped);

        state.MoveCardZone(trail.InstanceId, Zone.Hand);
        state.CreateCardInstance(Def("fhand", "Forest", ["Land"], supertypes: ["Basic"], subtypes: ["Forest"]), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, trail.InstanceId));
        Assert.False(trail.IsTapped);

        state.MoveCardZone(gorge.InstanceId, Zone.Hand);
        state.CreateCardInstance(Def("l1", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("l2", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        Run(engine, new PlayLandAction(0, gorge.InstanceId));
        Assert.True(gorge.IsTapped);
    }

    [Fact]
    public void P21_KarplusanForest_ShouldDealOneDamageOnlyForColoredMana()
    {
        var (engine, state) = CreateMatch();
        var land = state.CreateCardInstance(Def("kf", "Karplusan Forest", ["Land"],
            oracleText: "{T}: Add {C}.\n{T}: Add {R} or {G}. This land deals 1 damage to you."), 0, Zone.Battlefield);

        Run(engine, new TapPermanentForManaAction(0, land.InstanceId, ManaColor.Colorless));
        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Colorless);

        land.IsTapped = false;
        var events = Run(engine, new TapPermanentForManaAction(0, land.InstanceId, ManaColor.Green));
        Assert.Equal(39, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Green);
        Assert.Contains(events, ev => ev is DamageDealtEvent { Amount: 1, TargetId: 0 });
    }

    [Fact]
    public void P21_ShelteredThicketAndTranquilThicket_ShouldEnterTappedAndCycle()
    {
        var (engine, state) = CreateMatch();
        var sheltered = state.CreateCardInstance(Def("st", "Sheltered Thicket", ["Land"], subtypes: ["Mountain", "Forest"],
            oracleText: "({T}: Add {R} or {G}.)\nThis land enters tapped.\nCycling {2}"), 0, Zone.Hand);
        var tranquil = state.CreateCardInstance(Def("tt", "Tranquil Thicket", ["Land"],
            oracleText: "This land enters tapped.\n{T}: Add {G}.\nCycling {G}"), 0, Zone.Hand);
        var drawCard = state.CreateCardInstance(Def("d1", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Library);
        var drawCard2 = state.CreateCardInstance(Def("d2", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Library);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateHandAbilityAction(0, sheltered.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, sheltered.CurrentZone);
        Assert.Equal(Zone.Hand, drawCard2.CurrentZone);

        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new ActivateHandAbilityAction(0, tranquil.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, tranquil.CurrentZone);
        Assert.Equal(Zone.Hand, drawCard.CurrentZone);
    }

    [Fact]
    public void P21_GildedLotusAndThranDynamo_ShouldProduceThreeMana()
    {
        var (engine, state) = CreateMatch();
        var lotus = state.CreateCardInstance(Def("gl", "Gilded Lotus", ["Artifact"], manaCost: "{5}", mv: 5,
            oracleText: "{T}: Add three mana of any one color."), 0, Zone.Battlefield);
        var dynamo = state.CreateCardInstance(Def("td", "Thran Dynamo", ["Artifact"], manaCost: "{4}", mv: 4,
            oracleText: "{T}: Add {C}{C}{C}."), 0, Zone.Battlefield);

        AssertRejected(engine, new TapPermanentForManaAction(0, lotus.InstanceId, ManaColor.Colorless), ActionErrorCode.CannotProduceMana);
        Run(engine, new TapPermanentForManaAction(0, lotus.InstanceId, ManaColor.Green));
        Assert.Equal(3, state.Players[0].ManaPool.Green);

        Run(engine, new TapPermanentForManaAction(0, dynamo.InstanceId, ManaColor.Colorless));
        Assert.Equal(3, state.Players[0].ManaPool.Colorless);
    }

    [Fact]
    public void P21_PathOfAncestry_ShouldScryOneWhenCastingMatchingCreatureType()
    {
        var (engine, state) = CreateMatch();
        var bello = state.CreateCardInstance(Def("bello", "Bello, Bard of the Brambles", ["Creature"],
            supertypes: ["Legendary"], subtypes: ["Raccoon", "Bard"], colorIdentity: ["R", "G"], basePower: "3", baseToughness: "3"),
            0, Zone.Command, isCommander: true);
        state.Players[0].CommanderIds.Add(bello.InstanceId);

        var path = state.CreateCardInstance(Def("poa", "Path of Ancestry", ["Land"],
            oracleText: "This land enters tapped.\n{T}: Add one mana of any color in your commander's color identity."), 0, Zone.Hand);
        var topLib = state.CreateCardInstance(Def("top", "Forest", ["Land"]), 0, Zone.Library);
        var raccoon = state.CreateCardInstance(Def("rac", "Test Raccoon", ["Creature"],
            subtypes: ["Raccoon"], manaCost: "{G}", mv: 1, basePower: "2", baseToughness: "2"), 0, Zone.Hand);
        var nonRaccoon = state.CreateCardInstance(Def("elf", "Test Elf", ["Creature"],
            subtypes: ["Elf"], manaCost: "{G}", mv: 1, basePower: "1", baseToughness: "1"), 0, Zone.Hand);

        Run(engine, new PlayLandAction(0, path.InstanceId));
        Assert.True(path.IsTapped);
        path.IsTapped = false;
        AssertRejected(engine, new TapPermanentForManaAction(0, path.InstanceId, ManaColor.Blue), ActionErrorCode.CannotProduceMana);

        Run(engine, new TapPermanentForManaAction(0, path.InstanceId, ManaColor.Green));
        Run(engine, new CastSpellAction(0, nonRaccoon.InstanceId));
        Assert.Empty(state.PendingCardChoices);
        ResolveTopOfStack(engine);

        path.IsTapped = false;
        Run(engine, new TapPermanentForManaAction(0, path.InstanceId, ManaColor.Green));
        Run(engine, new CastSpellAction(0, raccoon.InstanceId));
        var scry = Assert.Single(state.PendingCardChoices);
        Assert.Equal("Path of Ancestry", scry.SourceName);
        Run(engine, new ResolveCardChoiceAction(0, scry.ChoiceId, [topLib.InstanceId]));
        Assert.Equal(topLib.InstanceId, state.Players[0].Library[0]);
    }

    [Fact]
    public void P21_TerramorphicExpanseFarseekAndNaturesLore_ShouldSearchCorrectLands()
    {
        var (engine, state) = CreateMatch();
        var expanse = state.CreateCardInstance(Def("te", "Terramorphic Expanse", ["Land"]), 0, Zone.Battlefield);
        var farseek = state.CreateCardInstance(Def("fs", "Farseek", ["Sorcery"], manaCost: "{1}{G}", mv: 2), 0, Zone.Hand);
        var naturesLore = state.CreateCardInstance(Def("nl", "Nature's Lore", ["Sorcery"], manaCost: "{1}{G}", mv: 2), 0, Zone.Hand);
        var basicForest = state.CreateCardInstance(Def("bf", "Forest", ["Land"], supertypes: ["Basic"], subtypes: ["Forest"]), 0, Zone.Library);
        var stomping = state.CreateCardInstance(Def("sg", "Stomping Ground", ["Land"], subtypes: ["Mountain", "Forest"]), 0, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, expanse.InstanceId, 0));
        ResolveTopOfStack(engine);
        var search1 = Assert.Single(state.PendingLibrarySearches);
        Assert.Contains(basicForest.InstanceId, search1.EligibleCardInstanceIds);
        Assert.DoesNotContain(stomping.InstanceId, search1.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(0, search1.SearchId, [basicForest.InstanceId]));
        Assert.Equal(Zone.Battlefield, basicForest.CurrentZone);
        Assert.True(basicForest.IsTapped);

        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, farseek.InstanceId));
        ResolveTopOfStack(engine);
        var search2 = Assert.Single(state.PendingLibrarySearches);
        Assert.Contains(stomping.InstanceId, search2.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(0, search2.SearchId, [stomping.InstanceId]));
        Assert.True(stomping.IsTapped);

        state.MoveCardZone(stomping.InstanceId, Zone.Library);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, naturesLore.InstanceId));
        ResolveTopOfStack(engine);
        var search3 = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, search3.SearchId, [stomping.InstanceId]));
        Assert.False(stomping.IsTapped);
    }

    [Fact]
    public void P21_FoundryInspectorAndJhoirasFamiliar_ShouldReduceArtifactAndHistoricSpellCosts()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("fi", "Foundry Inspector", ["Artifact", "Creature"], basePower: "3", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("jf", "Jhoira's Familiar", ["Artifact", "Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);

        var artifactSpell = state.CreateCardInstance(Def("art", "Test Relic", ["Artifact"], manaCost: "{3}", mv: 3), 0, Zone.Hand);
        var legendaryCreature = state.CreateCardInstance(Def("leg", "Test Legend", ["Creature"], supertypes: ["Legendary"],
            manaCost: "{2}{G}", mv: 3, basePower: "3", baseToughness: "3"), 0, Zone.Hand);
        var plainBear = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"],
            manaCost: "{1}{G}", mv: 2, basePower: "2", baseToughness: "2"), 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, artifactSpell.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, artifactSpell.CurrentZone);

        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, legendaryCreature.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, legendaryCreature.CurrentZone);

        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        AssertRejected(engine, new CastSpellAction(0, plainBear.InstanceId), ActionErrorCode.InsufficientMana);
    }

    [Fact]
    public void P21_KonstrariImproviserAndBrambleFamiliarBounce_ShouldResolvePreparedAndReturnToHand()
    {
        var (engine, state) = CreateMatch();
        var konstrariDef = Def("ki", "Konstrari Improviser // Soul Tether", ["Creature"], manaCost: "{1}{R}", mv: 2,
            basePower: "2", baseToughness: "2", oracleText: "This creature enters prepared.") with
        {
            BackFace = new CardFaceDefinition
            {
                Name = "Soul Tether",
                ManaCost = "{2}{G}",
                TypeLine = "Sorcery",
                Types = ["Sorcery"],
                OracleText = "Create a Heartwood token."
            }
        };
        var konstrari = state.CreateCardInstance(konstrariDef, 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(engine, new CastSpellAction(0, konstrari.InstanceId));
        ResolveTopOfStack(engine);
        Assert.True(konstrari.IsPrepared);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        var prepAbility = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, konstrari));
        Run(engine, new ActivateAbilityAction(0, konstrari.InstanceId, prepAbility.Index));
        ResolveTopOfStack(engine);
        Assert.False(konstrari.IsPrepared);
        var heartwood = Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Heartwood");
        Run(engine, new ActivateAbilityAction(0, heartwood.InstanceId, 0, ManaChoice: ManaColor.Red));
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        var bramble = state.CreateCardInstance(Def("bfam", "Bramble Familiar // Fetch Quest", ["Creature"],
            basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        var discardCard = state.CreateCardInstance(Def("dc", "Mountain", ["Land"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new ActivateAbilityAction(0, bramble.InstanceId, 0, CostCardIds: [discardCard.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, bramble.CurrentZone);
        Assert.Equal(Zone.Graveyard, discardCard.CurrentZone);
    }
}
