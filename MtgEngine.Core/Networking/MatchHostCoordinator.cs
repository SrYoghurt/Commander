using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using MtgEngine.Core.Testing;
using MtgEngine.Core.Views;

namespace MtgEngine.Core.Networking;

/// <summary>
/// Resultado de procesar un comando remoto en el Host con salidas filtradas por peer.
/// </summary>
public sealed record HostDispatchResult(
    bool IsSuccess,
    string? ErrorReason,
    IReadOnlyDictionary<long, (string ViewJson, string EventsJson)> PeerPayloads)
{
    public static HostDispatchResult Fail(string reason) =>
        new(false, reason, new Dictionary<long, (string, string)>());
}

/// <summary>
/// Coordina en el Host la sesión activa de <see cref="GameEngine"/> y filtra vistas/eventos por peer ENet.
/// </summary>
public sealed class MatchHostCoordinator
{
    private readonly Dictionary<long, int> _peerToPlayerId = [];
    private readonly HashSet<int> _botSeats = [];
    private GameEngine? _engine;
    private IReadOnlyList<(long PeerId, string PlayerName, DeckList Deck)>? _lastSeatSetups;
    private string? _lastRigId;
    private IReadOnlyList<(long PeerId, string PlayerName)>? _lastRigSeats;
    private CardCatalog? _lastCatalog;
    private bool _lastEnableMulligan;

    public bool IsActive => _engine is not null;
    public bool HasBotSeats => _botSeats.Count > 0;

    public HostDispatchResult StartMatch(
        IReadOnlyList<(long PeerId, string PlayerName, DeckList Deck)> seatSetups,
        CardCatalog catalog,
        Random? rng = null,
        bool enableMulligan = false)
    {
        ArgumentNullException.ThrowIfNull(seatSetups);
        ArgumentNullException.ThrowIfNull(catalog);

        _lastSeatSetups = seatSetups.ToArray();
        _lastRigId = null;
        _lastRigSeats = null;
        _lastCatalog = catalog;
        _lastEnableMulligan = enableMulligan;
        _peerToPlayerId.Clear();
        _botSeats.Clear();
        var setups = new List<PlayerDeckSetup>(seatSetups.Count);
        for (var seat = 0; seat < seatSetups.Count; seat++)
        {
            var (peerId, playerName, deck) = seatSetups[seat];
            setups.Add(new PlayerDeckSetup(playerName, deck));
            if (peerId > 0)
            {
                _peerToPlayerId[peerId] = seat;
            }
            else
            {
                _botSeats.Add(seat);
            }
        }

        var initialState = GameStateFactory.CreateCommanderMatch(setups, catalog, rng);
        _engine = new GameEngine(initialState, rng);
        var events = _engine.StartMatch(enableMulligan, _botSeats);
        return new HostDispatchResult(true, null, BuildPeerPayloads(events));
    }

    public HostDispatchResult StartRigMatch(
        string rigId,
        IReadOnlyList<(long PeerId, string PlayerName)> seats,
        CardCatalog? catalog = null,
        Random? rng = null)
    {
        var rig = DebugRigCatalog.FindById(rigId);
        if (rig is null) return HostDispatchResult.Fail($"Rig desconocido: '{rigId}'.");

        _lastRigId = rig.Id;
        _lastRigSeats = seats.ToArray();
        _lastSeatSetups = null;
        _lastCatalog = catalog;
        _peerToPlayerId.Clear();
        _botSeats.Clear();

        var names = new List<string>(rig.PlayerCount);
        for (var seat = 0; seat < rig.PlayerCount; seat++)
        {
            var (peerId, name) = seat < seats.Count ? seats[seat] : (-seat - 1L, $"Bot {seat + 1}");
            names.Add(name);
            if (peerId > 0) _peerToPlayerId[peerId] = seat;
            else _botSeats.Add(seat);
        }

        var state = DebugRigCatalog.CreateState(rig.Id, names, catalog);
        _engine = new GameEngine(state, rng);
        var notice = new GameEvent[] { new RefereeOverrideAppliedEvent($"Rig cargado: {rig.DisplayName}") };
        return new HostDispatchResult(true, null, BuildPeerPayloads(notice));
    }

    public HostDispatchResult ProcessPeerAction(long senderPeerId, string actionJson)
    {
        if (_engine is null) return HostDispatchResult.Fail("La partida no ha comenzado.");
        if (!_peerToPlayerId.TryGetValue(senderPeerId, out var expectedPlayerId)) return HostDispatchResult.Fail("Peer no registrado en la partida.");

        var action = MatchJsonSerializer.DeserializeAction(actionJson);
        if (action is null) return HostDispatchResult.Fail("Acción JSON inválida.");
        if (action.PlayerId != expectedPlayerId) return HostDispatchResult.Fail("El PlayerId de la acción no coincide con el peer remitente.");

        var result = _engine.ExecuteAction(action);
        if (!result.IsSuccess) return HostDispatchResult.Fail(result.ErrorReason ?? "Acción ilegal.");

        var events = new List<GameEvent>(result.Events);
        ResolvePendingBotDecisions(events);
        if (action is EndTurnAction && _botSeats.Count > 0) DrainBotPriorities(events);
        return new HostDispatchResult(true, null, BuildPeerPayloads(events));
    }

