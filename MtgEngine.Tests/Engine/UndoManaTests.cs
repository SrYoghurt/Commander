using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Engine;

public sealed class UndoManaTests
{
    [Fact]
    public void UndoManaAction_ShouldUndoSequentialManaTapsAndManaAbilityInLifoOrder()
    {
        var (engine, ids) = CreateEngineWithManaSources();

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, ids.HandForestId)).IsSuccess);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.HandForestId, ManaColor.Green)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, ids.LotusPetalId, 0, ManaChoice: ManaColor.Red)).IsSuccess);

        Assert.Equal(1, engine.State.Players[0].ManaPool.Green);
        Assert.Equal(1, engine.State.Players[0].ManaPool.Red);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(ids.LotusPetalId).CurrentZone);
        Assert.True(engine.CanExecuteAction(new UndoManaAction(0)));

        var undoPetal = engine.ExecuteAction(new UndoManaAction(0));
        Assert.True(undoPetal.IsSuccess, undoPetal.ErrorReason);
        Assert.Contains(undoPetal.Events, e => e is ManaUndoneEvent { PlayerId: 0 });
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(ids.LotusPetalId).CurrentZone);
        Assert.False(engine.State.GetCard(ids.LotusPetalId).IsTapped);
        Assert.Equal(0, engine.State.Players[0].ManaPool.Red);
        Assert.Equal(1, engine.State.Players[0].ManaPool.Green);

        var undoForest = engine.ExecuteAction(new UndoManaAction(0));
        Assert.True(undoForest.IsSuccess, undoForest.ErrorReason);
        Assert.Contains(undoForest.Events, e => e is ManaUndoneEvent { PlayerId: 0 });
        Assert.False(engine.State.GetCard(ids.HandForestId).IsTapped);
        Assert.Equal(0, engine.State.Players[0].ManaPool.Total);

        // No debe deshacer la jugada de tierra previa
        Assert.False(engine.CanExecuteAction(new UndoManaAction(0)));
        Assert.False(engine.ExecuteAction(new UndoManaAction(0)).IsSuccess);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(ids.HandForestId).CurrentZone);
    }

    [Fact]
    public void UndoManaAction_ShouldRestorePainLandLifeLoss()
    {
        var (engine, ids) = CreateEngineWithManaSources();
        var initialLife = engine.State.Players[0].Life;

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.PainLandId, ManaColor.Red)).IsSuccess);
        Assert.Equal(initialLife - 1, engine.State.Players[0].Life);
        Assert.Equal(1, engine.State.Players[0].ManaPool.Red);

        var undo = engine.ExecuteAction(new UndoManaAction(0));
        Assert.True(undo.IsSuccess, undo.ErrorReason);
        Assert.Equal(initialLife, engine.State.Players[0].Life);
        Assert.Equal(0, engine.State.Players[0].ManaPool.Total);
        Assert.False(engine.State.GetCard(ids.PainLandId).IsTapped);
    }

    [Fact]
    public void UndoManaAction_ShouldRejectAfterNonManaActionAndWithoutPriority()
    {
        var (engine, ids) = CreateEngineWithManaSources();

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.BattlefieldForestId, ManaColor.Green)).IsSuccess);

        // Jugador sin prioridad no puede deshacer maná
        Assert.False(engine.CanExecuteAction(new UndoManaAction(1)));
        Assert.False(engine.ExecuteAction(new UndoManaAction(1)).IsSuccess);

        // Tras pasar prioridad (acción que no es de maná), ya no se puede usar UndoMana
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.False(engine.CanExecuteAction(new UndoManaAction(0)));
        Assert.False(engine.ExecuteAction(new UndoManaAction(0)).IsSuccess);
        Assert.True(engine.State.GetCard(ids.BattlefieldForestId).IsTapped);
    }

    [Fact]
    public void UndoManaAction_OverMatchHostCoordinator_ShouldWorkForNonHostPeer()
    {
        var cmdr = Def("cmdr", "Korvold", "{2}{B}{R}{G}", ["Creature"], [], ["Legendary"]);
        var forest = Def("forest", "Forest", "", ["Land"], ["Forest"], ["Basic"]);
        var catalog = new CardCatalog([cmdr, forest]);
        long[] peerIds = [1, 20];
        var setups = peerIds.Select((peerId, i) => (
            peerId,
            $"Jugador {i + 1}",
            new DeckList($"Deck{i + 1}", [new DeckEntry(1, cmdr.Name)], [new DeckEntry(99, forest.Name)], [], [])))
            .ToArray();

        var coordinator = new MatchHostCoordinator();
        coordinator.StartMatch(setups, catalog, new Random(11), enableMulligan: false);

        // Turno 1 tiene a J0 con prioridad; tapamos su tierra o avanzamos a J1? Conceder J0 o pasar turno a J1.
        // En 2 jugadores pasamos Turno 1 completo (8 pasos de 2 pases c/u) + Upkeep/Draw de Turno 2 (2 pasos de 2 pases c/u)
        var guard = 0;
        long currentPeer = 1;
        while (guard++ < 40)
        {
            var viewJson = coordinator.ProcessPeerAction(currentPeer, MatchJsonSerializer.SerializeAction(new PassPriorityAction(currentPeer == 1 ? 0 : 1)));
            Assert.True(viewJson.IsSuccess, viewJson.ErrorReason);
            var p1View = MatchJsonSerializer.DeserializeViewState(viewJson.PeerPayloads[20].ViewJson)!;
            currentPeer = p1View.PriorityPlayerId == 0 ? 1 : 20;
            if (p1View.ActivePlayerId == 1 && p1View.CurrentStep == TurnStep.Main1 && p1View.PriorityPlayerId == 1)
            {
                break;
            }
        }

        // Sincronizar mano del Jugador 1 desde su vista en Main1
        var syncResult = coordinator.ProcessPeerAction(20, MatchJsonSerializer.SerializeAction(new ToggleAutoPassTurnAction(1, false)));
        Assert.True(syncResult.IsSuccess, syncResult.ErrorReason);
        var p1State = MatchJsonSerializer.DeserializeViewState(syncResult.PeerPayloads[20].ViewJson)!;
        var forestCardId = p1State.ViewerHand.First(c => c.Name == "Forest").InstanceId;

        Assert.True(coordinator.ProcessPeerAction(20, MatchJsonSerializer.SerializeAction(new PlayLandAction(1, forestCardId))).IsSuccess);
        Assert.True(coordinator.ProcessPeerAction(20, MatchJsonSerializer.SerializeAction(new TapPermanentForManaAction(1, forestCardId, ManaColor.Green))).IsSuccess);

        var undoResult = coordinator.ProcessPeerAction(20, MatchJsonSerializer.SerializeAction(new UndoManaAction(1)));
        Assert.True(undoResult.IsSuccess, undoResult.ErrorReason);

        var afterUndoView = MatchJsonSerializer.DeserializeViewState(undoResult.PeerPayloads[20].ViewJson)!;
        var afterUndoEvents = MatchJsonSerializer.DeserializeEvents(undoResult.PeerPayloads[20].EventsJson);
        Assert.Contains(afterUndoEvents, e => e is ManaUndoneEvent { PlayerId: 1 });
        Assert.Equal(0, afterUndoView.ViewerManaPool.Total);
        Assert.False(afterUndoView.Battlefield.Single(c => c.InstanceId == forestCardId).IsTapped);
    }

    [Fact]
    public void LandsTappedForMana_ShouldRemainTappedAfterCastingAndResolvingSpell()
    {
        var (engine, ids) = CreateEngineWithManaSources();
        var bear = Def("bear", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], [], power: "2", toughness: "2");
        var bearId = engine.State.CreateCardInstance(bear, 0, Zone.Hand).InstanceId;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, ids.HandForestId)).IsSuccess);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.HandForestId, ManaColor.Green)).IsSuccess);
        Assert.True(engine.ExecuteAction(new UndoManaAction(0)).IsSuccess);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.HandForestId, ManaColor.Green)).IsSuccess);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ids.BattlefieldForestId, ManaColor.Green)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bearId)).IsSuccess);

        Assert.True(engine.State.GetCard(ids.HandForestId).IsTapped);
        Assert.True(engine.State.GetCard(ids.BattlefieldForestId).IsTapped);

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);

        Assert.Equal(Zone.Battlefield, engine.State.GetCard(bearId).CurrentZone);
        Assert.True(engine.State.GetCard(ids.HandForestId).IsTapped);
        Assert.True(engine.State.GetCard(ids.BattlefieldForestId).IsTapped);

        var view = MtgEngine.Core.Views.PlayerViewStateBuilder.Build(engine.State, 0, engine.UndoCount);
        Assert.True(view.Battlefield.Single(c => c.InstanceId == ids.HandForestId).IsTapped);
        Assert.True(view.Battlefield.Single(c => c.InstanceId == ids.BattlefieldForestId).IsTapped);
    }

    private static (GameEngine Engine, ManaTestIds Ids) CreateEngineWithManaSources()
    {
        var cmdr = Def("cmdr", "Yeva, Nature's Herald", "{2}{G}{G}", ["Creature"], [], ["Legendary"]);
        var forest = Def("forest", "Forest", "", ["Land"], ["Forest"], ["Basic"]);
        var painLand = Def(
            "springs",
            "Sulfurous Springs",
            "",
            ["Land"],
            [],
            [],
            "{T}: Add {C}.\n{T}: Add {B} or {R}. This land deals 1 damage to you.");
        var lotusPetal = Def("petal", "Lotus Petal", "{0}", ["Artifact"], [], []);
        var players = new List<PlayerState> { new(0, "Jugador 1"), new(1, "Jugador 2") };
        var state = new GameState(players);

        state.CreateCardInstance(cmdr, 0, Zone.Command, isCommander: true);
        var handForest = state.CreateCardInstance(forest, 0, Zone.Hand).InstanceId;
        var bfForest = state.CreateCardInstance(forest, 0, Zone.Battlefield).InstanceId;
        var pain = state.CreateCardInstance(painLand, 0, Zone.Battlefield).InstanceId;
        var petal = state.CreateCardInstance(lotusPetal, 0, Zone.Battlefield).InstanceId;

        foreach (var p in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(forest, p.PlayerId, Zone.Library);
            }
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        while (engine.State.CurrentStep != TurnStep.Main1)
        {
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
        }

        return (engine, new ManaTestIds(handForest, bfForest, pain, petal));
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string[] supertypes,
        string oracleText = "",
        string power = "",
        string toughness = "") => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes,
        OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness
    };

    private sealed record ManaTestIds(int HandForestId, int BattlefieldForestId, int PainLandId, int LotusPetalId);
}
