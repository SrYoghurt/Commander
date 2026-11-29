using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class CardAuditAndPhyrexianTests
{
    [Fact]
    public void Dismember_And_TragicSlip_ShouldHandlePhyrexianManaAndMorbid()
    {
        var dismember = Def("dm", "Dismember", "{1}{B/P}{B/P}", ["Instant"], [], "Target creature gets -5/-5 until end of turn.", mv: 3);
        var slip = Def("ts", "Tragic Slip", "{B}", ["Instant"], [], "Target creature gets -1/-1 until end of turn.\nMorbid", mv: 1);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var worm = Def("wm", "Pelakka Wurm", "{4}{G}{G}{G}", ["Creature"], ["Wurm"], "", "7", "7", mv: 7);

        var state = CreateBaseState();
        var dismemberId = state.CreateCardInstance(dismember, 0, Zone.Hand).InstanceId;
        var slipId = state.CreateCardInstance(slip, 0, Zone.Hand).InstanceId;
        var targetBear = state.CreateCardInstance(bear, 1, Zone.Battlefield).InstanceId;
        var targetWorm = state.CreateCardInstance(worm, 1, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Con {1} incoloro y 4 vidas, Dismember paga {B/P}{B/P} con vida antes de resolver
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, dismemberId, [targetBear])).IsSuccess);
        Assert.Equal(36, state.Players[0].Life);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(targetBear).CurrentZone);
        Assert.True(state.CreaturesDiedThisTurnCount > 0);

        // Morbid activo tras morir el oso -> Tragic Slip da -13/-13 al Wurm 7/7
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, slipId, [targetWorm])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(targetWorm).CurrentZone);
    }

    [Fact]
    public void SacrificeActivatedAbilities_ShouldPayCostBeforeEnteringStack()
    {
        var zuran = Def("zo", "Zuran Orb", "{0}", ["Artifact"], [], "Sacrifice a land: You gain 2 life.");
        var soultrader = Def("ws", "Warren Soultrader", "{2}{B}", ["Creature"], ["Zombie", "Wizard"], "", "3", "3");
        var safekeeper = Def("sk", "Sylvan Safekeeper", "{G}", ["Creature"], ["Human", "Wizard"], "", "1", "1");
        var lumberjack = Def("ol", "Orcish Lumberjack", "{R}", ["Creature"], ["Orc"], "", "1", "1");
        var petal = Def("lp", "Lotus Petal", "{0}", ["Artifact"], [], "");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);
        var swamp = Def("sw", "Swamp", "", ["Land"], ["Swamp"], "", supertypes: ["Basic"]);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");

        var state = CreateBaseState();
        var zuranId = state.CreateCardInstance(zuran, 0, Zone.Battlefield).InstanceId;
        var soultraderId = state.CreateCardInstance(soultrader, 0, Zone.Battlefield).InstanceId;
        var safekeeperId = state.CreateCardInstance(safekeeper, 0, Zone.Battlefield).InstanceId;
        var lumberjackId = state.CreateCardInstance(lumberjack, 0, Zone.Battlefield).InstanceId;
        var petalId = state.CreateCardInstance(petal, 0, Zone.Battlefield).InstanceId;
        var forestId = state.CreateCardInstance(forest, 0, Zone.Battlefield).InstanceId;
        var swampId = state.CreateCardInstance(swamp, 0, Zone.Battlefield).InstanceId;
        var bearId = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Warren Soultrader paga 1 vida y sacrifica OTRA criatura al activar (no a sí mismo)
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, soultraderId, 0, CostCardIds: [soultraderId])));
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, soultraderId, 0, CostCardIds: [bearId])).IsSuccess);
        Assert.Equal(39, state.Players[0].Life);
        Assert.Equal(Zone.Graveyard, state.GetCard(bearId).CurrentZone);
        PassRound(engine);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Treasure");

        // Sylvan Safekeeper sacrifica tierra antes de entrar a pila y protege al resolver
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, safekeeperId, 0, [soultraderId], CostCardIds: [swampId])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(swampId).CurrentZone);
        PassRound(engine);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, state.GetCard(soultraderId), "Shroud"));

        // Orcish Lumberjack solo acepta Forest (rechaza Swamps) y genera {R}{R}{G}
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, lumberjackId, 0, CostCardIds: [forestId])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(forestId).CurrentZone);
        Assert.Equal(2, state.Players[0].ManaPool.Red);
        Assert.Equal(1, state.Players[0].ManaPool.Green);

        // Lotus Petal genera maná del color elegido y Zuran Orb requiere tierra restante
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, petalId, 0, ManaChoice: ManaColor.Blue)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, zuranId, 0)));
    }

    [Fact]
    public void SncFetch_CostReducers_Tokens_And_Collar_ShouldApplyRulings()
    {
        var courtyard = Def("cc", "Cabaretti Courtyard", "", ["Land"], [], "");
        var herald = Def("hp", "Herald of the Pantheon", "{1}{G}", ["Creature"], ["Centaur"], "", "2", "2");
        var asceticism = Def("ac", "Asceticism", "{3}{G}{G}", ["Enchantment"], [], "");
        var talrand = Def("tl", "Talrand, Sky Summoner", "{2}{U}{U}", ["Creature"], ["Merfolk"], "", "2", "2");
        var opt = Def("op", "Opt", "{U}", ["Instant"], [], "");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var courtyardId = state.CreateCardInstance(courtyard, 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(herald, 0, Zone.Battlefield);
        state.CreateCardInstance(talrand, 0, Zone.Battlefield);
        var ascId = state.CreateCardInstance(asceticism, 0, Zone.Hand).InstanceId;
        var optId = state.CreateCardInstance(opt, 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(forest, 0, Zone.Library);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Cabaretti Courtyard ETB sacrifica, busca básica girada y +1 vida
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, courtyardId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(courtyardId).CurrentZone);
        Assert.Equal(41, state.Players[0].Life);

        // Herald reduce Asceticism en {1} ({2}{G}{G}) y gana +1 vida al lanzarse
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ascId)).IsSuccess);
        PassRound(engine); // trigger +1 vida
        PassRound(engine); // resuelve Asceticism
        Assert.Equal(42, state.Players[0].Life);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, state.GetCard(state.Battlefield.First(id => state.GetCard(id).Definition.Name == "Herald of the Pantheon")), "Hexproof"));

        // Talrand crea Drake 2/2 con Flying
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, optId)).IsSuccess);
        PassRound(engine); // resuelve Talrand trigger
        PassRound(engine); // resuelve Opt
        var drake = state.Battlefield.Select(state.GetCard).First(c => c.Definition.Name == "Drake");
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, drake, "Flying"));
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        foreach (var p in players)
            for (var i = 0; i < 12; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        return state;
    }

    private static void AdvanceToMain1(GameEngine engine) { PassRound(engine); PassRound(engine); }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string? power = null, string? toughness = null, string[]? supertypes = null, decimal mv = 0) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        OracleText = oracleText, BasePower = power, BaseToughness = toughness
    };
}
