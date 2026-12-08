using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class StarStatsAndLandAnimationTests
{
    [Fact]
    public void Lumra_And_CultivatorColossus_ShouldSurviveEtbAndTrackControlledLandsDynamically()
    {
        var (engine, state) = CreateMain1();
        for (var i = 0; i < 4; i++)
            state.CreateCardInstance(Def($"f{i}", "Forest", ["Land"]), 0, Zone.Battlefield);

        var lumra = state.CreateCardInstance(
            Def("lumra", "Lumra, Bellow of the Woods", ["Creature"], "*", "*", "{4}{G}{G}", 6, supertypes: ["Legendary"]),
            0, Zone.Hand);
        var colossus = state.CreateCardInstance(
            Def("col", "Cultivator Colossus", ["Creature"], "*", "*", "{4}{G}{G}{G}", 7),
            0, Zone.Battlefield);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 6);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, lumra.InstanceId)).IsSuccess);
        PassRound(engine); // Resuelve Lumra -> entra al campo sin morir por SBA y apila su ETB
        Assert.Equal(Zone.Battlefield, lumra.CurrentZone);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, lumra));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, lumra));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, colossus));

        // Resolver ETB de Lumra (muele 4 Wastes y los devuelve al campo) -> pasan a 8/8
        PassRound(engine);
        Assert.Equal(8, CardCharacteristicEvaluator.GetEffectivePower(state, lumra));
        Assert.Equal(8, CardCharacteristicEvaluator.GetEffectiveToughness(state, colossus));

        // Al jugar una tierra extra, ambos crecen dinámicamente a 9/9
        var extraLand = state.CreateCardInstance(Def("f5", "Forest", ["Land"]), 0, Zone.Hand).InstanceId;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, extraLand)).IsSuccess);
        Assert.Equal(9, CardCharacteristicEvaluator.GetEffectivePower(state, lumra));
        Assert.Equal(9, CardCharacteristicEvaluator.GetEffectiveToughness(state, colossus));
    }

    [Fact]
    public void PsychosisCrawler_ShouldTrackCardsInHandDynamically_AndDieWhenHandEmpties()
    {
        var (engine, state) = CreateMain1();
        var crawler = state.CreateCardInstance(
            Def("pc", "Psychosis Crawler", ["Artifact", "Creature"], "*", "*", "{5}", 5),
            0, Zone.Hand);
        for (var i = 0; i < 3; i++)
            state.CreateCardInstance(Def($"h{i}", "Card", ["Instant"]), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 5);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, crawler.InstanceId)).IsSuccess);
        PassRound(engine);

        var handCount = state.GetPlayer(0).Hand.Count;
        Assert.Equal(Zone.Battlefield, crawler.CurrentZone);
        Assert.Equal(handCount, CardCharacteristicEvaluator.GetEffectivePower(state, crawler));
        Assert.Equal(handCount, CardCharacteristicEvaluator.GetEffectiveToughness(state, crawler));

        // Al vaciar la mano y pasar prioridad, SBA mata a Psychosis Crawler (0/0)
        foreach (var id in state.GetPlayer(0).Hand.ToArray()) state.MoveCardZone(id, Zone.Graveyard);
        Assert.Equal(0, CardCharacteristicEvaluator.GetEffectiveToughness(state, crawler));
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.Equal(Zone.Graveyard, crawler.CurrentZone);
    }

    [Fact]
    public void NissaVitalForcePlusOne_ShouldAnimateLandInLayer4UntilControllersNextTurn()
    {
        var (engine, state) = CreateMain1();
        var nissa = state.CreateCardInstance(Def("nvf", "Nissa, Vital Force", ["Planeswalker"], supertypes: ["Legendary"]), 0, Zone.Battlefield);
        nissa.Counters[CounterType.Loyalty] = 5;
        var forest = state.CreateCardInstance(Def("f", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        forest.IsTapped = true;

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, nissa.InstanceId, 0, TargetIds: [forest.InstanceId])).IsSuccess);
        PassRound(engine);

        Assert.False(forest.IsTapped);
        var eff = LayerEvaluator.Evaluate(state, forest);
        Assert.True(eff.IsCreature);
        Assert.Contains("Land", eff.Types);
        Assert.Contains("Creature", eff.Types);
        Assert.Contains("Elemental", eff.Subtypes);
        Assert.Contains("Haste", eff.Keywords);
        Assert.Equal(5, eff.Power);
        Assert.Equal(5, eff.Toughness);

        // Sigue animada durante el turno del rival (puede bloquear)
        Assert.True(engine.ExecuteAction(new EndTurnAction(0)).IsSuccess);
        AdvanceToPlayerTurn(engine, 1);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, forest));

        // Al volver el turno de J0 (Untap), la animación expira
        AdvanceToPlayerTurn(engine, 0);
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, forest));
    }

    [Fact]
    public void NissaSageAnimistMinusSeven_ShouldPermanentlyAnimateChosenLandAs6x6Elemental()
    {
        var (engine, state) = CreateMain1();
        var forest = state.CreateCardInstance(Def("f", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        forest.IsTapped = true;

        PlaneswalkerAndEquipHandlers.ResolveNissaSageMinusSeven(
            state, new StackItem { StackItemId = 1, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Nissa -7" }, null, []);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [forest.InstanceId])).IsSuccess);

        Assert.False(forest.IsTapped);
        var eff = LayerEvaluator.Evaluate(state, forest);
        Assert.True(eff.IsCreature);
        Assert.Contains("Elemental", eff.Subtypes);
        Assert.Equal(6, eff.Power);
        Assert.Equal(6, eff.Toughness);

        // Permanece animada incluso al cambiar de turno
        Assert.True(engine.ExecuteAction(new EndTurnAction(0)).IsSuccess);
        AdvanceToPlayerTurn(engine, 0);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, forest));
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, forest));
    }

    [Fact]
    public void RagingRavine_And_RestlessRidgeline_ShouldAnimateUntilEndOfTurnAndStackCounters()
    {
        var (engine, state) = CreateMain1();
        var ravine = state.CreateCardInstance(Def("rr", "Raging Ravine", ["Land"]), 0, Zone.Battlefield);
        var ridgeline = state.CreateCardInstance(Def("rl", "Restless Ridgeline", ["Land"]), 0, Zone.Battlefield);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 4);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 4);

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, ravine.InstanceId, 0)).IsSuccess);
        PassRound(engine);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, ridgeline.InstanceId, 0)).IsSuccess);
        PassRound(engine);

        var ravineEff = LayerEvaluator.Evaluate(state, ravine);
        Assert.True(ravineEff.IsCreature);
        Assert.Contains("Elemental", ravineEff.Subtypes);
        Assert.Equal(3, ravineEff.Power);
        Assert.Equal(3, ravineEff.Toughness);

        var ridgeEff = LayerEvaluator.Evaluate(state, ridgeline);
        Assert.True(ridgeEff.IsCreature);
        Assert.Contains("Dinosaur", ridgeEff.Subtypes);
        Assert.Equal(3, ridgeEff.Power);
        Assert.Equal(4, ridgeEff.Toughness);

        // Atacar con Raging Ravine dispara +1/+1 -> Capa 7b (3/3) + Capa 7c (+1/+1) = 4/4
        PassRound(engine); // BeginCombat
        PassRound(engine); // DeclareAttackers
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [ravine.InstanceId] = 1 })).IsSuccess);
        PassRound(engine); // Resuelve trigger de Raging Ravine
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, ravine));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, ravine));

        // Al terminar el turno dejan de ser criaturas pero Raging Ravine conserva su contador +1/+1
        AdvanceToPlayerTurn(engine, 1);
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, ravine));
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, ridgeline));
        Assert.Equal(1, ravine.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));
    }

    private static void AdvanceToPlayerTurn(GameEngine engine, int targetActivePlayerId)
    {
        var startTurn = engine.State.TurnNumber;
        for (var i = 0; i < 200; i++)
        {
            if (engine.State.TurnNumber > startTurn
                && engine.State.Players[engine.State.ActivePlayerIndex].PlayerId == targetActivePlayerId
                && engine.State.CurrentStep == TurnStep.Main1)
            {
                return;
            }

            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            Assert.True(engine.ExecuteAction(new PassPriorityAction(holderId)).IsSuccess);
        }

        Assert.Fail($"No se alcanzó Main1 del jugador {targetActivePlayerId}.");
    }
}
