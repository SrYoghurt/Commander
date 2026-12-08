using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class AurasAndVehiclesBlockThreeTests
{
    [Fact]
    public void Aura_ShouldRequireTargetAttachApplyLayerModifiersAndFallOffBySba()
    {
        var (engine, state) = CreateMain1();
        var bear = state.CreateCardInstance(Def("b", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var rancorDef = Def("rn", "Rancor", ["Enchantment"], subtypes: ["Aura"], manaCost: "{G}", mv: 1) with
        {
            OracleText = "Enchant creature\nEnchanted creature gets +2/+0 and has trample."
        };
        var rancor = state.CreateCardInstance(rancorDef, 0, Zone.Hand);
        var terminate = state.CreateCardInstance(Def("tm", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand);

        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 1);
        // Sin objetivo falla
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, rancor.InstanceId)).IsSuccess);
        // Con criatura objetivo entra anexada y aplica +2/+0 y Trample en capas
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, rancor.InstanceId, [bear.InstanceId])).IsSuccess);
        PassRound(engine);

        Assert.Equal(Zone.Battlefield, rancor.CurrentZone);
        Assert.Equal(bear.InstanceId, rancor.AttachedToId);
        Assert.Contains(rancor.InstanceId, bear.Attachments);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Trample"));

        // Al morir la criatura encantada, SBA (CR 704.5m) envía el Aura al cementerio
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, terminate.InstanceId, [bear.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, bear.CurrentZone);
        Assert.Equal(Zone.Graveyard, rancor.CurrentZone);
    }

    [Fact]
    public void AnimateDeadAndUtopiaSprawl_ShouldFollowDeckAuraRules()
    {
        var (engine, state) = CreateMain1();
        var gyGiant = state.CreateCardInstance(Def("gg", "Hill Giant", ["Creature"], "5", "5"), 1, Zone.Graveyard);
        var animateDef = Def("ad", "Animate Dead", ["Enchantment"], subtypes: ["Aura"], manaCost: "{1}{B}", mv: 2) with
        {
            OracleText = "Enchant creature card in a graveyard\nWhen this Aura enters, return enchanted creature card to the battlefield under your control and attach this Aura to it.\nEnchanted creature gets -1/-0."
        };
        var animate = state.CreateCardInstance(animateDef, 0, Zone.Hand);
        var disenchant = state.CreateCardInstance(Def("de", "Disenchant", ["Instant"], manaCost: "{1}{W}", mv: 2), 0, Zone.Hand);

        var forest = state.CreateCardInstance(Def("f", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        var island = state.CreateCardInstance(Def("i", "Island", ["Land"], subtypes: ["Island"]), 0, Zone.Battlefield);
        var sprawlDef = Def("us", "Utopia Sprawl", ["Enchantment"], subtypes: ["Aura"], manaCost: "{G}", mv: 1) with
        {
            OracleText = "Enchant Forest\nWhenever enchanted Forest is tapped for mana, its controller adds an additional one mana of the chosen color."
        };
        var sprawl = state.CreateCardInstance(sprawlDef, 0, Zone.Hand);

        // 1) Utopia Sprawl rechaza Island, acepta Forest y suma +1 maná verde al girar el Forest
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 1);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, sprawl.InstanceId, [island.InstanceId])).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, sprawl.InstanceId, [forest.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(forest.InstanceId, sprawl.AttachedToId);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, forest.InstanceId, ManaColor.Green)).IsSuccess);
        Assert.Equal(2, state.GetPlayer(0).ManaPool.Green);

        // 2) Animate Dead reanima criatura de cementerio, se anexa y aplica -1/-0 (5/5 -> 4/5)
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, animate.InstanceId, [gyGiant.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, gyGiant.CurrentZone);
        Assert.Equal(0, gyGiant.ControllerId);
        Assert.Equal(gyGiant.InstanceId, animate.AttachedToId);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, gyGiant));

        // Al destruir Animate Dead, la criatura encantada se sacrifica
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, disenchant.InstanceId, [animate.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, animate.CurrentZone);
        Assert.Equal(Zone.Graveyard, gyGiant.CurrentZone);
    }

    [Fact]
    public void VehicleCrew_ShouldAnimateUntilEndOfTurnAllowCombatAndExpireAtCleanup()
    {
        var (engine, state) = CreateMain1();
        var shipDef = Def("ss", "Skysovereign, Consul Flagship", ["Artifact"], "6", "5", subtypes: ["Vehicle"], supertypes: ["Legendary"], keywords: ["Flying"]) with
        {
            OracleText = "Flying\nCrew 3 (Tap any number of creatures you control with total power 3 or more: This Vehicle becomes an artifact creature until end of turn.)"
        };
        var ship = state.CreateCardInstance(shipDef, 0, Zone.Battlefield);
        var pilotA = state.CreateCardInstance(Def("pa", "Elf A", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var pilotB = state.CreateCardInstance(Def("pb", "Elf B", ["Creature"], "2", "2"), 0, Zone.Battlefield);

        // Antes de Crew: NO es criatura
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, ship));
        var crewAbilities = ActivatedAbilityRegistry.GetAbilities(ship);
        var crewAb = Assert.Single(crewAbilities);

        // Activar Crew 3 -> abre CardChoiceManager -> elegir ambos 2/2 (poder 4 >= 3)
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, ship.InstanceId, crewAb.Index)).IsSuccess);
        PassRound(engine);
        var crewChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, crewChoice.ChoiceId, [pilotA.InstanceId, pilotB.InstanceId])).IsSuccess);

        Assert.True(pilotA.IsTapped);
        Assert.True(pilotB.IsTapped);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, ship));
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, ship));
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectiveToughness(state, ship));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, ship, "Flying"));

        // Puede atacar en combate y hacer 6 de daño
        while (state.CurrentStep != TurnStep.DeclareAttackers)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [ship.InstanceId] = 1 })).IsSuccess);
        while (state.CurrentStep != TurnStep.Main2)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        Assert.Equal(34, state.GetPlayer(1).Life);

        // Al pasar de turno (Cleanup), deja de ser criatura
        var startTurn = state.TurnNumber;
        while (state.TurnNumber == startTurn)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, ship));
    }
}
