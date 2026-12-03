using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Networking;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Networking;

public sealed class MatchHostCoordinatorTests
{
    [Fact]
    public void StartMatchAndProcessPeerAction_ShouldFilterViewsAndRejectSpoofedPlayerId()
    {
        var (setups, catalog) = CreateFourPeerSetups();
        var coordinator = new MatchHostCoordinator();

        var start = coordinator.StartMatch(setups, catalog, new Random(10));
        Assert.True(start.IsSuccess);
        Assert.Equal(4, start.PeerPayloads.Count);

        // Peer 20 (Jugador 1) intenta enviar una acción haciéndose pasar por Jugador 0
        var spoofJson = MatchJsonSerializer.SerializeAction(new PassPriorityAction(0));
        var spoofResult = coordinator.ProcessPeerAction(20, spoofJson);
        Assert.False(spoofResult.IsSuccess);

        // Host (Peer 1, Jugador 0) pasa prioridad válidamente
        var passJson = MatchJsonSerializer.SerializeAction(new PassPriorityAction(0));
        var passResult = coordinator.ProcessPeerAction(1, passJson);
        Assert.True(passResult.IsSuccess);

        var p1View = MatchJsonSerializer.DeserializeViewState(passResult.PeerPayloads[20].ViewJson);
        Assert.NotNull(p1View);
        Assert.Equal(1, p1View.ViewerPlayerId);
        Assert.Equal(1, p1View.PriorityPlayerId);
        Assert.Equal(1, p1View.UndoCount);
    }

    [Fact]
    public void UndoLastAction_ShouldRequireHostPeerAndRestorePreviousState()
    {
        var (setups, catalog) = CreateFourPeerSetups();
        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(setups, catalog, new Random(5));

        var passJson = MatchJsonSerializer.SerializeAction(new PassPriorityAction(0));
        coordinator.ProcessPeerAction(1, passJson);

        Assert.False(coordinator.UndoLastAction(20).IsSuccess);

        var undoResult = coordinator.UndoLastAction(1);
        Assert.True(undoResult.IsSuccess);

        var hostView = MatchJsonSerializer.DeserializeViewState(undoResult.PeerPayloads[1].ViewJson);
        Assert.NotNull(hostView);
        Assert.Equal(0, hostView.PriorityPlayerId);
        Assert.Equal(0, hostView.UndoCount);
        Assert.Contains(
            MatchJsonSerializer.DeserializeEvents(undoResult.PeerPayloads[1].EventsJson),
            e => e is RefereeOverrideAppliedEvent);
    }

