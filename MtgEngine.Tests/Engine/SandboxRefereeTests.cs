using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using MtgEngine.Core.Testing;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

/// <summary>
/// Pruebas del modo Sandbox (Rig determinista y acciones de Árbitro para pruebas rápidas de cartas).
/// </summary>
public sealed class SandboxRefereeTests
{
    private static CardCatalog BuildCatalog() => new(
    [
        TestCards.Spell("bolt", "Lightning Bolt", "{R}", "Instant"),
        TestCards.Creature("bear", "Grizzly Bears", "2", "2", manaCost: "{1}{G}"),
        new CardDefinition { OracleId = "jace", ScryfallId = "jace", Name = "Jace, the Mind Sculptor", Types = ["Planeswalker"], Supertypes = ["Legendary"], ManaCost = "{2}{U}{U}", ManaValue = 4, BaseLoyalty = "3" },
        TestCards.Spell("ex", "Exsanguinate", "{X}{B}{B}", "Sorcery")
    ]);

    [Fact]
    public void SandboxRig_ShouldStartWithDummyAutoPassAndLegalTargets()
    {
        var state = DebugRigCatalog.CreateState(DebugRigCatalog.Sandbox, ["Tester"], BuildCatalog());

        Assert.Equal(2, state.Players.Count);
        Assert.Equal(TurnStep.Main1, state.CurrentStep);
        Assert.True(state.Players[1].AutoPassTurn);
        Assert.NotEmpty(state.Players[1].Graveyard);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).ControllerId == 1);
        Assert.True(state.Players[0].Hand.Count >= 3);
    }

    [Fact]
    public void RefereeAddManaAndUntapAndAutoPass_ShouldWorkForHostAndRejectNonHost()
    {
        var catalog = BuildCatalog();
        var state = DebugRigCatalog.CreateState(DebugRigCatalog.Sandbox, ["Tester"], catalog);
        var engine = new GameEngine(state, catalog: catalog);

        AssertRejected(engine, new RefereeAddManaAction(1, 0, 10), ActionErrorCode.InvalidRefereeAction);
        AssertRejected(engine, new RefereeAddManaAction(0, 0, 0), ActionErrorCode.InvalidRefereeAction);

        var manaEvents = Run(engine, new RefereeAddManaAction(0, 0, 10));
        foreach (var color in Enum.GetValues<ManaColor>())
            Assert.Equal(10, engine.State.Players[0].ManaPool.GetAmount(color));
        Assert.Equal(6, manaEvents.OfType<ManaAddedEvent>().Count());

        // Girar una tierra propia y agregar criatura con mareo
        var ownLand = engine.State.Battlefield.Select(engine.State.GetCard).First(c => c.ControllerId == 0);
        ownLand.IsTapped = true;
        var sick = engine.State.CreateCardInstance(TestCards.Creature("s", "Grizzly Bears", "2", "2"), 0, Zone.Battlefield);
        sick.HasSummoningSickness = true;
        var rivalLand = engine.State.Battlefield.Select(engine.State.GetCard).First(c => c.ControllerId == 1);
        rivalLand.IsTapped = true;

        Run(engine, new RefereeUntapAllAction(0, 0, ClearSummoningSickness: true));
        Assert.False(engine.State.GetCard(ownLand.InstanceId).IsTapped);
        Assert.False(engine.State.GetCard(sick.InstanceId).HasSummoningSickness);
        Assert.True(engine.State.GetCard(rivalLand.InstanceId).IsTapped);

        AssertRejected(engine, new RefereeSetAutoPassAction(1, 1, false), ActionErrorCode.InvalidRefereeAction);
        Run(engine, new RefereeSetAutoPassAction(0, 1, false));
        Assert.False(engine.State.Players[1].AutoPassTurn);
    }

    [Fact]
    public void RefereeSpawnCard_ShouldResolveNormalizedNamesAndRespectZones()
    {
        var catalog = BuildCatalog();
        var state = DebugRigCatalog.CreateState(DebugRigCatalog.Sandbox, ["Tester"], catalog);
        var engine = new GameEngine(state, catalog: catalog);

        AssertRejected(engine, new RefereeSpawnCardAction(1, 0, "Lightning Bolt", Zone.Hand), ActionErrorCode.InvalidRefereeAction);
        AssertRejected(engine, new RefereeSpawnCardAction(0, 0, "Carta Inexistente", Zone.Hand), ActionErrorCode.InvalidRefereeAction);
        AssertRejected(engine, new RefereeSpawnCardAction(0, 0, "Lightning Bolt", Zone.Stack), ActionErrorCode.InvalidRefereeAction);

        var handBefore = engine.State.Players[0].Hand.Count;
        Run(engine, new RefereeSpawnCardAction(0, 0, "a-lightning bolt!", Zone.Hand));
        Assert.Equal(handBefore + 1, engine.State.Players[0].Hand.Count);

        var bfEvents = Run(engine, new RefereeSpawnCardAction(0, 0, "Jace, the Mind Sculptor", Zone.Battlefield));
        var jace = engine.State.Battlefield.Select(engine.State.GetCard).Single(c => c.Definition.Name == "Jace, the Mind Sculptor");
        Assert.Equal(3, jace.Counters[CounterType.Loyalty]);
        Assert.Contains(bfEvents, e => e is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == jace.InstanceId);

        Run(engine, new RefereeSpawnCardAction(0, 0, "Exsanguinate", Zone.Library));
        var topCardId = engine.State.Players[0].Library[^1];
        Assert.Equal("Exsanguinate", engine.State.GetCard(topCardId).Definition.Name);
    }

    [Fact]
    public void MatchHostCoordinator_ShouldSupportSandboxRigAndSerializeNewRefereeActions()
    {
        var catalog = BuildCatalog();
        var coordinator = new MatchHostCoordinator();
        var start = coordinator.StartRigMatch(DebugRigCatalog.Sandbox, [(1, "Tester")], catalog);
        Assert.True(start.IsSuccess, start.ErrorReason);

        PlayerAction[] actions =
        [
            new RefereeAddManaAction(0, 0, 10),
            new RefereeSpawnCardAction(0, 0, "Exsanguinate", Zone.Hand),
            new RefereeUntapAllAction(0, 0, true),
            new RefereeSetAutoPassAction(0, 1, false)
        ];

        foreach (var action in actions)
        {
            var json = MatchJsonSerializer.SerializeAction(action);
            var roundTripped = MatchJsonSerializer.DeserializeAction(json);
            Assert.Equal(action, roundTripped);

            var dispatch = coordinator.ProcessPeerAction(1, json);
            Assert.True(dispatch.IsSuccess, dispatch.ErrorReason);
        }
    }
}
