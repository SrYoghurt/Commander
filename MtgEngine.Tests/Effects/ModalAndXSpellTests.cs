using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class ModalAndXSpellTests
{
    [Fact]
    public void PlayerViewStateBuilder_ShouldProjectMaxAffordableX_AndAvailableModes()
    {
        var exsang = Def("ex", "Exsanguinate", "{X}{B}{B}", ["Sorcery"], [], "");
        var pest = Def("pi", "Pest Infestation", "{X}{X}{G}", ["Sorcery"], [], "");
        var charm = Def("rc", "Rakdos Charm", "{B}{R}", ["Instant"], [], "");
        var deluge = Def("td", "Toxic Deluge", "{2}{B}", ["Sorcery"], [], "");
        var (engine, ids) = CreateMain1Engine([exsang, pest, charm, deluge]);

        engine.State.Players[0].ManaPool.Add(ManaColor.Black, 2);
        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 1);
        engine.State.Players[0].ManaPool.Add(ManaColor.Colorless, 4);

        var view = PlayerViewStateBuilder.Build(engine.State, 0);
        var exView = view.ViewerHand.Single(c => c.InstanceId == ids[0]);
        var pestView = view.ViewerHand.Single(c => c.InstanceId == ids[1]);
        var charmView = view.ViewerHand.Single(c => c.InstanceId == ids[2]);
        var delugeView = view.ViewerHand.Single(c => c.InstanceId == ids[3]);

        Assert.Equal(1, exView.XCount);
        Assert.Equal(5, exView.MaxAffordableX); // {B}{B} + 5 sobrantes ({G} + 4{C})
        Assert.Equal(2, pestView.XCount);
        Assert.Equal(3, pestView.MaxAffordableX); // {G} + 6 sobrantes -> {X}{X} max 3
        Assert.Equal(3, charmView.AvailableModes.Count);
        Assert.Equal(TargetKind.Player, charmView.AvailableModes[0].RequiredTargetKind);
        Assert.Equal(TargetKind.Artifact, charmView.AvailableModes[1].RequiredTargetKind);
        Assert.Equal(TargetKind.None, charmView.AvailableModes[2].RequiredTargetKind);
        Assert.Equal(1, delugeView.XCount);
        Assert.Equal(40, delugeView.MaxAffordableX);
    }

    [Fact]
    public void RakdosCharm_ShouldValidateAndResolveAllThreeModes()
    {
        var charm = Def("rc", "Rakdos Charm", "{B}{R}", ["Instant"], [], "");
        var solRing = Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var (engine, ids) = CreateMain1Engine([charm, charm, charm]);

        var gyCard = engine.State.CreateCardInstance(bear, 1, Zone.Graveyard).InstanceId;
        var ringId = engine.State.CreateCardInstance(solRing, 1, Zone.Battlefield).InstanceId;
        engine.State.CreateCardInstance(bear, 1, Zone.Battlefield);

        // Modo inválido o sin modo debe fallar
        engine.State.Players[0].ManaPool.Add(ManaColor.Black, 3);
        engine.State.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, ids[0])));
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, ids[0], SelectedModes: [9])));

        // Modo 0: Exiliar cementerio objetivo
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids[0], [1], SelectedModes: [0])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Exile, engine.State.GetCard(gyCard).CurrentZone);

        // Modo 1: Destruir artefacto objetivo
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids[1], [ringId], SelectedModes: [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(ringId).CurrentZone);

        // Modo 2: Cada criatura hace 1 daño a su controlador (solo J2 tiene 1 criatura)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids[2], SelectedModes: [2])).IsSuccess);
        PassRound(engine);
        Assert.Equal(39, engine.State.Players[1].Life);
        Assert.Equal(40, engine.State.Players[0].Life);
    }

    [Fact]
    public void PyroblastAndRedElementalBlast_ShouldSupportCounterAndDestroyBlueModes()
    {
        var pyro = Def("pb", "Pyroblast", "{R}", ["Instant"], [], "");
        var reb = Def("reb", "Red Elemental Blast", "{R}", ["Instant"], [], "");
        var bluePerm = Def("bp", "Talrand, Sky Summoner", "{2}{U}{U}", ["Creature"], ["Merfolk"], "", "2", "2", colorIdentity: ["U"]);
        var redPerm = Def("rp", "Goblin Guide", "{R}", ["Creature"], ["Goblin"], "", "2", "2", colorIdentity: ["R"]);
        var counter = Def("cs", "Counterspell", "{U}{U}", ["Instant"], [], "", colorIdentity: ["U"]);
        var (engine, ids) = CreateMain1Engine([pyro, reb]);

        var blueId = engine.State.CreateCardInstance(bluePerm, 1, Zone.Battlefield).InstanceId;
        var redId = engine.State.CreateCardInstance(redPerm, 1, Zone.Battlefield).InstanceId;
        var counterId = engine.State.CreateCardInstance(counter, 1, Zone.Hand).InstanceId;

        engine.State.Players[0].ManaPool.Add(ManaColor.Red, 2);
        engine.State.Players[1].ManaPool.Add(ManaColor.Blue, 2);

        // REB modo 1 rechaza permanente rojo al castear, pero destruye permanente azul
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, ids[1], [redId], SelectedModes: [1])));
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids[1], [blueId], SelectedModes: [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(blueId).CurrentZone);

        // Pyroblast modo 0 contrarresta Counterspell en la pila (cuando ambos existen en pila)
        var opt = Def("op", "Opt", "{U}", ["Instant"], [], "", colorIdentity: ["U"]);
        var optId = engine.State.CreateCardInstance(opt, 0, Zone.Hand).InstanceId;
        engine.State.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, optId)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counterId, [engine.State.Stack[0].StackItemId])).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);

        var counterStackId = engine.State.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ids[0], [counterStackId], SelectedModes: [0])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(counterId).CurrentZone);
    }

    private static (GameEngine Engine, List<int> HandIds) CreateMain1Engine(CardDefinition[] handCards)
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = Def("f", "Mountain", "", ["Land"], ["Mountain"], "");
        foreach (var p in players)
            for (var i = 0; i < 10; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var ids = handCards.Select(c => state.CreateCardInstance(c, 0, Zone.Hand).InstanceId).ToList();
        var engine = new GameEngine(state);
        engine.StartMatch();
        while (engine.State.CurrentStep != TurnStep.Main1)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
        return (engine, ids);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string oracleText,
        string power = "",
        string toughness = "",
        string[]? colorIdentity = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colorIdentity ?? []
    };
}
