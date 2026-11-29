using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Engine;

public sealed class TurnAndStackEngineTests
{
    [Fact]
    public void StartMatchAndPassPriority_ShouldDrawOnTurnOneAndAdvanceToPlayerTwoOnTurnTwo()
    {
        var (engine, _) = CreateStandardEngine();
        var startEvents = engine.StartMatch();

        Assert.Contains(startEvents, e => e is TurnStartedEvent { TurnNumber: 1, ActivePlayerId: 0 });
        Assert.Equal(TurnStep.Upkeep, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);

        PassRound(engine);
        Assert.Equal(TurnStep.Draw, engine.State.CurrentStep);
        Assert.Equal(8, engine.State.Players[0].Hand.Count); // 7 iniciales + robo de turno 1

        // Pasar los 7 pasos restantes del turno 1 (Draw -> Main1 -> BegCbt -> DeclareAtk [salta Blk/Dmg por CR 508.8] -> EndCbt -> Main2 -> EndStep)
        for (var i = 0; i < 7; i++)
        {
            PassRound(engine);
        }

        Assert.Equal(2, engine.State.TurnNumber);
        Assert.Equal(1, engine.State.ActivePlayerIndex);
        Assert.Equal(1, engine.State.PriorityPlayerIndex);
        Assert.Equal(TurnStep.Upkeep, engine.State.CurrentStep);
    }

    [Fact]
    public void PlayLandTapAndPhaseChange_ShouldEnforceOneLandPerTurnAndEmptyManaPool()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        var forest1 = ids.Player0Forests[0];
        var forest2 = ids.Player0Forests[1];

