using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class CardChoiceContractTests
{
    [Fact]
    public void ResolveCardChoiceAction_ShouldRoundTripThroughJson()
    {
        var action = new ResolveCardChoiceAction(2, 5, [10, 20]);

        var roundTrip = Assert.IsType<ResolveCardChoiceAction>(
            MatchJsonSerializer.DeserializeAction(MatchJsonSerializer.SerializeAction(action)));

        Assert.Equal(2, roundTrip.PlayerId);
        Assert.Equal(5, roundTrip.ChoiceId);
        Assert.Equal([10, 20], roundTrip.SelectedCardIds);
    }

    [Fact]
    public void PendingCardChoiceView_ShouldBeProjectedOnlyToTheDecidingPlayer()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var landA = state.CreateCardInstance(Land("Forest A"), 0, Zone.Graveyard).InstanceId;
        var landB = state.CreateCardInstance(Land("Forest B"), 0, Zone.Graveyard).InstanceId;
        state.CreateCardInstance(Land("Rival Forest"), 1, Zone.Graveyard);

        CardChoiceManager.Queue(
            state, 0, "Life from the Loam", "Elige hasta 3 tierras", Zone.Graveyard,
            CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]), CardChoiceOperation.ReturnToHand,
            0, 3, new List<GameEvent>());

        var deciding = PlayerViewStateBuilder.Build(state, 0);
        var waiting = PlayerViewStateBuilder.Build(state, 1);

        var view = Assert.IsType<PendingCardChoiceView>(deciding.PendingCardChoice);
        Assert.Equal("Cementerio", view.ZoneLabel);
        Assert.Equal("Life from the Loam", view.SourceName);
        Assert.Equal(2, view.MaxSelect);
        Assert.Equal([landA, landB], view.Options.Select(o => o.InstanceId).OrderBy(id => id).ToArray());
        Assert.Null(waiting.PendingCardChoice);
        Assert.Equal("J1", waiting.WaitingForCardChoicePlayerName);
    }

    [Fact]
    public void PendingOptionChoiceView_ShouldBeProjectedToDeciderAndCopiedWithState()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        OptionChoiceManager.Queue(
            state, 0, "Tireless Provisioner", "Elige un tipo de ficha", ["Food", "Treasure"],
            new OptionChoiceContinuation("test", 0, []), []);

        var clone = state.Clone();
        var deciding = PlayerViewStateBuilder.Build(state, 0);
        var waiting = PlayerViewStateBuilder.Build(state, 1);

        var choice = Assert.IsType<PendingOptionChoiceView>(deciding.PendingOptionChoice);
        Assert.Equal(["Food", "Treasure"], choice.Options);
        Assert.Equal(choice, PlayerViewStateBuilder.Build(clone, 0).PendingOptionChoice);
        Assert.Null(waiting.PendingOptionChoice);
        Assert.Equal("J1", waiting.WaitingForOptionChoicePlayerName);
        Assert.True(clone.HasPendingDecision);
    }

    [Fact]
    public void BattlefieldCreatureFilter_ShouldIncludeLayerAnimatedCreatures()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]) { ActivePlayerIndex = 0 };
        var bello = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "bello",
            ScryfallId = "bello",
            Name = "Bello, Bard of the Brambles",
            TypeLine = "Legendary Creature — Raccoon Bard",
            Types = ["Creature"],
            Supertypes = ["Legendary"],
            BasePower = "3",
            BaseToughness = "3"
        }, 0, Zone.Battlefield);
        var animatedArtifact = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "dynamo",
            ScryfallId = "dynamo",
            Name = "Thran Dynamo",
            ManaCost = "{4}",
            ManaValue = 4,
            TypeLine = "Artifact",
            Types = ["Artifact"]
        }, 0, Zone.Battlefield);
        var normalLand = state.CreateCardInstance(Land("Swamp"), 0, Zone.Battlefield);

        var eligible = CardChoiceFilterEvaluator.GetEligibleCardIds(
            state, 0, Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]));

        Assert.Contains(bello.InstanceId, eligible);
        Assert.Contains(animatedArtifact.InstanceId, eligible);
        Assert.DoesNotContain(normalLand.InstanceId, eligible);
    }

    private static CardDefinition Land(string name) => new()
    {
        OracleId = name,
        ScryfallId = name,
        Name = name,
        TypeLine = "Land",
        Types = ["Land"],
        Subtypes = [],
        Supertypes = [],
        Keywords = [],
        OracleText = string.Empty
    };
}
