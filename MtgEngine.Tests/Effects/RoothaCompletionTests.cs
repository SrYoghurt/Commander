using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using Xunit;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class RoothaCompletionTests
{
    [Fact]
    public void P21_Rootha_SpellsBlockA_Modal_Damage_Copy_Delve_And_Control_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Goblin Electromancer (-1 instant/sorcery), Ashling's Command (choose 2), Flame of Anor (choose 2 with Wizard)
        var wizard = state.CreateCardInstance(Card("Goblin Electromancer", "{U}{R}", ["Creature"], "2", "2", subtypes: ["Goblin", "Wizard"], colors: ["U", "R"]), 0, Zone.Battlefield);
        var elem = state.CreateCardInstance(Card("My Elem", "{1}{R}", ["Creature"], "3", "3", subtypes: ["Elemental"], colors: ["R"]), 0, Zone.Battlefield);
        var oppArt = state.CreateCardInstance(Card("Opp Rock", "{2}", ["Artifact"]), 1, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Card("Opp Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);

        var ashCmd = state.CreateCardInstance(Card("Ashling's Command", "{3}{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2); // -1 from Electromancer
        Run(engine, new CastSpellAction(0, ashCmd.InstanceId, [elem.InstanceId, 0], SelectedModes: [0, 3]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Treasure"));
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "My Elem"));

        // Flame of Anor: 2 modes allowed because P0 controls a Wizard (Goblin Electromancer)
        var flame = state.CreateCardInstance(Card("Flame of Anor", "{1}{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, flame.InstanceId, [oppArt.InstanceId, oppBear.InstanceId], SelectedModes: [1, 2]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, oppArt.CurrentZone);
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);

        // Prismari Charm (bounce), Prismari Command (2 modes), Blatant Thievery
        var oppPerm = state.CreateCardInstance(Card("Opp Statue", "{3}", ["Artifact"]), 1, Zone.Battlefield);
        var oppPerm2 = state.CreateCardInstance(Card("Opp Throne", "{4}", ["Artifact"]), 1, Zone.Battlefield);
        var pCharm = state.CreateCardInstance(Card("Prismari Charm", "{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        var pCmd = state.CreateCardInstance(Card("Prismari Command", "{1}{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        var blatant = state.CreateCardInstance(Card("Blatant Thievery", "{4}{U}{U}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, pCharm.InstanceId, [oppPerm.InstanceId], SelectedModes: [2]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Hand, oppPerm.CurrentZone);

        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        var p1Life = state.Players[1].Life;
        Run(engine, new CastSpellAction(0, pCmd.InstanceId, [1, 0], SelectedModes: [0, 2]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(p1Life - 2, state.Players[1].Life);

        state.Players[0].ManaPool.Add(ManaColor.Blue, 6);
        Run(engine, new CastSpellAction(0, blatant.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(0, oppPerm2.ControllerId);

        // Expressive Iteration, Flow State (2 cards with instant + sorcery in gy), Treasure Cruise (Delve)
        var ei = state.CreateCardInstance(Card("Expressive Iteration", "{U}{R}", ["Sorcery"], colors: ["U", "R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, ei.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Contains(state.Players[0].Exile, id => state.GetCard(id).ExilePlayPermission is not null);

        var flow = state.CreateCardInstance(Card("Flow State", "{1}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        var handBeforeFlow = state.Players[0].Hand.Count;
        Run(engine, new CastSpellAction(0, flow.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(handBeforeFlow - 1 + 2, state.Players[0].Hand.Count); // both Instant & Sorcery in gy -> draw 2!

        var delveIds = state.Players[0].Graveyard.Take(5).ToArray();
        var cruise = state.CreateCardInstance(Card("Treasure Cruise", "{7}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2); // 7 - 5 (Delve) - 1 (Electromancer) = 1 generic + {U}
        var handBeforeCruise = state.Players[0].Hand.Count;
        Run(engine, new CastSpellAction(0, cruise.InstanceId, AdditionalCostCardIds: delveIds));
        DrainStackAndChoices(engine, state);
        Assert.Equal(handBeforeCruise - 1 + 3, state.Players[0].Hand.Count);

        // Furygale Flocking, Mana Sculpt, Reality Shift, Relentless Assault, Rite of Replication (Kicker), Volcanic Salvo, Volcanic Vision
        var flocking = state.CreateCardInstance(Card("Furygale Flocking", "{8}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 10);
        Run(engine, new CastSpellAction(0, flocking.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Elemental") >= 2);

        var oppCast = state.CreateCardInstance(Card("Big Spell", "{2}{G}", ["Sorcery"], colors: ["G"]), 0, Zone.Hand);
        var sculpt = state.CreateCardInstance(Card("Mana Sculpt", "{1}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2); // -1 from Electromancer -> spends 2
        Run(engine, new CastSpellAction(0, oppCast.InstanceId));
        var bigStack = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        Run(engine, new CastSpellAction(0, sculpt.InstanceId, [bigStack]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, oppCast.CurrentZone);
        Assert.True(state.Players[0].PendingManaDrainColorless >= 2);

        var victim = state.CreateCardInstance(Card("Victim", "{2}{G}", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var shift = state.CreateCardInstance(Card("Reality Shift", "{1}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new CastSpellAction(0, shift.InstanceId, [victim.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Exile, victim.CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).IsFaceDownManifest && state.GetCard(id).ControllerId == 1);

        var rite = state.CreateCardInstance(Card("Rite of Replication", "{2}{U}{U}", ["Sorcery"], oracle: "Kicker {5}", colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 8); // 2+5-1 = 6 generic + UU
        Run(engine, new CastSpellAction(0, rite.InstanceId, [wizard.InstanceId], CastOption: CastOptionKind.Kicker, KickerCount: 1));
        DrainStackAndChoices(engine, state);
        Assert.Equal(6, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Goblin Electromancer"));

        var assault = state.CreateCardInstance(Card("Relentless Assault", "{2}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, assault.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(1, state.ExtraCombatPhasesAfterMain);

        var t1 = state.CreateCardInstance(Card("T1", "{2}{G}", ["Creature"], "5", "5"), 1, Zone.Battlefield);
        var t2 = state.CreateCardInstance(Card("T2", "{2}{G}", ["Creature"], "5", "5"), 1, Zone.Battlefield);
        var salvo = state.CreateCardInstance(Card("Volcanic Salvo", "{10}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2); // total power > 10 reduces generic to 0!
        Run(engine, new CastSpellAction(0, salvo.InstanceId, [t1.InstanceId, t2.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, t1.CurrentZone);
        Assert.Equal(Zone.Graveyard, t2.CurrentZone);

        var oppSmall = state.CreateCardInstance(Card("Small", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var visionTarget = state.CreateCardInstance(Card("Big Burn", "{4}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Graveyard);
        var vision = state.CreateCardInstance(Card("Volcanic Vision", "{5}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 6);
        Run(engine, new CastSpellAction(0, vision.InstanceId, [visionTarget.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Exile, vision.CurrentZone);
        Assert.Equal(Zone.Hand, visionTarget.CurrentZone);
        Assert.Equal(Zone.Graveyard, oppSmall.CurrentZone);
    }

    [Fact]
    public void P21_Rootha_SpellsBlockB_BigSpells_Cascade_Discover_Demonstrate_Suspend_And_Surge_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Abstract Performance, Aminatou's Augury, Creative Technique (Demonstrate), Replication Technique (Demonstrate)
        var ap = state.CreateCardInstance(Card("Abstract Performance", "{5}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 6);
        Run(engine, new CastSpellAction(0, ap.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Players[0].Graveyard.Count >= 4);

        var augury = state.CreateCardInstance(Card("Aminatou's Augury", "{6}{U}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 8);
        Run(engine, new CastSpellAction(0, augury.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Contains(state.Players[0].Exile, id => state.GetCard(id).ExilePlayPermission is { FreeCast: true });

        var creative = state.CreateCardInstance(Card("Creative Technique", "{4}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(engine, new CastSpellAction(0, creative.InstanceId));
        DrainStackAndChoices(engine, state);

        var myPerm = state.CreateCardInstance(Card("My Sol Ring", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        var repTech = state.CreateCardInstance(Card("Replication Technique", "{4}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 5);
        Run(engine, new CastSpellAction(0, repTech.InstanceId, [myPerm.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "My Sol Ring") >= 2);

        // Flood of Tears (bounces 4+ own nontokens -> puts permanent from hand onto battlefield)
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        for (var i = 0; i < 4; i++) s2.CreateCardInstance(Card($"Rock{i}", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        var bigHandPerm = s2.CreateCardInstance(Card("Omniscience", "{7}{U}{U}{U}", ["Enchantment"], colors: ["U"]), 0, Zone.Hand);
        var flood = s2.CreateCardInstance(Card("Flood of Tears", "{4}{U}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Blue, 6);
        Run(e2, new CastSpellAction(0, flood.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var flChoice = Assert.Single(s2.PendingCardChoices);
        Run(e2, new ResolveCardChoiceAction(0, flChoice.ChoiceId, [bigHandPerm.InstanceId]));
        Assert.Equal(Zone.Battlefield, bigHandPerm.CurrentZone);

        // Omniscience lets us cast Hit the Mother Lode, Magma Opus, Mnemonic Deluge, Reckless Endeavor, Rousing Refrain, Volcanic Torrent FREE from hand!
        var hit = s2.CreateCardInstance(Card("Hit the Mother Lode", "{4}{R}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        Run(e2, new CastSpellAction(0, hit.InstanceId, CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);
        Assert.Contains(s2.Battlefield, id => s2.GetCard(id).Definition.Name == "Treasure" && s2.GetCard(id).IsTapped);

        var opus = s2.CreateCardInstance(Card("Magma Opus", "{6}{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        var p1BeforeOpus = s2.Players[1].Life;
        Run(e2, new CastSpellAction(0, opus.InstanceId, [1], CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(p1BeforeOpus - 4, s2.Players[1].Life);
        Assert.Contains(s2.Battlefield, id => s2.GetCard(id).Definition.Name == "Elemental");

        // Magma Opus discard hand ability -> creates Treasure
        var opusDiscard = s2.CreateCardInstance(Card("Magma Opus", "{6}{U}{R}", ["Instant"], colors: ["U", "R"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e2, new ActivateHandAbilityAction(0, opusDiscard.InstanceId, 0));
        DrainStackAndChoices(e2, s2);

        // Mnemonic Deluge exiles instant/sorcery from gy and casts 3 copies
        var gyDraw = s2.CreateCardInstance(Card("Divination", "{2}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Graveyard);
        var deluge = s2.CreateCardInstance(Card("Mnemonic Deluge", "{6}{U}{U}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        Run(e2, new CastSpellAction(0, deluge.InstanceId, [gyDraw.InstanceId], CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Exile, gyDraw.CurrentZone);
        Assert.Equal(Zone.Exile, deluge.CurrentZone);

        // Reckless Endeavor + Volcanic Torrent (Cascade) + Rousing Refrain (Suspend + resolve)
        var reckless = s2.CreateCardInstance(Card("Reckless Endeavor", "{5}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        Run(e2, new CastSpellAction(0, reckless.InstanceId, CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);

        var oppC = s2.CreateCardInstance(Card("Opp Guy", "{2}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var torrent = s2.CreateCardInstance(Card("Volcanic Torrent", "{4}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        Run(e2, new CastSpellAction(0, torrent.InstanceId, CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, oppC.CurrentZone);

        s2.CreateCardInstance(Card("OppH1", "{1}", ["Artifact"]), 1, Zone.Hand);
        s2.CreateCardInstance(Card("OppH2", "{1}", ["Artifact"]), 1, Zone.Hand);
        var refrain = s2.CreateCardInstance(Card("Rousing Refrain", "{3}{R}{R}", ["Sorcery"], oracle: "Suspend 3—{1}{R}", colors: ["R"]), 0, Zone.Hand);
        Run(e2, new CastSpellAction(0, refrain.InstanceId, [1], CastOption: CastOptionKind.OneWithMultiverse));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Exile, refrain.CurrentZone);
        Assert.Equal(3, refrain.Counters[CounterType.Time]);
        Assert.True(s2.Players[0].ManaPool.Red >= 2);

        // Surge to Victory: exiles gy spell, buffs own creatures +X/+0, combat damage casts copy!
        var (e3, s3) = CreateMain1(2);
        SeedLibraries(s3);
        var atk = s3.CreateCardInstance(Card("Attacker", "{1}{R}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        atk.HasSummoningSickness = false;
        var gySurge = s3.CreateCardInstance(Card("Divination", "{2}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Graveyard);
        var surge = s3.CreateCardInstance(Card("Surge to Victory", "{4}{R}{R}", ["Sorcery"], colors: ["R"]), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Red, 6);
        Run(e3, new CastSpellAction(0, surge.InstanceId, [gySurge.InstanceId]));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectivePower(s3, atk)); // 2 + MV 3
        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [atk.InstanceId] = 1 }));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(35, s3.Players[1].Life);
    }

    [Fact]
    public void P21_Rootha_Permanents_And_All11Lands_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Abstract Paintmage, Alania, Arcane Bombardment, Ashling, Brudiclad, Cursed Mirror, Dirgur Focusmage, Galazeth, Goliath, Lutri, Rain of Riches, Redoubled Stormsinger, Resonating Lute, Shantotto, Tellah, Thunderclap Drake, Zaffai
        state.CreateCardInstance(Card("Alania, Divergent Storm", "{3}{U}{R}", ["Creature"], "3", "5", subtypes: ["Otter", "Wizard"], colors: ["U", "R"]), 0, Zone.Battlefield);
        var bombard = state.CreateCardInstance(Card("Arcane Bombardment", "{4}{R}{R}", ["Enchantment"], colors: ["R"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Divination", "{2}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Graveyard);
        var dirgurDef = new CardDefinition
        {
            OracleId = "dirgur", ScryfallId = "dirgur", Name = "Dirgur Focusmage // Braingeyser", ManaCost = "{2}{U}", ManaValue = 3,
            TypeLine = "Creature — Djinn Monk", Types = ["Creature"], Subtypes = ["Djinn", "Monk"], Colors = ["U"], BasePower = "1", BaseToughness = "4",
            BackFace = new CardFaceDefinition { Name = "Braingeyser", ManaCost = "{X}{U}{U}", TypeLine = "Sorcery", Types = ["Sorcery"] }
        };
        var dirgur = state.CreateCardInstance(dirgurDef, 0, Zone.Battlefield);
        var goliath = state.CreateCardInstance(Card("Goliath Daydreamer", "{2}{R}{R}", ["Creature"], "4", "4", colors: ["R"]), 0, Zone.Battlefield);
        goliath.HasSummoningSickness = false;
        var shantotto = state.CreateCardInstance(Card("Shantotto, Tactician Magician", "{1}{U}{R}", ["Creature"], "0", "4", colors: ["U", "R"]), 0, Zone.Battlefield);
        var tellah = state.CreateCardInstance(Card("Tellah, Great Sage", "{3}{U}{R}", ["Creature"], "3", "3", colors: ["U", "R"]), 0, Zone.Battlefield);
        var drake = state.CreateCardInstance(Card("Thunderclap Drake", "{1}{U}", ["Creature"], "2", "1", colors: ["U"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Zaffai and the Tempests", "{5}{U}{R}", ["Creature"], "5", "7", colors: ["U", "R"]), 0, Zone.Battlefield);

        // Cast 5-MV sorcery from hand -> triggers Alania, Arcane Bombardment, Dirgur Focusmage (becomes Prepared), Goliath (exiles with Dream counter), Shantotto (+X/+0 & draw), Tellah (Hero + draw 2)
        var bigDraw = state.CreateCardInstance(Card("Big Sorc", "{4}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 5);
        Run(engine, new CastSpellAction(0, bigDraw.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.True(dirgur.IsPrepared);
        Assert.Equal(Zone.Exile, bigDraw.CurrentZone);
        Assert.Equal(1, bigDraw.Counters[CounterType.Dream]);
        Assert.True(CardCharacteristicEvaluator.GetEffectivePower(state, shantotto) >= 3);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Hero");

        // Dirgur Braingeyser prepared ability draws X cards
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        var handBeforeBg = state.Players[0].Hand.Count;
        Run(engine, new ActivateAbilityAction(0, dirgur.InstanceId, 0, [0], XValue: 2));
        DrainStackAndChoices(engine, state);
        Assert.False(dirgur.IsPrepared);
        Assert.Equal(handBeforeBg + 2, state.Players[0].Hand.Count);

        // Zaffai free cast of instant/sorcery from hand + Thunderclap Drake sacrifice copy
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        Run(engine, new ActivateAbilityAction(0, drake.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, drake.CurrentZone);
        var zaffaiSpell = state.CreateCardInstance(Card("Opt", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        Run(engine, new CastSpellAction(0, zaffaiSpell.InstanceId, CastOption: CastOptionKind.OneWithMultiverse));
        // Lutri flashes in and copies Opt on stack!
        var lutri = state.CreateCardInstance(Card("Lutri, the Spellchaser", "{1}{U/R}{U/R}", ["Creature"], "3", "2", keywords: ["Flash"], colors: ["U", "R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        Run(engine, new CastSpellAction(0, lutri.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, lutri.CurrentZone);

        // Galazeth Prismari + Resonating Lute + Cursed Mirror + Rain of Riches + Brudiclad + Redoubled Stormsinger + Ashling + Abstract Paintmage
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        var galazeth = s2.CreateCardInstance(Card("Galazeth Prismari", "{2}{U}{R}", ["Creature"], "3", "4", colors: ["U", "R"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e2, new CastSpellAction(0, galazeth.InstanceId));
        DrainStackAndChoices(e2, s2);
        var treasure = s2.Battlefield.Select(s2.GetCard).First(c => c.Definition.Name == "Treasure");
        var galAb = ActivatedAbilityRegistry.GetAbilities(s2, treasure).Single(a => a.Label.Contains("Galazeth"));
        Run(e2, new ActivateAbilityAction(0, treasure.InstanceId, galAb.Index, ManaChoice: ManaColor.Blue));
        Assert.True(s2.Players[0].ManaPool.Blue >= 1);

        var lute = s2.CreateCardInstance(Card("Resonating Lute", "{2}{U}{R}", ["Artifact"], colors: ["U", "R"]), 0, Zone.Battlefield);
        var island = s2.CreateCardInstance(Basic("Island"), 0, Zone.Battlefield);
        var luteLandAb = ActivatedAbilityRegistry.GetAbilities(s2, island).Single(a => a.Label.Contains("Resonating Lute"));
        Run(e2, new ActivateAbilityAction(0, island.InstanceId, luteLandAb.Index, ManaChoice: ManaColor.Red));
        Assert.True(s2.Players[0].ManaPool.Red >= 2);
        for (var i = 0; i < 7; i++) s2.CreateCardInstance(Card($"LH{i}", "{1}", ["Artifact"]), 0, Zone.Hand);
        var handBeforeLute = s2.Players[0].Hand.Count;
        Run(e2, new ActivateAbilityAction(0, lute.InstanceId, 0));
        ResolveTopOfStack(e2);
        Assert.Equal(handBeforeLute + 1, s2.Players[0].Hand.Count);

        var mirror = s2.CreateCardInstance(Card("Cursed Mirror", "{2}{R}", ["Artifact"], oracle: "{T}: Add {R}.", colors: ["R"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(e2, new CastSpellAction(0, mirror.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal("Galazeth Prismari", mirror.Definition.Name);
        Assert.True(mirror.CopiedDefinitionExpiresAtEndOfTurn);

        // Rain of Riches ETB 2 Treasures + Treasure mana Cascade
        var rain = s2.CreateCardInstance(Card("Rain of Riches", "{3}{R}{R}", ["Enchantment"], colors: ["R"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(e2, new CastSpellAction(0, rain.InstanceId));
        DrainStackAndChoices(e2, s2);
        var freshT = s2.Battlefield.Select(s2.GetCard).First(c => c.Definition.Name == "Treasure" && !c.IsTapped);
        Run(e2, new ActivateAbilityAction(0, freshT.InstanceId, 0, ManaChoice: ManaColor.Red));
        Assert.True(s2.Players[0].HasTreasureManaThisTurn);

        // Brudiclad + Redoubled Stormsinger + Ashling + Abstract Paintmage across combat & Main1
        s2.CreateCardInstance(Card("Brudiclad, Telchor Engineer", "{4}{U}{R}", ["Artifact", "Creature"], "4", "4", colors: ["U", "R"]), 0, Zone.Battlefield);
        var redoubled = s2.CreateCardInstance(Card("Redoubled Stormsinger", "{2}{R}", ["Creature"], "3", "3", keywords: ["First strike"], colors: ["R"]), 0, Zone.Battlefield);
        redoubled.HasSummoningSickness = false;
        AdvanceToStep(e2, TurnStep.BeginningOfCombat);
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var myr = s2.Battlefield.Select(s2.GetCard).First(c => c.Definition.Name == "Phyrexian Myr");
        var brudiChoice = Assert.Single(s2.PendingCardChoices);
        Run(e2, new ResolveCardChoiceAction(0, brudiChoice.ChoiceId, [myr.InstanceId]));
        AdvanceToStep(e2, TurnStep.DeclareAttackers);
        Assert.True(s2.Battlefield.Count(id => s2.GetCard(id).Definition.Name == "Phyrexian Myr") >= 2);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s2, myr, "Haste"));
        Run(e2, new DeclareAttackersAction(0, new Dictionary<int, int> { [redoubled.InstanceId] = 1 }));
        DrainStackAndChoices(e2, s2);
        Assert.True(s2.Battlefield.Count(id => s2.GetCard(id).IsToken && CardCharacteristicEvaluator.IsCreature(s2, s2.GetCard(id))) >= 2);

        // Ashling + Abstract Paintmage Main 1
        var (e3, s3) = CreateMain1(2);
        SeedLibraries(s3);
        var ashDef = new CardDefinition
        {
            OracleId = "ash", ScryfallId = "ash", Name = "Ashling, Rekindled // Ashling, Rimebound", ManaCost = "{1}{R}", ManaValue = 2,
            TypeLine = "Legendary Creature — Elemental Sorcerer", Types = ["Creature"], Colors = ["R"], BasePower = "1", BaseToughness = "3",
            BackFace = new CardFaceDefinition { Name = "Ashling, Rimebound", TypeLine = "Legendary Creature — Elemental Wizard", Types = ["Creature"], BasePower = "1", BaseToughness = "3" }
        };
        var ash = s3.CreateCardInstance(ashDef, 0, Zone.Battlefield);
        s3.CreateCardInstance(Card("Abstract Paintmage", "{U}{U/R}{R}", ["Creature"], "2", "2", colors: ["U", "R"]), 0, Zone.Battlefield);
        AdvanceToTurnStep(e3, 3, TurnStep.Main1);
        DrainStackAndChoices(e3, s3);
        Assert.True(ash.IsTransformed); // paid {U} from Abstract Paintmage!

        // All 11 Rootha lands
        var (e4, s4) = CreateMain1(2);
        SeedLibraries(s4);
        s4.Players[0].BonusLandsThisTurn += 20;
        s4.CreateCardInstance(Basic("Island"), 0, Zone.Hand);
        var frostboil = s4.CreateCardInstance(Land("Frostboil Snarl", "As this land enters, you may reveal an Island or Mountain card from your hand. If you don't, this land enters tapped.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var canal = s4.CreateCardInstance(Land("Spirebluff Canal", "This land enters tapped unless you control two or fewer other lands.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var reef = s4.CreateCardInstance(Land("Shivan Reef", "{T}: Add {C}.\n{T}: Add {U} or {R}. This land deals 1 damage to you."), 0, Zone.Hand);
        var coastal = s4.CreateCardInstance(Land("Coastal Peak", "This land enters tapped.\nCycling {2}", ["Island", "Mountain"]), 0, Zone.Hand);
        var molten = s4.CreateCardInstance(Land("Molten Tributary", "This land enters tapped.", ["Island", "Mountain"]), 0, Zone.Hand);
        var geyser = s4.CreateCardInstance(Land("Scorched Geyser", "This land enters tapped unless you control two or more basic lands.", ["Island", "Mountain"]), 0, Zone.Hand);
        var springs = s4.CreateCardInstance(Land("Turbulent Springs", "This land enters tapped unless your opponents control eight or more lands.", ["Island", "Mountain"]), 0, Zone.Hand);
        var campus = s4.CreateCardInstance(Land("Prismari Campus", "This land enters tapped.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var summit = s4.CreateCardInstance(Land("Spectacle Summit", "This land enters tapped.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var temple = s4.CreateCardInstance(Land("Temple of Epiphany", "This land enters tapped.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var spire = s4.CreateCardInstance(Land("Restless Spire", "This land enters tapped.\n{T}: Add {U} or {R}."), 0, Zone.Hand);
        var lake = s4.CreateCardInstance(Land("Ferrous Lake", "{1}, {T}: Add {U}{R}."), 0, Zone.Battlefield);

        Run(e4, new PlayLandAction(0, frostboil.InstanceId)); Assert.False(frostboil.IsTapped);
        Run(e4, new PlayLandAction(0, canal.InstanceId)); Assert.False(canal.IsTapped);
        Run(e4, new PlayLandAction(0, reef.InstanceId)); Assert.False(reef.IsTapped);
        Run(e4, new PlayLandAction(0, coastal.InstanceId)); Assert.True(coastal.IsTapped);
        Run(e4, new PlayLandAction(0, molten.InstanceId)); Assert.True(molten.IsTapped);
        Run(e4, new PlayLandAction(0, geyser.InstanceId)); Assert.True(geyser.IsTapped);
        for (var i = 0; i < 8; i++) s4.CreateCardInstance(Basic("Mountain"), 1, Zone.Battlefield);
        Run(e4, new PlayLandAction(0, springs.InstanceId)); Assert.False(springs.IsTapped);
        Run(e4, new PlayLandAction(0, campus.InstanceId));
        Run(e4, new PlayLandAction(0, summit.InstanceId));
        Run(e4, new PlayLandAction(0, temple.InstanceId)); DrainStackAndChoices(e4, s4);
        Run(e4, new PlayLandAction(0, spire.InstanceId));

        s4.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(e4, new ActivateAbilityAction(0, lake.InstanceId, 0));
        Assert.True(s4.Players[0].ManaPool.Blue >= 1 && s4.Players[0].ManaPool.Red >= 1);

        spire.IsTapped = false;
        Run(e4, new ActivateAbilityAction(0, spire.InstanceId, 0));
        ResolveTopOfStack(e4);
        Assert.True(CardCharacteristicEvaluator.IsCreature(s4, spire));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s4, spire, "First strike"));
        _ = bombard; _ = tellah;
    }

    private static void SeedLibraries(GameState state)
    {
        for (var p = 0; p < state.Players.Count; p++)
            for (var i = 0; i < 35; i++)
                state.CreateCardInstance(Card($"Lib_{p}_{i}", "{1}", ["Artifact"]), p, Zone.Library);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state)
    {
        for (var guard = 0; guard < 120; guard++)
        {
            if (state.PendingOptionChoices.Count > 0) { var oc = state.PendingOptionChoices[0]; Run(engine, new ResolveOptionChoiceAction(oc.PlayerId, oc.ChoiceId, 0)); continue; }
            if (state.PendingCardChoices.Count > 0)
            {
                var cc = state.PendingCardChoices[0];
                var count = cc.MinSelect > 0 ? cc.MinSelect : Math.Min(1, cc.MaxSelect);
                Run(engine, new ResolveCardChoiceAction(cc.PlayerId, cc.ChoiceId, cc.EligibleCardInstanceIds.Take(count).ToArray()));
                continue;
            }
            if (state.PendingTargetChoices.Count > 0)
            {
                var tc = state.PendingTargetChoices[0];
                if (tc.EligiblePlayerIds.Count > 0) Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, tc.EligiblePlayerIds[0], true));
                else if (tc.EligibleCardIds.Count > 0) Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, tc.EligibleCardIds[0], false));
                else Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, null, false));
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

    private static CardDefinition Card(string name, string cost, string[] types, string? pow = null, string? tgh = null, string oracle = "", string[]? keywords = null, string[]? subtypes = null, string[]? colors = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'), ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, ManaValue = ManaCostParser.Parse(cost).ManaValue,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes ?? [],
        Colors = colors ?? [], Keywords = keywords ?? [], BasePower = pow, BaseToughness = tgh, OracleText = oracle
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
