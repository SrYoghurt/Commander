using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Effects.MultiversePlaneswalkerBatchOneToThreeTests;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: lotes 4 a 6 de planeswalkers de Multiverse Reforged (incluyendo estática de Karn y ETB desde mano en Ugin -10).
/// </summary>
public sealed class MultiversePlaneswalkerBatchFourToSixTests
{
    [Fact]
    public void P21_DackFaydenPlusOneLootsAndMinusTwoStealsArtifact()
    {
        var (engine, state) = CreateMain1();
        var dack = CreatePlaneswalker(state, "Dack Fayden", "Dack", 3);
        var kept = state.CreateCardInstance(Def("kept", "Kept Card", ["Instant"]), 0, Zone.Hand);
        var library = Enumerable.Range(0, 4)
            .Select(i => state.CreateCardInstance(Def($"lib-{i}", $"Library {i}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, dack.InstanceId, 0, [0]));
        ResolveTopOfStack(engine);
        var drawn = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, drawn.Select(c => c.InstanceId).ToArray()));
        Assert.All(drawn, card => Assert.Equal(Zone.Graveyard, card.CurrentZone));
        Assert.Equal(Zone.Hand, kept.CurrentZone);

        dack.HasActivatedLoyaltyAbilityThisTurn = false;
        var artifact = state.CreateCardInstance(Def("art", "Opponent Artifact", ["Artifact"]), 1, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, dack.InstanceId, 1, [artifact.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(0, artifact.ControllerId);
        Assert.Equal(1, artifact.OwnerId);
    }

    [Fact]
    public void P21_TeferiPlusOneEternalWandererZeroAndWillKenrithMinusTwoResolveCorrectly()
    {
        var (engine, state) = CreateMain1();
        var teferi = CreatePlaneswalker(state, "Teferi, Temporal Archmage", "Teferi", 5);
        var library = Enumerable.Range(0, 3)
            .Select(i => state.CreateCardInstance(Def($"lib-{i}", $"Library {i}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();

        Run(engine, new ActivateAbilityAction(0, teferi.InstanceId, 0));
        ResolveTopOfStack(engine);
        var lookedAt = library.Where(card => card.CurrentZone == Zone.Hand).ToArray();
        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [lookedAt[0].InstanceId]));
        Assert.Equal(lookedAt[0].InstanceId, state.GetPlayer(0).Library[0]);
        Assert.Equal(Zone.Hand, lookedAt[1].CurrentZone);

        // The Eternal Wanderer 0 usa CreateToken y respeta duplicadores como Elspeth.
        var wanderer = CreatePlaneswalker(state, "The Eternal Wanderer", "", 5);
        CreatePlaneswalker(state, "Elspeth, Storm Slayer", "Elspeth", 5);
        Run(engine, new ActivateAbilityAction(0, wanderer.InstanceId, 0));
        ResolveTopOfStack(engine);
        var samurais = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Samurai").ToArray();
        Assert.Equal(2, samurais.Length);
        Assert.All(samurais, s => Assert.True(CardCharacteristicEvaluator.HasKeyword(state, s, "Double strike")));

        var will = CreatePlaneswalker(state, "Will Kenrith", "Will", 4);
        var oppLib = Enumerable.Range(0, 3)
            .Select(i => state.CreateCardInstance(Def($"opp-lib-{i}", $"Opp Library {i}", ["Sorcery"]), 1, Zone.Library))
            .ToArray();
        Run(engine, new ActivateAbilityAction(0, will.InstanceId, 0, [1]));
        ResolveTopOfStack(engine);
        Assert.Equal(2, oppLib.Count(card => card.CurrentZone == Zone.Hand));
    }

    [Fact]
    public void P21_UginSpiritDragonMinusTenPutsPlaneswalkerFromHandWithStartingLoyalty()
    {
        var (engine, state) = CreateMain1();
        var ugin = CreatePlaneswalker(state, "Ugin, the Spirit Dragon", "Ugin", 10);
        var walkerInHand = CreatePlaneswalker(state, "Dack Fayden", "Dack", 3, ownerId: 0, zone: Zone.Hand);
        for (var i = 0; i < 7; i++)
            state.CreateCardInstance(Def($"lib-{i}", $"Library Creature {i}", ["Creature"], "1", "1"), 0, Zone.Library);
        var lifeBefore = state.GetPlayer(0).Life;

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 2));
        ResolveTopOfStack(engine);
        Assert.Equal(lifeBefore + 7, state.GetPlayer(0).Life);

        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [walkerInHand.InstanceId]));
        Assert.Equal(Zone.Battlefield, walkerInHand.CurrentZone);
        Assert.Equal(3, walkerInHand.Counters.GetValueOrDefault(CounterType.Loyalty));
    }

