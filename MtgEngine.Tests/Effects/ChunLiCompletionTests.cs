using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using Xunit;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class ChunLiCompletionTests
{
    [Fact]
    public void P21_ChunLi_NewCards_DigThroughTime_NexusOfFate_RestorationMagic_ReinsOfPower_SingleCombat_Hurkyl_Mangara_Metallurgic_SentinelTower_SphinxBoneWand_AndLands_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Dig Through Time with Delve (exile 6 from graveyard -> pay only {U}{U}, pick 2 of top 7)
        var delveCards = Enumerable.Range(0, 6).Select(i => state.CreateCardInstance(Card($"Gy{i}", "{1}", ["Artifact"]), 0, Zone.Graveyard).InstanceId).ToArray();
        var dig = state.CreateCardInstance(Card("Dig Through Time", "{6}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        var handBeforeDig = state.Players[0].Hand.Count;
        Run(engine, new CastSpellAction(0, dig.InstanceId, AdditionalCostCardIds: delveCards));
        DrainStackAndChoices(engine, state);
        Assert.All(delveCards, id => Assert.Equal(Zone.Exile, state.GetCard(id).CurrentZone));
        Assert.Equal(handBeforeDig - 1 + 2, state.Players[0].Hand.Count);

        // Metallurgic Summonings + Sentinel Tower + Sphinx-Bone Wand + Restoration Magic (Cura + Curaga)
        var metallurgic = state.CreateCardInstance(Card("Metallurgic Summonings", "{3}{U}{U}", ["Enchantment"], colors: ["U"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Sentinel Tower", "{4}", ["Artifact"]), 0, Zone.Battlefield);
        var wand = state.CreateCardInstance(Card("Sphinx-Bone Wand", "{7}", ["Artifact"]), 0, Zone.Battlefield);
        var resto = state.CreateCardInstance(Card("Restoration Magic", "{W}", ["Instant"], colors: ["W"]), 0, Zone.Hand);
        var targetPerm = state.CreateCardInstance(Card("My Soldier", "{1}{W}", ["Creature"], "2", "2", subtypes: ["Soldier"], colors: ["W"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var p1LifeBefore = state.Players[1].Life;
        Run(engine, new CastSpellAction(0, resto.InstanceId, [targetPerm.InstanceId], SelectedModes: [1])); // Cura: +{1}, +3 life
        DrainStackAndChoices(engine, state);
        Assert.Equal(43, state.Players[0].Life);
        Assert.Contains("Indestructible", targetPerm.UntilEndOfTurnKeywords);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Construct");
        Assert.Equal(1, wand.Counters[CounterType.Charge]);
        Assert.True(state.Players[1].Life < p1LifeBefore);

        // Curaga mode (mode 2: +{3}{W}, +6 life)
        var resto2 = state.CreateCardInstance(Card("Restoration Magic", "{W}", ["Instant"], colors: ["W"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.White, 5);
        Run(engine, new CastSpellAction(0, resto2.InstanceId, SelectedModes: [2]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(49, state.Players[0].Life);
        Assert.Equal(2, wand.Counters[CounterType.Charge]);

        // Metallurgic Summonings activated ability (with 6+ artifacts) returns all instants/sorceries from graveyard to hand
        for (var i = 0; i < 4; i++) state.CreateCardInstance(Card($"Rock{i}", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 5);
        Run(engine, new ActivateAbilityAction(0, metallurgic.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, metallurgic.CurrentZone);
        Assert.Equal(Zone.Hand, dig.CurrentZone);

        // Nexus of Fate gives extra turn AND shuffles into library instead of graveyard!
        var nexus = state.CreateCardInstance(Card("Nexus of Fate", "{5}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 7);
        Run(engine, new CastSpellAction(0, nexus.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Library, nexus.CurrentZone);
        Assert.Contains(0, state.ExtraTurnPlayerIds);

        // Reins of Power swaps control until end of turn with Haste
        var oppBear = state.CreateCardInstance(Card("Opp Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        oppBear.IsTapped = true;
        var reins = state.CreateCardInstance(Card("Reins of Power", "{2}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 4);
        Run(engine, new CastSpellAction(0, reins.InstanceId, [1]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(0, oppBear.ControllerId);
        Assert.False(oppBear.IsTapped);
        Assert.Contains("Haste", oppBear.UntilEndOfTurnKeywords);
        Assert.Equal(1, targetPerm.ControllerId);

        // Lands: Fortified Beachhead, Seachrome Coast, Irrigated Farmland, Mystic Sanctuary, Maze of Ith
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        s2.Players[0].BonusLandsThisTurn += 10;
        var sol = s2.CreateCardInstance(Card("Soldier Dude", "{W}", ["Creature"], "1", "1", subtypes: ["Soldier"], colors: ["W"]), 0, Zone.Battlefield);
        var beachhead = s2.CreateCardInstance(Land("Fortified Beachhead", "As this land enters, you may reveal a Soldier card from your hand. This land enters tapped unless you revealed a Soldier card this way or you control a Soldier.\n{T}: Add {W} or {U}."), 0, Zone.Hand);
        var coast = s2.CreateCardInstance(Land("Seachrome Coast", "This land enters tapped unless you control two or fewer other lands.\n{T}: Add {W} or {U}."), 0, Zone.Hand);
        var farmland = s2.CreateCardInstance(Land("Irrigated Farmland", "This land enters tapped.\nCycling {2}", ["Plains", "Island"]), 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, beachhead.InstanceId));
        Assert.False(beachhead.IsTapped);
        Run(e2, new PlayLandAction(0, coast.InstanceId));
        Assert.False(coast.IsTapped);
        Run(e2, new PlayLandAction(0, farmland.InstanceId));
        Assert.True(farmland.IsTapped);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 5);
        Run(e2, new ActivateAbilityAction(0, beachhead.InstanceId, 0));
        ResolveTopOfStack(e2);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(s2, sol));

        // Mystic Sanctuary enters untapped with 3+ other Islands and puts instant/sorcery from graveyard on top of library
        for (var i = 0; i < 3; i++) s2.CreateCardInstance(Basic("Island"), 0, Zone.Battlefield);
        var gySpell = s2.CreateCardInstance(Card("Opt", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Graveyard);
        var sanctuary = s2.CreateCardInstance(Land("Mystic Sanctuary", "This land enters tapped unless you control three or more other Islands.", ["Island"]), 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, sanctuary.InstanceId));
        Assert.False(sanctuary.IsTapped);
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Library, gySpell.CurrentZone);
        Assert.Equal(gySpell.InstanceId, s2.Players[0].Library[^1]);

        // Hurkyl End Step + Single Combat + Maze of Ith + Mangara
        var (e3, s3) = CreateMain1(2);
        SeedLibraries(s3);
        s3.CreateCardInstance(Card("Hurkyl, Master Wizard", "{1}{U}{U}", ["Creature"], "2", "4", colors: ["U"]), 0, Zone.Battlefield);
        var mangara = s3.CreateCardInstance(Card("Mangara, the Diplomat", "{3}{W}", ["Creature"], "2", "4", keywords: ["Lifelink"], colors: ["W"]), 1, Zone.Battlefield);
        var maze = s3.CreateCardInstance(Land("Maze of Ith", ""), 1, Zone.Battlefield);
        var atk1 = s3.CreateCardInstance(Card("Atk1", "{1}{W}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var atk2 = s3.CreateCardInstance(Card("Atk2", "{1}{W}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        atk1.HasSummoningSickness = false;
        atk2.HasSummoningSickness = false;

        // P0 casts 2 spells -> Mangara (P1) draws 1 on P0's 2nd spell!
        var p1HandBeforeSpells = s3.Players[1].Hand.Count;
        var sp1 = s3.CreateCardInstance(Card("Opt", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        var sp2 = s3.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        s3.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(e3, new CastSpellAction(0, sp1.InstanceId));
        DrainStackAndChoices(e3, s3);
        Run(e3, new CastSpellAction(0, sp2.InstanceId));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(p1HandBeforeSpells + 1, s3.Players[1].Hand.Count); // Mangara 2nd spell draw

        // Attack with 2 creatures -> Mangara draws 1 AND P1 activates Maze of Ith on atk1 -> untaps & prevents damage!
        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        var p1HandBeforeAtk = s3.Players[1].Hand.Count;
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [atk1.InstanceId] = 1, [atk2.InstanceId] = 1 }));
        PassPriority(e3); // P0 passes -> P1 gets priority to activate Maze of Ith!
        Run(e3, new ActivateAbilityAction(1, maze.InstanceId, 0, [atk1.InstanceId]));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(p1HandBeforeAtk + 1, s3.Players[1].Hand.Count); // Mangara 2+ attackers draw
        Assert.False(atk1.IsTapped);
        Assert.Equal(38, s3.Players[1].Life); // only atk2 (2 dmg) dealt damage, atk1 (3 dmg) prevented!

        // Main2: Single Combat sacrifices extra creatures and blocks casting creatures
        AdvanceToStep(e3, TurnStep.Main2);
        var sc = s3.CreateCardInstance(Card("Single Combat", "{3}{W}{W}", ["Sorcery"], colors: ["W"]), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.White, 5);
        Run(e3, new CastSpellAction(0, sc.InstanceId));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(1, s3.Battlefield.Count(id => s3.GetCard(id).ControllerId == 0 && CardCharacteristicEvaluator.IsCreature(s3, s3.GetCard(id))));
        var blockedBear = s3.CreateCardInstance(Card("Blocked Bear", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.False(e3.ExecuteAction(new CastSpellAction(0, blockedBear.InstanceId)).IsSuccess);

        // End Step: Hurkyl reveals top 5 and puts matching Artifact/Instant into hand
        var topArt = s3.CreateCardInstance(Card("Top Art", "{1}", ["Artifact"]), 0, Zone.Library);
        AdvanceToStep(e3, TurnStep.EndStep);
        DrainStackAndChoices(e3, s3);
        Assert.Equal(Zone.Hand, topArt.CurrentZone);
        _ = mangara;
    }

    [Fact]
    public void P21_ChunLi_PreviouslyImplementedCards_And_DovinsVeto_ShouldAllWork()
    {
        var (engine, state) = CreateMain1(2);
        SeedLibraries(state);

        // Dovin's Veto: cannot be countered, counters noncreature spell
        var targetArt = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Hand);
        var veto = state.CreateCardInstance(Card("Dovin's Veto", "{W}{U}", ["Instant"], oracle: "This spell can't be countered.\nCounter target noncreature spell.", colors: ["W", "U"]), 0, Zone.Hand);
        var cs = state.CreateCardInstance(Card("Counterspell", "{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, targetArt.InstanceId));
        var artStack = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new CastSpellAction(0, veto.InstanceId, [artStack]));
        var vetoStack = state.Stack[^1].StackItemId;
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        Run(engine, new CastSpellAction(0, cs.InstanceId, [vetoStack]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, targetArt.CurrentZone); // Veto wasn't countered and countered Sol Ring!

        // Case of the Ransacked Lab (-1 instant/sorcery + solves at 4+ casts), Mindsplice Apparatus, Leonin Lightscribe
        var caseLab = state.CreateCardInstance(Card("Case of the Ransacked Lab", "{2}{U}", ["Enchantment"], colors: ["U"]), 0, Zone.Battlefield);
        var mindsplice = state.CreateCardInstance(Card("Mindsplice Apparatus", "{3}{U}", ["Artifact"], colors: ["U"]), 0, Zone.Battlefield);
        mindsplice.Counters[CounterType.Oil] = 2;
        var lightscribe = state.CreateCardInstance(Card("Leonin Lightscribe", "{1}{W}", ["Creature"], "2", "2", colors: ["W"]), 0, Zone.Battlefield);
        var leap = state.CreateCardInstance(Card("Leap", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        var shadowRift = state.CreateCardInstance(Card("Shadow Rift", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        var showConf = state.CreateCardInstance(Card("Show of Confidence", "{1}{W}", ["Instant"], colors: ["W"]), 0, Zone.Hand);
        var thoughtScour = state.CreateCardInstance(Card("Thought Scour", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        Run(engine, new CastSpellAction(0, leap.InstanceId, [lightscribe.InstanceId]));
        DrainStackAndChoices(engine, state);
        Run(engine, new CastSpellAction(0, shadowRift.InstanceId, [lightscribe.InstanceId]));
        DrainStackAndChoices(engine, state);
        Run(engine, new CastSpellAction(0, showConf.InstanceId, [lightscribe.InstanceId]));
        DrainStackAndChoices(engine, state);
        Run(engine, new CastSpellAction(0, thoughtScour.InstanceId, [1]));
        DrainStackAndChoices(engine, state);
        Assert.Contains("Flying", lightscribe.UntilEndOfTurnKeywords);
        Assert.Contains("Shadow", lightscribe.UntilEndOfTurnKeywords);
        Assert.Contains("Vigilance", lightscribe.UntilEndOfTurnKeywords);
        Assert.True(CardCharacteristicEvaluator.GetEffectivePower(state, lightscribe) >= 6);

        // Mother of Runes, Stenn, Arch of Orazca, Otawara, Solve the Equation, Whir of Invention, Windfall
        var mom = state.CreateCardInstance(Card("Mother of Runes", "{W}", ["Creature"], "1", "1", colors: ["W"]), 0, Zone.Battlefield);
        mom.HasSummoningSickness = false;
        Run(engine, new ActivateAbilityAction(0, mom.InstanceId, 0, [lightscribe.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.True(mom.IsTapped);

        var stenn = state.CreateCardInstance(Card("Stenn, Paranoid Partisan", "{W}{U}", ["Creature"], "2", "2", colors: ["W", "U"]), 0, Zone.Battlefield);
        stenn.IsTapped = true;
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new ActivateAbilityAction(0, stenn.InstanceId, 0));
        DrainStackAndChoices(engine, state);
        Assert.False(stenn.IsTapped);

        var arch = state.CreateCardInstance(Card("Arch of Orazca", "", ["Land"]), 0, Zone.Battlefield);
        for (var i = 0; i < 8; i++) state.CreateCardInstance(Basic("Island"), 0, Zone.Battlefield);
        var handBeforeArch = state.Players[0].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 5);
        Run(engine, new ActivateAbilityAction(0, arch.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(handBeforeArch + 1, state.Players[0].Hand.Count);

        var oppPerm = state.CreateCardInstance(Card("Opp Rock", "{2}", ["Artifact"]), 1, Zone.Battlefield);
        var otawara = state.CreateCardInstance(Card("Otawara, Soaring City", "", ["Land"], oracle: "Channel — {3}{U}, Discard Otawara, Soaring City: Return target artifact, creature, enchantment, or planeswalker you don't control to its owner's hand."), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 4);
        Run(engine, new ActivateHandAbilityAction(0, otawara.InstanceId, 0, [oppPerm.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, oppPerm.CurrentZone);

        // Solve the Equation, Whir of Invention, Windfall, Final Showdown
        var libInst = state.CreateCardInstance(Card("Brainstorm", "{U}", ["Instant"], colors: ["U"]), 0, Zone.Library);
        var libArt = state.CreateCardInstance(Card("Mana Vault", "{1}", ["Artifact"]), 0, Zone.Library);
        var solve = state.CreateCardInstance(Card("Solve the Equation", "{2}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        var whir = state.CreateCardInstance(Card("Whir of Invention", "{X}{U}{U}{U}", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        var windfall = state.CreateCardInstance(Card("Windfall", "{2}{U}", ["Sorcery"], colors: ["U"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 8);
        Run(engine, new CastSpellAction(0, solve.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Hand, libInst.CurrentZone);
        Run(engine, new CastSpellAction(0, whir.InstanceId, XValue: 1));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var whirSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, whirSearch.SearchId, [libArt.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, libArt.CurrentZone);
        Run(engine, new CastSpellAction(0, windfall.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.NotEmpty(state.Players[0].Hand);

        // End Step solves Case of the Ransacked Lab
        AdvanceToStep(engine, TurnStep.EndStep);
        DrainStackAndChoices(engine, state);
        Assert.True(caseLab.IsCaseSolved);

        // Condemn & Aetherize & Final Showdown
        var (e2, s2) = CreateMain1(2);
        SeedLibraries(s2);
        var atkA = s2.CreateCardInstance(Card("AtkA", "{1}{G}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var atkB = s2.CreateCardInstance(Card("AtkB", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        atkA.HasSummoningSickness = false;
        atkB.HasSummoningSickness = false;
        var condemn = s2.CreateCardInstance(Card("Condemn", "{W}", ["Instant"], colors: ["W"]), 1, Zone.Hand);
        var aetherize = s2.CreateCardInstance(Card("Aetherize", "{3}{U}", ["Instant"], colors: ["U"]), 1, Zone.Hand);
        var showdown = s2.CreateCardInstance(Card("Final Showdown", "{W}", ["Instant"], colors: ["W"]), 1, Zone.Hand);
        AdvanceToStep(e2, TurnStep.DeclareAttackers);
        Run(e2, new DeclareAttackersAction(0, new Dictionary<int, int> { [atkA.InstanceId] = 1, [atkB.InstanceId] = 1 }));
        PassPriority(e2);
        s2.Players[1].ManaPool.Add(ManaColor.White, 1);
        Run(e2, new CastSpellAction(1, condemn.InstanceId, [atkA.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Library, atkA.CurrentZone);
        PassPriority(e2);
        s2.Players[1].ManaPool.Add(ManaColor.Blue, 4);
        Run(e2, new CastSpellAction(1, aetherize.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Hand, atkB.CurrentZone);

        var bearS = s2.CreateCardInstance(Card("BearS", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        PassPriority(e2);
        s2.Players[1].ManaPool.Add(ManaColor.White, 6);
        Run(e2, new CastSpellAction(1, showdown.InstanceId, SelectedModes: [2]));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Graveyard, bearS.CurrentZone);
    }

    private static void SeedLibraries(GameState state)
    {
        for (var p = 0; p < state.Players.Count; p++)
            for (var i = 0; i < 30; i++)
                state.CreateCardInstance(Card($"Lib_{p}_{i}", "{1}", ["Artifact"]), p, Zone.Library);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state)
    {
        for (var guard = 0; guard < 100; guard++)
        {
            if (state.PendingOptionChoices.Count > 0) { var oc = state.PendingOptionChoices[0]; Run(engine, new ResolveOptionChoiceAction(oc.PlayerId, oc.ChoiceId, 0)); continue; }
            if (state.PendingLibrarySearches.Count > 0)
            {
                var ls = state.PendingLibrarySearches[0];
                Run(engine, new ResolveLibrarySearchAction(ls.PlayerId, ls.SearchId, ls.EligibleCardInstanceIds.Take(1).ToArray()));
                continue;
            }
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
                var opp = tc.EligiblePlayerIds.FirstOrDefault(id => id != tc.PlayerId);
                if (tc.EligiblePlayerIds.Contains(opp) && opp != tc.PlayerId) Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, opp, true));
                else if (tc.EligiblePlayerIds.Count > 0) Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, tc.EligiblePlayerIds[0], true));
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
