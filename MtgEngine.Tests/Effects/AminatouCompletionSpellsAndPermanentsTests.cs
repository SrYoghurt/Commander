using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: Pruebas de cierre para las 25 cartas no tierra restantes de Aminatou_control_B3.txt.
/// </summary>
public sealed class AminatouCompletionSpellsAndPermanentsTests
{
    [Fact]
    public void P21_Aminatou_Spells_AngelsGrace_IntoTheFloodMaw_OrimsChant_Pact_Pull_Stifle_Trickbind_ShouldWork()
    {
        // Angel's Grace: Split Second + clamps damage to 1 + can't lose this turn
        var (engine, state) = CreateMain1();
        state.Players[0].Life = 3;
        var grace = state.CreateCardInstance(Card("Angel's Grace", "{W}", ["Instant"], oracle: "Split second"), 0, Zone.Hand);
        var bolt = state.CreateCardInstance(Card("Lightning Bolt", "{R}", ["Instant"]), 1, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, grace.InstanceId));
        Run(engine, new PassPriorityAction(0));
        AssertRejected(engine, new CastSpellAction(1, bolt.InstanceId, [0]), ActionErrorCode.CastRestrictionNotMet);
        ResolveTopOfStack(engine);
        Run(engine, new PassPriorityAction(0));
        Run(engine, new CastSpellAction(1, bolt.InstanceId, [0]));
        ResolveTopOfStack(engine);
        Assert.Equal(1, state.Players[0].Life);
        Assert.False(state.Players[0].HasLost);

