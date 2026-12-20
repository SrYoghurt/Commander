using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using Xunit;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class NekoWaifuCompletionTests
{
    [Fact]
    public void P21_NekoWaifu_Spells_And_Auras_Censor_ManaLeak_Disallow_IntoTheStory_Offer_GrandArbiter_Curiosity_Ophidian_Helm_ObservedStasis_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Grand Arbiter Augustin IV: -2 on WU spell for controller, +1 tax on opponent
        state.CreateCardInstance(Card("Grand Arbiter Augustin IV", "{2}{W}{U}", ["Creature"], "2", "3", colors: ["W", "U"]), 0, Zone.Battlefield);
        var wuSpell = state.CreateCardInstance(Card("Azorius Charm", "{2}{W}{U}", ["Instant"], colors: ["W", "U"]), 0, Zone.Hand);
        Assert.Equal((0, 2), SpellCostCalculator.GetModifiers(state, state.Players[0], wuSpell, Zone.Hand));
        var oppSpell = state.CreateCardInstance(Card("Divination", "{2}{U}", ["Sorcery"], colors: ["U"]), 1, Zone.Hand);
        Assert.Equal((1, 0), SpellCostCalculator.GetModifiers(state, state.Players[1], oppSpell, Zone.Hand));

        // Into the Story costs {3} less with 7+ cards in opponent's graveyard and draws 4
        for (var i = 0; i < 7; i++)
            state.CreateCardInstance(Card($"Gy{i}", "{1}", ["Artifact"]), 1, Zone.Graveyard);
        var story = state.CreateCardInstance(Card("Into the Story", "{5}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3); // 7 - 3 (Into the Story) - 1 (Grand Arbiter) = 3!
        var handBefore = state.Players[0].Hand.Count;
        Run(engine, new CastSpellAction(0, story.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(handBefore - 1 + 4, state.Players[0].Hand.Count);

        // An Offer You Can't Refuse counters noncreature spell and gives 2 Treasures to its controller
        var targetArtifact = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        var offer = state.CreateCardInstance(Card("An Offer You Can't Refuse", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new CastSpellAction(0, targetArtifact.InstanceId));
        var solStackId = state.Stack[^1].StackItemId;
        Run(engine, new CastSpellAction(0, offer.InstanceId, [solStackId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, targetArtifact.CurrentZone);
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Treasure"));

        // Censor counters spell unless controller pays {1} + Cycling {U}
        var dummy1 = state.CreateCardInstance(Card("Bear One", "{1}{G}", ["Creature"], "2", "2", colors: ["G"]), 0, Zone.Hand);
        var censor = state.CreateCardInstance(Card("Censor", "{1}{U}", ["Instant"], oracle: "Counter target spell unless its controller pays {1}.\nCycling {U}", colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, dummy1.InstanceId));
        var d1Stack = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1); // Grand Arbiter reduces {1}
        Run(engine, new CastSpellAction(0, censor.InstanceId, [d1Stack]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, dummy1.CurrentZone);

        var censorCycle = state.CreateCardInstance(Card("Censor", "{1}{U}", ["Instant"], oracle: "Counter target spell unless its controller pays {1}.\nCycling {U}", colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new ActivateHandAbilityAction(0, censorCycle.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, censorCycle.CurrentZone);

        // Mana Leak lets controller pay {3} to save the spell, or counters if declined
        var dummy2 = state.CreateCardInstance(Card("Bear Two", "{1}{G}", ["Creature"], "2", "2", colors: ["G"]), 0, Zone.Hand);
        var leak = state.CreateCardInstance(Card("Mana Leak", "{1}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, dummy2.InstanceId));
        var d2Stack = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, leak.InstanceId, [d2Stack]));
        while (state.Stack.Count > 1 && !state.HasPendingDecision) PassPriority(engine);
        var payOpt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, payOpt.ChoiceId, 0)); // pay {3} -> spell survives!
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, dummy2.CurrentZone);

        // Disallow counters activated ability on stack
        var shivan = state.CreateCardInstance(Card("Shivan Gorge", "", ["Land"]), 0, Zone.Battlefield);
        var disallow = state.CreateCardInstance(Card("Disallow", "{1}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new ActivateAbilityAction(0, shivan.InstanceId, 0));
        var abStackId = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        Run(engine, new CastSpellAction(0, disallow.InstanceId, [abStackId]));
        DrainStackAndChoices(engine, state);
        Assert.Empty(state.Stack);
        Assert.Equal(40, state.Players[1].Life);

        // Curiosity, Ophidian Eye, Helm of the Ghastlord, Observed Stasis
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        var dimirCreature = s2.CreateCardInstance(Card("Dimir Striker", "{U}{B}", ["Creature"], "2", "2", colors: ["U", "B"]), 0, Zone.Battlefield);
        dimirCreature.HasSummoningSickness = false;
        var curiosity = s2.CreateCardInstance(Aura("Curiosity", "{U}", "Enchant creature\nWhenever enchanted creature deals damage to an opponent, you may draw a card.", ["U"]), 0, Zone.Hand);
        var ophidian = s2.CreateCardInstance(Aura("Ophidian Eye", "{2}{U}", "Flash\nEnchant creature\nWhenever enchanted creature deals damage to an opponent, you may draw a card.", ["U"]), 0, Zone.Hand);
        var helm = s2.CreateCardInstance(Aura("Helm of the Ghastlord", "{3}{U/B}", "Enchant creature\nAs long as enchanted creature is blue, it gets +1/+1.\nAs long as enchanted creature is black, it gets +1/+1.", ["U", "B"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Blue, 8);
        Run(e2, new CastSpellAction(0, curiosity.InstanceId, [dimirCreature.InstanceId]));
        ResolveTopOfStack(e2);
        Run(e2, new CastSpellAction(0, ophidian.InstanceId, [dimirCreature.InstanceId]));
        ResolveTopOfStack(e2);
        Run(e2, new CastSpellAction(0, helm.InstanceId, [dimirCreature.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(s2, dimirCreature)); // 2 + 1 (U) + 1 (B)
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(s2, dimirCreature));

        var oppHandCard = s2.CreateCardInstance(Card("Opp Card", "{1}", ["Artifact"]), 1, Zone.Hand);
        var oppCreature = s2.CreateCardInstance(Card("Opp Bird", "{1}{U}", ["Creature"], "2", "2", keywords: ["Flying"]), 1, Zone.Battlefield);
        oppCreature.IsTapped = true;
        var stasis = s2.CreateCardInstance(Aura("Observed Stasis", "{3}{U}", "Flash\nEnchant creature an opponent controls\nEnchanted creature loses all abilities and can't attack or block.", ["U"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Blue, 4);
        Assert.False(e2.ExecuteAction(new CastSpellAction(0, stasis.InstanceId, [dimirCreature.InstanceId])).IsSuccess);
        var handBeforeStasis = s2.Players[0].Hand.Count;
        Run(e2, new CastSpellAction(0, stasis.InstanceId, [oppCreature.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(handBeforeStasis - 1 + 1, s2.Players[0].Hand.Count); // 1 tapped opponent creature -> draw 1
        Assert.False(CardCharacteristicEvaluator.HasKeyword(s2, oppCreature, "Flying"));

        // Combat: Dimir Striker hits P1 -> Curiosity (+1 draw), Ophidian Eye (+1 draw), Helm (+1 draw & P1 discards 1)
        var handBeforeCombat = s2.Players[0].Hand.Count;
        AdvanceToStep(e2, TurnStep.DeclareAttackers);
        Run(e2, new DeclareAttackersAction(0, new Dictionary<int, int> { [dimirCreature.InstanceId] = 1 }));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(handBeforeCombat + 3, s2.Players[0].Hand.Count);
        Assert.Equal(Zone.Graveyard, oppHandCard.CurrentZone);
    }

    [Fact]
    public void P21_NekoWaifu_Creatures_Artifacts_And_Saga_Alisaie_Alphinaud_Lyse_Relic_Auracite_Gearhulk_EmetSelch_Fandaniel_JinGitaxias_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Partner with: Alisaie fetches Alphinaud, Dualcast (-2 on 2nd spell), Alphinaud draws on 2nd spell, Lyse Hext (-1 noncreature + Double strike at 2nd)
        var alphinaudInLib = state.CreateCardInstance(Card("Alphinaud Leveilleur", "{3}{U}", ["Creature"], "2", "4", supertypes: ["Legendary"], colors: ["U"]), 0, Zone.Library);
        var alisaie = state.CreateCardInstance(Card("Alisaie Leveilleur", "{2}{W}", ["Creature"], "3", "2", supertypes: ["Legendary"], colors: ["W"]), 0, Zone.Hand);
        var lyse = state.CreateCardInstance(Card("Lyse Hext", "{1}{W}{U}", ["Creature"], "2", "2", supertypes: ["Legendary"], keywords: ["Prowess"], colors: ["W", "U"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.White, 3);
        Run(engine, new CastSpellAction(0, alisaie.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Hand, alphinaudInLib.CurrentZone);

        // Cast Alphinaud as 2nd spell (gets -2 from Alisaie Dualcast -> costs {1}{U}!)
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        Run(engine, new CastSpellAction(0, alphinaudInLib.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, alphinaudInLib.CurrentZone);

        // Relic of Legends taps legendary creature for any color mana
        var relic = state.CreateCardInstance(Card("Relic of Legends", "{3}", ["Artifact"], oracle: "{T}: Add one mana of any color."), 0, Zone.Battlefield);
        var blackBefore = state.Players[0].ManaPool.Black;
        Run(engine, new ActivateAbilityAction(0, relic.InstanceId, 0, ManaChoice: ManaColor.Black, CostCardIds: [alisaie.InstanceId]));
        Assert.Equal(blackBefore + 1, state.Players[0].ManaPool.Black);
        Assert.True(alisaie.IsTapped);

        // White Auracite exiles opponent permanent until it leaves battlefield
        var oppRock = state.CreateCardInstance(Card("Opp Sol Ring", "{1}", ["Artifact"]), 1, Zone.Battlefield);
        var auracite = state.CreateCardInstance(Card("White Auracite", "{2}{W}{W}", ["Artifact"], oracle: "{T}: Add {W}.", colors: ["W"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.White, 3); // Lyse reduces noncreature by 1
        Run(engine, new CastSpellAction(0, auracite.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Exile, oppRock.CurrentZone);
        var disenchant = state.CreateCardInstance(Card("Nature's Claim", "{G}", ["Instant"], colors: ["G"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new CastSpellAction(0, disenchant.InstanceId, [auracite.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, oppRock.CurrentZone);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, lyse, "Double strike")); // 2 noncreature spells cast

        // Torrential Gearhulk casts instant from graveyard free and exiles it instead of graveyard
        var gyInstant = state.CreateCardInstance(Card("Into the Story", "{5}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Graveyard);
        var gearhulk = state.CreateCardInstance(Card("Torrential Gearhulk", "{4}{U}{U}", ["Artifact", "Creature"], "5", "6", keywords: ["Flash"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 6);
        var handBeforeGh = state.Players[0].Hand.Count;
        Run(engine, new CastSpellAction(0, gearhulk.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var ghChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, ghChoice.ChoiceId, [gyInstant.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Exile, gyInstant.CurrentZone);
        Assert.Equal(handBeforeGh - 1 + 4, state.Players[0].Hand.Count);

        // Emet-Selch reduces graveyard cast by {2} & triggers when opponent loses life; Fandaniel Surveil 1 & End Step life loss
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        s2.CreateCardInstance(Card("Emet-Selch of the Third Seat", "{2}{U}{B}", ["Creature"], "3", "3", colors: ["U", "B"]), 0, Zone.Battlefield);
        s2.CreateCardInstance(Card("Fandaniel, Telophoroi Ascian", "{4}{B}", ["Creature"], "4", "5", colors: ["B"]), 0, Zone.Battlefield);
        var gyDraw = s2.CreateCardInstance(Card("Sign in Blood", "{B}{B}", ["Sorcery"], colors: ["B"]), 0, Zone.Graveyard);
        var bolt = s2.CreateCardInstance(Card("Lightning Bolt", "{R}", ["Instant"], colors: ["R"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 1);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(e2, new CastSpellAction(0, bolt.InstanceId, [1]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Exile, gyDraw.CurrentZone); // cast via Emet-Selch trigger and exiled!
        // End step: P1 has no nontoken creatures and P0 has 1 instant (Bolt) in gy -> P1 loses 2 life
        var p1LifeBeforeEnd = s2.Players[1].Life;
        AdvanceToStep(e2, TurnStep.EndStep);
        DrainStackAndChoices(e2, s2);
        Assert.Equal(p1LifeBeforeEnd - 2, s2.Players[1].Life);

        // Jin-Gitaxias // The Great Synthesis: MV>=3 noncreature draw + transform -> Saga I, II, III
        var (e3, s3) = CreateMain1(2);
        SeedLibraries(s3);
        var jinDef = new CardDefinition
        {
            OracleId = "jin", ScryfallId = "jin", Name = "Jin-Gitaxias // The Great Synthesis", ManaCost = "{3}{U}{U}", ManaValue = 5,
            TypeLine = "Legendary Creature — Phyrexian Praetor", Supertypes = ["Legendary"], Types = ["Creature"], Subtypes = ["Phyrexian", "Praetor"],
            Colors = ["U"], BasePower = "5", BaseToughness = "5", OracleText = "Ward {2}",
            BackFace = new CardFaceDefinition
            {
                Name = "The Great Synthesis", TypeLine = "Enchantment — Saga", Types = ["Enchantment"], Subtypes = ["Saga"],
                OracleText = "You have no maximum hand size for as long as you control this Saga."
            }
        };
        var jin = s3.CreateCardInstance(jinDef, 0, Zone.Battlefield);
        var nonPhyr = s3.CreateCardInstance(Card("Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        for (var i = 0; i < 7; i++) s3.CreateCardInstance(Card($"H{i}", "{1}", ["Artifact"]), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Blue, 4);
        Run(e3, new ActivateAbilityAction(0, jin.InstanceId, 0));
        ResolveTopOfStack(e3);
        Assert.True(jin.IsTransformed);
        Assert.Equal(14, s3.Players[0].Hand.Count); // Chapter I doubled 7 -> 14
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(s3, 0));

        AdvanceToTurnStep(e3, 3, TurnStep.Main1); // Chapter II bounces non-Phyrexian creature
        DrainStackAndChoices(e3, s3);
        Assert.Equal(Zone.Hand, nonPhyr.CurrentZone);

        AdvanceToTurnStep(e3, 5, TurnStep.Main1); // Chapter III casts spells from hand free and returns front face up
        DrainStackAndChoices(e3, s3);
        Assert.False(jin.IsTransformed);
        Assert.Equal(Zone.Battlefield, jin.CurrentZone);
    }

    [Fact]
    public void P21_NekoWaifu_All15Lands_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        state.Players[0].BonusLandsThisTurn += 25;

        // Basic lands in hand & battlefield for reveal/tango checks
        var basicPlains = state.CreateCardInstance(Basic("Plains"), 0, Zone.Battlefield);
        var basicIsland = state.CreateCardInstance(Basic("Island"), 0, Zone.Battlefield);
        state.CreateCardInstance(Basic("Swamp"), 0, Zone.Hand);
        state.CreateCardInstance(Basic("Plains"), 0, Zone.Hand);

        // Reveal lands (enter untapped with matching basic in hand)
        foreach (var (name, oracle) in new[]
        {
            ("Choked Estuary", "As this land enters, you may reveal an Island or Swamp card from your hand. If you don't, this land enters tapped.\n{T}: Add {U} or {B}."),
            ("Port Town", "As this land enters, you may reveal a Plains or Island card from your hand. If you don't, this land enters tapped.\n{T}: Add {W} or {U}."),
            ("Shineshadow Snarl", "As this land enters, you may reveal a Plains or Swamp card from your hand. If you don't, this land enters tapped.\n{T}: Add {W} or {B}.")
        })
        {
            var l = state.CreateCardInstance(Land(name, oracle), 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, l.InstanceId));
            Assert.False(l.IsTapped);
        }

        // Tango lands (enter untapped with 2+ basics)
        foreach (var (name, subs) in new[] { ("Prairie Stream", new[] { "Plains", "Island" }), ("Sunken Hollow", new[] { "Island", "Swamp" }) })
        {
            var l = state.CreateCardInstance(Land(name, "This land enters tapped unless you control two or more basic lands.", subs), 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, l.InstanceId));
            Assert.False(l.IsTapped);
        }

        // Tap duals & Arcane Sanctum
        foreach (var (name, oracle, subs) in new[]
        {
            ("Arcane Sanctum", "This land enters tapped.\n{T}: Add {W}, {U}, or {B}.", Array.Empty<string>()),
            ("Contaminated Aquifer", "This land enters tapped.", new[] { "Island", "Swamp" }),
            ("Idyllic Beachfront", "This land enters tapped.", new[] { "Plains", "Island" }),
            ("Sunlit Marsh", "This land enters tapped.", new[] { "Plains", "Swamp" })
        })
        {
            var l = state.CreateCardInstance(Land(name, oracle, subs), 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, l.InstanceId));
            Assert.True(l.IsTapped);
        }

        // Bounce lands: Azorius Chancery & Dimir Aqueduct
        foreach (var (name, oracle) in new[]
        {
            ("Azorius Chancery", "This land enters tapped.\nWhen this land enters, return a land you control to its owner's hand.\n{T}: Add {W}{U}."),
            ("Dimir Aqueduct", "This land enters tapped.\nWhen this land enters, return a land you control to its owner's hand.\n{T}: Add {U}{B}.")
        })
        {
            var bounce = state.CreateCardInstance(Land(name, oracle), 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, bounce.InstanceId));
            while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
            var ch = Assert.Single(state.PendingCardChoices);
            Run(engine, new ResolveCardChoiceAction(0, ch.ChoiceId, [basicPlains.InstanceId]));
            Assert.Equal(Zone.Hand, basicPlains.CurrentZone);
            Run(engine, new PlayLandAction(0, basicPlains.InstanceId));
        }

        // Signet lands: Darkwater Catacombs, Desolate Mire, Skycloud Expanse
        foreach (var (name, colorA, colorB) in new[]
        {
            ("Darkwater Catacombs", ManaColor.Blue, ManaColor.Black),
            ("Desolate Mire", ManaColor.White, ManaColor.Black),
            ("Skycloud Expanse", ManaColor.White, ManaColor.Blue)
        })
        {
            var sig = state.CreateCardInstance(Land(name, "{1}, {T}: Add."), 0, Zone.Battlefield);
            state.Players[0].ManaPool.Empty();
            state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
            Run(engine, new ActivateAbilityAction(0, sig.InstanceId, 0));
            var p = state.Players[0].ManaPool;
            Assert.True((colorA switch { ManaColor.White => p.White, ManaColor.Blue => p.Blue, _ => p.Black }) >= 1
                && (colorB switch { ManaColor.White => p.White, ManaColor.Blue => p.Blue, _ => p.Black }) >= 1);
        }

        // Scavenger Grounds sacrifices itself (a Desert) to exile all graveyards
        var gy0 = state.CreateCardInstance(Card("Gy0", "{1}", ["Artifact"]), 0, Zone.Graveyard);
        var gy1 = state.CreateCardInstance(Card("Gy1", "{1}", ["Artifact"]), 1, Zone.Graveyard);
        var desert = state.CreateCardInstance(Land("Scavenger Grounds", "{T}: Add {C}.", ["Desert"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, desert.InstanceId, 0, CostCardIds: [desert.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, gy0.CurrentZone);
        Assert.Equal(Zone.Exile, gy1.CurrentZone);
        _ = basicIsland;
    }

    private static void SeedLibraries(GameState state)
    {
        for (var p = 0; p < state.Players.Count; p++)
            for (var i = 0; i < 30; i++)
                state.CreateCardInstance(Card($"Lib_{p}_{i}", "{1}", ["Artifact"]), p, Zone.Library);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state)
    {
        for (var guard = 0; guard < 80; guard++)
        {
            if (state.PendingOptionChoices.Count > 0) { var ch = state.PendingOptionChoices[0]; Run(engine, new ResolveOptionChoiceAction(ch.PlayerId, ch.ChoiceId, 0)); continue; }
            if (state.PendingCardChoices.Count > 0)
            {
                var ch = state.PendingCardChoices[0];
                var pick = ch.SourceName.Contains("Fandaniel")
                    ? Array.Empty<int>()
                    : ch.EligibleCardInstanceIds.Take(Math.Min(ch.MaxSelect, Math.Max(1, ch.MinSelect))).ToArray();
                Run(engine, new ResolveCardChoiceAction(ch.PlayerId, ch.ChoiceId, pick));
                continue;
            }
            if (state.PendingTargetChoices.Count > 0)
            {
                var ch = state.PendingTargetChoices[0];
                if (ch.EligiblePlayerIds.Count > 0) Run(engine, new ResolveTargetChoiceAction(ch.PlayerId, ch.ChoiceId, ch.EligiblePlayerIds[0], true));
                else if (ch.EligibleCardIds.Count > 0) Run(engine, new ResolveTargetChoiceAction(ch.PlayerId, ch.ChoiceId, ch.EligibleCardIds[0], false));
                else Run(engine, new ResolveTargetChoiceAction(ch.PlayerId, ch.ChoiceId, null, false));
                continue;
            }
            if (state.Stack.Count > 0) { PassPriority(engine); continue; }
            if (state.CurrentStep is TurnStep.DeclareAttackers or TurnStep.DeclareBlockers or TurnStep.CombatDamage) { PassPriority(engine); continue; }
            break;
        }
    }

    private static (GameEngine Engine, GameState State) CreateMain1(int playerCount)
    {
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"J{i + 1}")).ToArray();
        var state = new GameState(players);
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return (engine, state);
    }

    private static CardDefinition Card(string name, string cost, string[] types, string? pow = null, string? tgh = null, string oracle = "", string[]? keywords = null, string[]? supertypes = null, string[]? colors = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'), ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, ManaValue = ManaCostParser.Parse(cost).ManaValue,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)), Supertypes = supertypes ?? [], Types = types,
        Colors = colors ?? [], Keywords = keywords ?? [], BasePower = pow, BaseToughness = tgh, OracleText = oracle
    };

    private static CardDefinition Aura(string name, string cost, string oracle, string[] colors) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'), ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, ManaValue = ManaCostParser.Parse(cost).ManaValue,
        TypeLine = "Enchantment — Aura", Types = ["Enchantment"], Subtypes = ["Aura"], Colors = colors, OracleText = oracle
    };

    private static CardDefinition Land(string name, string oracle, string[]? subtypes = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'), ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = "", ManaValue = 0,
        TypeLine = subtypes is { Length: > 0 } ? $"Land — {string.Join(" ", subtypes)}" : "Land",
        Types = ["Land"], Subtypes = subtypes ?? [], OracleText = oracle
    };

    private static CardDefinition Basic(string subtype) => new()
    {
        OracleId = $"basic-{subtype.ToLowerInvariant()}", ScryfallId = $"basic-{subtype.ToLowerInvariant()}",
        Name = subtype, ManaCost = "", ManaValue = 0,
        TypeLine = $"Basic Land — {subtype}", Supertypes = ["Basic"], Types = ["Land"], Subtypes = [subtype]
    };
}
