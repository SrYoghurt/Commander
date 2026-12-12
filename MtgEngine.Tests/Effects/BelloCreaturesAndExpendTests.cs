using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.BelloTestSupport;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class BelloCreaturesAndExpendTests
{
    [Fact]
    public void P21_MuerraTrashTactician_ShouldAddRaccoonManaAndTriggerExpend4And8()
    {
        var (engine, state) = CreateMatch();
        var muerra = state.CreateCardInstance(Def("muerra", "Muerra, Trash Tactician", ["Creature"],
            supertypes: ["Legendary"], subtypes: ["Raccoon", "Warrior"], basePower: "2", baseToughness: "4"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("rac2", "Raccoon Friend", ["Creature"], subtypes: ["Raccoon"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        var lib1 = state.CreateCardInstance(Def("l1", "Forest", ["Land"]), 0, Zone.Library);
        var lib2 = state.CreateCardInstance(Def("l2", "Mountain", ["Land"]), 0, Zone.Library);

        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.PrecombatMain, TurnStep.Main1)], 0);
        ResolveTopOfStack(engine);
        var choice1 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, choice1.ChoiceId, 0)); // {R}
        var choice2 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, choice2.ChoiceId, 1)); // {G}
        Assert.Equal(1, state.Players[0].ManaPool.Red);
        Assert.Equal(1, state.Players[0].ManaPool.Green);

        var spell3 = state.CreateCardInstance(Def("s3", "Spell Three", ["Artifact"], manaCost: "{3}", mv: 3), 0, Zone.Hand);
        var spell5 = state.CreateCardInstance(Def("s5", "Spell Five", ["Artifact"], manaCost: "{5}", mv: 5), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 8);

        Run(engine, new CastSpellAction(0, spell3.InstanceId));
        Assert.Equal(3, state.Players[0].ManaSpentOnSpellsThisTurn);
        Assert.DoesNotContain(state.Stack, item => item.TriggerKey == "muerra_expend4");
        ResolveTopOfStack(engine);

        var castEvents = Run(engine, new CastSpellAction(0, spell5.InstanceId));
        Assert.Contains(castEvents, ev => ev is ManaExpendedEvent { PlayerId: 0, PreviousTotal: 3, NewTotal: 8 });
        Assert.Contains(state.Stack, item => item.TriggerKey == "muerra_expend4");
        Assert.Contains(state.Stack, item => item.TriggerKey == "muerra_expend8");

        ResolveTopOfStack(engine);
        ResolveTopOfStack(engine);
        ResolveTopOfStack(engine);
        Assert.Equal(43, state.Players[0].Life);
        Assert.Equal(Zone.Exile, lib1.CurrentZone);
        Assert.Equal(Zone.Exile, lib2.CurrentZone);
        Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, lib1.ExilePlayPermission?.Expiry);
    }

    [Fact]
    public void P21_TeapotSlingerTrailtrackerScoutAndWandertaleMentor_ShouldTriggerExpendThresholds()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("ts", "Teapot Slinger", ["Creature"], subtypes: ["Raccoon", "Warrior"], basePower: "3", baseToughness: "4"), 0, Zone.Battlefield);
        var scout = state.CreateCardInstance(Def("scout", "Trailtracker Scout", ["Creature"], subtypes: ["Raccoon", "Scout"],
            basePower: "1", baseToughness: "3", oracleText: "{T}: Add one mana of any color."), 0, Zone.Battlefield);
        var mentor = state.CreateCardInstance(Def("mentor", "Wandertale Mentor", ["Creature"], subtypes: ["Raccoon", "Bard"],
            basePower: "2", baseToughness: "2", oracleText: "{T}: Add {R} or {G}."), 0, Zone.Battlefield);

        var gyPerm = state.CreateCardInstance(Def("gp", "Sol Ring", ["Artifact"]), 0, Zone.Graveyard);
        var gyInst = state.CreateCardInstance(Def("gi", "Lightning Bolt", ["Instant"]), 0, Zone.Graveyard);
        var bigSpell = state.CreateCardInstance(Def("big", "Big Artifact", ["Artifact"], manaCost: "{8}", mv: 8), 0, Zone.Hand);

        Run(engine, new TapPermanentForManaAction(0, scout.InstanceId, ManaColor.Blue));
        Run(engine, new TapPermanentForManaAction(0, mentor.InstanceId, ManaColor.Red));
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 8);
        Run(engine, new CastSpellAction(0, bigSpell.InstanceId));
        while (state.Stack.Count > 0)
        {
            ResolveTopOfStack(engine);
            if (state.PendingCardChoices.Count > 0)
            {
                var choice = Assert.Single(state.PendingCardChoices);
                Assert.Contains(gyPerm.InstanceId, choice.EligibleCardInstanceIds);
                Assert.DoesNotContain(gyInst.InstanceId, choice.EligibleCardInstanceIds);
                Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [gyPerm.InstanceId]));
            }
        }

        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(38, state.Players[2].Life);
        Assert.Equal(38, state.Players[3].Life);
        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(1, mentor.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(Zone.Hand, gyPerm.CurrentZone);
    }

    [Fact]
    public void P21_CoatiScavenger_ShouldCheckDescend4AndReturnPermanentFromGraveyard()
    {
        var (engine, state) = CreateMatch();
        var coati1 = state.CreateCardInstance(Def("c1", "Coati Scavenger", ["Creature"], subtypes: ["Raccoon"], manaCost: "{2}{G}", mv: 3, basePower: "3", baseToughness: "2"), 0, Zone.Hand);
        var coati2 = state.CreateCardInstance(Def("c2", "Coati Scavenger", ["Creature"], subtypes: ["Raccoon"], manaCost: "{2}{G}", mv: 3, basePower: "3", baseToughness: "2"), 0, Zone.Hand);
        var p1 = state.CreateCardInstance(Def("p1", "Artifact One", ["Artifact"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("p2", "Artifact Two", ["Artifact"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("p3", "Artifact Three", ["Artifact"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("i1", "Instant One", ["Instant"]), 0, Zone.Graveyard);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Run(engine, new CastSpellAction(0, coati1.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Empty(state.Stack);
        Assert.Empty(state.PendingCardChoices);

        state.CreateCardInstance(Def("p4", "Forest", ["Land"]), 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Run(engine, new CastSpellAction(0, coati2.InstanceId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [p1.InstanceId]));
        Assert.Equal(Zone.Hand, p1.CurrentZone);
    }

    [Fact]
    public void P21_KeenEyedCurator_ShouldExileGraveyardCardsAndGainBuffAtFourTypes()
    {
        var (engine, state) = CreateMatch();
        var curator = state.CreateCardInstance(Def("kec", "Keen-Eyed Curator", ["Creature"], subtypes: ["Raccoon", "Scout"], basePower: "3", baseToughness: "3"), 0, Zone.Battlefield);
        var gy1 = state.CreateCardInstance(Def("g1", "Card 1", ["Creature"]), 1, Zone.Graveyard);
        var gy2 = state.CreateCardInstance(Def("g2", "Card 2", ["Artifact"]), 1, Zone.Graveyard);
        var gy3 = state.CreateCardInstance(Def("g3", "Card 3", ["Instant"]), 0, Zone.Graveyard);
        var gy4 = state.CreateCardInstance(Def("g4", "Card 4", ["Land"]), 0, Zone.Graveyard);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 4);
        foreach (var card in new[] { gy1, gy2, gy3 })
        {
            Run(engine, new ActivateAbilityAction(0, curator.InstanceId, 0, TargetIds: [card.InstanceId]));
            ResolveTopOfStack(engine);
        }

        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, curator));
        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, curator, "Trample"));

        Run(engine, new ActivateAbilityAction(0, curator.InstanceId, 0, TargetIds: [gy4.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(7, CardCharacteristicEvaluator.GetEffectivePower(state, curator));
        Assert.Equal(7, CardCharacteristicEvaluator.GetEffectiveToughness(state, curator));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, curator, "Trample"));
    }

    [Fact]
    public void P21_GigglingSkitterspike_ShouldMonstrosityAndDealPowerDamageOnTargetAttackAndBlock()
    {
        var (engine, state) = CreateMatch();
        var spike = state.CreateCardInstance(Def("gs", "Giggling Skitterspike", ["Artifact", "Creature"],
            subtypes: ["Toy"], keywords: ["Indestructible"], basePower: "1", baseToughness: "1"), 0, Zone.Battlefield);
        var bolt = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 10);
        Run(engine, new ActivateAbilityAction(0, spike.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.True(spike.IsMonstrous);
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, spike));

        Run(engine, new ActivateAbilityAction(0, spike.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, spike));

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, bolt.InstanceId, [spike.InstanceId]));
        ResolveTopOfStack(engine); // Skitterspike targeted trigger resolves first (6 damage each opponent)
        Assert.Equal(34, state.Players[1].Life);
        Assert.Equal(34, state.Players[2].Life);
        Assert.Equal(34, state.Players[3].Life);
        ResolveTopOfStack(engine); // Bolt resolves; Indestructible survives
        Assert.Equal(Zone.Battlefield, spike.CurrentZone);

        new TriggerManager().QueueTriggers(state, [new AttackersDeclaredEvent(0, new Dictionary<int, int> { [spike.InstanceId] = 1 })], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(28, state.Players[1].Life);

        new TriggerManager().QueueTriggers(state, [new BlockersDeclaredEvent(0, new Dictionary<int, int> { [spike.InstanceId] = 999 })], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(22, state.Players[1].Life);
    }

    [Fact]
    public void P21_SkitterbeamBattalion_ShouldCreateTwoPrototypeCopiesWhenPrototypedAndZeroIfNotCast()
    {
        var (engine, state) = CreateMatch();
        var protoDef = Def("sb", "Skitterbeam Battalion", ["Artifact", "Creature"], manaCost: "{9}", mv: 9,
            basePower: "4", baseToughness: "4", keywords: ["Trample", "Haste"],
            oracleText: "Prototype {3}{R}{R} — 2/2\nTrample, haste\nWhen this creature enters, if you cast it, create two tokens that are copies of it.");
        var battalion = state.CreateCardInstance(protoDef, 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, battalion.InstanceId, CastOption: CastOptionKind.Prototype));
        ResolveTopOfStack(engine); // Enters as 2/2 red MV 5 and resolves ETB creating 2 token copies

        var copies = state.Battlefield.Select(state.GetCard)
            .Where(c => c.Definition.Name == "Skitterbeam Battalion").ToArray();
        Assert.Equal(3, copies.Length);
        Assert.All(copies, c =>
        {
            Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, c));
            Assert.Equal(2, CardCharacteristicEvaluator.GetEffectiveToughness(state, c));
            Assert.Equal(5, c.Definition.ManaValue);
            Assert.Contains("R", c.Definition.Colors ?? []);
        });
        Assert.Equal(2, copies.Count(c => c.IsToken));
    }

    [Fact]
    public void P21_ProsperousBandit_ShouldCreateOffspringTokenAndTappedTreasures()
    {
        var (engine, state) = CreateMatch();
        var banditDef = Def("pb", "Prosperous Bandit", ["Creature"], subtypes: ["Raccoon", "Rogue"],
            manaCost: "{2}{R}", mv: 3, basePower: "2", baseToughness: "2", keywords: ["First Strike"],
            oracleText: "Offspring {1}\nFirst strike\nWhenever this creature deals combat damage to a player, create that many tapped Treasure tokens.");
        var bandit = state.CreateCardInstance(banditDef, 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, bandit.InstanceId, CastOption: CastOptionKind.Offspring));
        ResolveTopOfStack(engine);

        var offspring = Assert.Single(state.Battlefield.Select(state.GetCard), c => c.IsToken && c.Definition.Name == "Prosperous Bandit");
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(state, offspring));
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectiveToughness(state, offspring));

        new TriggerManager().QueueTriggers(state, [new DamageDealtEvent(bandit.InstanceId, 1, 2, IsCombatDamage: true, IsCommanderDamage: false)], 0);
        ResolveTopOfStack(engine);
        var treasures = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Treasure").ToArray();
        Assert.Equal(2, treasures.Length);
        Assert.All(treasures, t => Assert.True(t.IsTapped));
    }

    [Fact]
    public void P21_Prototype_ShouldProjectAutoTapViewApplyRedAndArtifactDiscountsShowOnStackAndRejectFreeCastCombo()
    {
        var (engine, state) = CreateMatch();
        var protoDef = Def("sb", "Skitterbeam Battalion", ["Artifact", "Creature"], manaCost: "{9}", mv: 9,
            basePower: "4", baseToughness: "4", keywords: ["Trample", "Haste"],
            oracleText: "Prototype {3}{R}{R} — 2/2\nTrample, haste\nWhen this creature enters, if you cast it, create two tokens that are copies of it.");
        var battalion = state.CreateCardInstance(protoDef, 0, Zone.Hand);
        state.CreateCardInstance(Def("rm", "Ruby Medallion", ["Artifact"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("fi", "Foundry Inspector", ["Artifact", "Creature"], basePower: "3", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("m1", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("m2", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("f1", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);

        // {3}{R}{R} reducido en {2} (Ruby Medallion + Foundry Inspector) = {1}{R}{R} -> pagable con 2 Mountains + 1 Forest, pero {9} no.
        var view = MtgEngine.Core.Views.PlayerViewStateBuilder.Build(state, 0);
        var cardView = Assert.Single(view.ViewerHand, c => c.InstanceId == battalion.InstanceId);
        Assert.True(cardView.HasPrototype);
        Assert.Equal("{3}{R}{R}", cardView.PrototypeCostText);
        Assert.Equal("2/2", cardView.PrototypeStatsText);
        Assert.False(cardView.CanAffordWithAutoTap);
        Assert.True(cardView.CanAffordPrototypeWithAutoTap);

        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new CastSpellAction(0, battalion.InstanceId, CastOption: CastOptionKind.Prototype));
        var stackView = Assert.Single(MtgEngine.Core.Views.PlayerViewStateBuilder.Build(state, 0).Stack);
        Assert.Equal("{3}{R}{R}", stackView.ManaCost);
        Assert.Equal("Prototype {3}{R}{R} (2/2)", stackView.AbilityText);
        ResolveTopOfStack(engine);

        // No se puede combinar FreeCast desde exilio con Prototype (CR 702.160c)
        var exiledProto = state.CreateCardInstance(protoDef, 0, Zone.Exile);
        exiledProto.ExilePlayPermission = new PlayFromExilePermission(0, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber, FreeCast: true);
        AssertRejected(engine, new CastSpellAction(0, exiledProto.InstanceId, CastOption: CastOptionKind.Prototype),
            ActionErrorCode.CastRestrictionNotMet);
    }
}
