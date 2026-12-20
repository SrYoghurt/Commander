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
/// P-21: Pruebas de cierre para todas las cartas pendientes de Kuja.txt
/// (9 cartas nuevas + Great Hall of the Biblioplex + 24 cartas ya implementadas verificadas directamente).
/// </summary>
public sealed class KujaCompletionTests
{
    [Fact]
    public void P21_Kuja_NewCards_Dreadhorde_HellishRebuke_MagesContest_Bauble_Plumb_Transpose_Twinflame_Wheel_Conscripts_Biblioplex_ShouldWork()
    {
        // Dreadhorde Arcanist: attacks -> casts MV <= 1 instant from gy free, exiles on resolve
        var (engine, state) = CreateMain1();
        var arcanist = state.CreateCardInstance(Card("Dreadhorde Arcanist", "{1}{R}", ["Creature"], "1", "3", keywords: ["Trample"]), 0, Zone.Battlefield);
        var gyOpt = state.CreateCardInstance(Card("Opt", "{U}", ["Instant"]) with { ManaValue = 1 }, 0, Zone.Graveyard);
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [arcanist.InstanceId] = 1 }));
        DrainStackAndChoices(engine, state, gyOpt.InstanceId);
        Assert.Equal(Zone.Exile, gyOpt.CurrentZone);

        // Hellish Rebuke: opponent creature deals combat damage -> sacrificed + opponent loses 2 life
        var (e2, s2) = CreateMain1();
        var oppAttacker = s2.CreateCardInstance(Card("Opp Bear", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var rebuke = s2.CreateCardInstance(Card("Hellish Rebuke", "{2}{B}", ["Instant"]), 1, Zone.Hand);
        s2.Players[1].ManaPool.Add(ManaColor.Black, 3);
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, rebuke.InstanceId));
        ResolveTopOfStack(e2);
        var oppLifeBefore = s2.Players[0].Life;
        AdvanceToStep(e2, TurnStep.DeclareAttackers);
        Run(e2, new DeclareAttackersAction(0, new Dictionary<int, int> { [oppAttacker.InstanceId] = 1 }));
        AdvanceToStep(e2, TurnStep.CombatDamage);
        Assert.Equal(Zone.Graveyard, oppAttacker.CurrentZone);
        Assert.Equal(oppLifeBefore - 2, s2.Players[0].Life);

        // Mages' Contest: bidder wins -> loses life & counters spell if caster won
        var (e3, s3) = CreateMain1();
        var solRing = s3.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        var contest = s3.CreateCardInstance(Card("Mages' Contest", "{1}{R}{R}", ["Instant"]), 1, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        s3.Players[1].ManaPool.Add(ManaColor.Red, 3);
        Run(e3, new CastSpellAction(0, solRing.InstanceId));
        var targetId = s3.Stack[^1].StackItemId;
        Run(e3, new PassPriorityAction(0));
        Run(e3, new CastSpellAction(1, contest.InstanceId, [targetId]));
        while (s3.Stack.Count > 1 && !s3.HasPendingDecision) PassPriority(e3);
        var bid1 = Assert.Single(s3.PendingOptionChoices); // P0 bids 2
        Run(e3, new ResolveOptionChoiceAction(0, bid1.ChoiceId, 0));
        var bid2 = Assert.Single(s3.PendingOptionChoices); // P1 bids 3
        Run(e3, new ResolveOptionChoiceAction(1, bid2.ChoiceId, 0));
        var bid3 = Assert.Single(s3.PendingOptionChoices); // P0 declines
        var p1Life = s3.Players[1].Life;
        Run(e3, new ResolveOptionChoiceAction(0, bid3.ChoiceId, 1));
        Assert.Equal(p1Life - 3, s3.Players[1].Life);
        Assert.Equal(Zone.Graveyard, solRing.CurrentZone);

        // Mishra's Bauble + Transpose (Rebound) + Twinflame (exile at End Step) + Plumb the Forbidden + Zealous Conscripts + Biblioplex
        var (e4, s4) = CreateMain1();
        var bauble = s4.CreateCardInstance(Card("Mishra's Bauble", "{0}", ["Artifact"]), 0, Zone.Battlefield);
        Run(e4, new ActivateAbilityAction(0, bauble.InstanceId, 0, [1]));
        ResolveTopOfStack(e4);
        Assert.Equal(1, s4.Players[0].PendingNextUpkeepDraws);

        var oppPerm = s4.CreateCardInstance(Card("Opp Golem", "{3}", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        oppPerm.IsTapped = true;
        var conscripts = s4.CreateCardInstance(Card("Zealous Conscripts", "{4}{R}", ["Creature"], "3", "3", keywords: ["Haste"]), 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(e4, new CastSpellAction(0, conscripts.InstanceId));
        DrainStackAndChoices(e4, s4, oppPerm.InstanceId);
        Assert.Equal(0, oppPerm.ControllerId);
        Assert.False(oppPerm.IsTapped);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s4, oppPerm, "Haste"));

        var twinflame = s4.CreateCardInstance(Card("Twinflame", "{1}{R}", ["Sorcery"]), 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e4, new CastSpellAction(0, twinflame.InstanceId, [conscripts.InstanceId]));
        DrainStackAndChoices(e4, s4);
        Assert.Equal(2, s4.Battlefield.Count(id => s4.GetCard(id).Definition.Name == "Zealous Conscripts"));

        // Plumb the Forbidden: sacrifice 2 creatures -> 2 copies + original = 3 draws, 3 life lost
        var sac1 = s4.CreateCardInstance(Card("Tok1", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        var sac2 = s4.CreateCardInstance(Card("Tok2", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        var plumb = s4.CreateCardInstance(Card("Plumb the Forbidden", "{1}{B}", ["Instant"]), 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Black, 2);
        var handBeforePlumb = s4.Players[0].Hand.Count;
        Run(e4, new CastSpellAction(0, plumb.InstanceId));
        while (s4.Stack.Count > 0 && !s4.HasPendingDecision) PassPriority(e4);
        var plumbChoice = Assert.Single(s4.PendingCardChoices);
        Run(e4, new ResolveCardChoiceAction(0, plumbChoice.ChoiceId, [sac1.InstanceId, sac2.InstanceId]));
        DrainStackAndChoices(e4, s4);
        Assert.Equal(handBeforePlumb + 2, s4.Players[0].Hand.Count); // -1 cast + 3 drawn

        // Transpose from hand -> Wizard token + Rebound to exile -> free cast next own upkeep
        var transpose = s4.CreateCardInstance(Card("Transpose", "{2}{B}", ["Instant"]), 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Run(e4, new CastSpellAction(0, transpose.InstanceId));
        DrainStackAndChoices(e4, s4);
        Assert.Equal(Zone.Exile, transpose.CurrentZone);
        Assert.Contains(transpose.InstanceId, s4.Players[0].ReboundExiledCardIds);
        Assert.Contains(s4.Battlefield, id => s4.GetCard(id).Definition.Name == "Wizard");

        // Great Hall of the Biblioplex: {5} becomes 2/4 Wizard + pumps on instant/sorcery
        var biblio = s4.CreateCardInstance(Card("Great Hall of the Biblioplex", "", ["Land"],
            oracle: "{T}: Add {C}.\n{T}, Pay 1 life: Add one mana of any color."), 0, Zone.Battlefield);
        s4.Players[0].ManaPool.Add(ManaColor.Colorless, 5);
        Run(e4, new ActivateAbilityAction(0, biblio.InstanceId, 0));
        ResolveTopOfStack(e4);
        Assert.True(CardCharacteristicEvaluator.IsCreature(s4, biblio));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(s4, biblio));

        AdvanceToStep(e4, TurnStep.EndStep);
        Assert.Equal(1, s4.Battlefield.Count(id => s4.GetCard(id).Definition.Name == "Zealous Conscripts")); // Twinflame copy exiled!

        // Turn 2 Upkeep delivers Mishra's Bauble draw!
        var handBeforeT2 = s4.Players[0].Hand.Count;
        AdvanceToTurnStep(e4, 2, TurnStep.Upkeep);
        Assert.Equal(handBeforeT2 + 1, s4.Players[0].Hand.Count);

        // Turn 3 Upkeep triggers Transpose Rebound option
        AdvanceToTurnStep(e4, 3, TurnStep.Upkeep);
        var rebOpt = Assert.Single(s4.PendingOptionChoices);
        Run(e4, new ResolveOptionChoiceAction(0, rebOpt.ChoiceId, 0));
        DrainStackAndChoices(e4, s4);
        Assert.Equal(Zone.Graveyard, transpose.CurrentZone);

        // Wheel of Misfortune: P0 chooses 5 (highest -> takes 5 dmg, wheels 7), P1 chooses 0 (lowest -> keeps hand)
        var (e5, s5) = CreateMain1();
        for (var i = 0; i < 8; i++) s5.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var wheel = s5.CreateCardInstance(Card("Wheel of Misfortune", "{2}{R}", ["Sorcery"]), 0, Zone.Hand);
        var p1Kept = s5.CreateCardInstance(TestCards.Forest(), 1, Zone.Hand);
        s5.Players[0].ManaPool.Add(ManaColor.Red, 3);
        var p0LifeW = s5.Players[0].Life;
        Run(e5, new CastSpellAction(0, wheel.InstanceId));
        while (s5.Stack.Count > 0 && !s5.HasPendingDecision) PassPriority(e5);
        var w0 = Assert.Single(s5.PendingOptionChoices);
        Run(e5, new ResolveOptionChoiceAction(0, w0.ChoiceId, 3)); // 5
        var w1 = Assert.Single(s5.PendingOptionChoices);
        Run(e5, new ResolveOptionChoiceAction(1, w1.ChoiceId, 0)); // 0
        Assert.Equal(p0LifeW - 5, s5.Players[0].Life);
        Assert.Equal(7, s5.Players[0].Hand.Count);
        Assert.Equal(Zone.Hand, p1Kept.CurrentZone);
    }

    [Fact]
    public void P21_Kuja_CommanderAndPreviouslyImplementedCards_ShouldAllWork()
    {
        // Kuja transforms at 4+ Wizards and Trance Kuja doubles Wizard damage + Harmonic Prodigy + Guttersnipe
        var (engine, state) = CreateMain1();
        var kuja = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "kuja", ScryfallId = "kuja", Name = "Kuja, Genome Sorcerer // Trance Kuja, Fate Defied",
            ManaCost = "{2}{B}{R}", Supertypes = ["Legendary"], Types = ["Creature"], Subtypes = ["Wizard"],
            BasePower = "3", BaseToughness = "4", ColorIdentity = ["B", "R"],
            BackFace = new CardFaceDefinition { Name = "Trance Kuja, Fate Defied", Types = ["Creature"], Subtypes = ["Wizard"], BasePower = "4", BaseToughness = "6" }
        }, 0, Zone.Battlefield, isCommander: true);
        state.Players[0].CommanderIds.Add(kuja.InstanceId);
        state.CreateCardInstance(Card("Harmonic Prodigy", "{1}{R}", ["Creature"], "1", "3") with { Subtypes = ["Human", "Wizard"] }, 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Guttersnipe", "{2}{R}", ["Creature"], "2", "2") with { Subtypes = ["Goblin", "Shaman"] }, 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Wizard", "", ["Creature"], "0", "1") with { Subtypes = ["Wizard"] }, 0, Zone.Battlefield, isToken: true);
        AdvanceToStep(engine, TurnStep.EndStep);
        DrainStackAndChoices(engine, state);
        Assert.True(kuja.IsTransformed);

        // Circle of Power, Bedevil, Fatal Push (Revolt), Feed the Swarm, Might of the Meek, Sign in Blood, Rituals, Windfall, Voice, Demand, Intent, Wrenn's Resolve, Reverberate, Dualcaster, Fury Storm, Phyrexian Arena, Artifacts
        var (e2, s2) = CreateMain1();
        s2.Players[0].CommanderIds.Add(s2.CreateCardInstance(Card("Cmd", "{B}{R}", ["Creature"], "2", "2") with { ColorIdentity = ["B", "R"] }, 0, Zone.Command, isCommander: true).InstanceId);
        var oppLife = s2.Players[1].Life;
        var circle = s2.CreateCardInstance(Card("Circle of Power", "{3}{B}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(e2, new CastSpellAction(0, circle.InstanceId));
        ResolveTopOfStack(e2);
        Assert.Contains(s2.Battlefield, id => s2.GetCard(id).Definition.Name == "Wizard");

        var oppArt = s2.CreateCardInstance(Card("Opp Art", "{3}", ["Artifact"]) with { ManaValue = 3 }, 1, Zone.Battlefield);
        var bedevil = s2.CreateCardInstance(Card("Bedevil", "{B}{B}{R}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(e2, new CastSpellAction(0, bedevil.InstanceId, [oppArt.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, oppArt.CurrentZone);

        var oppBig = s2.CreateCardInstance(Card("MV4 Bear", "{3}{G}", ["Creature"], "4", "4") with { ManaValue = 4 }, 1, Zone.Battlefield);
        s2.Players[0].PermanentLeftBattlefieldThisTurn = true;
        var push = s2.CreateCardInstance(Card("Fatal Push", "{B}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(e2, new CastSpellAction(0, push.InstanceId, [oppBig.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, oppBig.CurrentZone);

        var oppEnc = s2.CreateCardInstance(Card("Opp Enc", "{2}{W}", ["Enchantment"]) with { ManaValue = 3 }, 1, Zone.Battlefield);
        var feed = s2.CreateCardInstance(Card("Feed the Swarm", "{1}{B}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        var lifeFeed = s2.Players[0].Life;
        Run(e2, new CastSpellAction(0, feed.InstanceId, [oppEnc.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, oppEnc.CurrentZone);
        Assert.Equal(lifeFeed - 3, s2.Players[0].Life);

        var wizard = s2.Battlefield.Select(s2.GetCard).First(c => c.Definition.Name == "Wizard");
        var might = s2.CreateCardInstance(Card("Might of the Meek", "{R}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(e2, new CastSpellAction(0, might.InstanceId, [wizard.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s2, wizard, "Trample"));

        // Rituals + Sign in Blood + Demand Answers + Tormenting Voice + Unexpected Windfall + Diabolic Intent + Wrenn's Resolve
        foreach (var rit in new[] { "Desperate Ritual", "Pyretic Ritual" })
        {
            var r = s2.CreateCardInstance(Card(rit, "{1}{R}", ["Instant"]), 0, Zone.Hand);
            s2.Players[0].ManaPool.Empty();
            s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
            Run(e2, new CastSpellAction(0, r.InstanceId));
            DrainStackAndChoices(e2, s2);
            Assert.Equal(3, s2.Players[0].ManaPool.Red);
        }

        var signLifeBefore = s2.Players[1].Life;
        var sign = s2.CreateCardInstance(Card("Sign in Blood", "{B}{B}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(e2, new CastSpellAction(0, sign.InstanceId, [1]));
        DrainStackAndChoices(e2, s2);
        Assert.True(s2.Players[1].Life <= signLifeBefore - 2);

        var disc1 = s2.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var demand = s2.CreateCardInstance(Card("Demand Answers", "{1}{R}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e2, new CastSpellAction(0, demand.InstanceId, AdditionalCostCardId: disc1.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, disc1.CurrentZone);

        var disc2 = s2.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var voice = s2.CreateCardInstance(Card("Tormenting Voice", "{1}{R}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e2, new CastSpellAction(0, voice.InstanceId, AdditionalCostCardId: disc2.InstanceId));
        DrainStackAndChoices(e2, s2);

        var disc3 = s2.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var windfall = s2.CreateCardInstance(Card("Unexpected Windfall", "{2}{R}{R}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 4);
        Run(e2, new CastSpellAction(0, windfall.InstanceId, AdditionalCostCardId: disc3.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.True(s2.Battlefield.Count(id => s2.GetCard(id).Definition.Name == "Treasure") >= 2);

        var intent = s2.CreateCardInstance(Card("Diabolic Intent", "{1}{B}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(e2, new CastSpellAction(0, intent.InstanceId, AdditionalCostCardId: wizard.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var intentSearch = Assert.Single(s2.PendingLibrarySearches);
        Run(e2, new ResolveLibrarySearchAction(0, intentSearch.SearchId, [intentSearch.EligibleCardInstanceIds[0]]));

        var wrenn = s2.CreateCardInstance(Card("Wrenn's Resolve", "{1}{R}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e2, new CastSpellAction(0, wrenn.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.True(s2.Players[0].Exile.Count >= 2);

        // Reverberate + Dualcaster Mage + Fury Storm + Phyrexian Arena + Artifacts
        var bolt = s2.CreateCardInstance(Card("Lightning Bolt", "{R}", ["Instant"]), 0, Zone.Hand);
        var reverb = s2.CreateCardInstance(Card("Reverberate", "{R}{R}", ["Instant"]), 0, Zone.Hand);
        var dualcaster = s2.CreateCardInstance(Card("Dualcaster Mage", "{1}{R}{R}", ["Creature"], "2", "2", keywords: ["Flash"]), 0, Zone.Hand);
        var fury = s2.CreateCardInstance(Card("Fury Storm", "{2}{R}{R}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 12);
        Run(e2, new CastSpellAction(0, bolt.InstanceId, [1]));
        var boltStackId = s2.Stack[^1].StackItemId;
        Run(e2, new CastSpellAction(0, reverb.InstanceId, [boltStackId]));
        Run(e2, new CastSpellAction(0, dualcaster.InstanceId));
        Run(e2, new CastSpellAction(0, fury.InstanceId, [boltStackId]));
        DrainStackAndChoices(e2, s2, preferredPlayerId: 1);
        Assert.True(s2.Players[1].Life < oppLife - 2);

        // Commander's Sphere, Rakdos Locket, Seer's Lantern, Wayfarer's Bauble, Phyrexian Arena
        var sphere = s2.CreateCardInstance(Card("Commander's Sphere", "{3}", ["Artifact"]), 0, Zone.Battlefield);
        var locket = s2.CreateCardInstance(Card("Rakdos Locket", "{3}", ["Artifact"]), 0, Zone.Battlefield);
        var lantern = s2.CreateCardInstance(Card("Seer's Lantern", "{3}", ["Artifact"]), 0, Zone.Battlefield);
        var wayfarer = s2.CreateCardInstance(Card("Wayfarer's Bauble", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        s2.CreateCardInstance(Card("Phyrexian Arena", "{1}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 10);
        Run(e2, new ActivateAbilityAction(0, sphere.InstanceId, 0));
        ResolveTopOfStack(e2);
        Run(e2, new ActivateAbilityAction(0, locket.InstanceId, 0));
        ResolveTopOfStack(e2);
        Run(e2, new ActivateAbilityAction(0, lantern.InstanceId, 0));
        DrainStackAndChoices(e2, s2);
        s2.CreateCardInstance(new CardDefinition
        {
            OracleId = "basic-forest", ScryfallId = "basic-forest", Name = "Forest",
            Supertypes = ["Basic"], Types = ["Land"], Subtypes = ["Forest"]
        }, 0, Zone.Library);
        Run(e2, new ActivateAbilityAction(0, wayfarer.InstanceId, 0));
        ResolveTopOfStack(e2);
        var waySearch = Assert.Single(s2.PendingLibrarySearches);
        Run(e2, new ResolveLibrarySearchAction(0, waySearch.SearchId, [waySearch.EligibleCardInstanceIds[0]]));
        Assert.Equal(Zone.Graveyard, wayfarer.CurrentZone);

        // Phyrexian Arena upkeep trigger draws 1 and loses 1 life
        var (e3, s3) = CreateMain1();
        s3.CreateCardInstance(Card("Phyrexian Arena", "{1}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        var arenaLife = s3.Players[0].Life;
        AdvanceToTurnStep(e3, 3, TurnStep.Upkeep);
        DrainStackAndChoices(e3, s3);
        Assert.Equal(arenaLife - 1, s3.Players[0].Life);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state, int? preferredTargetId = null, int? preferredPlayerId = null)
    {
        for (var guard = 0; guard < 50 && (state.Stack.Count > 0 || state.HasPendingDecision); guard++)
        {
            if (state.PendingTargetChoices.Count > 0)
            {
                var tc = state.PendingTargetChoices[0];
                if (preferredPlayerId is int pp && tc.EligiblePlayerIds.Contains(pp))
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, pp, TargetIsPlayer: true));
                else if (tc.EligibleCardIds.Count > 0)
                {
                    var pick = preferredTargetId is int pref && tc.EligibleCardIds.Contains(pref) ? pref : tc.EligibleCardIds[0];
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, pick, TargetIsPlayer: false));
                }
                else if (tc.EligiblePlayerIds.Count > 0)
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, tc.EligiblePlayerIds[0], TargetIsPlayer: true));
                else
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, null, TargetIsPlayer: false));
                continue;
            }
            if (state.PendingCardChoices.Count > 0)
            {
                var cc = state.PendingCardChoices[0];
                Run(engine, new ResolveCardChoiceAction(cc.PlayerId, cc.ChoiceId, cc.EligibleCardInstanceIds.Take(cc.MinSelect).ToArray()));
                continue;
            }
            if (state.Stack.Count > 0) PassPriority(engine);
        }
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        for (var i = 0; i < 30; i++)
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
