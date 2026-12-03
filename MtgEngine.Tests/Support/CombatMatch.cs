using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Support;

/// <summary>
/// Mesa de combate 4P: J1 controla un comandante legendario configurable y un 4/4; todos tienen biblioteca de Forests.
/// </summary>
internal sealed record CombatMatch(GameEngine Engine, int CommanderId, int BearId)
{
    public const string CommanderName = "Korvold, Test Legend";

    public GameState State => Engine.State;

    public static CombatMatch Create(string commanderPower, string commanderToughness, params string[] commanderKeywords)
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var commanderDef = TestCards.Creature("cmdr", CommanderName, commanderPower, commanderToughness, commanderKeywords, ["Legendary"]);
        var commander = state.CreateCardInstance(commanderDef, 0, Zone.Battlefield, isCommander: true);
        players[0].CommanderIds.Add(commander.InstanceId);
        var bear = state.CreateCardInstance(TestCards.Creature("bear", "Watchwolf", "4", "4"), 0, Zone.Battlefield);

        var forest = TestCards.Forest();
        foreach (var player in players)
        {
            for (var i = 0; i < 12; i++) state.CreateCardInstance(forest, player.PlayerId, Zone.Library);
        }

        return new CombatMatch(new GameEngine(state), commander.InstanceId, bear.InstanceId);
    }

    /// <summary>
    /// Crea una criatura en el campo antes de iniciar la partida (preparación del escenario).
    /// </summary>
    public int AddCreature(CardDefinition definition, int controllerId) =>
        State.CreateCardInstance(definition, controllerId, Zone.Battlefield).InstanceId;

    /// <summary>
    /// Inicia la partida y declara los atacantes de J1 en su primer turno.
    /// </summary>
    public void StartAndDeclareAttack(Dictionary<int, int> attackerToDefender)
    {
        Engine.StartMatch();
        AdvanceToStep(Engine, TurnStep.DeclareAttackers);
        Run(Engine, new DeclareAttackersAction(0, attackerToDefender));
    }

    /// <summary>
    /// Declara el ataque, avanza a DeclareBlockers y J1 pasa: la prioridad queda en J2 para bloquear.
    /// </summary>
    public void DeclareAttackAndOpenBlocks(Dictionary<int, int> attackerToDefender)
    {
        StartAndDeclareAttack(attackerToDefender);
        AdvanceToStep(Engine, TurnStep.DeclareBlockers);
        Run(Engine, new PassPriorityAction(0));
        Assert.Equal(1, State.PriorityPlayerIndex);
    }
}
