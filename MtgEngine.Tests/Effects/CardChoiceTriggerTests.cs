using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class CardChoiceTriggerTests
{
    [Fact]
    public void BounceLand_ShouldLetThePlayerReturnAnotherLand()
    {
        var state = CreateBaseState();
        var keptForest = AddLand(state, "Forest", Zone.Battlefield);
        var returnedForest = AddLand(state, "Forest", Zone.Battlefield);
        var bounce = AddBounceLandToHand(state, "Golgari Rot Farm");
        var engine = StartAtMain1(state);

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bounce)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, choice.EligibleCardInstanceIds.Count);
        Assert.Contains(bounce, choice.EligibleCardInstanceIds);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [returnedForest]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Hand, state.GetCard(returnedForest).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(keptForest).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(bounce).CurrentZone);
    }

    [Fact]
    public void BounceLand_ShouldAllowReturningItself()
    {
        var state = CreateBaseState();
        var forest = AddLand(state, "Forest", Zone.Battlefield);
        var bounce = AddBounceLandToHand(state, "Gruul Turf");
        var engine = StartAtMain1(state);

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bounce)).IsSuccess);
        PassRound(engine);
        var choice = Assert.Single(state.PendingCardChoices);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [bounce]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Hand, state.GetCard(bounce).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(forest).CurrentZone);
    }

    [Theory]
    [InlineData("Golgari Rot Farm")]
    [InlineData("Gruul Turf")]
    [InlineData("Rakdos Carnarium")]
    public void BounceLand_ShouldReturnItselfWithoutPromptWhenItIsTheOnlyLand(string landName)
    {
        var state = CreateBaseState();
        var bounce = AddBounceLandToHand(state, landName);
        var engine = StartAtMain1(state);

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bounce)).IsSuccess);
        PassRound(engine);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Hand, state.GetCard(bounce).CurrentZone);
    }

    [Fact]
    public void WindgracePlusTwo_ShouldDrawTwoWhenTheChosenDiscardIsALand()
    {
        var state = CreateBaseState();
        var engine = StartAtMain1(state);
        ClearHand(state, 0);
        var land = AddLand(state, "Forest", Zone.Hand);
        var spell = AddSpell(state, "Lightning Bolt");
        var libraryBefore = state.Players[0].Library.Count;

        ResolveWindgracePlusTwo(state);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [land])).IsSuccess);

        Assert.Equal(Zone.Graveyard, state.GetCard(land).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(spell).CurrentZone);
        Assert.Equal(libraryBefore - 2, state.Players[0].Library.Count);
        Assert.Equal(3, state.Players[0].Hand.Count);
    }

    [Fact]
    public void WindgracePlusTwo_ShouldDrawOneWhenTheChosenDiscardIsNotALand()
    {
        var state = CreateBaseState();
        var engine = StartAtMain1(state);
        ClearHand(state, 0);
        var land = AddLand(state, "Forest", Zone.Hand);
        var spell = AddSpell(state, "Lightning Bolt");
        var libraryBefore = state.Players[0].Library.Count;

        ResolveWindgracePlusTwo(state);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [spell])).IsSuccess);

        Assert.Equal(Zone.Graveyard, state.GetCard(spell).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(land).CurrentZone);
        Assert.Equal(libraryBefore - 1, state.Players[0].Library.Count);
        Assert.Equal(2, state.Players[0].Hand.Count);
    }

    [Fact]
    public void WindgracePlusTwo_ShouldDiscardTheOnlyCardWithoutPrompt()
    {
        var state = CreateBaseState();
        StartAtMain1(state);
        ClearHand(state, 0);
        var onlyCard = AddSpell(state, "Lightning Bolt");
        var libraryBefore = state.Players[0].Library.Count;

        ResolveWindgracePlusTwo(state);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(onlyCard).CurrentZone);
        Assert.Equal(libraryBefore - 1, state.Players[0].Library.Count);
    }

    [Fact]
    public void WindgracePlusTwo_ShouldJustDrawWhenTheHandIsEmpty()
    {
        var state = CreateBaseState();
        StartAtMain1(state);
        ClearHand(state, 0);
        var libraryBefore = state.Players[0].Library.Count;

        ResolveWindgracePlusTwo(state);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(1, state.Players[0].Hand.Count);
        Assert.Equal(libraryBefore - 1, state.Players[0].Library.Count);
    }

    [Fact]
    public void WindgracePlusTwo_ShouldPromptForTheDiscardWhenActivatedThroughTheEngine()
    {
        var state = CreateBaseState();
        var windgrace = state.CreateCardInstance(
            Def("lw", "Lord Windgrace", ["Planeswalker"], ["Windgrace"], string.Empty, ["Legendary"], "5"), 0, Zone.Battlefield);
        windgrace.Counters[CounterType.Loyalty] = 5;
        var engine = StartAtMain1(state);
        ClearHand(state, 0);
        var land = AddLand(state, "Forest", Zone.Hand);
        var spell = AddSpell(state, "Lightning Bolt");

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, windgrace.InstanceId, 0)).IsSuccess);
        Assert.Equal(7, windgrace.Counters[CounterType.Loyalty]);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.EligibleCardInstanceIds.Count);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [spell])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(spell).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(land).CurrentZone);
    }

    [Fact]
    public void Continuations_ShouldRegisterTheDrawAfterDiscardKey()
    {
        Assert.Contains(CardChoiceContinuations.DrawAfterDiscard, CardChoiceContinuations.Keys);
    }

    private static void ResolveWindgracePlusTwo(GameState state)
    {
        var item = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = 0,
            ControllerId = 0,
            DisplayLabel = "Lord Windgrace +2"
        };
        PlaneswalkerAndEquipHandlers.ResolveWindgracePlusTwo(state, item, null, new List<GameEvent>());
    }

    private static void ClearHand(GameState state, int playerId)
    {
        foreach (var id in state.Players[playerId].Hand.ToArray())
        {
            state.MoveCardZone(id, Zone.Graveyard);
        }
    }

    private static int AddLand(GameState state, string name, Zone zone) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, ["Land"], [name], string.Empty, ["Basic"]), 0, zone).InstanceId;

    private static int AddSpell(GameState state, string name) =>
        state.CreateCardInstance(Def(name.ToLowerInvariant(), name, ["Instant"], [], string.Empty), 0, Zone.Hand).InstanceId;

    private static int AddBounceLandToHand(GameState state, string name) =>
        state.CreateCardInstance(
            Def(name.ToLowerInvariant(), name, ["Land"], [], "This land enters tapped.\nWhen this land enters, return a land you control to its owner's hand."),
            0, Zone.Hand).InstanceId;

    private static GameEngine StartAtMain1(GameState state)
    {
        var engine = new GameEngine(state);
        engine.StartMatch();
        PassRound(engine);
        PassRound(engine);
        return engine;
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Wastes", ["Land"], [], string.Empty);
        foreach (var p in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
            }
        }

        return state;
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id, string name, string[] types, string[] subtypes, string oracleText,
        string[]? supertypes = null, string? loyalty = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        Keywords = [],
        OracleText = oracleText,
        BaseLoyalty = loyalty
    };
}
