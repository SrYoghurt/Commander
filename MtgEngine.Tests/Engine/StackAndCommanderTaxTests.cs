using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

public sealed class StackAndCommanderTaxTests
{
    [Fact]
    public void Stack_ShouldResolveLifoWithInstantResponseFromOpponent()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2); // preparación de recursos
        engine.State.Players[1].ManaPool.Add(ManaColor.Blue, 1);
        var creatureId = match.Player0CreatureId;
        var instantId = match.Player1InstantId;

        Run(engine, new CastSpellAction(0, creatureId));
        Assert.Equal(Zone.Stack, engine.State.GetCard(creatureId).CurrentZone);
        Assert.Equal(0, engine.State.PriorityPlayerIndex); // El lanzador retiene prioridad

        Run(engine, new PassPriorityAction(0));
        Assert.Equal(1, engine.State.PriorityPlayerIndex);
        Run(engine, new CastSpellAction(1, instantId));
        Assert.Equal(2, engine.State.Stack.Count);

        // Resuelve primero el Instant (tope LIFO) y la prioridad vuelve al jugador activo
        var firstResolution = ResolveTopOfStack(engine);
        Assert.Equal(instantId, Assert.Single(firstResolution.OfType<StackItemResolvedEvent>()).SourceInstanceId);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(instantId).CurrentZone);
        Assert.Equal(Zone.Stack, engine.State.GetCard(creatureId).CurrentZone);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);
        var optScry = Assert.Single(engine.State.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(optScry.PlayerId, optScry.ChoiceId, []));

        // Luego la criatura entra al campo con mareo de invocación
        var secondResolution = ResolveTopOfStack(engine);
        Assert.Equal(creatureId, Assert.Single(secondResolution.OfType<StackItemResolvedEvent>()).SourceInstanceId);
        Assert.Empty(engine.State.Stack);
        var creature = engine.State.GetCard(creatureId);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        Assert.True(creature.HasSummoningSickness);
    }

    [Fact]
    public void CommanderCastFromCommandZone_ShouldApplyExactlyPlusTwoTaxOnSecondCast()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        var commanderId = match.CommanderId;
        var pool = engine.State.Players[0].ManaPool; // los recursos se preparan directamente; el resto pasa por el motor
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        pool.Add(ManaColor.Green, 1);
        AssertRejected(engine, new CastSpellAction(0, commanderId), ActionErrorCode.InsufficientMana);
        pool.Add(ManaColor.Green, 1);
        Run(engine, new CastSpellAction(0, commanderId));
        ResolveTopOfStack(engine);
        Assert.Equal(1, engine.State.Players[0].CommanderCastCount[commanderId]);

        ReturnCommanderToCommandZoneWithTerminate(match, pool);

        // {1}{G} + impuesto {2}: con 2 y 3 manás falla, con exactamente 4 se lanza
        pool.Add(ManaColor.Green, 2);
        AssertRejected(engine, new CastSpellAction(0, commanderId), ActionErrorCode.InsufficientMana);
        pool.Add(ManaColor.Colorless, 1);
        AssertRejected(engine, new CastSpellAction(0, commanderId), ActionErrorCode.InsufficientMana);
        pool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, commanderId));

        Assert.Equal(0, pool.Total);
        Assert.Equal(2, engine.State.Players[0].CommanderCastCount[commanderId]);
    }

    /// <summary>
    /// Terminate destruye al comandante y su dueño elige devolverlo a la Command Zone (CR 903.9a).
    /// </summary>
    private static void ReturnCommanderToCommandZoneWithTerminate(StandardMatch match, ManaPool pool)
    {
        var engine = match.Engine;
        pool.Add(ManaColor.Black, 1);
        pool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, match.Player0TerminateId, [match.CommanderId]));
        ResolveTopOfStack(engine);

        Assert.Single(engine.State.PendingCommanderReplacements);
        AssertRejected(engine, new PassPriorityAction(0), ActionErrorCode.PendingCommanderDecision);
        Run(engine, new ChooseCommanderZoneReplacementAction(0, match.CommanderId, MoveToCommandZone: true));
        Assert.Equal(Zone.Command, engine.State.GetCard(match.CommanderId).CurrentZone);
    }
}