    public HostDispatchResult UndoLastAction(long senderPeerId)
    {
        if (_engine is null || senderPeerId != 1) return HostDispatchResult.Fail("Solo el Host puede ejecutar Undo durante una partida activa.");
        if (!_engine.UndoLastAction()) return HostDispatchResult.Fail("No hay acciones recientes para deshacer.");

        var events = new GameEvent[] { new RefereeOverrideAppliedEvent("Host deshizo la última acción (Undo).") };
        return new HostDispatchResult(true, null, BuildPeerPayloads(events));
    }

    public HostDispatchResult RestartMatch(long senderPeerId, Random? rng = null)
    {
        if (senderPeerId != 1) return HostDispatchResult.Fail("Solo el Host puede reiniciar una partida iniciada.");
        if (_lastRigId is not null && _lastRigSeats is not null) return StartRigMatch(_lastRigId, _lastRigSeats, _lastCatalog, rng);
        if (_lastSeatSetups is null || _lastCatalog is null) return HostDispatchResult.Fail("Solo el Host puede reiniciar una partida iniciada.");

        var result = StartMatch(_lastSeatSetups, _lastCatalog, rng, _lastEnableMulligan);
        if (!result.IsSuccess) return result;

        var notice = new GameEvent[] { new RefereeOverrideAppliedEvent("La partida fue reiniciada por el Host.") };
        return new HostDispatchResult(true, null, BuildPeerPayloads(notice));
    }

    public void EndSession() { _engine = null; _peerToPlayerId.Clear(); _botSeats.Clear(); }

    public HostDispatchResult AdvanceBotPriority(long senderPeerId)
    {
        if (_engine is null || senderPeerId != 1 || _botSeats.Count == 0 || _engine.State.IsInMulliganPhase)
            return HostDispatchResult.Fail("No hay bots activos para avanzar prioridad.");

        var collectedEvents = new List<GameEvent>();
        DrainBotPriorities(collectedEvents);
        return new HostDispatchResult(true, null, BuildPeerPayloads(collectedEvents));
    }

    private void DrainBotPriorities(List<GameEvent> collectedEvents)
    {
        if (_engine is null) return;
        for (var i = 0; i < 64; i++)
        {
            ResolvePendingBotDecisions(collectedEvents);
            var holderId = _engine.State.Players[_engine.State.PriorityPlayerIndex].PlayerId;
            if (!_botSeats.Contains(holderId) || _engine.State.IsInMulliganPhase
                || _engine.State.PendingCommanderReplacements.Count > 0
                || _engine.State.PendingLibrarySearches.Count > 0
                || _engine.State.PendingCardChoices.Count > 0)
            {
                break;
            }

            var result = _engine.ExecuteAction(new PassPriorityAction(holderId));
            if (!result.IsSuccess) break;
            collectedEvents.AddRange(result.Events);
            ResolvePendingBotDecisions(collectedEvents);
        }
    }

    private void ResolvePendingBotDecisions(List<GameEvent> collectedEvents)
    {
        if (_engine is null || _botSeats.Count == 0) return;
        for (var guard = 0; guard < 16; guard++)
        {
            if (TryResolveOneBotLibrarySearch(collectedEvents)) continue;
            if (TryResolveOneBotCardChoice(collectedEvents)) continue;
            return;
        }
    }

    private bool TryResolveOneBotLibrarySearch(List<GameEvent> collectedEvents)
    {
        var botSearch = _engine!.State.PendingLibrarySearches.FirstOrDefault(s => _botSeats.Contains(s.PlayerId));
        if (botSearch is null) return false;
        var picks = botSearch.EligibleCardInstanceIds.Take(botSearch.MaxSelect).ToArray();
        var res = _engine.ExecuteAction(new ResolveLibrarySearchAction(botSearch.PlayerId, botSearch.SearchId, picks));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private bool TryResolveOneBotCardChoice(List<GameEvent> collectedEvents)
    {
        var botChoice = _engine!.State.PendingCardChoices.FirstOrDefault(c => _botSeats.Contains(c.PlayerId));
        if (botChoice is null) return false;
        var picks = SelectBotCardChoicePicks(botChoice);
        var res = _engine.ExecuteAction(new ResolveCardChoiceAction(botChoice.PlayerId, botChoice.ChoiceId, picks));
        if (!res.IsSuccess) return false;
        collectedEvents.AddRange(res.Events);
        return true;
    }

    private static int[] SelectBotCardChoicePicks(PendingCardChoice choice)
    {
        var desiredCount = choice.MinSelect > 0
            ? choice.MinSelect
            : choice.Operation is CardChoiceOperation.Sacrifice or CardChoiceOperation.Discard
                ? (choice.Then?.Key == CardChoiceContinuations.SacrificeSourceUnlessChosen ? Math.Min(1, choice.MaxSelect) : 0)
                : choice.MaxSelect;
        return choice.EligibleCardInstanceIds.Take(desiredCount).ToArray();
    }

    private Dictionary<long, (string ViewJson, string EventsJson)> BuildPeerPayloads(IReadOnlyList<GameEvent> events)
    {
        var payloads = new Dictionary<long, (string ViewJson, string EventsJson)>();
        if (_engine is null) return payloads;

        foreach (var (peerId, playerId) in _peerToPlayerId)
        {
            var view = PlayerViewStateBuilder.Build(_engine.State, playerId, _engine.UndoCount);
            var filteredEvents = PlayerViewStateBuilder.FilterEventsForViewer(events, playerId);
            payloads[peerId] = (MatchJsonSerializer.SerializeViewState(view), MatchJsonSerializer.SerializeEvents(filteredEvents));
        }

        return payloads;
    }
}
