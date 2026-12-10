using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: primer lote de planeswalkers de Multiverse Reforged.
/// </summary>
public sealed class MultiversePlaneswalkerTests
{
    [Fact]
    public void P21_AjaniPlusOneCreatesCadetAndGivesYourCreaturesPlusOnePowerAndHaste()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        var bear = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var opponentBear = state.CreateCardInstance(Def("opp-bear", "Opponent Bears", ["Creature"], "2", "2"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, ajani.Counters[CounterType.Loyalty]);
        var cadet = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Cadet");
        Assert.Equal(0, cadet.ControllerId);
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, cadet));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, cadet, "Haste"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Haste"));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, opponentBear));
        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, opponentBear, "Haste"));
    }

    [Fact]
    public void P21_AjaniMinusTwoDiscardsHandAndDrawsOneCardPerCreature()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var handA = state.CreateCardInstance(Def("hand-a", "Hand A", ["Instant"]), 0, Zone.Hand);
        var handB = state.CreateCardInstance(Def("hand-b", "Hand B", ["Sorcery"]), 0, Zone.Hand);
        var library = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 1));
        ResolveTopOfStack(engine);

        Assert.Equal(3, ajani.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, handA.CurrentZone);
        Assert.Equal(Zone.Graveyard, handB.CurrentZone);
        Assert.Equal(2, library.Count(card => card.CurrentZone == Zone.Hand));
        Assert.Equal(1, library.Count(card => card.CurrentZone == Zone.Library));
    }

    [Fact]
    public void P21_AjaniMinusThreeDamagesEveryCreatureExceptYourTokens()
    {
        var (engine, state) = CreateMain1();
        var ajani = CreatePlaneswalker(state, "Ajani Unrelenting", "Ajani", 5);
        var own = state.CreateCardInstance(Def("own", "Own Giant", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        var ownToken = state.CreateCardInstance(Def("own-token", "Own Token", ["Creature"], "4", "4"), 0, Zone.Battlefield, isToken: true);
        var opponent = state.CreateCardInstance(Def("opp", "Opponent Giant", ["Creature"], "4", "4"), 1, Zone.Battlefield);
        var opponentToken = state.CreateCardInstance(Def("opp-token", "Opponent Token", ["Creature"], "4", "4"), 1, Zone.Battlefield, isToken: true);

        Run(engine, new ActivateAbilityAction(0, ajani.InstanceId, 2));
        ResolveTopOfStack(engine);

        Assert.Equal(2, ajani.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, own.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponent.CurrentZone);
        Assert.Equal(Zone.Graveyard, opponentToken.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownToken.CurrentZone);
        var cadet = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Cadet");
        Assert.Equal(0, cadet.DamageMarked);
    }

    [Fact]
    public void P21_ChandraTorchOfDefiancePlusOneAddsTwoRedMana()
    {
        var (engine, state) = CreateMain1();
        var chandra = CreatePlaneswalker(state, "Chandra, Torch of Defiance", "Chandra", 4);

        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(5, chandra.Counters[CounterType.Loyalty]);
        Assert.Equal(2, state.GetPlayer(0).ManaPool.Total);
    }

    [Fact]
    public void P21_ChandraTorchOfDefianceMinusThreeDealsFourDamageToTargetCreature()
    {
        var (engine, state) = CreateMain1();
        var chandra = CreatePlaneswalker(state, "Chandra, Torch of Defiance", "Chandra", 4);
        var target = state.CreateCardInstance(Def("wall", "Large Wall", ["Creature"], "0", "5"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 1, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, chandra.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Battlefield, target.CurrentZone);
        Assert.Equal(4, target.DamageMarked);
    }

    [Fact]
    public void P21_KayaTheInexorableMinusThreeExilesTargetNonlandPermanent()
    {
        var (engine, state) = CreateMain1();
        var kaya = CreatePlaneswalker(state, "Kaya the Inexorable", "Kaya", 5);
        var target = state.CreateCardInstance(Def("artifact", "Opponent Artifact", ["Artifact"]), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, kaya.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(2, kaya.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Exile, target.CurrentZone);
    }

    private static CardInstance CreatePlaneswalker(GameState state, string name, string subtype, int loyalty)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = 4,
            TypeLine = $"Legendary Planeswalker — {subtype}",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = [subtype],
            BaseLoyalty = loyalty.ToString()
        }, 0, Zone.Battlefield);
        card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }
}
