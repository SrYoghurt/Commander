using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

public sealed class TurnStructureTests
{
    [Fact]
    public void StartMatchAndPassPriority_ShouldDrawOnTurnOneAndAdvanceToPlayerTwoOnTurnTwo()
    {
        var engine = StandardMatch.Create().Engine;
        var startEvents = engine.StartMatch();

        Assert.Single(startEvents, e => e is TurnStartedEvent { TurnNumber: 1, ActivePlayerId: 0 });
        Assert.Equal(TurnStep.Upkeep, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);

        AdvanceToStep(engine, TurnStep.Draw);
        Assert.Equal(8, engine.State.Players[0].Hand.Count); // 7 iniciales + robo de turno 1 (Commander 4P)

        var turnOneEvents = PassUntil(engine, s => s.PendingCardChoices.Count > 0, "descarte en Cleanup");
        var cleanupChoice = Assert.Single(engine.State.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, cleanupChoice.ChoiceId, [cleanupChoice.EligibleCardInstanceIds[0]]));
        Assert.Equal(7, engine.State.Players[0].Hand.Count);
        Assert.Equal(2, engine.State.TurnNumber);
        var visitedSteps = turnOneEvents.OfType<PhaseChangedEvent>().Select(e => e.Step).ToList();
        Assert.Contains(TurnStep.EndOfCombat, visitedSteps);
        Assert.Contains(TurnStep.Main2, visitedSteps);
        Assert.DoesNotContain(TurnStep.DeclareBlockers, visitedSteps); // CR 508.8: sin atacantes
        Assert.DoesNotContain(TurnStep.CombatDamage, visitedSteps);

        Assert.Equal(1, engine.State.ActivePlayerIndex);
        Assert.Equal(1, engine.State.PriorityPlayerIndex);
        Assert.Equal(TurnStep.Upkeep, engine.State.CurrentStep);
    }

    [Fact]
    public void TurnOneDraw_ShouldSkipForTwoPlayersAndDrawForThreePlayers()
    {
        // CR 103.8a: en partida de 2 jugadores, el jugador inicial salta su primer robo
        var engine2P = StandardMatch.Create(playerCount: 2).Engine;
        engine2P.StartMatch();
        var p0InitialHand = engine2P.State.Players[0].Hand.Count;
        var p1InitialHand = engine2P.State.Players[1].Hand.Count;

        var toMain = AdvanceToStep(engine2P, TurnStep.Main1);
        Assert.DoesNotContain(toMain, e => e is PhaseChangedEvent { Step: TurnStep.Draw });
        Assert.Equal(p0InitialHand, engine2P.State.Players[0].Hand.Count);

        // El jugador 2 sí roba en su primer turno (Turno 2)
        Run(engine2P, new ToggleAutoPassTurnAction(1, true));
        Run(engine2P, new EndTurnAction(0));
        Assert.Equal(2, engine2P.State.TurnNumber);
        Assert.Equal(1, engine2P.State.ActivePlayerIndex);

        AdvanceToStep(engine2P, TurnStep.Draw);
        Assert.Equal(p1InitialHand + 1, engine2P.State.Players[1].Hand.Count);

        // CR 103.8c: en partida multijugador (3P), el jugador inicial sí roba en Turno 1
        var engine3P = StandardMatch.Create(playerCount: 3).Engine;
        engine3P.StartMatch();
        var p0InitialHand3P = engine3P.State.Players[0].Hand.Count;

        AdvanceToStep(engine3P, TurnStep.Draw);
        Assert.Equal(p0InitialHand3P + 1, engine3P.State.Players[0].Hand.Count);
    }

    [Fact]
    public void AutoPassTurnAndUndo_ShouldSkipAutoPassingPlayersAndRestoreSnapshots()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        Run(engine, new ToggleAutoPassTurnAction(1, true));
        Run(engine, new ToggleAutoPassTurnAction(2, true));
        Run(engine, new ToggleAutoPassTurnAction(3, true));

        // Solo el jugador 0 pasa prioridad -> los 3 rivales con F6 pasan automáticamente
        Run(engine, new PassPriorityAction(0));
        Assert.Equal(TurnStep.BeginningOfCombat, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);

        // Undo revierte el paso de prioridad y vuelve a Main1
        Assert.True(engine.UndoLastAction());
        Assert.Equal(TurnStep.Main1, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);
        Assert.Equal(Zone.Hand, engine.State.GetCard(match.Player0Forests[0]).CurrentZone);
    }

    [Fact]
    public void EndTurnAction_ShouldRequireActivePlayerAndEmptyStackAndAdvanceTurnWhenRivalsAutoPass()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        AssertRejected(engine, new EndTurnAction(1), ActionErrorCode.NotPriorityHolder);

        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2); // preparación de recursos
        Run(engine, new CastSpellAction(0, match.Player0CreatureId));
        AssertRejected(engine, new EndTurnAction(0), ActionErrorCode.StackNotEmpty);

        // J2 recibe prioridad, pero no puede terminar un turno que no es suyo
        Run(engine, new PassPriorityAction(0));
        AssertRejected(engine, new EndTurnAction(1), ActionErrorCode.NotActivePlayer);
        ResolveTopOfStack(engine);

        Run(engine, new ToggleAutoPassTurnAction(1, true));
        Run(engine, new ToggleAutoPassTurnAction(2, true));
        Run(engine, new ToggleAutoPassTurnAction(3, true));

        Run(engine, new EndTurnAction(0));
        Assert.Equal(2, engine.State.TurnNumber);
        Assert.Equal(1, engine.State.ActivePlayerIndex);
        Assert.False(engine.State.Players[0].AutoPassTurn);
    }
}
