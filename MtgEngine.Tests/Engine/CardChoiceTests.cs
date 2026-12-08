using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Engine;

public sealed class CardChoiceTests
{
    private static readonly CardChoiceFilter LandFilter = new(Types: ["Land"]);

    [Fact]
    public void Queue_ShouldOfferOnlyMatchingOwnCardsFromTheSourceZone()
    {
        var (_, state) = CreateMatch();
        var land1 = AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        var land2 = AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        AddCard(state, "Bear", "Creature", 0, Zone.Graveyard);
        AddCard(state, "Opponent Land", "Land", 1, Zone.Graveyard);

        CardChoiceManager.Queue(
            state, 0, "Life from the Loam", "Elige hasta 3 tierras", Zone.Graveyard,
            CardChoiceScope.Own, LandFilter, CardChoiceOperation.ReturnToHand, 0, 3, []);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.MaxSelect);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal([land1, land2], choice.EligibleCardInstanceIds.OrderBy(id => id).ToArray());
    }

    [Fact]
    public void Resolve_ShouldReturnOnlyTheSelectedCardsToHand()
    {
        var (engine, state) = CreateMatch();
        var chosen = AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        var left = AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        QueueLoam(state);
        var choice = Assert.Single(state.PendingCardChoices);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [chosen]));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Hand, state.GetCard(chosen).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(left).CurrentZone);
        Assert.Contains(result.Events, e => e is ZoneChangedEvent { FromZone: Zone.Graveyard, ToZone: Zone.Hand } z && z.CardInstanceId == chosen);
    }

    [Fact]
    public void Resolve_ShouldRejectCardsOutsideTheEligibleList()
    {
        var (engine, state) = CreateMatch();
        AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        var creature = AddCard(state, "Bear", "Creature", 0, Zone.Graveyard);
        QueueLoam(state);
        var choice = Assert.Single(state.PendingCardChoices);

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [creature]));

        Assert.False(result.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidCardChoice, result.ErrorCode);
        Assert.Single(state.PendingCardChoices);
    }

    [Fact]
    public void PendingChoice_ShouldBlockOtherActions()
    {
        var (engine, state) = CreateMatch();
        AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        QueueLoam(state);

        var result = engine.ExecuteAction(new PassPriorityAction(0));

        Assert.False(result.IsSuccess);
        Assert.Equal(ActionErrorCode.PendingCardChoice, result.ErrorCode);
    }

    [Fact]
    public void Queue_ShouldApplyImmediatelyWhenTheChoiceIsForced()
    {
        var (_, state) = CreateMatch();
        var card1 = AddCard(state, "Bear", "Creature", 0, Zone.Hand);
        var card2 = AddCard(state, "Wolf", "Creature", 0, Zone.Hand);
        var events = new List<GameEvent>();

        CardChoiceManager.Queue(
            state, 0, "Frantic Search", "Descarta 2 cartas", Zone.Hand,
            CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 2, 2, events);

        Assert.Empty(state.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, state.GetCard(card1).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(card2).CurrentZone);
        Assert.Equal(2, events.OfType<ZoneChangedEvent>().Count());
    }

    [Fact]
    public void Queue_ShouldDoNothingWhenNoCardIsEligible()
    {
        var (_, state) = CreateMatch();
        AddCard(state, "Bear", "Creature", 0, Zone.Graveyard);

        QueueLoam(state);

        Assert.Empty(state.PendingCardChoices);
    }

    [Fact]
    public void Undo_ShouldRestoreThePendingChoice()
    {
        var (engine, state) = CreateMatch();
        var chosen = AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        QueueLoam(state);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [chosen])).IsSuccess);

        Assert.True(engine.UndoLastAction());

        Assert.Single(engine.State.PendingCardChoices);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(chosen).CurrentZone);
    }

    [Fact]
    public void Concede_ShouldClearPendingCardChoicesForTheConcedingPlayer()
    {
        var (engine, state) = CreateMatch();
        AddCard(state, "Forest", "Land", 0, Zone.Graveyard);
        AddCard(state, "Swamp", "Land", 0, Zone.Graveyard);
        QueueLoam(state);
        Assert.Single(state.PendingCardChoices);

        var result = engine.ExecuteAction(new ConcedeAction(0));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Empty(state.PendingCardChoices);
    }

    private static void QueueLoam(GameState state) =>
        CardChoiceManager.Queue(
            state, 0, "Life from the Loam", "Elige hasta 3 tierras", Zone.Graveyard,
            CardChoiceScope.Own, LandFilter, CardChoiceOperation.ReturnToHand, 0, 3, []);

    private static (GameEngine Engine, GameState State) CreateMatch()
    {
        var players = Enumerable.Range(0, 2).Select(i => new PlayerState(i, $"P{i}")).ToList();
        var state = new GameState(players);
        return (new GameEngine(state), state);
    }

    private static int AddCard(GameState state, string name, string type, int ownerId, Zone zone)
    {
        var definition = new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            TypeLine = type,
            Types = [type]
        };
        return state.CreateCardInstance(definition, ownerId, zone).InstanceId;
    }
}
