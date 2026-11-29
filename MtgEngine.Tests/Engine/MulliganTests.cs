using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Engine;

public sealed class MulliganTests
{
    [Fact]
    public void StartMatchWithMulligan_ShouldSupportFreeFirstMulliganLondonBottomAndTurnOneTransition()
    {
        var engine = CreateMulliganEngine(seed: 12);
        var startEvents = engine.StartMatch(enableMulligan: true);

        Assert.True(engine.State.IsInMulliganPhase);
        Assert.Contains(startEvents, e => e is MulliganPhaseStartedEvent);
        Assert.DoesNotContain(startEvents, e => e is TurnStartedEvent);

        // Durante fase de Mulligan no se puede pasar prioridad ni jugar tierras
        Assert.False(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // 1.er mulligan es gratis (7 cartas, 0 al fondo)
        var firstMull = engine.ExecuteAction(new TakeMulliganAction(0));
        Assert.True(firstMull.IsSuccess, firstMull.ErrorReason);
        var m1 = Assert.Single(firstMull.Events.OfType<MulliganTakenEvent>());
        Assert.True(m1.IsFreeMulligan);
        Assert.Equal(1, m1.MulliganCount);
        Assert.Equal(7, engine.State.Players[0].Hand.Count);
        Assert.Equal(0, MulliganManager.GetRequiredBottomCount(engine.State.Players[0]));

        // 2.º mulligan ya cuesta 1 carta al fondo
        var secondMull = engine.ExecuteAction(new TakeMulliganAction(0));
        Assert.True(secondMull.IsSuccess, secondMull.ErrorReason);
        var m2 = Assert.Single(secondMull.Events.OfType<MulliganTakenEvent>());
        Assert.False(m2.IsFreeMulligan);
        Assert.Equal(2, m2.MulliganCount);
        Assert.Equal(1, MulliganManager.GetRequiredBottomCount(engine.State.Players[0]));

        // Debe rechazar Keep con 0 cartas cuando corresponde 1 al fondo
        Assert.False(engine.ExecuteAction(new KeepOpeningHandAction(0, [])).IsSuccess);

        var bottomCardId = engine.State.Players[0].Hand[0];
        var keepP0 = engine.ExecuteAction(new KeepOpeningHandAction(0, [bottomCardId]));
        Assert.True(keepP0.IsSuccess, keepP0.ErrorReason);
        Assert.True(engine.State.Players[0].HasKeptOpeningHand);
        Assert.Equal(6, engine.State.Players[0].Hand.Count);
        Assert.Equal(bottomCardId, engine.State.Players[0].Library[0]); // fondo de biblioteca
        Assert.True(engine.State.IsInMulliganPhase); // aún faltan jugadores 1..3

        // No puede volver a hacer mulligan después de conservar
        Assert.False(engine.ExecuteAction(new TakeMulliganAction(0)).IsSuccess);

        // Jugadores 1 y 2 conservan sus 7 cartas
        Assert.True(engine.ExecuteAction(new KeepOpeningHandAction(1, [])).IsSuccess);
        Assert.True(engine.ExecuteAction(new KeepOpeningHandAction(2, [])).IsSuccess);
        Assert.True(engine.State.IsInMulliganPhase);

        // Al conservar el jugador 3, finaliza Mulligan y arranca el Turno 1
        var keepP3 = engine.ExecuteAction(new KeepOpeningHandAction(3, []));
        Assert.True(keepP3.IsSuccess, keepP3.ErrorReason);
        Assert.False(engine.State.IsInMulliganPhase);
        Assert.Equal(1, engine.State.TurnNumber);
        Assert.Equal(TurnStep.Upkeep, engine.State.CurrentStep);
        Assert.Contains(keepP3.Events, e => e is TurnStartedEvent { TurnNumber: 1, ActivePlayerId: 0 });
    }

    [Fact]
    public void KeepOpeningHand_ShouldRejectInvalidDuplicatesAndNonHandCards()
    {
        var engine = CreateMulliganEngine(seed: 42);
        engine.StartMatch(enableMulligan: true);

        Assert.True(engine.ExecuteAction(new TakeMulliganAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new TakeMulliganAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new TakeMulliganAction(0)).IsSuccess);
        Assert.Equal(2, MulliganManager.GetRequiredBottomCount(engine.State.Players[0]));

        var handCard = engine.State.Players[0].Hand[0];
        var rivalCard = engine.State.Players[1].Hand[0];
        var libraryCard = engine.State.Players[0].Library[0];

        Assert.False(engine.ExecuteAction(new KeepOpeningHandAction(0, [handCard, handCard])).IsSuccess);
        Assert.False(engine.ExecuteAction(new KeepOpeningHandAction(0, [handCard, rivalCard])).IsSuccess);
        Assert.False(engine.ExecuteAction(new KeepOpeningHandAction(0, [handCard, libraryCard])).IsSuccess);
    }

    [Fact]
    public void HostCoordinatorAndViews_ShouldAutoKeepBotsExposeMulliganFieldsAndRoundTripJson()
    {
        var (setups, catalog) = CreateFourSetupList();
        var soloSetups = setups
            .Select((s, index) => (index == 0 ? 1L : -index - 1L, s.Name, s.Deck))
            .ToArray();

        var coordinator = new MatchHostCoordinator();
        var start = coordinator.StartMatch(soloSetups, catalog, new Random(7), enableMulligan: true);
        Assert.True(start.IsSuccess);

        var startView = MatchJsonSerializer.DeserializeViewState(start.PeerPayloads[1].ViewJson)!;
        Assert.True(startView.IsInMulliganPhase);
        Assert.False(startView.ViewerHasKeptOpeningHand);
        Assert.Equal(0, startView.ViewerMulligansTaken);
        Assert.Equal(0, startView.ViewerRequiredBottomCount);
        Assert.True(startView.Players[1].HasKeptOpeningHand);
        Assert.True(startView.Players[2].HasKeptOpeningHand);
        Assert.True(startView.Players[3].HasKeptOpeningHand);

        var mullJson = MatchJsonSerializer.SerializeAction(new TakeMulliganAction(0));
        var mullResult = coordinator.ProcessPeerAction(1, mullJson);
        Assert.True(mullResult.IsSuccess);
        var mullView = MatchJsonSerializer.DeserializeViewState(mullResult.PeerPayloads[1].ViewJson)!;
        Assert.Equal(1, mullView.ViewerMulligansTaken);
        Assert.Equal(0, mullView.ViewerRequiredBottomCount);

        var keepJson = MatchJsonSerializer.SerializeAction(new KeepOpeningHandAction(0, []));
        var keepResult = coordinator.ProcessPeerAction(1, keepJson);
        Assert.True(keepResult.IsSuccess);
        var afterKeepView = MatchJsonSerializer.DeserializeViewState(keepResult.PeerPayloads[1].ViewJson)!;
        Assert.False(afterKeepView.IsInMulliganPhase);
        Assert.Equal(TurnStep.Upkeep, afterKeepView.CurrentStep);
        Assert.Equal(1, afterKeepView.TurnNumber);
    }

    private static GameEngine CreateMulliganEngine(int seed)
    {
        var (setups, catalog) = CreateFourSetupList();
        var playerSetups = setups.Select(s => new PlayerDeckSetup(s.Name, s.Deck)).ToArray();
        var state = GameStateFactory.CreateCommanderMatch(playerSetups, catalog, new Random(seed));
        return new GameEngine(state, new Random(seed));
    }

    private static (IReadOnlyList<(string Name, DeckList Deck)> Setups, CardCatalog Catalog) CreateFourSetupList()
    {
        var cmdr = new CardDefinition
        {
            OracleId = "cmdr",
            ScryfallId = "cmdr",
            Name = "Bello, Bard of the Brambles",
            TypeLine = "Legendary Creature — Raccoon Bard",
            Supertypes = ["Legendary"],
            Types = ["Creature"]
        };
        var forest = new CardDefinition
        {
            OracleId = "forest",
            ScryfallId = "forest",
            Name = "Forest",
            TypeLine = "Basic Land — Forest",
            Supertypes = ["Basic"],
            Types = ["Land"],
            Subtypes = ["Forest"]
        };

        var catalog = new CardCatalog([cmdr, forest]);
        var setups = Enumerable.Range(0, 4).Select(i => (
            $"Jugador {i + 1}",
            new DeckList(
                $"Deck{i + 1}",
                [new DeckEntry(1, cmdr.Name)],
                [new DeckEntry(99, forest.Name)],
                [],
                []))).ToArray();

        return (setups, catalog);
    }
}
