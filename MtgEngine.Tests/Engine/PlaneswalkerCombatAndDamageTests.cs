using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Engine;

public sealed class PlaneswalkerCombatAndDamageTests
{
    [Fact]
    public void Combat_ShouldAllowAttackingBlockingAndTramplingPlaneswalkerWithoutPropagandaTax()
    {
        var (engine, state) = CreateMain1();
        var bear = state.CreateCardInstance(Def("b1", "Centaur Courser", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var trampler = state.CreateCardInstance(Def("tr", "Ravenous Baloth", ["Creature"], "4", "4", keywords: ["Trample"]), 0, Zone.Battlefield);
        var windgrace = state.CreateCardInstance(Def("lw", "Lord Windgrace", ["Planeswalker"], supertypes: ["Legendary"]), 1, Zone.Battlefield);
        windgrace.Counters[CounterType.Loyalty] = 5;
        var blocker = state.CreateCardInstance(Def("bl", "Grizzly Bears", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("pr", "Propaganda", ["Enchantment"]), 1, Zone.Battlefield);

        AdvanceToStep(engine, TurnStep.DeclareAttackers);

        // Propaganda NO cobra impuesto por atacar a un Planeswalker (CR 508.1d) y J0 tiene 0 maná
        var atkRes = engine.ExecuteAction(new DeclareAttackersAction(
            0,
            new Dictionary<int, int>(),
            new Dictionary<int, int>
            {
                [bear.InstanceId] = windgrace.InstanceId,
                [trampler.InstanceId] = windgrace.InstanceId
            }));
        Assert.True(atkRes.IsSuccess, atkRes.ErrorReason);

        AdvanceToStep(engine, TurnStep.DeclareBlockers);
        // J1 (controlador del Planeswalker) puede bloquear al trampler
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var blkRes = engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [blocker.InstanceId] = trampler.InstanceId }));
        Assert.True(blkRes.IsSuccess, blkRes.ErrorReason);

        AdvanceToStep(engine, TurnStep.Main2);

        // 3 de daño no bloqueado + 2 de Trample = 5 lealtad removida -> SBA destruye a Lord Windgrace; vida de J1 intacta (40)
        Assert.Equal(Zone.Graveyard, windgrace.CurrentZone);
        Assert.Equal(Zone.Graveyard, blocker.CurrentZone);
        Assert.Equal(40, state.GetPlayer(1).Life);
    }

    [Fact]
    public void DirectDamageSpellsAndTargetChoiceTriggers_ShouldTargetAndKillPlaneswalkers()
    {
        var (engine, state) = CreateMain1();
        var nissa = state.CreateCardInstance(Def("nv", "Nissa, Vital Force", ["Planeswalker"], supertypes: ["Legendary"]), 1, Zone.Battlefield);
        nissa.Counters[CounterType.Loyalty] = 4;
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(Def("md", "Mayhem Devil", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        ResourceEffectHandlers.CreateToken(state, 0, "Treasure", 0, 0, [], "Artifact Token — Treasure");
        var treasure = state.Battlefield.First(id => state.GetCard(id).Definition.Name == "Treasure");

        // 1) Lightning Bolt (TargetKind.CreatureOrPlayer) hace 3 de daño a Nissa (4 -> 1 lealtad)
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        var castBolt = engine.ExecuteAction(new CastSpellAction(0, bolt, [nissa.InstanceId]));
        Assert.True(castBolt.IsSuccess, castBolt.ErrorReason);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, nissa.CurrentZone);
        Assert.Equal(1, nissa.Counters.GetValueOrDefault(CounterType.Loyalty, 0));

        // 2) Mayhem Devil (TargetChoiceManager CreatureOrPlayer) ofrece a Nissa y le hace el 1 de daño final -> muere por SBA
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, treasure, 0, ManaChoice: ManaColor.Red)).IsSuccess);
        PassRound(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(nissa.InstanceId, choice.EligibleCardIds);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, choice.ChoiceId, nissa.InstanceId, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(Zone.Graveyard, nissa.CurrentZone);
    }

    [Fact]
    public void AttackingPlaneswalker_ShouldValidateTargetsAndApplyLifelinkAndDamageModifiers()
    {
        var (engine, state) = CreateMain1();
        var lifelinker = state.CreateCardInstance(Def("ll", "Vampire Nighthawk", ["Creature"], "2", "3", keywords: ["Lifelink"]), 0, Zone.Battlefield);
        var ownPw = state.CreateCardInstance(Def("opw", "Wrenn and Seven", ["Planeswalker"], supertypes: ["Legendary"]), 0, Zone.Battlefield);
        ownPw.Counters[CounterType.Loyalty] = 5;
        var oppPw = state.CreateCardInstance(Def("epw", "Ob Nixilis Reignited", ["Planeswalker"], supertypes: ["Legendary"]), 1, Zone.Battlefield);
        oppPw.Counters[CounterType.Loyalty] = 7;
        state.CreateCardInstance(Def("cf", "City on Fire", ["Enchantment"]), 0, Zone.Battlefield);

        AdvanceToStep(engine, TurnStep.DeclareAttackers);

        // No puede atacar a su propio Planeswalker
        var selfAttack = engine.ExecuteAction(new DeclareAttackersAction(
            0, new Dictionary<int, int>(), new Dictionary<int, int> { [lifelinker.InstanceId] = ownPw.InstanceId }));
        Assert.False(selfAttack.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidAttackDeclaration, selfAttack.ErrorCode);

        // No puede atacar al mismo tiempo a un jugador y a un Planeswalker
        var dualAttack = engine.ExecuteAction(new DeclareAttackersAction(
            0, new Dictionary<int, int> { [lifelinker.InstanceId] = 1 }, new Dictionary<int, int> { [lifelinker.InstanceId] = oppPw.InstanceId }));
        Assert.False(dualAttack.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidAttackDeclaration, dualAttack.ErrorCode);

        // Ataque legal con Lifelink + City on Fire (2 * 3 = 6 daño al Planeswalker: 7 -> 1 lealtad, y J0 gana 6 vidas)
        var validAttack = engine.ExecuteAction(new DeclareAttackersAction(
            0, new Dictionary<int, int>(), new Dictionary<int, int> { [lifelinker.InstanceId] = oppPw.InstanceId }));
        Assert.True(validAttack.IsSuccess, validAttack.ErrorReason);

        AdvanceToStep(engine, TurnStep.Main2);
        Assert.Equal(1, oppPw.Counters.GetValueOrDefault(CounterType.Loyalty, 0));
        Assert.Equal(46, state.GetPlayer(0).Life);
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep targetStep)
    {
        for (var guard = 0; guard < 40 && engine.State.CurrentStep != targetStep; guard++)
        {
            var holder = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            Assert.True(engine.ExecuteAction(new PassPriorityAction(holder)).IsSuccess);
        }
        Assert.Equal(targetStep, engine.State.CurrentStep);
    }
}
