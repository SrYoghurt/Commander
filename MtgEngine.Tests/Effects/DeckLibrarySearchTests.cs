using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;

namespace MtgEngine.Tests.Effects;

public sealed class DeckLibrarySearchTests
{
    [Fact]
    public void ArchaeomancersMap_ShouldSearchUpToTwoBasicPlainsToHand()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var plainsA = Create(state, Def("Plains A", ["Land"], ["Plains"], basic: true), 0, Zone.Library);
        var plainsB = Create(state, Def("Plains B", ["Land"], ["Plains"], basic: true), 0, Zone.Library);
        var island = Create(state, Def("Island", ["Land"], ["Island"], basic: true), 0, Zone.Library);
        var mapId = Create(state, Def("Archaeomancer's Map", ["Artifact"], manaCost: "{2}{W}", manaValue: 3), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        EngineTestDriver.Run(engine, new CastSpellAction(0, mapId));
        EngineTestDriver.ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.BasicLandWithSubtypes, search.FilterKind);
        Assert.Equal(["Plains"], search.AllowedSubtypes);
        Assert.Equal(2, search.MaxSelect);
        Assert.Contains(plainsA, search.EligibleCardInstanceIds);
        Assert.Contains(plainsB, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(island, search.EligibleCardInstanceIds);

        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [plainsA, plainsB]));
        Assert.Equal(Zone.Hand, state.GetCard(plainsA).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(plainsB).CurrentZone);
        Assert.Equal(Zone.Library, state.GetCard(island).CurrentZone);
    }

    [Fact]
    public void BeseechTheMirror_WithoutBargain_ShouldSearchAnyCardToHand()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var target = Create(state, Def("Searched Card", ["Enchantment"], manaValue: 2), 0, Zone.Library);
        var spellId = Create(state, Def("Beseech the Mirror", ["Sorcery"], manaCost: "{1}{B}{B}{B}", manaValue: 4), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 3);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);

        EngineTestDriver.Run(engine, new CastSpellAction(0, spellId));
        EngineTestDriver.ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.AnyCard, search.FilterKind);
        Assert.Equal(LibrarySearchDestination.Hand, search.Destination);
        Assert.Equal(1, search.MinSelect);
        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [target]));
        Assert.Equal(Zone.Hand, state.GetCard(target).CurrentZone);
    }

    [Fact]
    public void DemolitionField_ShouldDestroyOpponentsNonbasicLandAndQueueBothBasicSearches()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var field = Create(state, Def("Demolition Field", ["Land"]), 0, Zone.Battlefield);
        var ownNonbasic = Create(state, Def("Own Nonbasic", ["Land"], ["Swamp"]), 0, Zone.Battlefield);
        var opponentNonbasic = Create(state, Def("Opponent Nonbasic", ["Land"], ["Forest"]), 1, Zone.Battlefield);
        var ownBasic = Create(state, Def("Own Basic", ["Land"], ["Swamp"], basic: true), 0, Zone.Library);
        var opponentBasic = Create(state, Def("Opponent Basic", ["Land"], ["Forest"], basic: true), 1, Zone.Library);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        var rejected = engine.ExecuteAction(new ActivateAbilityAction(0, field, 1, [ownNonbasic]));
        Assert.False(rejected.IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(field).CurrentZone);

        EngineTestDriver.Run(engine, new ActivateAbilityAction(0, field, 1, [opponentNonbasic]));
        EngineTestDriver.ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, state.GetCard(field).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(opponentNonbasic).CurrentZone);
        Assert.Equal(2, state.PendingLibrarySearches.Count);
        var ownSearch = Assert.Single(state.PendingLibrarySearches, search => search.PlayerId == 0);
        var opponentSearch = Assert.Single(state.PendingLibrarySearches, search => search.PlayerId == 1);
        Assert.Equal(LibrarySearchFilterKind.BasicLand, ownSearch.FilterKind);
        Assert.Equal(LibrarySearchFilterKind.BasicLand, opponentSearch.FilterKind);

        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(1, opponentSearch.SearchId, [opponentBasic]));
        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(0, ownSearch.SearchId, [ownBasic]));
        Assert.Equal(Zone.Battlefield, state.GetCard(ownBasic).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(opponentBasic).CurrentZone);
    }

    [Fact]
    public void LilianaOfTheDarkRealms_ShouldSearchAnySwampToHand()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var basicSwamp = Create(state, Def("Basic Swamp", ["Land"], ["Swamp"], basic: true), 0, Zone.Library);
        var nonbasicSwamp = Create(state, Def("Swamp Dual", ["Land"], ["Swamp", "Forest"]), 0, Zone.Library);
        var mountain = Create(state, Def("Mountain", ["Land"], ["Mountain"], basic: true), 0, Zone.Library);
        var liliana = Create(state, Def("Liliana of the Dark Realms", ["Planeswalker"], loyalty: "3"), 0, Zone.Battlefield);

        EngineTestDriver.Run(engine, new ActivateAbilityAction(0, liliana, 0));
        EngineTestDriver.ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.LandWithSubtypes, search.FilterKind);
        Assert.Equal(["Swamp"], search.AllowedSubtypes);
        Assert.Contains(basicSwamp, search.EligibleCardInstanceIds);
        Assert.Contains(nonbasicSwamp, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(mountain, search.EligibleCardInstanceIds);
        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [nonbasicSwamp]));
        Assert.Equal(Zone.Hand, state.GetCard(nonbasicSwamp).CurrentZone);
    }

    [Fact]
    public void NaturesRhythm_ShouldSearchCreatureWithinXToBattlefield()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var twoDrop = Create(state, Def("Two Drop", ["Creature"], manaCost: "{1}{G}", manaValue: 2, power: "2", toughness: "2"), 0, Zone.Library);
        var threeDrop = Create(state, Def("Three Drop", ["Creature"], manaCost: "{2}{G}", manaValue: 3, power: "3", toughness: "3"), 0, Zone.Library);
        var spellId = Create(state, Def("Nature's Rhythm", ["Sorcery"], manaCost: "{X}{G}{G}", manaValue: 2), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 4);

        EngineTestDriver.Run(engine, new CastSpellAction(0, spellId, XValue: 2));
        EngineTestDriver.ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.CreatureMaxManaValue, search.FilterKind);
        Assert.Equal(2, search.MaxNumericValue);
        Assert.Equal(LibrarySearchDestination.BattlefieldUntapped, search.Destination);
        Assert.Contains(twoDrop, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(threeDrop, search.EligibleCardInstanceIds);
        EngineTestDriver.Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [twoDrop]));
        Assert.Equal(Zone.Battlefield, state.GetCard(twoDrop).CurrentZone);
    }

    [Fact]
    public void ArchaeomancersMap_ShouldOfferLandFromHandWhenAnOpponentWithMoreLandsPlaysOne()
    {
        var engine = StartAtMain1();
        var state = engine.State;
        var map = Create(state, Def("Archaeomancer's Map", ["Artifact"]), 1, Zone.Battlefield);
        Create(state, Def("My Land 1", ["Land"], ["Plains"], basic: true), 0, Zone.Battlefield);
        Create(state, Def("My Land 2", ["Land"], ["Plains"], basic: true), 0, Zone.Battlefield);
        Create(state, Def("Map Controller Land", ["Land"], ["Island"], basic: true), 1, Zone.Battlefield);
        var opponentLand = Create(state, Def("My Land 3", ["Land"], ["Plains"], basic: true), 0, Zone.Hand);
        var landToPut = Create(state, Def("Land From Hand", ["Land"], ["Island"], basic: true), 1, Zone.Hand);

        EngineTestDriver.Run(engine, new PlayLandAction(0, opponentLand));
        EngineTestDriver.ResolveTopOfStack(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, choice.PlayerId);
        Assert.Contains(landToPut, choice.EligibleCardInstanceIds);
        EngineTestDriver.Run(engine, new ResolveCardChoiceAction(1, choice.ChoiceId, [landToPut]));
        Assert.Equal(Zone.Battlefield, state.GetCard(landToPut).CurrentZone);
        Assert.False(state.GetCard(landToPut).IsTapped);
        Assert.Equal(1, state.GetCard(landToPut).ControllerId);
        Assert.NotEqual(map, state.GetCard(landToPut).InstanceId);
    }

    private static GameEngine StartAtMain1()
    {
        var engine = new GameEngine(new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]));
        engine.StartMatch();
        EngineTestDriver.AdvanceToStep(engine, TurnStep.Main1);
        return engine;
    }

    private static int Create(GameState state, CardDefinition definition, int ownerId, Zone zone) =>
        state.CreateCardInstance(definition, ownerId, zone).InstanceId;

    private static CardDefinition Def(
        string name,
        string[] types,
        string[]? subtypes = null,
        string manaCost = "",
        decimal manaValue = 0,
        bool basic = false,
        string? power = null,
        string? toughness = null,
        string? loyalty = null) => new()
    {
        OracleId = name,
        ScryfallId = name,
        Name = name,
        ManaCost = manaCost,
        ManaValue = manaValue,
        TypeLine = string.Join(" ", (basic ? new[] { "Basic" } : []).Concat(types).Concat(subtypes ?? [])),
        Types = types,
        Supertypes = basic ? ["Basic"] : [],
        Subtypes = subtypes ?? [],
        BasePower = power,
        BaseToughness = toughness,
        BaseLoyalty = loyalty
    };
}