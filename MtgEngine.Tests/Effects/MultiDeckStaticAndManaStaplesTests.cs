using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class MultiDeckStaticAndManaStaplesTests
{
    [Fact]
    public void P21_ParallelLives_And_BilboFellowConspirator_ShouldMultiplyAndAddTreasuresOnFood()
    {
        var (_, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("pl", "Parallel Lives", "{3}{G}", ["Enchantment"], []), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("bf", "Bilbo, Fellow Conspirator", "{2}{G}", ["Creature"], ["Halfling"], power: "2", toughness: "2"), 0, Zone.Battlefield);

        var events = new List<GameEvent>();
        ResourceEffectHandlers.CreateTokens(state, 0, 2, "Food", 0, 0, events, "Artifact Token — Food");

        Assert.Equal(4, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Food"));
        Assert.Equal(4, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Treasure"));
    }

    [Fact]
    public void P21_ChromaticLantern_DecanterOfEndlessWater_And_StormcatchMentor_ShouldApplyStaticRules()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("cl", "Chromatic Lantern", "{3}", ["Artifact"], [], "{T}: Add one mana of any color."), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("dw", "Decanter of Endless Water", "{3}", ["Artifact"], [], "You have no maximum hand size.\n{T}: Add one mana of any color."), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("sm", "Stormcatch Mentor", "{U}{R}", ["Creature"], ["Otter", "Wizard"], power: "1", toughness: "1"), 0, Zone.Battlefield);
        var ownPlains = state.CreateCardInstance(Def("p0", "Plains", "", ["Land"], ["Plains"]), 0, Zone.Battlefield);
        var oppPlains = state.CreateCardInstance(Def("p1", "Plains", "", ["Land"], ["Plains"]), 1, Zone.Battlefield);

        // Chromatic Lantern permite a tierras propias generar cualquier color, no a tierras rivales
        Assert.Equal(1, ManaProductionRules.GetTapManaAmount(state, ownPlains, ManaColor.Blue));
        Assert.Equal(1, ManaProductionRules.GetTapManaAmount(state, ownPlains, ManaColor.Black));
        Assert.Equal(0, ManaProductionRules.GetTapManaAmount(state, oppPlains, ManaColor.Blue));

        // Decanter of Endless Water quita límite de mano
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(state, 0));

        // Stormcatch Mentor descuenta {1} a instantáneos y conjuros, no a criaturas
        var divination = state.CreateCardInstance(Def("dv", "Divination", "{2}{U}", ["Sorcery"], []), 0, Zone.Hand);
        var bear = state.CreateCardInstance(Def("br", "Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 0, Zone.Hand);
        Assert.Equal(1, SpellCostCalculator.GetModifiers(state, state.Players[0], divination, Zone.Hand).GenericReduction);
        Assert.Equal(0, SpellCostCalculator.GetModifiers(state, state.Players[0], bear, Zone.Hand).GenericReduction);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, ownPlains.InstanceId, ManaColor.Blue)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
    }

    [Fact]
    public void P21_CollectorOuphe_GrandAbolisher_BlindObedience_And_WornPowerstone_ShouldEnforceLocksAndTappedEntry()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var ouphe = state.CreateCardInstance(Def("co", "Collector Ouphe", "{1}{G}", ["Creature"], ["Ouphe"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        var abolisher = state.CreateCardInstance(Def("ga", "Grand Abolisher", "{W}{W}", ["Creature"], ["Human"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("bo", "Blind Obedience", "{1}{W}", ["Enchantment"], []), 1, Zone.Battlefield);

        var solRing = state.CreateCardInstance(Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "{T}: Add {C}{C}."), 0, Zone.Battlefield);
        var powerstone = state.CreateCardInstance(Def("wp", "Worn Powerstone", "{3}", ["Artifact"], [], "This artifact enters tapped.\n{T}: Add {C}{C}."), 0, Zone.Hand);
        var oppInstant = state.CreateCardInstance(Def("oi", "Lightning Bolt", "{R}", ["Instant"], []), 1, Zone.Hand);
        var oppArtifact = state.CreateCardInstance(Def("oa", "Mind Stone", "{2}", ["Artifact"], [], "{T}: Add {C}."), 0, Zone.Hand);

        // Collector Ouphe bloquea activar habilidades de artefactos (incluso maná) para todos
        var blockedMana = engine.ExecuteAction(new TapPermanentForManaAction(0, solRing.InstanceId, ManaColor.Colorless));
        Assert.False(blockedMana.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidAbilityActivation, blockedMana.ErrorCode);

        // Retiramos Ouphe para probar Worn Powerstone y Blind Obedience
        state.MoveCardZone(ouphe.InstanceId, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 5);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, powerstone.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.True(powerstone.IsTapped); // Worn Powerstone entra girado
        powerstone.IsTapped = false;
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, powerstone.InstanceId, ManaColor.Colorless)).IsSuccess);
        Assert.Equal(4, state.Players[0].ManaPool.Colorless); // 2 sobrantes + 2 de Worn Powerstone

        // Blind Obedience hace entrar girado incluso un artefacto normal rival (Mind Stone)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, oppArtifact.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.True(oppArtifact.IsTapped);

        // Grand Abolisher impide al oponente lanzar instantáneos en el turno de J0
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var blockedCast = engine.ExecuteAction(new CastSpellAction(1, oppInstant.InstanceId, [0]));
        Assert.False(blockedCast.IsSuccess);
        Assert.Equal(ActionErrorCode.CastRestrictionNotMet, blockedCast.ErrorCode);
        Assert.NotNull(abolisher);
    }

    [Theory]
    [InlineData("Talisman of Creativity", ManaColor.Blue, ManaColor.Red, "{T}: Add {C}.\n{T}: Add {U} or {R}. This artifact deals 1 damage to you.")]
    [InlineData("Talisman of Dominance", ManaColor.Blue, ManaColor.Black, "{T}: Add {C}.\n{T}: Add {U} or {B}. This artifact deals 1 damage to you.")]
    [InlineData("Talisman of Hierarchy", ManaColor.White, ManaColor.Black, "{T}: Add {C}.\n{T}: Add {W} or {B}. This artifact deals 1 damage to you.")]
    [InlineData("Talisman of Progress", ManaColor.White, ManaColor.Blue, "{T}: Add {C}.\n{T}: Add {W} or {U}. This artifact deals 1 damage to you.")]
    [InlineData("Talisman of Conviction", ManaColor.Red, ManaColor.White, "{T}: Add {C}.\n{T}: Add {R} or {W}. This artifact deals 1 damage to you.")]
    [InlineData("Talisman of Impulse", ManaColor.Red, ManaColor.Green, "{T}: Add {C}.\n{T}: Add {R} or {G}. This artifact deals 1 damage to you.")]
    public void P21_AllSixTalismans_ShouldTapForColorlessFreeAndDealOneDamageForColoredMana(
        string name, ManaColor colorA, ManaColor colorB, string oracle)
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var talisman = state.CreateCardInstance(Def(name, name, "{2}", ["Artifact"], [], oracle), 0, Zone.Battlefield);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, talisman.InstanceId, ManaColor.Colorless)).IsSuccess);
        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Colorless);

        talisman.IsTapped = false;
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, talisman.InstanceId, colorA)).IsSuccess);
        Assert.Equal(39, state.Players[0].Life);

        talisman.IsTapped = false;
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, talisman.InstanceId, colorB)).IsSuccess);
        Assert.Equal(38, state.Players[0].Life);
    }

    private static (GameEngine Engine, GameState State) CreateTwoPlayerMain1()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = Def("f", "Plains", "", ["Land"], ["Plains"]);
        foreach (var p in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        var guard = 0;
        while (state.CurrentStep != TurnStep.Main1 && guard++ < 40)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));
        return (engine, state);
    }

    private static void ResolveTop(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string oracleText = "", string? power = null, string? toughness = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost,
        TypeLine = subtypes.Length == 0 ? string.Join(" ", types) : $"{string.Join(" ", types)} — {string.Join(" ", subtypes)}",
        Types = types, Subtypes = subtypes, OracleText = oracleText, BasePower = power, BaseToughness = toughness
    };
}
