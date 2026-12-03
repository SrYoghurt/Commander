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
        Assert.Equal(3, view.MaxSelect);
        Assert.Equal([landA, landB], view.Options.Select(o => o.InstanceId).OrderBy(id => id).ToArray());
        Assert.Null(waiting.PendingCardChoice);
        Assert.Equal("J1", waiting.WaitingForCardChoicePlayerName);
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
