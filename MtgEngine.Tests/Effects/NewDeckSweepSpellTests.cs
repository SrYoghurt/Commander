using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class NewDeckSweepSpellTests
{
    [Fact]
    public void P21_FarewellExilesOnlyTheSelectedPermanentTypesAndAllGraveyards()
    {
        var (engine, state) = CreateMain1();
        var artifact = state.CreateCardInstance(Def("artifact", "Artifact", ["Artifact"]), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("creature", "Creature", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var artifactCreature = state.CreateCardInstance(
            Def("artifact-creature", "Artifact Creature", ["Artifact", "Creature"], "2", "2"), 2, Zone.Battlefield);
        var enchantment = state.CreateCardInstance(Def("enchantment", "Enchantment", ["Enchantment"]), 3, Zone.Battlefield);
        var ownGraveyardCard = state.CreateCardInstance(Def("gy-own", "Own Instant", ["Instant"]), 0, Zone.Graveyard);
        var opposingGraveyardCard = state.CreateCardInstance(Def("gy-opponent", "Opponent Land", ["Land"]), 2, Zone.Graveyard);
        var farewell = state.CreateCardInstance(Def("farewell", "Farewell", ["Sorcery"], manaCost: "{4}{W}{W}", mv: 6), 0, Zone.Hand);
        var farewellEnchantments = state.CreateCardInstance(
            Def("farewell-enchantments", "Farewell", ["Sorcery"], manaCost: "{4}{W}{W}", mv: 6), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 4);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 8);

        Run(engine, new CastSpellAction(0, farewell.InstanceId, SelectedModes: [0, 1, 3]));
        var farewellEvents = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, artifact.CurrentZone);
        Assert.Equal(Zone.Exile, creature.CurrentZone);
        Assert.Equal(Zone.Exile, artifactCreature.CurrentZone);
        Assert.Equal(Zone.Exile, ownGraveyardCard.CurrentZone);
        Assert.Equal(Zone.Exile, opposingGraveyardCard.CurrentZone);
        Assert.Equal(Zone.Battlefield, enchantment.CurrentZone);
        var farewellChangedIds = farewellEvents.OfType<ZoneChangedEvent>().Select(ev => ev.CardInstanceId).ToArray();
        Assert.Contains(artifact.InstanceId, farewellChangedIds);
        Assert.Contains(creature.InstanceId, farewellChangedIds);
        Assert.Contains(artifactCreature.InstanceId, farewellChangedIds);
        Assert.Contains(ownGraveyardCard.InstanceId, farewellChangedIds);
        Assert.Contains(opposingGraveyardCard.InstanceId, farewellChangedIds);

        Run(engine, new CastSpellAction(0, farewellEnchantments.InstanceId, SelectedModes: [2]));
        var enchantmentEvents = ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, enchantment.CurrentZone);
        Assert.Contains(enchantmentEvents.OfType<ZoneChangedEvent>(), ev => ev.CardInstanceId == enchantment.InstanceId);
    }

    [Fact]
    public void P21_VandalblastSupportsTargetedAndOverloadModes()
    {
        var (engine, state) = CreateMain1();
        var ownArtifact = state.CreateCardInstance(Def("own-artifact", "Own Artifact", ["Artifact"]), 0, Zone.Battlefield);
        var targetedArtifact = state.CreateCardInstance(Def("target-artifact", "Target Artifact", ["Artifact"]), 1, Zone.Battlefield);
        var overloadArtifact = state.CreateCardInstance(Def("overload-artifact", "Overload Artifact", ["Artifact"]), 2, Zone.Battlefield);
        var artifactCreature = state.CreateCardInstance(
            Def("artifact-creature", "Artifact Creature", ["Artifact", "Creature"], "2", "2"), 3, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("creature", "Creature", ["Creature"], "2", "2"), 2, Zone.Battlefield);
        var vandalblast = state.CreateCardInstance(VandalblastDefinition("vandalblast"), 0, Zone.Hand);
        var overloadedVandalblast = state.CreateCardInstance(VandalblastDefinition("vandalblast-overload"), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 2);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 4);

        AssertRejected(engine, new CastSpellAction(0, vandalblast.InstanceId, [ownArtifact.InstanceId]), ActionErrorCode.InvalidTarget);
        AssertRejected(engine, new CastSpellAction(0, vandalblast.InstanceId, [creature.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, vandalblast.InstanceId, [targetedArtifact.InstanceId]));
        var normalEvents = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, targetedArtifact.CurrentZone);
        Assert.Equal(Zone.Battlefield, overloadArtifact.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownArtifact.CurrentZone);
        Assert.Contains(normalEvents.OfType<ZoneChangedEvent>(), ev => ev.CardInstanceId == targetedArtifact.InstanceId);

        Run(engine, new CastSpellAction(0, overloadedVandalblast.InstanceId, CastOption: CastOptionKind.Overload));
        var overloadEvents = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, overloadArtifact.CurrentZone);
        Assert.Equal(Zone.Graveyard, artifactCreature.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownArtifact.CurrentZone);
        Assert.Equal(Zone.Battlefield, creature.CurrentZone);
        var overloadChangedIds = overloadEvents.OfType<ZoneChangedEvent>().Select(ev => ev.CardInstanceId).ToArray();
        Assert.Contains(overloadArtifact.InstanceId, overloadChangedIds);
        Assert.Contains(artifactCreature.InstanceId, overloadChangedIds);
    }

    [Fact]
    public void P21_ToxicDelugePaysXLifeAndGivesAllCreaturesMinusXMinusX()
    {
        var (engine, state) = CreateMain1();
        var ownCreature = state.CreateCardInstance(Def("own-bear", "Own Bear", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var opposingCreature = state.CreateCardInstance(Def("opposing-bear", "Opposing Bear", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var enchantment = state.CreateCardInstance(Def("enchantment", "Enchantment", ["Enchantment"]), 2, Zone.Battlefield);
        var deluge = state.CreateCardInstance(Def("toxic-deluge", "Toxic Deluge", ["Sorcery"], manaCost: "{2}{B}", mv: 3), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        AssertRejected(engine, new CastSpellAction(0, deluge.InstanceId, XValue: 41), ActionErrorCode.InsufficientLife);
        Run(engine, new CastSpellAction(0, deluge.InstanceId, XValue: 2));

        Assert.Equal(38, state.GetPlayer(0).Life);
        var resolutionEvents = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, opposingCreature.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownCreature.CurrentZone);
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(state, ownCreature));
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectiveToughness(state, ownCreature));
        Assert.Equal(Zone.Battlefield, enchantment.CurrentZone);
        Assert.Contains(resolutionEvents.OfType<ZoneChangedEvent>(), ev => ev.CardInstanceId == opposingCreature.InstanceId);
    }

    [Fact]
    public void P21_ToxicDelugePaysItsLifeCostWhenCastForFreeFromExile()
    {
        var (engine, state) = CreateMain1();
        var deluge = state.CreateCardInstance(
            Def("toxic-deluge-exile", "Toxic Deluge", ["Sorcery"], manaCost: "{2}{B}", mv: 3), 0, Zone.Exile);
        deluge.ExilePlayPermission = new PlayFromExilePermission(
            0, ExilePlayExpiry.Indefinite, state.TurnNumber, FreeCast: true);

        Run(engine, new CastSpellAction(0, deluge.InstanceId, XValue: 2));

        Assert.Equal(38, state.GetPlayer(0).Life);
    }

    private static MtgEngine.Core.Cards.CardDefinition VandalblastDefinition(string id) =>
        Def(id, "Vandalblast", ["Sorcery"], manaCost: "{R}", mv: 1) with
        {
            OracleText = "Destroy target artifact you don't control.\nOverload {4}{R}"
        };
}