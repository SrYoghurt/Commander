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
/// P-21: tercer lote de planeswalkers de Multiverse Reforged.
/// </summary>
public sealed class MultiversePlaneswalkerBatchThreeTests
{
    [Fact]
    public void P21_UginTheIneffableMinusThreeDestroysTargetColoredPermanent()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Ineffable", "Ugin", 4);
        var target = CreateCreature(state, "Red Creature", 1, ["R"], 2);

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(1, ugin.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    [Fact]
    public void P21_ElspethStormSlayerPlusOneCreatesTwoSoldiers()
    {
        var (engine, state) = CreateMain1();
        var elspeth = CreatePlaneswalker(state, "Elspeth, Storm Slayer", "Elspeth", 5);

        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, elspeth.Counters[CounterType.Loyalty]);
        var soldiers = state.Battlefield.Select(state.GetCard)
            .Where(card => card.Definition.Name == "Soldier" && card.ControllerId == 0)
            .ToArray();
        Assert.Equal(2, soldiers.Length);
    }

    [Fact]
    public void P21_ElspethStormSlayerZeroAddsCountersAndFlyingToYourCreaturesOnly()
    {
        var (engine, state) = CreateMain1();
        var elspeth = CreatePlaneswalker(state, "Elspeth, Storm Slayer", "Elspeth", 5);
        var own = CreateCreature(state, "Own Creature", 0, ["W"], 2);
        var opponent = CreateCreature(state, "Opponent Creature", 1, ["W"], 2);

        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 1));
        ResolveTopOfStack(engine);

        Assert.Equal(5, elspeth.Counters[CounterType.Loyalty]);
        Assert.Equal(1, own.Counters[CounterType.PlusOnePlusOne]);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, own, "Flying"));
        Assert.False(opponent.Counters.ContainsKey(CounterType.PlusOnePlusOne));
        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, opponent, "Flying"));
    }

    [Fact]
    public void P21_ElspethStormSlayerMinusThreeDestroysOpponentCreatureWithManaValueThreeOrMore()
    {
        var (engine, state) = CreateMain1();
        var elspeth = CreatePlaneswalker(state, "Elspeth, Storm Slayer", "Elspeth", 5);
        var target = CreateCreature(state, "Expensive Creature", 1, ["U"], 4);

        Run(engine, new ActivateAbilityAction(0, elspeth.InstanceId, 2, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(2, elspeth.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    [Fact]
    public void P21_UginTheSpiritDragonPlusTwoDealsThreeDamageToTargetCreature()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Spirit Dragon", "Ugin", 7);
        var target = state.CreateCardInstance(Def("wall", "Large Wall", ["Creature"], "0", "5"), 1, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0, [target.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(9, ugin.Counters[CounterType.Loyalty]);
        Assert.Equal(3, target.DamageMarked);
    }

    [Fact]
    public void P21_VraskaBetrayalsStingZeroDrawsACardAndLosesOneLife()
    {
        var (engine, state) = CreateMain1();
        var vraska = CreatePlaneswalker(state, "Vraska, Betrayal's Sting", "Vraska", 6);
        var drawn = state.CreateCardInstance(Def("drawn", "Drawn Card", ["Sorcery"]), 0, Zone.Library);
        var lifeBefore = state.GetPlayer(0).Life;

        Run(engine, new ActivateAbilityAction(0, vraska.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, vraska.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Hand, drawn.CurrentZone);
        Assert.Equal(lifeBefore - 1, state.GetPlayer(0).Life);
    }

    [Fact]
    public void P21_VraskaBetrayalsStingMinusNineBringsTargetPlayerToNinePoisonCounters()
    {
        var (engine, state) = CreateMain1();
        var vraska = CreatePlaneswalker(state, "Vraska, Betrayal's Sting", "Vraska", 9);
        state.GetPlayer(1).PoisonCounters = 4;

        Run(engine, new ActivateAbilityAction(0, vraska.InstanceId, 1, [1]));
        ResolveTopOfStack(engine);

        Assert.Equal(9, state.GetPlayer(1).PoisonCounters);
    }

    private static CardInstance CreateCreature(GameState state, string name, int ownerId, string[] colors, int manaValue) =>
        state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = manaValue,
            TypeLine = "Creature — Test",
            Types = ["Creature"],
            Subtypes = ["Test"],
            BasePower = "2",
            BaseToughness = "2",
            Colors = colors
        }, ownerId, Zone.Battlefield);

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
