using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Testing;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Engine;

/// <summary>
/// Pruebas de SelfPlay determinista (fuzzer de invariantes y fugas de información oculta)
/// y verificación de todos los escenarios Debug Rig del motor.
/// </summary>
public sealed class SelfPlayInvariantTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(42)]
    public void HeadlessSelfPlay_FourPlayers_ShouldPreserveInvariantsAndNeverLeakHiddenInfo(int seed)
    {
        var rng = new Random(seed);
        var (setups, catalog) = BuildFourPlayerSelfPlaySetups();
        var coordinator = new MatchHostCoordinator();
        long[] peers = [1, 20, 30, 40];

        var lastResult = coordinator.StartMatch(setups, catalog, new Random(seed), enableMulligan: true);
        Assert.True(lastResult.IsSuccess, lastResult.ErrorReason);
        AssertViewsAndEventPrivacy(lastResult, peers);

        for (var step = 0; step < 120; step++)
        {
            var views = peers.ToDictionary(p => p, p => DeserializeView(lastResult, p));
            var hostView = views[1];
            if (hostView.Players.Count(p => !p.HasLost) <= 1) break;

            var (actingPeer, action) = ChooseNextSelfPlayAction(views, peers, rng);
            lastResult = coordinator.ProcessPeerAction(actingPeer, MatchJsonSerializer.SerializeAction(action));
            Assert.True(lastResult.IsSuccess, $"Seed {seed} step {step} ({action.GetType().Name}): {lastResult.ErrorReason}");
            AssertViewsAndEventPrivacy(lastResult, peers);
        }
    }

    [Fact]
    public void DebugRigs_ShouldAllInitializeCleanlyAndMatchExpectedScenarios()
    {
        foreach (var rig in DebugRigCatalog.All)
        {
            var coordinator = new MatchHostCoordinator();
            var start = coordinator.StartRigMatch(rig.Id, [(1L, "Tester")], catalog: null, new Random(1));
            Assert.True(start.IsSuccess, $"Rig {rig.Id} falló: {start.ErrorReason}");

            var view = DeserializeView(start, 1);
            Assert.Equal(rig.PlayerCount, view.Players.Count);
            Assert.Equal(TurnStep.Main1, view.CurrentStep);
            Assert.Equal(0, view.PriorityPlayerId);

            var restart = coordinator.RestartMatch(1, new Random(2));
            Assert.True(restart.IsSuccess, $"Restart del rig {rig.Id} falló: {restart.ErrorReason}");
        }
    }

    [Fact]
    public void DebugRig_Combat4P_ShouldDealLethalCommanderDamage21()
    {
        var coordinator = new MatchHostCoordinator();
        var start = coordinator.StartRigMatch(DebugRigCatalog.Combat4P, [(1L, "P1"), (20L, "P2"), (30L, "P3"), (40L, "P4")]);
        var view = DeserializeView(start, 1);
        var korvoldId = view.Battlefield.Single(c => c.Name == "Korvold, Fae-Cursed King").InstanceId;

        // Avanzar a DeclareAttackers (4 jugadores pasan Main1 y BeginCombat)
        var current = start;
        while (DeserializeView(current, 1).CurrentStep != TurnStep.DeclareAttackers)
        {
            var holder = DeserializeView(current, 1).PriorityPlayerId;
            var peer = holder == 0 ? 1L : (holder + 1) * 10L;
            current = coordinator.ProcessPeerAction(peer, MatchJsonSerializer.SerializeAction(new PassPriorityAction(holder)));
            Assert.True(current.IsSuccess, current.ErrorReason);
        }

        // Korvold (Flying 4/4) ataca a J2 (que ya tenía 18 de daño de comandante) -> 22 >= 21 -> J2 pierde
        current = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(
            new DeclareAttackersAction(0, new Dictionary<int, int> { [korvoldId] = 1 })));
        Assert.True(current.IsSuccess, current.ErrorReason);

        for (var i = 0; i < 24 && !DeserializeView(current, 1).Players[1].HasLost; i++)
        {
            var currentView = DeserializeView(current, 1);

            // El disparo de ataque de Korvold pide elegir qué otro permanente sacrificar: J1 elige la primera opción.
            if (currentView.PendingCardChoice is { } choice)
            {
                current = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(
                    new ResolveCardChoiceAction(0, choice.ChoiceId, [choice.Options[0].InstanceId])));
                Assert.True(current.IsSuccess, current.ErrorReason);
                continue;
            }

            var holder = currentView.PriorityPlayerId;
            var peer = holder == 0 ? 1L : (holder + 1) * 10L;
            current = coordinator.ProcessPeerAction(peer, MatchJsonSerializer.SerializeAction(new PassPriorityAction(holder)));
            Assert.True(current.IsSuccess, current.ErrorReason);
        }

        Assert.True(DeserializeView(current, 1).Players[1].HasLost);
    }

    [Fact]
    public void DebugRig_XAndCostReduction_ShouldProjectReducedAutoTapForBlasphemousAct()
    {
        var coordinator = new MatchHostCoordinator();
        var start = coordinator.StartRigMatch(DebugRigCatalog.XAndCostReduction, [(1L, "Tester")]);
        var view = DeserializeView(start, 1);

        // Hay 4 criaturas en mesa (Baral + 3 Grizzly Bears -> -4) y Baral reduce Sorceries (-1) -> {8}{R} cuesta {3}{R} = 4 fuentes
        var blasphemous = view.ViewerHand.Single(c => c.Name == "Blasphemous Act");
        Assert.True(blasphemous.CanAffordWithAutoTap);
        Assert.Equal(4, blasphemous.AutoTapPreviewIds.Count);
    }

    [Fact]
    public void DebugRig_TutorShockland_ShouldOpenLibrarySearchOnFetchlandActivation()
    {
        var coordinator = new MatchHostCoordinator();
        var start = coordinator.StartRigMatch(DebugRigCatalog.TutorShockland, [(1L, "Tester")]);
        var view = DeserializeView(start, 1);
        var mire = view.Battlefield.Single(c => c.Name == "Bloodstained Mire");

        var res = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new ActivateAbilityAction(0, mire.InstanceId, 0)));
        Assert.True(res.IsSuccess, res.ErrorReason);
        res = coordinator.AdvanceBotPriority(1);
        res = coordinator.ProcessPeerAction(1, MatchJsonSerializer.SerializeAction(new PassPriorityAction(0)));
        res = coordinator.AdvanceBotPriority(1);

        var searchView = DeserializeView(res, 1);
        Assert.NotNull(searchView.PendingLibrarySearch);
        Assert.Contains(searchView.PendingLibrarySearch.Options, o => o.Name == "Blood Crypt");
    }

    private static (long PeerId, PlayerAction Action) ChooseNextSelfPlayAction(
        Dictionary<long, PlayerViewState> views, long[] peers, Random rng)
    {
        var host = views[1];
        if (host.IsInMulliganPhase)
        {
            for (var i = 0; i < host.Players.Count; i++)
            {
                var p = host.Players[i];
                if (p.HasKeptOpeningHand || p.HasLost) continue;
                var peer = peers[i];
                var v = views[peer];
                var takeMull = v.ViewerMulligansTaken == 0 && rng.Next(4) == 0;
                return takeMull
                    ? (peer, new TakeMulliganAction(i))
                    : (peer, new KeepOpeningHandAction(i, v.ViewerHand.Take(v.ViewerRequiredBottomCount).Select(c => c.InstanceId).ToArray()));
            }
        }

        var seat = host.PriorityPlayerId;
        var actingPeer = peers[seat];
        var vSeat = views[actingPeer];
        var pub = vSeat.Players[seat];

        if (vSeat.ActivePlayerId == seat && vSeat.CurrentStep is TurnStep.Main1 or TurnStep.Main2 && vSeat.Stack.Count == 0)
        {
            var land = vSeat.ViewerHand.FirstOrDefault(c => c.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase));
            if (land is not null && pub.LandsPlayedThisTurn < pub.MaxLandsPerTurn)
                return (actingPeer, new PlayLandAction(seat, land.InstanceId));

            var castable = vSeat.ViewerHand.FirstOrDefault(c => c.CanAffordWithAutoTap && c.RequiredTargetKind == MtgEngine.Core.Effects.TargetKind.None && c.AvailableModes.Count == 0);
            if (castable is not null)
            {
                if (castable.AutoTapPreviewIds.Count > 0)
                {
                    var tapCard = vSeat.Battlefield.First(c => c.InstanceId == castable.AutoTapPreviewIds[0]);
                    return (actingPeer, new TapPermanentForManaAction(seat, tapCard.InstanceId, tapCard.AvailableTapManaColors[0]));
                }
                return (actingPeer, new CastSpellAction(seat, castable.InstanceId));
            }
        }

        if (vSeat.ActivePlayerId == seat && vSeat.CurrentStep == TurnStep.DeclareAttackers && !vSeat.AttackersDeclared)
        {
            var attackers = vSeat.Battlefield
                .Where(c => c.ControllerId == seat && c.TypeLine.Contains("Creature") && !c.IsTapped && !c.HasSummoningSickness)
                .ToArray();
            var defender = vSeat.Players.FirstOrDefault(p => p.PlayerId != seat && !p.HasLost);
            if (attackers.Length > 0 && defender is not null)
                return (actingPeer, new DeclareAttackersAction(seat, attackers.ToDictionary(a => a.InstanceId, _ => defender.PlayerId)));
        }

        return (actingPeer, new PassPriorityAction(seat));
    }

    private static void AssertViewsAndEventPrivacy(HostDispatchResult result, long[] peers)
    {
        foreach (var peer in peers)
        {
            var view = DeserializeView(result, peer);
            var events = MatchJsonSerializer.DeserializeEvents(result.PeerPayloads[peer].EventsJson);

            // 1. La mano visible solo contiene cartas del propio jugador y en Zone.Hand
            Assert.All(view.ViewerHand, c =>
            {
                Assert.Equal(view.ViewerPlayerId, c.OwnerId);
                Assert.Equal(Zone.Hand, c.CurrentZone);
            });

            // 2. Nunca filtrar IDs de robos de oponentes en eventos
            foreach (var drawn in events.OfType<CardDrawnEvent>().Where(d => d.PlayerId != view.ViewerPlayerId))
            {
                Assert.Equal(-1, drawn.CardInstanceId);
            }

            // 3. No deben existir InstanceIds duplicados en el battlefield
            var bfIds = view.Battlefield.Select(c => c.InstanceId).ToArray();
            Assert.Equal(bfIds.Length, bfIds.Distinct().Count());

            // 4. Jugador con prioridad y jugador activo siguen vivos si la partida continúa
            if (view.Players.Count(p => !p.HasLost) > 1 && !view.IsInMulliganPhase)
            {
                Assert.False(view.Players[view.PriorityPlayerId].HasLost);
                Assert.False(view.Players[view.ActivePlayerId].HasLost);
            }
        }
    }

    private static PlayerViewState DeserializeView(HostDispatchResult result, long peerId)
    {
        var view = MatchJsonSerializer.DeserializeViewState(result.PeerPayloads[peerId].ViewJson);
        Assert.NotNull(view);
        return view;
    }

    private static (IReadOnlyList<(long PeerId, string Name, DeckList Deck)> Setups, CardCatalog Catalog) BuildFourPlayerSelfPlaySetups()
    {
        var cmdr = new CardDefinition { OracleId = "c1", ScryfallId = "c1", Name = "Korvold", ManaCost = "{2}{B}{R}{G}", TypeLine = "Legendary Creature — Dragon", Supertypes = ["Legendary"], Types = ["Creature"], Subtypes = ["Dragon"], BasePower = "4", BaseToughness = "4" };
        var forest = new CardDefinition { OracleId = "f1", ScryfallId = "f1", Name = "Forest", TypeLine = "Basic Land — Forest", Supertypes = ["Basic"], Types = ["Land"], Subtypes = ["Forest"] };
        var bear = new CardDefinition { OracleId = "b1", ScryfallId = "b1", Name = "Grizzly Bears", ManaCost = "{1}{G}", TypeLine = "Creature — Bear", Types = ["Creature"], Subtypes = ["Bear"], BasePower = "2", BaseToughness = "2" };
        var catalog = new CardCatalog([cmdr, forest, bear]);

        long[] peers = [1, 20, 30, 40];
        var setups = peers.Select((peer, idx) => (
            peer,
            $"Jugador {idx + 1}",
            new DeckList(
                $"SelfPlay{idx + 1}",
                [new DeckEntry(1, cmdr.Name)],
                [new DeckEntry(60, forest.Name), new DeckEntry(39, bear.Name)],
                [],
                []))).ToArray();

        return (setups, catalog);
    }
}