        // Into the Flood Maw: normal bounces opponent creature; Gift creates tapped Fish and bounces nonland permanent
        var oppArt = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 1, Zone.Battlefield);
        var flood = state.CreateCardInstance(Card("Into the Flood Maw", "{U}", ["Instant"], oracle: "Gift a tapped Fish"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        AssertRejected(engine, new CastSpellAction(0, flood.InstanceId, [oppArt.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, flood.InstanceId, [oppArt.InstanceId], CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, oppArt.CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).ControllerId == 1 && state.GetCard(id).Definition.Name == "Fish" && state.GetCard(id).IsTapped);

        // Orim's Chant: prevents target player casting spells + Kicker stops attacks
        var chant = state.CreateCardInstance(Card("Orim's Chant", "{W}", ["Instant"], oracle: "Kicker {W}"), 0, Zone.Hand);
        var bear = state.CreateCardInstance(Card("Bear", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        Run(engine, new CastSpellAction(0, chant.InstanceId, [1], CastOption: CastOptionKind.Kicker, KickerCount: 1));
        ResolveTopOfStack(engine);
        Assert.True(state.Players[1].CantCastSpellsThisTurn);
        Assert.True(state.CreaturesCantAttackThisTurn);
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        AssertRejected(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [bear.InstanceId] = 1 }), ActionErrorCode.InvalidAttackDeclaration);

        // Pull from Eternity: exiled card to owner's graveyard
        var (e2, s2) = CreateMain1();
        var exiled = s2.CreateCardInstance(Card("Exiled Gem", "{2}", ["Artifact"]), 0, Zone.Exile);
        var pull = s2.CreateCardInstance(Card("Pull from Eternity", "{W}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.White, 1);
        Run(e2, new CastSpellAction(0, pull.InstanceId, [exiled.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal(Zone.Graveyard, exiled.CurrentZone);

        // Stifle & Trickbind: counter activated ability; Trickbind also locks that permanent's activated abilities this turn
        var top = s2.CreateCardInstance(Card("Sensei's Divining Top", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        var stifle = s2.CreateCardInstance(Card("Stifle", "{U}", ["Instant"]), 1, Zone.Hand);
        var trickbind = s2.CreateCardInstance(Card("Trickbind", "{1}{U}", ["Instant"], oracle: "Split second"), 1, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        s2.Players[1].ManaPool.Add(ManaColor.Blue, 3);
        Run(e2, new ActivateAbilityAction(0, top.InstanceId, 0));
        var ab1 = s2.Stack[^1].StackItemId;
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, stifle.InstanceId, [ab1]));
        PassUntil(e2, s => s.Stack.Count == 0, "Stifle resuelve");
        Run(e2, new ActivateAbilityAction(0, top.InstanceId, 0));
        var ab2 = s2.Stack[^1].StackItemId;
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, trickbind.InstanceId, [ab2]));
        PassUntil(e2, s => s.Stack.Count == 0, "Trickbind resuelve");
        AssertRejected(e2, new ActivateAbilityAction(0, top.InstanceId, 0), ActionErrorCode.InvalidAbilityActivation);

        // Pact of Negation: {0} counters spell; next upkeep loses if unpaid
        var spell = s2.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        var pact = s2.CreateCardInstance(Card("Pact of Negation", "{0}", ["Instant"]), 1, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(e2, new CastSpellAction(0, spell.InstanceId));
        var spId = s2.Stack[^1].StackItemId;
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, pact.InstanceId, [spId]));
        PassUntil(e2, s => s.Stack.Count == 0, "Pact of Negation contrarresta");
        Assert.Equal(1, s2.Players[1].PendingPactOfNegationTriggers);
        AdvanceToTurnStep(e2, 2, TurnStep.Upkeep);
        Assert.True(s2.Players[1].HasLost);
    }

    [Fact]
    public void P21_Aminatou_StaticAndEtbPermanents_ShouldWork()
    {
        // Aven Mindcensor restricts opponent search to top 4 cards
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Card("Aven Mindcensor", "{2}{W}", ["Creature"], "2", "1"), 1, Zone.Battlefield);
        state.Players[0].Library.Clear();
        var bottom = state.CreateCardInstance(Card("Bottom Target", "{1}", ["Artifact"]), 0, Zone.Library);
        for (var i = 0; i < 4; i++)
            state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var tutor = state.CreateCardInstance(Card("Demonic Tutor", "{1}{B}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, tutor.InstanceId));
        ResolveTopOfStack(engine);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.DoesNotContain(bottom.InstanceId, search.EligibleCardInstanceIds);
        Assert.Equal(4, search.EligibleCardInstanceIds.Count);
        Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [search.EligibleCardInstanceIds[0]]));

        // Elesh Norn, Mother of Machines: doubles own ETB and suppresses opponent ETB
        state.CreateCardInstance(Card("Elesh Norn, Mother of Machines", "{4}{W}", ["Creature"], "4", "7"), 0, Zone.Battlefield);
        var ownStrix = state.CreateCardInstance(Card("Baleful Strix", "{U}{B}", ["Artifact", "Creature"], "1", "1"), 0, Zone.Hand);
        var handBefore = state.Players[0].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, ownStrix.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count); // -1 cast + 2 draws

        // Nowhere to Run: ignores Hexproof + suppresses Ward + ETB -3/-3
        var hexWard = state.CreateCardInstance(
            Card("Ward Hex Bear", "{2}{G}", ["Creature"], "3", "3", oracle: "Hexproof\nWard {2}", keywords: ["Hexproof", "Ward"]),
            1, Zone.Battlefield);
        var nowhere = state.CreateCardInstance(Card("Nowhere to Run", "{1}{B}", ["Enchantment"], oracle: "Flash"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, nowhere.InstanceId));
        DrainStackAndChoices(engine, state, hexWard.InstanceId);
        Assert.Equal(Zone.Graveyard, hexWard.CurrentZone);

        // Archaeomancer, Sister Hospitaller, Venser, Angel of the Ruins, Eldrazi Displacer
        var (e2, s2) = CreateMain1();
        var gyInstant = s2.CreateCardInstance(Card("Opt", "{U}", ["Instant"]), 0, Zone.Graveyard);
        var arch = s2.CreateCardInstance(Card("Archaeomancer", "{2}{U}{U}", ["Creature"], "1", "2"), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Blue, 4);
        Run(e2, new CastSpellAction(0, arch.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Hand, gyInstant.CurrentZone);

        var deadCreature = s2.CreateCardInstance(Card("Big Angel", "{4}{W}", ["Creature"], "4", "4") with { ManaValue = 5 }, 0, Zone.Graveyard);
        var sister = s2.CreateCardInstance(Card("Sister Hospitaller", "{4}{W}{B}", ["Creature"], "3", "2"), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.White, 5);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 1);
        var lifeBefore = s2.Players[0].Life;
        Run(e2, new CastSpellAction(0, sister.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Battlefield, deadCreature.CurrentZone);
        Assert.Equal(lifeBefore + 5, s2.Players[0].Life);

        // Venser bounces a spell on the stack
        var oppSpell = s2.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        var venser = s2.CreateCardInstance(Card("Venser, Shaper Savant", "{2}{U}{U}", ["Creature"], "2", "2", keywords: ["Flash"]), 1, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        s2.Players[1].ManaPool.Add(ManaColor.Blue, 4);
        Run(e2, new CastSpellAction(0, oppSpell.InstanceId));
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, venser.InstanceId));
        DrainStackAndChoices(e2, s2, oppSpell.InstanceId);
        Assert.Equal(Zone.Hand, oppSpell.CurrentZone);

        // Angel of the Ruins: ETB exiles up to 2 artifacts/enchantments + Plainscycling
        var art1 = s2.CreateCardInstance(Card("Artifact A", "{1}", ["Artifact"]), 1, Zone.Battlefield);
        var enc1 = s2.CreateCardInstance(Card("Enchantment B", "{1}", ["Enchantment"]), 1, Zone.Battlefield);
        var angel = s2.CreateCardInstance(Card("Angel of the Ruins", "{5}{W}{W}", ["Artifact", "Creature"], "5", "7", oracle: "Flying\nPlainscycling {2}"), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.White, 7);
        Run(e2, new CastSpellAction(0, angel.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var exChoice = Assert.Single(s2.PendingCardChoices);
        Run(e2, new ResolveCardChoiceAction(0, exChoice.ChoiceId, [art1.InstanceId, enc1.InstanceId]));
        Assert.Equal(Zone.Exile, art1.CurrentZone);
        Assert.Equal(Zone.Exile, enc1.CurrentZone);

        // Eldrazi Displacer flickers another creature tapped
        var displacer = s2.CreateCardInstance(Card("Eldrazi Displacer", "{2}{W}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        AssertRejected(e2, new ActivateAbilityAction(0, displacer.InstanceId, 0, [displacer.InstanceId]), ActionErrorCode.InvalidAbilityActivation);
        Run(e2, new ActivateAbilityAction(0, displacer.InstanceId, 0, [deadCreature.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal(Zone.Battlefield, deadCreature.CurrentZone);
        Assert.True(deadCreature.IsTapped);

        // Jin-Gitaxias, Core Augur + Nezahal, Primal Tide
        var (e3, s3) = CreateMain1();
        for (var i = 0; i < 12; i++) s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        s3.CreateCardInstance(Card("Jin-Gitaxias, Core Augur", "{8}{U}{U}", ["Creature"], "5", "4"), 0, Zone.Battlefield);
        var nezahal = s3.CreateCardInstance(Card("Nezahal, Primal Tide", "{5}{U}{U}", ["Creature"], "7", "7", oracle: "This spell can't be countered."), 0, Zone.Battlefield);
        Assert.Equal(0, AminatouPermanentRules.GetEffectiveMaxHandSize(s3, 1));
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(s3, 0));
        var d1 = s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var d2 = s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var d3 = s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        Run(e3, new ActivateAbilityAction(0, nezahal.InstanceId, 0, CostCardIds: [d1.InstanceId, d2.InstanceId, d3.InstanceId]));
        ResolveTopOfStack(e3);
        Assert.Equal(Zone.Exile, nezahal.CurrentZone);
        AdvanceToStep(e3, TurnStep.EndStep);
        DrainStackAndChoices(e3, s3);
        Assert.Equal(Zone.Battlefield, nezahal.CurrentZone);
        Assert.True(nezahal.IsTapped);
        Assert.True(s3.Players[0].Hand.Count >= 7);
    }

    [Fact]
    public void P21_Aminatou_Oculus_Airbender_Malcolm_Overlord_PsychicFrog_Raffine_Bahamut_And_VoiceOfVictory_ShouldWork()
    {
        // Abhorrent Oculus: exile 6 from gy to cast + opponent upkeep Manifest Dread + turn face up
        var (engine, state) = CreateMain1();
        var gy6 = Enumerable.Range(0, 6).Select(i => state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard).InstanceId).ToArray();
        var oculus = state.CreateCardInstance(Card("Abhorrent Oculus", "{2}{U}", ["Creature"], "5", "5"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        AssertRejected(engine, new CastSpellAction(0, oculus.InstanceId), ActionErrorCode.InvalidAdditionalCost);
        Run(engine, new CastSpellAction(0, oculus.InstanceId, AdditionalCostCardIds: gy6));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, oculus.CurrentZone);

        var manifestCreature = state.CreateCardInstance(Card("Hidden Bear", "{1}{G}", ["Creature"], "3", "3"), 0, Zone.Library);
        var manifestOther = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        AdvanceToTurnStep(engine, 2, TurnStep.Upkeep);
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var mdChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, mdChoice.ChoiceId, [manifestCreature.InstanceId]));
        Assert.True(manifestCreature.IsFaceDownManifest);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, manifestCreature));
        Assert.Equal(Zone.Graveyard, manifestOther.CurrentZone);
        var flipAbility = ActivatedAbilityRegistry.GetAbilities(state, manifestCreature).Single(a => a.Label.Contains("Voltear"));
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new PassPriorityAction(1));
        Run(engine, new ActivateAbilityAction(0, manifestCreature.InstanceId, flipAbility.Index));
        ResolveTopOfStack(engine);
        Assert.False(manifestCreature.IsFaceDownManifest);
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, manifestCreature));

        // Airbender Ascension: Airbend creature -> cast for {2}, +Quest counter, End Step flicker at 4+ Quest
        var (e2, s2) = CreateMain1();
        var bear = s2.CreateCardInstance(Card("Expensive Bear", "{4}{W}{W}", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        var asc = s2.CreateCardInstance(Card("Airbender Ascension", "{1}{W}", ["Enchantment"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.White, 2);
        Run(e2, new CastSpellAction(0, asc.InstanceId));
        DrainStackAndChoices(e2, s2, bear.InstanceId);
        Assert.Equal(Zone.Exile, bear.CurrentZone);
        Assert.Equal("{2}", bear.ExilePlayPermission?.AlternativeManaCost);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(e2, new CastSpellAction(0, bear.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);
        Assert.Equal(1, asc.Counters[CounterType.Quest]);
        asc.Counters[CounterType.Quest] = 4;
        AdvanceToStep(e2, TurnStep.EndStep);
        DrainStackAndChoices(e2, s2, bear.InstanceId);
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);

        // Overlord of the Floodpits (Impending 4), Psychic Frog, Malcolm, Raffine, Voice of Victory, Summon: Bahamut
        var (e3, s3) = CreateMain1();
        for (var i = 0; i < 8; i++) s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var overlord = s3.CreateCardInstance(Card("Overlord of the Floodpits", "{3}{U}{U}", ["Enchantment", "Creature"], "5", "3",
            oracle: "Impending 4—{1}{U}{U}"), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        Run(e3, new CastSpellAction(0, overlord.InstanceId, CastOption: CastOptionKind.Impending));
        while (s3.Stack.Count > 0 && !s3.HasPendingDecision) PassPriority(e3);
        Assert.False(CardCharacteristicEvaluator.IsCreature(s3, overlord));
        var ovDiscard = Assert.Single(s3.PendingCardChoices);
        Run(e3, new ResolveCardChoiceAction(0, ovDiscard.ChoiceId, [ovDiscard.EligibleCardInstanceIds[0]]));

        // Psychic Frog: discard -> +1/+1, exile 3 from gy -> Flying
        var frog = s3.CreateCardInstance(Card("Psychic Frog", "{U}{B}", ["Creature"], "1", "2"), 0, Zone.Battlefield);
        var handCard = s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var gy3 = Enumerable.Range(0, 3).Select(_ => s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard).InstanceId).ToArray();
        Run(e3, new ActivateAbilityAction(0, frog.InstanceId, 0, CostCardIds: [handCard.InstanceId]));
        ResolveTopOfStack(e3);
        Assert.Equal(1, frog.Counters[CounterType.PlusOnePlusOne]);
        Run(e3, new ActivateAbilityAction(0, frog.InstanceId, 1, CostCardIds: gy3));
        ResolveTopOfStack(e3);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s3, frog, "Flying"));

        // Voice of Victory blocks opponent spells on own turn + Mobilize 2 + Raffine Connive + Malcolm Chorus 4
        var voice = s3.CreateCardInstance(Card("Voice of Victory", "{1}{W}", ["Creature"], "1", "3"), 0, Zone.Battlefield);
        var raffine = s3.CreateCardInstance(Card("Raffine, Scheming Seer", "{W}{U}{B}", ["Creature"], "1", "4"), 0, Zone.Battlefield);
        var malcolm = s3.CreateCardInstance(Card("Malcolm, Alluring Scoundrel", "{1}{U}", ["Creature"], "2", "1"), 0, Zone.Battlefield);
        malcolm.Counters[CounterType.Chorus] = 3;
        var oppInstant = s3.CreateCardInstance(Card("Opt", "{U}", ["Instant"]), 1, Zone.Hand);
        s3.Players[1].ManaPool.Add(ManaColor.Blue, 1);
        Run(e3, new PassPriorityAction(0));
        AssertRejected(e3, new CastSpellAction(1, oppInstant.InstanceId), ActionErrorCode.CastRestrictionNotMet);
        Run(e3, new PassPriorityAction(1));

        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [voice.InstanceId] = 1, [malcolm.InstanceId] = 1 }));
        DrainStackAndChoices(e3, s3, voice.InstanceId);
        Assert.Equal(2, s3.Battlefield.Count(id => s3.GetCard(id).Definition.Name == "Warrior"));
        var freeSpell = s3.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        AdvanceToStep(e3, TurnStep.CombatDamage);
        // Malcolm trigger draws & asks discard; discard freeSpell -> option to cast free!
        while (s3.Stack.Count > 0 && !s3.HasPendingDecision) PassPriority(e3);
        var malcolmDisc = Assert.Single(s3.PendingCardChoices);
        Run(e3, new ResolveCardChoiceAction(0, malcolmDisc.ChoiceId, [freeSpell.InstanceId]));
        var freeOpt = Assert.Single(s3.PendingOptionChoices);
        Run(e3, new ResolveOptionChoiceAction(0, freeOpt.ChoiceId, 0));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(Zone.Battlefield, freeSpell.CurrentZone);
        AdvanceToStep(e3, TurnStep.EndStep);
        Assert.DoesNotContain(s3.Battlefield, id => s3.GetCard(id).Definition.Name == "Warrior");

        // Summon: Bahamut Saga chapters I..IV
        var (e4, s4) = CreateMain1();
        for (var i = 0; i < 6; i++) s4.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var oppTarget1 = s4.CreateCardInstance(Card("Target 1", "{2}", ["Artifact"]), 1, Zone.Battlefield);
        s4.CreateCardInstance(Card("Big Rock", "{5}", ["Artifact"]) with { ManaValue = 5 }, 0, Zone.Battlefield);
        var bahamut = s4.CreateCardInstance(Card("Summon: Bahamut", "{9}", ["Enchantment", "Creature"], "9", "9") with { Subtypes = ["Saga", "Dragon"] }, 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Colorless, 9);
        Run(e4, new CastSpellAction(0, bahamut.InstanceId));
        DrainStackAndChoices(e4, s4, oppTarget1.InstanceId);
        Assert.Equal(Zone.Graveyard, oppTarget1.CurrentZone);
        Assert.Equal(1, bahamut.Counters[CounterType.Lore]);
        bahamut.Counters[CounterType.Lore] = 3;
        var oppLifeBefore = s4.Players[1].Life;
        AdvanceToTurnStep(e4, 3, TurnStep.Main1);
        DrainStackAndChoices(e4, s4);
        Assert.Equal(oppLifeBefore - 5, s4.Players[1].Life);
        Assert.Equal(Zone.Graveyard, bahamut.CurrentZone);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state, int? preferredTargetId = null)
    {
        for (var guard = 0; guard < 40 && (state.Stack.Count > 0 || state.HasPendingDecision); guard++)
        {
            if (state.PendingTargetChoices.Count > 0)
            {
                var tc = state.PendingTargetChoices[0];
                var pick = preferredTargetId is int pref && tc.EligibleCardIds.Contains(pref) ? pref : tc.EligibleCardIds[0];
                Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, pick, false));
                continue;
            }
            if (state.PendingCardChoices.Count > 0)
            {
                var cc = state.PendingCardChoices[0];
                var picks = cc.EligibleCardInstanceIds.Take(cc.MinSelect).ToArray();
                Run(engine, new ResolveCardChoiceAction(cc.PlayerId, cc.ChoiceId, picks));
                continue;
            }
            if (state.Stack.Count > 0) PassPriority(engine);
        }
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        for (var i = 0; i < 6; i++)
        {
            state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
            state.CreateCardInstance(TestCards.Forest(), 1, Zone.Library);
        }
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return (engine, state);
    }

    private static CardDefinition Card(
        string name, string cost, string[] types, string? p = null, string? t = null,
        string oracle = "", string[]? keywords = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, Types = types, BasePower = p, BaseToughness = t,
        OracleText = oracle, Keywords = keywords ?? []
    };
}