        var play1 = engine.ExecuteAction(new PlayLandAction(0, forest1));
        Assert.True(play1.IsSuccess);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(forest1).CurrentZone);

        var play2 = engine.ExecuteAction(new PlayLandAction(0, forest2));
        Assert.False(play2.IsSuccess);

        var tap = engine.ExecuteAction(new TapPermanentForManaAction(0, forest1, ManaColor.Green));
        Assert.True(tap.IsSuccess);
        Assert.Equal(1, engine.State.Players[0].ManaPool.Green);

        // Cambiar de Main1 a BeginningOfCombat vacía el ManaPool
        PassRound(engine);
        Assert.Equal(TurnStep.BeginningOfCombat, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.Players[0].ManaPool.Total);

        // No se puede jugar tierra en Combat ni una segunda tierra en Main2 tras haber jugado en Main1
        Assert.False(engine.ExecuteAction(new PlayLandAction(0, forest2)).IsSuccess);
        while (engine.State.CurrentPhase != TurnPhase.PostcombatMain)
        {
            PassRound(engine);
        }

        Assert.Equal(TurnStep.Main2, engine.State.CurrentStep);
        Assert.False(engine.ExecuteAction(new PlayLandAction(0, forest2)).IsSuccess);
    }

    [Fact]
    public void PlayLand_ShouldAllowOneLandInMain2IfNonePlayedInMain1()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        var forest1 = ids.Player0Forests[0];
        var forest2 = ids.Player0Forests[1];

        // No se juega tierra en Main1 y se avanza hasta Main2
        while (engine.State.CurrentPhase != TurnPhase.PostcombatMain)
        {
            PassRound(engine);
        }

        Assert.Equal(TurnStep.Main2, engine.State.CurrentStep);
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, forest1)).IsSuccess);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(forest1).CurrentZone);
        Assert.False(engine.ExecuteAction(new PlayLandAction(0, forest2)).IsSuccess);
    }

    [Fact]
    public void Stack_ShouldResolveLifoWithInstantResponseFromOpponent()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2);
        engine.State.Players[1].ManaPool.Add(ManaColor.Blue, 1);

        var creatureId = ids.Player0CreatureId;
        var instantId = ids.Player1InstantId;

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, creatureId)).IsSuccess);
        Assert.Equal(Zone.Stack, engine.State.GetCard(creatureId).CurrentZone);
        Assert.Equal(0, engine.State.PriorityPlayerIndex); // El lanzador retiene prioridad

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.Equal(1, engine.State.PriorityPlayerIndex);

        Assert.True(engine.ExecuteAction(new CastSpellAction(1, instantId)).IsSuccess);
        Assert.Equal(2, engine.State.Stack.Count);

        // Todos pasan -> resuelve primero el Instant (tope LIFO)
        PassRound(engine);
        Assert.Single(engine.State.Stack);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(instantId).CurrentZone);
        Assert.Equal(Zone.Stack, engine.State.GetCard(creatureId).CurrentZone);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);

        // Todos pasan otra vez -> resuelve la criatura al campo con mareo de invocación
        PassRound(engine);
        Assert.Empty(engine.State.Stack);
        var creature = engine.State.GetCard(creatureId);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        Assert.True(creature.HasSummoningSickness);
    }

    [Fact]
    public void CommanderCastFromCommandZone_ShouldApplyPlusTwoTaxOnSubsequentCasts()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        var commanderId = ids.Player0CommanderId;
        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, commanderId)).IsSuccess);
        PassRound(engine); // Resuelve al campo
        Assert.Equal(1, engine.State.Players[0].CommanderCastCount[commanderId]);

        // Simulamos regreso a Command Zone para volver a lanzarlo
        engine.State.MoveCardZone(commanderId, Zone.Command);
        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2);

        // Con solo 2 manás falla por Commander Tax (+2)
        var secondAttempt = engine.ExecuteAction(new CastSpellAction(0, commanderId));
        Assert.False(secondAttempt.IsSuccess);

        engine.State.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, commanderId)).IsSuccess);
        Assert.Equal(2, engine.State.Players[0].CommanderCastCount[commanderId]);
    }

    [Fact]
    public void AutoPassTurnAndUndo_ShouldSkipAutoPassingPlayersAndRestoreSnapshots()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(1, true)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(2, true)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(3, true)).IsSuccess);

        // Solo el jugador 0 pasa prioridad -> los 3 rivales con F6 pasan automáticamente
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.Equal(TurnStep.BeginningOfCombat, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);

        // Undo revierte el paso de prioridad y vuelve a Main1
        Assert.True(engine.UndoLastAction());
        Assert.Equal(TurnStep.Main1, engine.State.CurrentStep);
        Assert.Equal(0, engine.State.PriorityPlayerIndex);
        Assert.Equal(Zone.Hand, engine.State.GetCard(ids.Player0Forests[0]).CurrentZone);
    }

    [Fact]
    public void EndTurnAction_ShouldRequireActivePlayerAndEmptyStackAndAdvanceTurnWhenRivalsAutoPass()
    {
        var (engine, ids) = CreateStandardEngine();
        engine.StartMatch();
        AdvanceToMain1(engine);

        // No puede terminar turno otro jugador
        Assert.False(engine.ExecuteAction(new EndTurnAction(1)).IsSuccess);

        // No puede terminar turno con pila no vacía
        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids.Player0CreatureId)).IsSuccess);
        Assert.False(engine.ExecuteAction(new EndTurnAction(0)).IsSuccess);
        PassRound(engine); // resuelve criatura

        // Con los rivales en AutoPass, EndTurn termina el turno 1 y comienza el turno 2
        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(1, true)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(2, true)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ToggleAutoPassTurnAction(3, true)).IsSuccess);

        var endTurn = engine.ExecuteAction(new EndTurnAction(0));
        Assert.True(endTurn.IsSuccess, endTurn.ErrorReason);
        Assert.Equal(2, engine.State.TurnNumber);
        Assert.Equal(1, engine.State.ActivePlayerIndex);
        Assert.False(engine.State.Players[0].AutoPassTurn);
    }

    [Fact]
    public void TurnOneDraw_ShouldSkipForTwoPlayersAndDrawForThreePlayers()
    {
        // CR 103.8a: en partida de 2 jugadores, el jugador inicial salta su primer robo (Upkeep -> Main1)
        var (engine2P, _) = CreateStandardEngine(playerCount: 2);
        engine2P.StartMatch();
        var p0InitialHand2P = engine2P.State.Players[0].Hand.Count;
        var p1InitialHand2P = engine2P.State.Players[1].Hand.Count;

        PassRound(engine2P);
        Assert.Equal(TurnStep.Main1, engine2P.State.CurrentStep);
        Assert.Equal(p0InitialHand2P, engine2P.State.Players[0].Hand.Count);

        // El jugador 2 sí roba en su primer turno (Turno 2)
        Assert.True(engine2P.ExecuteAction(new ToggleAutoPassTurnAction(1, true)).IsSuccess);
        var endTurn2P = engine2P.ExecuteAction(new EndTurnAction(0));
        Assert.True(endTurn2P.IsSuccess, endTurn2P.ErrorReason);
        Assert.Equal(2, engine2P.State.TurnNumber);
        Assert.Equal(1, engine2P.State.ActivePlayerIndex);

        PassRound(engine2P); // Upkeep -> Draw
        Assert.Equal(TurnStep.Draw, engine2P.State.CurrentStep);
        Assert.Equal(p1InitialHand2P + 1, engine2P.State.Players[1].Hand.Count);

        // CR 103.8c: en partida multijugador (3P), el jugador inicial sí roba en Turno 1
        var (engine3P, _) = CreateStandardEngine(playerCount: 3);
        engine3P.StartMatch();
        var p0InitialHand3P = engine3P.State.Players[0].Hand.Count;

        PassRound(engine3P); // Upkeep -> Draw
        Assert.Equal(TurnStep.Draw, engine3P.State.CurrentStep);
        Assert.Equal(p0InitialHand3P + 1, engine3P.State.Players[0].Hand.Count);
    }

    private static void AdvanceToMain1(GameEngine engine)
    {
        PassRound(engine); // Upkeep -> Draw
        PassRound(engine); // Draw -> Main1
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < engine.State.Players.Count; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var result = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(result.IsSuccess, result.ErrorReason);
        }
    }

    private static (GameEngine Engine, TestCardIds Ids) CreateStandardEngine(int playerCount = 4)
    {
        var cmdrDef = Def("cmdr", "Yeva, Nature's Herald", "{1}{G}", ["Creature"], [], "4", "4");
        var forestDef = Def("forest", "Forest", "", ["Land"], ["Forest"]);
        var bearDef = Def("bear", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "2", "2");
        var optDef = Def("opt", "Opt", "{U}", ["Instant"], []);
        var catalog = new CardCatalog([cmdrDef, forestDef, bearDef, optDef]);

        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"Jugador {i + 1}")).ToList();
        var state = new GameState(players);

        var p0Cmdr = state.CreateCardInstance(cmdrDef, 0, Zone.Command, isCommander: true);
        players[0].CommanderIds.Add(p0Cmdr.InstanceId);

        var p0Forests = new[]
        {
            state.CreateCardInstance(forestDef, 0, Zone.Hand).InstanceId,
            state.CreateCardInstance(forestDef, 0, Zone.Hand).InstanceId
        };
        var p0Creature = state.CreateCardInstance(bearDef, 0, Zone.Hand).InstanceId;
        var p1Instant = state.CreateCardInstance(optDef, 1, Zone.Hand).InstanceId;

        foreach (var player in players)
        {
            for (var i = 0; i < 15; i++)
            {
                state.CreateCardInstance(forestDef, player.PlayerId, Zone.Library);
                if (player.Hand.Count < 7)
                {
                    state.MoveCardZone(player.Library[^1], Zone.Hand);
                }
            }
        }

        _ = catalog;
        return (new GameEngine(state), new TestCardIds(p0Cmdr.InstanceId, p0Forests, p0Creature, p1Instant));
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string? power = null,
        string? toughness = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        BasePower = power,
        BaseToughness = toughness
    };

    private sealed record TestCardIds(
        int Player0CommanderId,
        int[] Player0Forests,
        int Player0CreatureId,
        int Player1InstantId);
}
