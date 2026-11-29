using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Views;

public sealed class PlayerViewAndRefereeTests
{
    [Fact]
    public void Build_ShouldExposeOnlyViewerHandAndHideRivalHandsAndLibraries()
    {
        var state = CreateFourPlayerState();
        var viewForPlayer1 = PlayerViewStateBuilder.Build(state, viewerPlayerId: 1, undoCount: 3);

        Assert.Equal(1, viewForPlayer1.ViewerPlayerId);
        Assert.Equal(3, viewForPlayer1.UndoCount);
        Assert.Single(viewForPlayer1.ViewerHand);
        Assert.Equal("Island", viewForPlayer1.ViewerHand[0].Name);
        Assert.Equal(4, viewForPlayer1.Players.Count);
        Assert.Equal(1, viewForPlayer1.Players[0].HandCount);
        Assert.Equal(1, viewForPlayer1.Players[0].LibraryCount);

        var json = MatchJsonSerializer.SerializeViewState(viewForPlayer1);
        Assert.DoesNotContain("Secret Tutor", json, StringComparison.Ordinal);

        var restored = MatchJsonSerializer.DeserializeViewState(json);
        Assert.NotNull(restored);
        Assert.Equal("Island", restored.ViewerHand[0].Name);
    }

    [Fact]
    public void FilterEventsForViewer_ShouldMaskOtherPlayersDrawnCardId()
    {
        var events = new GameEvent[]
        {
            new ZoneChangedEvent(42, Zone.Library, Zone.Hand),
            new CardDrawnEvent(0, 42)
        };

        var forDrawer = PlayerViewStateBuilder.FilterEventsForViewer(events, 0);
        var forRival = PlayerViewStateBuilder.FilterEventsForViewer(events, 2);

        Assert.Equal(42, Assert.IsType<CardDrawnEvent>(forDrawer[1]).CardInstanceId);
        Assert.Equal(-1, Assert.IsType<CardDrawnEvent>(forRival[1]).CardInstanceId);
        Assert.Equal(-1, Assert.IsType<ZoneChangedEvent>(forRival[0]).CardInstanceId);
    }

    [Fact]
    public void RefereeActions_ShouldAllowHostOverridesAndRejectNonHost()
    {
        var state = CreateFourPlayerState();
        var engine = new GameEngine(state);
        engine.StartMatch();

        // Cliente no-host no puede ejecutar overrides de árbitro
        var nonHostAttempt = engine.ExecuteAction(new RefereeAdjustLifeAction(1, 2, -5));
        Assert.False(nonHostAttempt.IsSuccess);

        // Host ajusta vida, crea token, agrega contadores y mueve zona
        Assert.True(engine.ExecuteAction(new RefereeAdjustLifeAction(0, 2, -5)).IsSuccess);
        Assert.Equal(35, engine.State.Players[2].Life);

        var tokenResult = engine.ExecuteAction(new RefereeCreateTokenAction(0, 1, "Beast", 3, 3, ["Trample"]));
        Assert.True(tokenResult.IsSuccess);
        var tokenEvent = Assert.Single(tokenResult.Events.OfType<PermanentEnteredBattlefieldEvent>());
        Assert.Equal("Beast", tokenEvent.CardName);

        Assert.True(engine.ExecuteAction(new RefereeAdjustPermanentCounterAction(0, tokenEvent.PermanentId, CounterType.PlusOnePlusOne, 2)).IsSuccess);
        Assert.Equal(2, engine.State.GetCard(tokenEvent.PermanentId).Counters[CounterType.PlusOnePlusOne]);

        Assert.True(engine.ExecuteAction(new RefereeMoveCardZoneAction(0, tokenEvent.PermanentId, Zone.Graveyard)).IsSuccess);
        Assert.DoesNotContain(tokenEvent.PermanentId, engine.State.Battlefield);
    }

    [Fact]
    public void MatchJsonSerializer_ShouldRoundTripPolymorphicActionsAndEvents()
    {
        PlayerAction action = new DeclareAttackersAction(0, new Dictionary<int, int> { [10] = 2 });
        var actionJson = MatchJsonSerializer.SerializeAction(action);
        var restoredAction = Assert.IsType<DeclareAttackersAction>(MatchJsonSerializer.DeserializeAction(actionJson));
        Assert.Equal(2, restoredAction.AttackerToDefenderMap[10]);

        var events = new GameEvent[] { new RefereeOverrideAppliedEvent("Ajuste manual") };
        var eventsJson = MatchJsonSerializer.SerializeEvents(events);
        var restoredEvents = MatchJsonSerializer.DeserializeEvents(eventsJson);
        Assert.IsType<RefereeOverrideAppliedEvent>(Assert.Single(restoredEvents));
    }

    private static GameState CreateFourPlayerState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"P{i}")).ToList();
        var state = new GameState(players);

        state.CreateCardInstance(Def("s", "Secret Tutor"), 0, Zone.Hand);
        state.CreateCardInstance(Def("i", "Island"), 1, Zone.Hand);
        foreach (var p in players)
        {
            state.CreateCardInstance(Def($"lib-{p.PlayerId}", "Forest"), p.PlayerId, Zone.Library);
        }

        return state;
    }

    private static CardDefinition Def(string id, string name) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = "Land"
    };
}