    [Fact]
    public void AdvanceBotPriority_ShouldPassThroughBotSeatsUntilHumanHasPriority()
    {
        var (fourSetups, catalog) = CreateFourPeerSetups();
        var soloSetups = fourSetups
            .Select((s, index) => (index == 0 ? 1L : -index - 1L, s.Name, s.Deck))
            .ToArray();

        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(soloSetups, catalog, new Random(2));
        Assert.True(coordinator.HasBotSeats);

        // Humano (Jugador 0) pasa prioridad en Upkeep -> prioridad queda en Bot 1
        var passResult = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new PassPriorityAction(0)));
        var viewAfterPass = MatchJsonSerializer.DeserializeViewState(passResult.PeerPayloads[1].ViewJson)!;
        Assert.Equal(1, viewAfterPass.PriorityPlayerId);

        // Pasar Bots avanza por los 3 bots y devuelve prioridad al humano en Draw (turno 1)
        var botAdvance = coordinator.AdvanceBotPriority(1);
        Assert.True(botAdvance.IsSuccess);
        var viewAfterBots = MatchJsonSerializer.DeserializeViewState(botAdvance.PeerPayloads[1].ViewJson)!;
        Assert.Equal(0, viewAfterBots.PriorityPlayerId);
        Assert.Equal(MtgEngine.Core.State.TurnStep.Draw, viewAfterBots.CurrentStep);
    }

    [Fact]
    public void EndTurnAction_InSoloMatchWithBots_ShouldAdvanceThroughTurnOneToTurnTwo()
    {
        var (fourSetups, catalog) = CreateFourPeerSetups();
        var soloSetups = fourSetups
            .Select((s, index) => (index == 0 ? 1L : -index - 1L, s.Name, s.Deck))
            .ToArray();

        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(soloSetups, catalog, new Random(2));

        var endTurnResult = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new EndTurnAction(0)));
        Assert.True(endTurnResult.IsSuccess, endTurnResult.ErrorReason);

        // Turno 1 de 4P roba a 8 cartas: Cleanup pausa para descartar 1 antes de iniciar el Turno 2
        var cleanupView = MatchJsonSerializer.DeserializeViewState(endTurnResult.PeerPayloads[1].ViewJson)!;
        var discardChoice = Assert.IsType<PendingCardChoiceView>(cleanupView.PendingCardChoice);
        Assert.Equal(1, discardChoice.MinSelect);

        var discardRes = coordinator.ProcessPeerAction(
            1, MatchJsonSerializer.SerializeAction(new ResolveCardChoiceAction(0, discardChoice.ChoiceId, [discardChoice.Options[0].InstanceId])));
        Assert.True(discardRes.IsSuccess, discardRes.ErrorReason);

        var botAdvance = coordinator.AdvanceBotPriority(1);
        Assert.True(botAdvance.IsSuccess, botAdvance.ErrorReason);

        var view = MatchJsonSerializer.DeserializeViewState(botAdvance.PeerPayloads[1].ViewJson)!;
        Assert.Equal(2, view.TurnNumber);
        Assert.Equal(1, view.ActivePlayerId);
        Assert.Equal(0, view.PriorityPlayerId);
        Assert.Equal(MtgEngine.Core.State.TurnStep.Upkeep, view.CurrentStep);
        Assert.False(view.Players[0].AutoPassTurn);
    }

    [Fact]
    public void ConcedeRestartAndEndSession_ShouldWorkAcrossFourPlayerMatch()
    {
        var (setups, catalog) = CreateFourPeerSetups();
        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(setups, catalog, new Random(3), enableMulligan: true);

        // Peer 20 (Jugador 1) puede conceder incluso durante fase de Mulligan
        var concedeJson = MatchJsonSerializer.SerializeAction(new ConcedeAction(1));
        var concedeResult = coordinator.ProcessPeerAction(20, concedeJson);
        Assert.True(concedeResult.IsSuccess, concedeResult.ErrorReason);

        var hostView = MatchJsonSerializer.DeserializeViewState(concedeResult.PeerPayloads[1].ViewJson)!;
        Assert.True(hostView.Players[1].HasLost);
        Assert.Contains(
            MatchJsonSerializer.DeserializeEvents(concedeResult.PeerPayloads[1].EventsJson),
            e => e is PlayerLostEvent { PlayerId: 1 });

        // Solo el Host (Peer 1) puede reiniciar la partida
        Assert.False(coordinator.RestartMatch(20).IsSuccess);
        var restartResult = coordinator.RestartMatch(1, new Random(4));
        Assert.True(restartResult.IsSuccess, restartResult.ErrorReason);

        var restartedView = MatchJsonSerializer.DeserializeViewState(restartResult.PeerPayloads[1].ViewJson)!;
        Assert.False(restartedView.Players[1].HasLost);
        Assert.True(restartedView.IsInMulliganPhase);
        Assert.Equal(1, restartedView.TurnNumber);

        // EndSession cierra la partida activa
        coordinator.EndSession();
        Assert.False(coordinator.IsActive);
    }

    [Fact]
    public void BotSeat_ShouldAutoResolvePendingCardChoiceWithoutSoftlock()
    {
        var cmdr = Def("cmdr", "Korvold", "Creature", ["Legendary"]);
        var cornered = new CardDefinition
        {
            OracleId = "cornered",
            ScryfallId = "cornered",
            Name = "Cornered by Black Mages",
            ManaCost = "{0}",
            ManaValue = 0,
            TypeLine = "Sorcery",
            Types = ["Sorcery"],
            ColorIdentity = ["B"]
        };
        var catalog = new CardCatalog([cmdr, cornered]);
        var deck = new DeckList("Test", [new DeckEntry(1, cmdr.Name)], [new DeckEntry(99, cornered.Name)], [], []);
        var setups = new (long PeerId, string Name, DeckList Deck)[]
        {
            (1, "Humano", deck),
            (-2, "Bot 2", deck)
        };

        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(setups, catalog, new Random(7));

        // En partida 2P el turno 1 salta Draw (CR 103.8a): una ronda de prioridad pasa de Upkeep a PrecombatMain
        Assert.True(coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new PassPriorityAction(0))).IsSuccess);
        var mainRes = coordinator.AdvanceBotPriority(1);
        Assert.True(mainRes.IsSuccess);

        Assert.True(coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new RefereeCreateTokenAction(0, 1, "Bear", 2, 2))).IsSuccess);
        var tokensRes = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new RefereeCreateTokenAction(0, 1, "Wolf", 2, 2)));
        Assert.True(tokensRes.IsSuccess);

        var mainView = MatchJsonSerializer.DeserializeViewState(tokensRes.PeerPayloads[1].ViewJson)!;
        var spellId = mainView.ViewerHand[0].InstanceId;
        var castRes = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new CastSpellAction(0, spellId, TargetIds: [1])));
        Assert.True(castRes.IsSuccess, castRes.ErrorReason);

        Assert.True(coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new PassPriorityAction(0))).IsSuccess);
        var resolved = coordinator.AdvanceBotPriority(1);
        Assert.True(resolved.IsSuccess, resolved.ErrorReason);

        var afterView = MatchJsonSerializer.DeserializeViewState(resolved.PeerPayloads[1].ViewJson)!;
        Assert.Null(afterView.WaitingForCardChoicePlayerName);
        Assert.Single(afterView.Battlefield, c => c.ControllerId == 1);
    }

    private static (IReadOnlyList<(long PeerId, string Name, DeckList Deck)> Setups, CardCatalog Catalog) CreateFourPeerSetups()
    {
        var cmdr = Def("cmdr", "Korvold", "Creature", ["Legendary"]);
        var forest = Def("forest", "Forest", "Basic Land — Forest", ["Basic"]);
        var catalog = new CardCatalog([cmdr, forest]);

        long[] peerIds = [1, 20, 30, 40];
        var setups = peerIds.Select((peerId, index) => (
            peerId,
            $"Jugador {index + 1}",
            new DeckList(
                $"Deck{index + 1}",
                [new DeckEntry(1, cmdr.Name)],
                [new DeckEntry(99, forest.Name)],
                [],
                []))).ToArray();

        return (setups, catalog);
    }

    private static CardDefinition Def(string id, string name, string typeLine, string[] supertypes) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = typeLine,
        Supertypes = supertypes
    };
}
