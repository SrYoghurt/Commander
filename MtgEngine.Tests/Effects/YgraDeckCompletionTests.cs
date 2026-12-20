using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: Pruebas de cierre para las 22 cartas pendientes de Data/decks/ygra_beatdown.txt
/// (9 con definición previa y 13 recién implementadas).
/// </summary>
public sealed class YgraDeckCompletionTests
{
    [Fact]
    public void P21_Ygra_PreviouslyDefinedAbilitiesAndLands_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        var altar = state.CreateCardInstance(Card("Ashnod's Altar", "{3}", ["Artifact"]), 0, Zone.Battlefield);
        var seer = state.CreateCardInstance(Card("Viscera Seer", "{B}", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var mire = state.CreateCardInstance(Card("Twilight Mire", "", ["Land"]), 0, Zone.Battlefield);
        var bog = state.CreateCardInstance(Card("Viridescent Bog", "", ["Land"]), 0, Zone.Battlefield);
        var fodder1 = state.CreateCardInstance(Card("Token1", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        var fodder2 = state.CreateCardInstance(Card("Token2", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);

        Run(engine, new ActivateAbilityAction(0, altar.InstanceId, 0, CostCardIds: [fodder1.InstanceId]));
        Assert.Equal(2, state.Players[0].ManaPool.Colorless);

        Run(engine, new ActivateAbilityAction(0, seer.InstanceId, 0, CostCardIds: [fodder2.InstanceId]));
        ResolveTopOfStack(engine);
        var scry = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, scry.ChoiceId, []));

        state.Players[0].ManaPool.Empty();
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.NotEmpty(ActivatedAbilityRegistry.GetAbilities(state, mire));
        Assert.NotEmpty(ActivatedAbilityRegistry.GetAbilities(state, bog));
        var bogResult = engine.ExecuteAction(new ActivateAbilityAction(0, bog.InstanceId, 0));
        Assert.True(bogResult.IsSuccess, bogResult.ErrorReason);
        Assert.Equal(1, state.Players[0].ManaPool.Black);
        Assert.Equal(1, state.Players[0].ManaPool.Green);
        var mireFilter = ActivatedAbilityRegistry.GetAbilities(state, mire).First(a => a.ManaCost == "{B/G}");
        state.Players[0].ManaPool.Empty();
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new ActivateAbilityAction(0, mire.InstanceId, mireFilter.Index));
        Assert.True(state.Players[0].ManaPool.Total >= 2);
    }

    [Fact]
    public void P21_Ygra_PreviouslyDefinedTutorsAndRamp_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        var bear = state.CreateCardInstance(Card("Grizzly Bears", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Library);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        state.CreateCardInstance(Swamp(), 0, Zone.Library);
        var fieldBear = state.CreateCardInstance(Card("Elvish Mystic", "{G}", ["Creature"], "1", "1"), 0, Zone.Battlefield);

        var reach = state.CreateCardInstance(Card("Kodama's Reach", "{2}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Run(engine, new CastSpellAction(0, reach.InstanceId));
        ResolveTopOfStack(engine);
        var reachSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, reachSearch.SearchId, reachSearch.EligibleCardInstanceIds.Take(2).ToArray()));

        var visits = state.CreateCardInstance(Card("Three Visits", "{1}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, visits.InstanceId));
        ResolveTopOfStack(engine);
        var visitsSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, visitsSearch.SearchId, [visitsSearch.EligibleCardInstanceIds[0]]));

        var worldly = state.CreateCardInstance(Card("Worldly Tutor", "{G}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new CastSpellAction(0, worldly.InstanceId));
        ResolveTopOfStack(engine);
        var wtSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, wtSearch.SearchId, [bear.InstanceId]));
        Assert.Equal(bear.InstanceId, state.Players[0].Library[^1]);

        var chord = state.CreateCardInstance(Card("Chord of Calling", "{X}{G}{G}{G}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 5);
        Run(engine, new CastSpellAction(0, chord.InstanceId, XValue: 2));
        ResolveTopOfStack(engine);
        var chordSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, chordSearch.SearchId, [bear.InstanceId]));
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);

        var bear2 = state.CreateCardInstance(Card("Runeclaw Bear", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Library);
        var finale = state.CreateCardInstance(Card("Finale of Devastation", "{X}{G}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 12);
        Run(engine, new CastSpellAction(0, finale.InstanceId, XValue: 10));
        ResolveTopOfStack(engine);
        var finSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, finSearch.SearchId, [bear2.InstanceId]));
        Assert.Equal(Zone.Battlefield, bear2.CurrentZone);
        Assert.Equal(10, fieldBear.UntilEndOfTurnPowerBonus);
        Assert.Contains("Haste", fieldBear.UntilEndOfTurnKeywords);
    }

    [Fact]
    public void P21_Ygra_DeadlyDispute_SawInHalf_SecondHarvest_And_SupperForSpiders_ShouldResolve()
    {
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var fodder = state.CreateCardInstance(Card("Servo", "", ["Artifact", "Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        var big = state.CreateCardInstance(Card("Big Beast", "{4}{G}", ["Creature"], "3", "5"), 0, Zone.Battlefield);
        var deadOppCreature = state.CreateCardInstance(Card("Rival Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        state.MoveCardZone(deadOppCreature.InstanceId, Zone.Graveyard);

        var dispute = state.CreateCardInstance(Card("Deadly Dispute", "{1}{B}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, dispute.InstanceId, AdditionalCostCardId: fodder.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Treasure" && state.GetCard(id).IsToken);

        var saw = state.CreateCardInstance(Card("Saw in Half", "{2}{B}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Run(engine, new CastSpellAction(0, saw.InstanceId, [big.InstanceId]));
        ResolveTopOfStack(engine);
        var halves = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Big Beast" && c.IsToken).ToArray();
        Assert.Equal(2, halves.Length);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, halves[0]));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectiveToughness(state, halves[0]));

        var tokensBefore = state.Battlefield.Select(state.GetCard).Count(c => c.ControllerId == 0 && c.IsToken);
        var harvest = state.CreateCardInstance(Card("Second Harvest", "{2}{G}{G}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, harvest.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(tokensBefore * 2, state.Battlefield.Select(state.GetCard).Count(c => c.ControllerId == 0 && c.IsToken));

        var supper = state.CreateCardInstance(Card("Supper for Spiders", "{1}{B}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, supper.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, deadOppCreature.CurrentZone);
        Assert.Equal(0, deadOppCreature.ControllerId);
        var eff = LayerEvaluator.Evaluate(state, deadOppCreature);
        Assert.Equal(["Artifact"], eff.Types);
        Assert.Equal(["Food"], eff.Subtypes);
    }

    [Fact]
    public void P21_Ygra_TaintedStrike_And_LegolasQuickReflexes_ShouldApplyInfectAndSplitSecond()
    {
        var (engine, state) = CreateMain1();
        var attacker = state.CreateCardInstance(Card("Elf Warrior", "{1}{G}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var oppCreature = state.CreateCardInstance(Card("Blocker", "{1}{G}", ["Creature"], "2", "4"), 1, Zone.Battlefield);
        attacker.IsTapped = true;

        var legolas = state.CreateCardInstance(Card("Legolas's Quick Reflexes", "{G}", ["Instant"]), 0, Zone.Hand);
        var rivalBolt = state.CreateCardInstance(Card("Lightning Bolt", "{R}", ["Instant"]), 1, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, legolas.InstanceId, [attacker.InstanceId]));
        Run(engine, new PassPriorityAction(0));
        AssertRejected(engine, new CastSpellAction(1, rivalBolt.InstanceId, [attacker.InstanceId]), ActionErrorCode.CastRestrictionNotMet);
        ResolveTopOfStack(engine);
        Assert.False(attacker.IsTapped);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, attacker, "Hexproof"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, attacker, "Reach"));

        var strike = state.CreateCardInstance(Card("Tainted Strike", "{B}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, strike.InstanceId, [attacker.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, attacker));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, attacker, "Infect"));

        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [attacker.InstanceId] = 1 }));
        var tapChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, tapChoice.ChoiceId, oppCreature.InstanceId, false));
        Assert.Equal(Zone.Graveyard, oppCreature.CurrentZone);
        AdvanceToStep(engine, TurnStep.CombatDamage);
        Assert.Equal(4, state.Players[1].PoisonCounters);
        Assert.Equal(40, state.Players[1].Life);
    }

    [Fact]
    public void P21_Ygra_SeasonOfGathering_And_RootcastApprenticeship_ShouldLoopModes()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2"), new PlayerState(2, "J3")]);
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        var bear = state.CreateCardInstance(Card("Big Bear", "{3}{G}", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        var bear2 = state.CreateCardInstance(Card("Small Bear", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var oppArt = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 1, Zone.Battlefield);
        for (var i = 0; i < 4; i++) state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);

        var season = state.CreateCardInstance(Card("Season of Gathering", "{4}{G}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 6);
        Run(engine, new CastSpellAction(0, season.InstanceId));
        ResolveTopOfStack(engine);
        var s1 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, s1.ChoiceId, 4)); // {P}{P}{P}: draw 4
        var s2 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, s2.ChoiceId, 1)); // {P}: +1/+1, Vigilance, Trample (interactive target)
        var sBuffTarget = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, sBuffTarget.ChoiceId, bear.InstanceId, false));
        Assert.Equal(1, bear.Counters[CounterType.PlusOnePlusOne]);
        Assert.False(bear2.Counters.ContainsKey(CounterType.PlusOnePlusOne));
        Assert.Contains("Vigilance", bear.UntilEndOfTurnKeywords);
        Assert.Contains("Trample", bear.UntilEndOfTurnKeywords);
        var s3 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, s3.ChoiceId, 0)); // Terminar

        var season2 = state.CreateCardInstance(Card("Season of Gathering", "{4}{G}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 6);
        Run(engine, new CastSpellAction(0, season2.InstanceId));
        ResolveTopOfStack(engine);
        var s2a = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, s2a.ChoiceId, 2)); // {P}{P}: destroy artifacts
        Assert.Equal(Zone.Graveyard, oppArt.CurrentZone);
        Run(engine, new ResolveOptionChoiceAction(0, Assert.Single(state.PendingOptionChoices).ChoiceId, 0));

        var oppArt2 = state.CreateCardInstance(Card("Mind Stone", "{2}", ["Artifact"]), 1, Zone.Battlefield);
        state.CreateCardInstance(Card("Thran Dynamo", "{4}", ["Artifact"]), 1, Zone.Battlefield);
        var rootcast = state.CreateCardInstance(Card("Rootcast Apprenticeship", "{3}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, rootcast.InstanceId));
        ResolveTopOfStack(engine);
        // Mode 0: +2/+2 counters on explicit target
        Run(engine, new ResolveOptionChoiceAction(0, Assert.Single(state.PendingOptionChoices).ChoiceId, 0));
        Run(engine, new ResolveTargetChoiceAction(0, Assert.Single(state.PendingTargetChoices).ChoiceId, bear.InstanceId, false));
        // Mode 2: Squirrel token for chosen player (player 0)
        Run(engine, new ResolveOptionChoiceAction(0, Assert.Single(state.PendingOptionChoices).ChoiceId, 2));
        Run(engine, new ResolveTargetChoiceAction(0, Assert.Single(state.PendingTargetChoices).ChoiceId, 0, true));
        // Mode 3: opponent sacrifices nontoken artifact
        Run(engine, new ResolveOptionChoiceAction(0, Assert.Single(state.PendingOptionChoices).ChoiceId, 3));
        var oppChoice = Assert.Single(state.PendingTargetChoices);
        AssertRejected(engine, new ResolveTargetChoiceAction(0, oppChoice.ChoiceId, 0, true), ActionErrorCode.InvalidTargetChoice);
        Run(engine, new ResolveTargetChoiceAction(0, oppChoice.ChoiceId, 1, true));
        var sacChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(1, sacChoice.ChoiceId, [oppArt2.InstanceId]));

        Assert.Equal(3, bear.Counters[CounterType.PlusOnePlusOne]);
        Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Squirrel" && c.IsToken);
        Assert.Equal(Zone.Graveyard, oppArt2.CurrentZone);
    }

    [Fact]
    public void P21_Ygra_AllTwelveNonBasicLands_ShouldRespectOracleText()
    {
        var (engine, state) = CreateMain1();
        var p0 = state.Players[0];
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);

        // 1. Barren Moor: ETB tapped + Cycling {B}
        var moor = state.CreateCardInstance(Land("Barren Moor", "This land enters tapped.\n{T}: Add {B}.\nCycling {B}"), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, moor.InstanceId));
        Assert.True(moor.IsTapped);
        var moor2 = state.CreateCardInstance(Land("Barren Moor", "This land enters tapped.\n{T}: Add {B}.\nCycling {B}"), 0, Zone.Hand);
        p0.ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new ActivateHandAbilityAction(0, moor2.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, moor2.CurrentZone);

        // 2. Haunted Mire: Swamp/Forest tapped
        p0.BonusLandsThisTurn += 20;
        var mire = state.CreateCardInstance(Land("Haunted Mire", "This land enters tapped.", ["Swamp", "Forest"]), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, mire.InstanceId));
        Assert.True(mire.IsTapped);
        Assert.Contains(ManaColor.Black, ManaProductionRules.GetAvailableTapColors(state, mire));
        Assert.Contains(ManaColor.Green, ManaProductionRules.GetAvailableTapColors(state, mire));

