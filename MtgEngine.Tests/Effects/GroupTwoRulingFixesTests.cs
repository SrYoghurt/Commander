using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class GroupTwoRulingFixesTests
{
    [Fact]
    public void MassacreWurm_ShouldDrainOnlyTheOpponentWhoseCreatureDied()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("wurm", "Massacre Wurm", ["Creature"], "6", "5"), 0, Zone.Battlefield);
        var p2Bear = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 2, Zone.Battlefield).InstanceId;
        var bolt = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt, TargetIds: [p2Bear])).IsSuccess);
        PassRound(engine); // Resuelve Lightning Bolt -> SBA mata al Bear -> apila trigger de Massacre Wurm
        PassRound(engine); // Resuelve trigger de Massacre Wurm

        Assert.Equal(40, state.GetPlayer(1).Life);
        Assert.Equal(38, state.GetPlayer(2).Life);
        Assert.Equal(40, state.GetPlayer(3).Life);
    }

    [Fact]
    public void Bedevil_ShouldRejectNormalEnchantments_AndAcceptArtifactsPlaneswalkersAndAnimatedEnchantments()
    {
        var (engine, state) = CreateMain1();
        var enchantment = state.CreateCardInstance(Def("ench", "Rhystic Study", ["Enchantment"], manaCost: "{2}{U}", mv: 3), 1, Zone.Battlefield).InstanceId;
        var artifact = state.CreateCardInstance(Def("art", "Sol Ring", ["Artifact"], manaCost: "{1}", mv: 1), 1, Zone.Battlefield).InstanceId;
        var planeswalker = state.CreateCardInstance(Def("pw", "Lord Windgrace", ["Planeswalker"], manaCost: "{2}{B}{R}{G}", mv: 5), 1, Zone.Battlefield).InstanceId;
        var bedevil = state.CreateCardInstance(Def("bedevil", "Bedevil", ["Instant"], manaCost: "{B}{B}{R}", mv: 3), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        var rejectEnch = engine.ExecuteAction(new CastSpellAction(0, bedevil, TargetIds: [enchantment]));
        Assert.False(rejectEnch.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidTarget, rejectEnch.ErrorCode);

        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, bedevil, TargetIds: [artifact])));
        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, bedevil, TargetIds: [planeswalker])));

        // En el turno del controlador de Bello, un encantamiento MV>=4 es criatura y sí es objetivo legal de Bedevil.
        state.CreateCardInstance(Def("bello", "Bello, Bard of the Brambles", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var animatedEnch = state.CreateCardInstance(Def("big_ench", "Garruk's Uprising", ["Enchantment"], manaCost: "{3}{G}", mv: 4), 0, Zone.Battlefield).InstanceId;
        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, bedevil, TargetIds: [animatedEnch])));
    }

    [Fact]
    public void ScuteSwarm_ShouldCreateInsectBelowSixLands_AndExponentialCopiesAtSixOrMore()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("scute", "Scute Swarm", ["Creature"], "1", "1", subtypes: ["Insect"]), 0, Zone.Battlefield);
        for (var i = 0; i < 4; i++)
            state.CreateCardInstance(Def($"f{i}", "Forest", ["Land"]), 0, Zone.Battlefield);

        var land5 = state.CreateCardInstance(Def("f5", "Forest", ["Land"]), 0, Zone.Hand).InstanceId;
        var land6 = state.CreateCardInstance(Def("f6", "Forest", ["Land"]), 0, Zone.Hand).InstanceId;
        var land7 = state.CreateCardInstance(Def("f7", "Forest", ["Land"]), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).BonusLandsThisTurn = 3;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, land5)).IsSuccess);
        PassRound(engine);
        Assert.Single(state.Battlefield, id => state.GetCard(id).Definition.Name == "Insect");
        Assert.Single(state.Battlefield, id => state.GetCard(id).Definition.Name == "Scute Swarm");

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, land6)).IsSuccess);
        PassRound(engine);
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Scute Swarm"));

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, land7)).IsSuccess);
        PassRound(engine); // Resuelve trigger #1
        PassRound(engine); // Resuelve trigger #2 (de la copia)
        Assert.Equal(4, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Scute Swarm"));
    }

    [Fact]
    public void LayerAnimatedCreatures_ShouldCountForBattleHymn_RakdosCharmMode3_AndMassacreWurmEtb()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Def("bello", "Bello, Bard of the Brambles", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var dynamo = state.CreateCardInstance(Def("dynamo", "Thran Dynamo", ["Artifact"], manaCost: "{4}", mv: 4), 0, Zone.Battlefield);

        var hymn = state.CreateCardInstance(Def("hymn", "Battle Hymn", ["Instant"], manaCost: "{1}{R}", mv: 2), 0, Zone.Hand).InstanceId;
        var charm = state.CreateCardInstance(Def("charm", "Rakdos Charm", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 2);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, hymn)).IsSuccess);
        PassRound(engine);
        // Genera 2 maná rojo: 1 por Bello + 1 por Thran Dynamo animado
        Assert.Equal(2, state.GetPlayer(0).ManaPool.GetAmount(ManaColor.Red));

        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, charm, SelectedModes: [2])).IsSuccess);
        PassRound(engine);
        Assert.Equal(38, state.GetPlayer(0).Life);

        // Massacre Wurm de un oponente aplica -2/-2 al artefacto animado por Bello (4/4 -> 2/2)
        var wurm = state.CreateCardInstance(Def("wurm", "Massacre Wurm", ["Creature"], "6", "5"), 1, Zone.Battlefield);
        var etb = TriggerRegistry.FindByKey("massacre_wurm_etb")!;
        etb.Resolve(state, new StackItem { StackItemId = 999, SourceInstanceId = wurm.InstanceId, ControllerId = 1, DisplayLabel = "ETB" }, []);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, dynamo));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectiveToughness(state, dynamo));
    }
}
