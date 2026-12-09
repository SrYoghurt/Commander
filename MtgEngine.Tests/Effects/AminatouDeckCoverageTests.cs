using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class AminatouDeckCoverageTests
{
    [Fact]
    public void P21_LivingDeathExilesGraveyardsSacrificesCreaturesAndReturnsExiledCards()
    {
        var (engine, state) = CreateMain1();
        var livingDeath = state.CreateCardInstance(
            Def("living-death", "Living Death", ["Sorcery"], manaCost: "{3}{B}{B}", mv: 5), 0, Zone.Hand);
        var ownGraveyardCreature = state.CreateCardInstance(Def("own-gy", "Own Graveyard Creature", ["Creature"], "2", "2"), 0, Zone.Graveyard);
        var opponentGraveyardCreature = state.CreateCardInstance(Def("opponent-gy", "Opponent Graveyard Creature", ["Creature"], "3", "3"), 1, Zone.Graveyard);
        var ownCreature = state.CreateCardInstance(Def("own-field", "Own Battlefield Creature", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var opponentCreature = state.CreateCardInstance(Def("opponent-field", "Opponent Battlefield Creature", ["Creature"], "4", "4"), 1, Zone.Battlefield);
        var ownArtifact = state.CreateCardInstance(Def("own-artifact", "Own Artifact", ["Artifact"]), 0, Zone.Graveyard);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new CastSpellAction(0, livingDeath.InstanceId));
        var events = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, ownCreature.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponentCreature.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownGraveyardCreature.CurrentZone);
        Assert.Equal(Zone.Battlefield, opponentGraveyardCreature.CurrentZone);
        Assert.Equal(0, ownGraveyardCreature.ControllerId);
        Assert.Equal(1, opponentGraveyardCreature.ControllerId);
        Assert.Equal(Zone.Graveyard, ownArtifact.CurrentZone);
        Assert.Equal(2, events.OfType<PermanentSacrificedEvent>().Count());
    }

    [Fact]
    public void P21_SwanSongCountersTargetAndGivesItsControllerABird()
    {
        var (engine, state) = CreateMain1();
        var enchantment = state.CreateCardInstance(Def("enchantment", "Test Enchantment", ["Enchantment"], manaCost: "{1}", mv: 1), 0, Zone.Hand);
        var swanSong = state.CreateCardInstance(Def("swan-song", "Swan Song", ["Instant"], manaCost: "{U}", mv: 1), 1, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 1);

        Run(engine, new CastSpellAction(0, enchantment.InstanceId));
        PassUntil(engine, s => s.Players[s.PriorityPlayerIndex].PlayerId == 1, "prioridad para responder con Swan Song");
        var targetStackId = Assert.Single(state.Stack, item => item.SourceInstanceId == enchantment.InstanceId).StackItemId;
        Run(engine, new CastSpellAction(1, swanSong.InstanceId, [targetStackId]));
        var swanSongStackId = Assert.Single(state.Stack, item => item.SourceInstanceId == swanSong.InstanceId).StackItemId;
        var events = PassUntil(engine, s => s.Stack.All(item => item.StackItemId != swanSongStackId), "resolver Swan Song");

        Assert.Equal(Zone.Graveyard, enchantment.CurrentZone);
        Assert.Contains(events.OfType<SpellCounteredEvent>(), item => item.CounteredStackItemId == targetStackId);
        var bird = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Bird");
        Assert.Equal(0, bird.ControllerId);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, bird));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bird, "Flying"));
    }

    [Fact]
    public void P21_SwanSongRejectsCreatureSpells()
    {
        var (engine, state) = CreateMain1();
        var creature = state.CreateCardInstance(Def("creature-spell", "Test Creature", ["Creature"], "2", "2", "{1}", 1), 0, Zone.Hand);
        var swanSong = state.CreateCardInstance(Def("swan-song", "Swan Song", ["Instant"], manaCost: "{U}", mv: 1), 1, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 1);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 1);

        Run(engine, new CastSpellAction(0, creature.InstanceId));
        PassUntil(engine, s => s.Players[s.PriorityPlayerIndex].PlayerId == 1, "prioridad para probar el objetivo de Swan Song");
        var targetStackId = Assert.Single(state.Stack, item => item.SourceInstanceId == creature.InstanceId).StackItemId;

        AssertRejected(engine, new CastSpellAction(1, swanSong.InstanceId, [targetStackId]), ActionErrorCode.InvalidTarget);
        Assert.Equal(Zone.Hand, swanSong.CurrentZone);
        Assert.Contains(state.Stack, item => item.StackItemId == targetStackId);
    }

    [Fact]
    public void P21_PeregrineDrakeLetsItsControllerChooseAnyFiveLandsToUntap()
    {
        var (engine, state) = CreateMain1();
        var drake = state.CreateCardInstance(
            Def("drake", "Peregrine Drake", ["Creature"], "2", "3", "{4}{U}", 5, ["Drake"], keywords: ["Flying"]),
            0, Zone.Hand);
        var lands = Enumerable.Range(0, 6)
            .Select(index => state.CreateCardInstance(Def($"land-{index}", $"Land {index}", ["Land"]), 0, Zone.Battlefield))
            .ToArray();
        var opponentLand = state.CreateCardInstance(Def("opponent-land", "Opponent Land", ["Land"]), 1, Zone.Battlefield);
        var untappedLand = state.CreateCardInstance(Def("untapped-land", "Untapped Land", ["Land"]), 2, Zone.Battlefield);
        foreach (var land in lands.Append(opponentLand)) land.IsTapped = true;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 4);

        Run(engine, new CastSpellAction(0, drake.InstanceId));
        ResolveTopOfStack(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal(5, choice.MaxSelect);
        Assert.Equal(lands.Append(opponentLand).Append(untappedLand).Select(land => land.InstanceId).ToHashSet(),
            choice.EligibleCardInstanceIds.ToHashSet());
        var selected = lands.Take(3).Select(land => land.InstanceId)
            .Append(opponentLand.InstanceId).Append(untappedLand.InstanceId).ToArray();
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, selected));

        Assert.All(lands.Take(3), land => Assert.False(land.IsTapped));
        Assert.All(lands.Skip(3), land => Assert.True(land.IsTapped));
        Assert.False(opponentLand.IsTapped);
        Assert.False(untappedLand.IsTapped);
    }

    [Fact]
    public void P21_PathToExileExilesCreatureAndLetsItsControllerFindABasicLandTapped()
    {
        var (engine, state) = CreateMain1();
        var path = state.CreateCardInstance(Def("path", "Path to Exile", ["Instant"], manaCost: "{W}", mv: 1), 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("target", "Target Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var plains = state.CreateCardInstance(
            Def("plains", "Plains", ["Land"], subtypes: ["Plains"], supertypes: ["Basic"]), 1, Zone.Library);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);

        Run(engine, new CastSpellAction(0, path.InstanceId, [creature.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, creature.CurrentZone);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(1, search.PlayerId);
        Assert.Equal(LibrarySearchDestination.BattlefieldTapped, search.Destination);
        Assert.Contains(plains.InstanceId, search.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(1, search.SearchId, [plains.InstanceId]));
        Assert.Equal(Zone.Battlefield, plains.CurrentZone);
        Assert.True(plains.IsTapped);
    }

    [Fact]
    public void P21_AminatouPlusOneDrawsThenLetsYouPutAHandCardOnLibraryTop()
    {
        var (engine, state) = CreateMain1();
        var aminatou = CreateAminatou(state, 3);
        var drawn = state.CreateCardInstance(Def("drawn", "Drawn Card", ["Instant"]), 0, Zone.Library);
        var chosen = state.CreateCardInstance(Def("chosen", "Chosen Card", ["Sorcery"]), 0, Zone.Hand);

        Run(engine, new ActivateAbilityAction(0, aminatou.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(4, aminatou.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Hand, drawn.CurrentZone);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(CardChoiceOperation.PutOnTopOfLibrary, choice.Operation);
        Assert.Contains(chosen.InstanceId, choice.EligibleCardInstanceIds);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [chosen.InstanceId]));

        Assert.Equal(Zone.Library, chosen.CurrentZone);
        Assert.Equal(chosen.InstanceId, state.GetPlayer(0).Library[^1]);
        Assert.Contains(drawn.InstanceId, state.GetPlayer(0).Hand);
    }

    [Fact]
    public void P21_AminatouMinusOneReturnsAnotherOwnedPermanentUnderHerControl()
    {
        var (engine, state) = CreateMain1();
        var aminatou = CreateAminatou(state, 3);
        var ownedPermanent = state.CreateCardInstance(Def("owned", "Owned Artifact", ["Artifact"]), 0, Zone.Battlefield);
        ownedPermanent.ControllerId = 1;
        ownedPermanent.Counters[CounterType.Charge] = 2;

        Run(engine, new ActivateAbilityAction(0, aminatou.InstanceId, 1, [ownedPermanent.InstanceId]));
        var events = ResolveTopOfStack(engine);

        Assert.Equal(2, aminatou.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Battlefield, ownedPermanent.CurrentZone);
        Assert.Equal(0, ownedPermanent.ControllerId);
        Assert.Empty(ownedPermanent.Counters);
        Assert.Contains(events, item => item is ZoneChangedEvent { CardInstanceId: var id, FromZone: Zone.Battlefield, ToZone: Zone.Exile } && id == ownedPermanent.InstanceId);
        Assert.Contains(events, item => item is ZoneChangedEvent { CardInstanceId: var id, FromZone: Zone.Exile, ToZone: Zone.Battlefield } && id == ownedPermanent.InstanceId);
    }

    [Fact]
    public void P21_AminatouMinusOneRejectsPermanentsOwnedByOpponents()
    {
        var (engine, state) = CreateMain1();
        var aminatou = CreateAminatou(state, 3);
        var opponentPermanent = state.CreateCardInstance(Def("opponent", "Opponent Artifact", ["Artifact"]), 1, Zone.Battlefield);

        AssertRejected(engine, new ActivateAbilityAction(0, aminatou.InstanceId, 1, [opponentPermanent.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        AssertRejected(engine, new ActivateAbilityAction(0, aminatou.InstanceId, 1, [aminatou.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        Assert.Equal(3, aminatou.Counters[CounterType.Loyalty]);
    }

    [Theory]
    [InlineData(0, 3, 0, 1, 2)]
    [InlineData(1, 1, 2, 3, 0)]
    public void P21_AminatouMinusSixTransfersNonlandsInChosenDirection(
        int direction, int controller0, int controller1, int controller2, int controller3)
    {
        var (engine, state) = CreateMain1();
        var aminatou = CreateAminatou(state, 8);
        var permanents = Enumerable.Range(0, 4)
            .Select(playerId => state.CreateCardInstance(Def($"artifact-{playerId}", $"Artifact {playerId}", ["Artifact"]), playerId, Zone.Battlefield))
            .ToArray();
        var lands = Enumerable.Range(0, 4)
            .Select(playerId => state.CreateCardInstance(Def($"land-{playerId}", $"Land {playerId}", ["Land"]), playerId, Zone.Battlefield))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, aminatou.InstanceId, 2));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingOptionChoices);
        Assert.Equal(new[] { "Izquierda", "Derecha" }, choice.Options);
        var events = Run(engine, new ResolveOptionChoiceAction(0, choice.ChoiceId, direction));

        Assert.Equal(new[] { controller0, controller1, controller2, controller3 }, permanents.Select(card => card.ControllerId));
        Assert.All(lands, land => Assert.Equal(land.OwnerId, land.ControllerId));
        Assert.Equal(0, aminatou.ControllerId);
        Assert.Equal(4, events.OfType<PermanentControlChangedEvent>().Count());
    }

    private static CardInstance CreateAminatou(GameState state, int loyalty)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "aminatou",
            ScryfallId = "aminatou",
            Name = "Aminatou, the Fateshifter",
            ManaCost = "{W}{U}{B}",
            ManaValue = 3,
            TypeLine = "Legendary Planeswalker — Aminatou",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = ["Aminatou"],
            BaseLoyalty = "3",
            Colors = ["W", "U", "B"],
            ColorIdentity = ["W", "U", "B"]
        }, 0, Zone.Battlefield);
        card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }
}