        // 3. Overgrown Tomb: Shockland (tapped vs pay 2 life)
        var tombDef = Land("Overgrown Tomb", "As this land enters, you may pay 2 life. If you don't, it enters tapped.", ["Swamp", "Forest"]);
        var tomb1 = state.CreateCardInstance(tombDef, 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, tomb1.InstanceId, PayLifeToEnterUntapped: false));
        Assert.True(tomb1.IsTapped);
        var lifeBeforeShock = p0.Life;
        var tomb2 = state.CreateCardInstance(tombDef, 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, tomb2.InstanceId, PayLifeToEnterUntapped: true));
        Assert.False(tomb2.IsTapped);
        Assert.Equal(lifeBeforeShock - 2, p0.Life);

        // 4. Jungle Hollow: ETB tapped + 1 life
        var lifeBeforeHollow = p0.Life;
        var hollow = state.CreateCardInstance(Land("Jungle Hollow", "This land enters tapped.\nWhen this land enters, you gain 1 life.\n{T}: Add {B} or {G}."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, hollow.InstanceId));
        ResolveTopOfStack(engine);
        Assert.True(hollow.IsTapped);
        Assert.Equal(lifeBeforeHollow + 1, p0.Life);

        // 5. Temple of Malady: ETB tapped + Scry 1
        var temple = state.CreateCardInstance(Land("Temple of Malady", "This land enters tapped.\nWhen this land enters, scry 1.\n{T}: Add {B} or {G}."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, temple.InstanceId));
        ResolveTopOfStack(engine);
        Assert.True(temple.IsTapped);
        Run(engine, new ResolveCardChoiceAction(0, Assert.Single(state.PendingCardChoices).ChoiceId, []));

        // 6. Llanowar Wastes: {C} free, {B}/{G} 1 damage
        var wastes = state.CreateCardInstance(Land("Llanowar Wastes", "{T}: Add {C}.\n{T}: Add {B} or {G}. This land deals 1 damage to you."), 0, Zone.Battlefield);
        var lifeBeforeWastes = p0.Life;
        Run(engine, new TapPermanentForManaAction(0, wastes.InstanceId, ManaColor.Colorless));
        Assert.Equal(lifeBeforeWastes, p0.Life);
        wastes.IsTapped = false;
        Run(engine, new TapPermanentForManaAction(0, wastes.InstanceId, ManaColor.Green));
        Assert.Equal(lifeBeforeWastes - 1, p0.Life);

        // 7. Necroblossom Snarl, Woodland Cemetery & Tainted Wood (check with and without Swamp/Forest)
        var (e2, s2) = CreateMain1();
        s2.Players[0].BonusLandsThisTurn += 5;
        var snarlDef = Land("Necroblossom Snarl", "As this land enters, you may reveal a Swamp or Forest card from your hand. If you don't, this land enters tapped.\n{T}: Add {B} or {G}.");
        var snarlTapped = s2.CreateCardInstance(snarlDef, 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, snarlTapped.InstanceId));
        Assert.True(snarlTapped.IsTapped);
        s2.CreateCardInstance(Swamp(), 0, Zone.Hand);
        var snarlUntapped = s2.CreateCardInstance(snarlDef, 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, snarlUntapped.InstanceId));
        Assert.False(snarlUntapped.IsTapped);

        var cemDef = Land("Woodland Cemetery", "This land enters tapped unless you control a Swamp or a Forest.\n{T}: Add {B} or {G}.");
        var cem1 = s2.CreateCardInstance(cemDef, 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, cem1.InstanceId));
        Assert.True(cem1.IsTapped);
        var tainted = s2.CreateCardInstance(Land("Tainted Wood", "{T}: Add {C}.\n{T}: Add {B} or {G}. Activate only if you control a Swamp."), 0, Zone.Battlefield);
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(s2, tainted));
        s2.CreateCardInstance(Swamp(), 0, Zone.Battlefield);
        var cem2 = s2.CreateCardInstance(cemDef, 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, cem2.InstanceId));
        Assert.False(cem2.IsTapped);
        Assert.Contains(ManaColor.Green, ManaProductionRules.GetAvailableTapColors(s2, tainted));

        // 9. Grim Backwoods: {2}{B}{G}, {T}, Sac creature: Draw 1
        var backwoods = state.CreateCardInstance(Land("Grim Backwoods", "{T}: Add {C}.\n{2}{B}{G}, {T}, Sacrifice a creature: Draw a card."), 0, Zone.Battlefield);
        var fodder = state.CreateCardInstance(Card("Saproling", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        p0.ManaPool.Add(ManaColor.Black, 2);
        p0.ManaPool.Add(ManaColor.Green, 2);
        var handBefore = p0.Hand.Count;
        Run(engine, new ActivateAbilityAction(0, backwoods.InstanceId, 0, CostCardIds: [fodder.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(handBefore + 1, p0.Hand.Count);

        // 10. Oran-Rief, the Vastwood: +1/+1 on green creatures entered this turn
        var oran = state.CreateCardInstance(Land("Oran-Rief, the Vastwood", "This land enters tapped.\n{T}: Add {G}."), 0, Zone.Battlefield);
        var greenNew = state.CreateCardInstance(Card("Green Cub", "{1}{G}", ["Creature"], "2", "2") with { Colors = ["G"] }, 0, Zone.Battlefield);
        greenNew.EnteredBattlefieldTurnNumber = state.TurnNumber;
        var greenOld = state.CreateCardInstance(Card("Old Cub", "{1}{G}", ["Creature"], "2", "2") with { Colors = ["G"] }, 0, Zone.Battlefield);
        greenOld.EnteredBattlefieldTurnNumber = state.TurnNumber - 1;
        Run(engine, new ActivateAbilityAction(0, oran.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(1, greenNew.Counters[CounterType.PlusOnePlusOne]);
        Assert.False(greenOld.Counters.ContainsKey(CounterType.PlusOnePlusOne));

        // 11. The Shire: tapped unless legendary creature + {1}{G}, {T}, Tap creature: Food
        var shireDef = Land("The Shire", "The Shire enters tapped unless you control a legendary creature.\n{T}: Add {G}.");
        var shire1 = state.CreateCardInstance(shireDef, 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, shire1.InstanceId));
        Assert.True(shire1.IsTapped);
        var legend = state.CreateCardInstance(Card("Legend", "{G}", ["Creature"], "1", "1") with { Supertypes = ["Legendary"] }, 0, Zone.Battlefield);
        var shire2 = state.CreateCardInstance(shireDef, 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, shire2.InstanceId));
        Assert.False(shire2.IsTapped);
        p0.ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new ActivateAbilityAction(0, shire2.InstanceId, 0, CostCardIds: [legend.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(legend.IsTapped);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Food");
    }

    [Fact]
    public void P21_Ygra_AltarOfDementia_Gyome_NightOfSweets_Necropotence_And_Frugivore_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        for (var i = 0; i < 5; i++) state.CreateCardInstance(TestCards.Forest(), 1, Zone.Library);
        for (var i = 0; i < 4; i++) state.CreateCardInstance(Swamp(), 0, Zone.Library);

        var altar = state.CreateCardInstance(Card("Altar of Dementia", "{2}", ["Artifact"]), 0, Zone.Battlefield);
        var fatty = state.CreateCardInstance(Card("Fatty", "{3}{G}", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, altar.InstanceId, 0, [1], CostCardIds: [fatty.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(4, state.Players[1].Graveyard.Count);

        var gyome = state.CreateCardInstance(Card("Gyome, Master Chef", "{2}{B}{G}", ["Creature"], "5", "3"), 0, Zone.Battlefield);
        var night = state.CreateCardInstance(Card("Night of the Sweets' Revenge", "{3}{G}", ["Enchantment"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, night.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) ResolveTopOfStack(engine);
        var food = state.Battlefield.Select(state.GetCard).Single(c => c.Definition.Name == "Food");
        Assert.Contains(ManaColor.Green, ManaProductionRules.GetAvailableTapColors(state, food));

        var frugivore = state.CreateCardInstance(Card("Insatiable Frugivore", "{3}{B}", ["Creature"], "3", "3"), 0, Zone.Hand);
        for (var i = 0; i < 3; i++) state.CreateCardInstance(Swamp(), 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(engine, new CastSpellAction(0, frugivore.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var repeat = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, repeat.ChoiceId, 0));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var foods = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Food").ToArray();
        Assert.True(foods.Length >= 3);
        state.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(engine, new ActivateAbilityAction(0, frugivore.InstanceId, 0, CostCardIds: [foods[0].InstanceId, foods[1].InstanceId], XValue: 2));
        ResolveTopOfStack(engine);
        Assert.Equal(2, gyome.UntilEndOfTurnPowerBonus);
        Assert.Contains("Menace", gyome.UntilEndOfTurnKeywords);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new ActivateAbilityAction(0, gyome.InstanceId, 0, [frugivore.InstanceId], CostCardIds: [foods[2].InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(frugivore.IsTapped);
        Assert.Contains("Indestructible", frugivore.UntilEndOfTurnKeywords);

        var necro = state.CreateCardInstance(Card("Necropotence", "{B}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, necro.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Single(state.Players[0].NecropotenceExiledCardIds);
        AdvanceToStep(engine, TurnStep.EndStep);
        while (state.Stack.Count > 0 && !state.HasPendingDecision) ResolveTopOfStack(engine);
        Assert.Empty(state.Players[0].NecropotenceExiledCardIds);
        Assert.True(state.Players[0].Hand.Count >= 1);
        var handBeforeNextTurn = state.Players[0].Hand.Count;
        AdvanceToTurnStep(engine, state.TurnNumber + 2, TurnStep.Main1);
        Assert.Equal(handBeforeNextTurn, state.Players[0].Hand.Count);
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return (engine, state);
    }

    private static CardDefinition Land(string name, string oracleText, string[]? subtypes = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name,
        Types = ["Land"],
        Subtypes = subtypes ?? [],
        OracleText = oracleText
    };

    private static CardDefinition Swamp() => new()
    {
        OracleId = "swamp-ygra", ScryfallId = "swamp-ygra", Name = "Swamp",
        Supertypes = ["Basic"], Types = ["Land"], Subtypes = ["Swamp"]
    };

    private static CardDefinition Card(string name, string cost, string[] types, string? p = null, string? t = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name,
        ManaCost = cost,
        Types = types,
        Subtypes = types.Contains("Land") ? [name] : [],
        BasePower = p,
        BaseToughness = t
    };
}
