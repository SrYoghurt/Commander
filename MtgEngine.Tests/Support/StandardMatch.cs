using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Support;

/// <summary>
/// Mesa estándar: J1 tiene comandante {1}{G} en Command Zone, 2 Forests, un Grizzly Bears y un Terminate en mano;
/// J2 tiene un Opt. Las manos se completan a 7 con Forests y cada biblioteca tiene Forests de sobra.
/// </summary>
internal sealed record StandardMatch(
    GameEngine Engine,
    int CommanderId,
    int[] Player0Forests,
    int Player0CreatureId,
    int Player0TerminateId,
    int Player1InstantId)
{
    public GameState State => Engine.State;

    public static StandardMatch Create(int playerCount = 4)
    {
        var forestDef = TestCards.Forest();
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"Jugador {i + 1}")).ToList();
        var state = new GameState(players);

        var commanderDef = TestCards.Creature("cmdr", "Yeva, Nature's Herald", "4", "4", manaCost: "{1}{G}");
        var commander = state.CreateCardInstance(commanderDef, 0, Zone.Command, isCommander: true);
        players[0].CommanderIds.Add(commander.InstanceId);

        int[] forests =
        [
            state.CreateCardInstance(forestDef, 0, Zone.Hand).InstanceId,
            state.CreateCardInstance(forestDef, 0, Zone.Hand).InstanceId
        ];
        var bear = state.CreateCardInstance(TestCards.Creature("bear", "Grizzly Bears", "2", "2", manaCost: "{1}{G}"), 0, Zone.Hand);
        var terminate = state.CreateCardInstance(TestCards.Spell("terminate", "Terminate", "{B}{R}", "Instant"), 0, Zone.Hand);
        var opt = state.CreateCardInstance(TestCards.Spell("opt", "Opt", "{U}", "Instant"), 1, Zone.Hand);

        foreach (var player in players)
        {
            FillHandAndLibrary(state, player, forestDef);
        }

        return new StandardMatch(new GameEngine(state), commander.InstanceId, forests, bear.InstanceId, terminate.InstanceId, opt.InstanceId);
    }

    private static void FillHandAndLibrary(GameState state, PlayerState player, CardDefinition forestDef)
    {
        for (var i = 0; i < 15; i++)
        {
            state.CreateCardInstance(forestDef, player.PlayerId, Zone.Library);
            if (player.Hand.Count < 7) state.MoveCardZone(player.Library[^1], Zone.Hand);
        }
    }
}