    [Fact]
    public void P21_KarnBlocksOpponentArtifactAbilitiesAnimatesArtifactsAndReturnsExiledArtifact()
    {
        var (engine, state) = CreateMain1();
        var karn = CreatePlaneswalker(state, "Karn, the Great Creator", "Karn", 5);
        var ownSolRing = state.CreateCardInstance(Def("own-sol", "Sol Ring", ["Artifact"], manaCost: "{1}", mv: 1) with { OracleText = "{T}: Add {C}{C}." }, 0, Zone.Battlefield);
        var oppSolRing = state.CreateCardInstance(Def("opp-sol", "Sol Ring", ["Artifact"], manaCost: "{1}", mv: 1) with { OracleText = "{T}: Add {C}{C}." }, 1, Zone.Battlefield);
        var exiledArtifact = state.CreateCardInstance(Def("exiled-art", "Exiled Relic", ["Artifact"], manaCost: "{2}", mv: 2), 0, Zone.Exile);

        // El controlador de Karn puede activar sus artefactos; el oponente queda bloqueado.
        Run(engine, new TapPermanentForManaAction(0, ownSolRing.InstanceId, ManaColor.Colorless));
        PassPriority(engine);
        AssertRejected(engine, new TapPermanentForManaAction(1, oppSolRing.InstanceId, ManaColor.Colorless), ActionErrorCode.InvalidAbilityActivation);

        // Volvemos a Main1 del turno activo de J0 para +1 y -2 de Karn.
        PassUntil(engine, s => s.ActivePlayerIndex == 0 && s.PriorityPlayerIndex == 0 && s.CurrentPhase == TurnPhase.PrecombatMain, "Main1 activo J0");
        Run(engine, new ActivateAbilityAction(0, karn.InstanceId, 0, [oppSolRing.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, oppSolRing));
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(state, oppSolRing));

        karn.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, karn.InstanceId, 1));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [exiledArtifact.InstanceId]));
        Assert.Equal(Zone.Hand, exiledArtifact.CurrentZone);
    }

    [Fact]
    public void P21_NicolBolasPlaneswalkerPlusThreeRejectsCreatureAndMinusTwoStealsCreature()
    {
        var (engine, state) = CreateMain1();
        var bolas = CreatePlaneswalker(state, "Nicol Bolas, Planeswalker", "Bolas", 5);
        var creature = state.CreateCardInstance(Def("cre", "Opponent Creature", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var enchantment = state.CreateCardInstance(Def("ench", "Opponent Enchantment", ["Enchantment"]), 1, Zone.Battlefield);

        AssertRejected(engine, new ActivateAbilityAction(0, bolas.InstanceId, 0, [creature.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 0, [enchantment.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, enchantment.CurrentZone);

        bolas.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, bolas.InstanceId, 1, [creature.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(0, creature.ControllerId);
    }

    [Fact]
    public void P21_TheoristAndJaceArchitectAndJaceRealitySculptorAndCommodoreGuffResolveCorrectly()
    {
        var (engine, state) = CreateMain1();
        var theorist = CreatePlaneswalker(state, "The Theorist, Jace Beleren", "Jace", 6);
        var bear = state.CreateCardInstance(Def("bear", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        for (var i = 0; i < 3; i++)
            state.CreateCardInstance(Def($"lib-{i}", $"Library {i}", ["Sorcery"]), 0, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, theorist.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Illusion" && c.IsToken);

        theorist.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, theorist.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(state.GetPlayer(0).Hand.Count, bear.Counters[CounterType.PlusOnePlusOne]);

        var architect = CreatePlaneswalker(state, "Jace, Multiverse Architect", "Jace", 4);
        Run(engine, new ActivateAbilityAction(0, architect.InstanceId, 0));
        ResolveTopOfStack(engine);
        var archChoice = Assert.Single(state.PendingCardChoices);
        var bottomedId = state.GetPlayer(0).Hand[0];
        Run(engine, new ResolveCardChoiceAction(0, archChoice.ChoiceId, [bottomedId]));
        Assert.Equal(bottomedId, state.GetPlayer(0).Library[0]);

        architect.HasActivatedLoyaltyAbilityThisTurn = false;
        AssertRejected(engine, new ActivateAbilityAction(0, architect.InstanceId, 1, [architect.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        var foundWalker = CreatePlaneswalker(state, "Will Kenrith", "Will", 4, ownerId: 0, zone: Zone.Library);
        state.CreateCardInstance(Def("skip", "Skipped Land", ["Land"]), 0, Zone.Library);
        state.CreateCardInstance(Def("oath", "Oath of Gideon", ["Enchantment"], supertypes: ["Legendary"]), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, architect.InstanceId, 1, [bear.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, bear.CurrentZone);
        Assert.Equal(Zone.Battlefield, foundWalker.CurrentZone);
        Assert.Equal(5, foundWalker.Counters[CounterType.Loyalty]);

        var sculptor = CreatePlaneswalker(state, "Jace, Reality Sculptor", "Jace", 5);
        AssertRejected(engine, new ActivateAbilityAction(0, sculptor.InstanceId, 0), ActionErrorCode.InvalidAbilityActivation);
        sculptor.Counters[CounterType.Loyalty] = 25;
        Run(engine, new ActivateAbilityAction(0, sculptor.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Single(state.GetPlayer(1).Library);

        var guff = CreatePlaneswalker(state, "Commodore Guff", "Guff", 5);
        Run(engine, new ActivateAbilityAction(0, guff.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Wizard" && c.IsToken);

        guff.HasActivatedLoyaltyAbilityThisTurn = false;
        var walkersCount = state.Battlefield.Select(state.GetCard).Count(c => c.ControllerId == 0 && CardFaceHelper.IsPlaneswalker(c));
        var lifeBefore = state.GetPlayer(1).Life;
        Run(engine, new ActivateAbilityAction(0, guff.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(lifeBefore - walkersCount, state.GetPlayer(1).Life);
    }
}
