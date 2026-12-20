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
/// P-21: Pruebas de cierre para todas las cartas pendientes de lord_windgrace.txt
/// (8 cartas nuevas + 19 implementadas sin test directo + 4 tierras genéricas).
/// </summary>
public sealed class WindgraceCompletionTests
{
    [Fact]
    public void P21_Windgrace_NewCards_Burgeoning_Craterhoof_DreadPresence_Druid_Moraug_Szarel_Tiller_WillOfSultai_ShouldWork()
    {
        // Burgeoning: opponent plays land -> put land from hand onto battlefield
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Card("Burgeoning", "{G}", ["Enchantment"]), 1, Zone.Battlefield);
        var p1Land = state.CreateCardInstance(TestCards.Forest(), 1, Zone.Hand);
        var p0Land = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, p0Land.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var burgChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(1, burgChoice.ChoiceId, [p1Land.InstanceId]));
        Assert.Equal(Zone.Battlefield, p1Land.CurrentZone);

        // Craterhoof Behemoth: ETB +X/+X and Trample to controlled creatures
        var elf = state.CreateCardInstance(Card("Elf", "{G}", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var hoof = state.CreateCardInstance(Card("Craterhoof Behemoth", "{5}{G}{G}{G}", ["Creature"], "5", "5", keywords: ["Haste"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 8);
        Run(engine, new CastSpellAction(0, hoof.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, elf));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, elf, "Trample"));

        // Dread Presence: Swamp enters -> mode 0 draw/lose 1 life; mode 1 deal 2 damage & gain 2 life
        var (e2, s2) = CreateMain1();
        s2.Players[0].BonusLandsThisTurn += 5;
        s2.CreateCardInstance(Card("Dread Presence", "{3}{B}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var swamp1 = s2.CreateCardInstance(Basic("Swamp"), 0, Zone.Hand);
        var swamp2 = s2.CreateCardInstance(Basic("Swamp"), 0, Zone.Hand);
        var life0 = s2.Players[0].Life;
        var hand0 = s2.Players[0].Hand.Count;
        Run(e2, new PlayLandAction(0, swamp1.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var dpOpt1 = Assert.Single(s2.PendingOptionChoices);
        Run(e2, new ResolveOptionChoiceAction(0, dpOpt1.ChoiceId, 0));
        Assert.Equal(life0 - 1, s2.Players[0].Life);
        Assert.Equal(hand0, s2.Players[0].Hand.Count); // -1 played + 1 drawn

        var oppLife = s2.Players[1].Life;
        Run(e2, new PlayLandAction(0, swamp2.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var dpOpt2 = Assert.Single(s2.PendingOptionChoices);
        Run(e2, new ResolveOptionChoiceAction(0, dpOpt2.ChoiceId, 1));
        var dpTarget = Assert.Single(s2.PendingTargetChoices);
        Run(e2, new ResolveTargetChoiceAction(0, dpTarget.ChoiceId, 1, TargetIsPlayer: true));
        Assert.Equal(oppLife - 2, s2.Players[1].Life);
        Assert.Equal(life0 + 1, s2.Players[0].Life);

        // Druid of Purification: each player may destroy an artifact/enchantment controller doesn't control
        var oppArt = s2.CreateCardInstance(Card("Opp Sol Ring", "{1}", ["Artifact"]), 1, Zone.Battlefield);
        var druid = s2.CreateCardInstance(Card("Druid of Purification", "{3}{G}", ["Creature"], "2", "3"), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(e2, new CastSpellAction(0, druid.InstanceId));
        while (s2.Stack.Count > 0 && !s2.HasPendingDecision) PassPriority(e2);
        var druidChoice0 = s2.PendingCardChoices.First(c => c.PlayerId == 0);
        Run(e2, new ResolveCardChoiceAction(0, druidChoice0.ChoiceId, [oppArt.InstanceId]));
        var druidChoice1 = s2.PendingCardChoices.First(c => c.PlayerId == 1);
        Run(e2, new ResolveCardChoiceAction(1, druidChoice1.ChoiceId, []));
        Assert.Equal(Zone.Graveyard, oppArt.CurrentZone);

        // Moraug, Fury of Akoum: Landfall in Main2 grants extra combat + untap + +1/+0 per attack
        var (e3, s3) = CreateMain1();
        var moraug = s3.CreateCardInstance(Card("Moraug, Fury of Akoum", "{4}{R}{R}", ["Creature"], "6", "6"), 0, Zone.Battlefield);
        var warrior = s3.CreateCardInstance(Card("Warrior", "{1}{R}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [warrior.InstanceId] = 1 }));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(s3, warrior));
        AdvanceToStep(e3, TurnStep.Main2);
        var m2Land = s3.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        Run(e3, new PlayLandAction(0, m2Land.InstanceId));
        DrainStackAndChoices(e3, s3);
        Assert.Equal(1, s3.ExtraCombatPhasesAfterMain);
        AdvanceToStep(e3, TurnStep.BeginningOfCombat);
        Assert.False(warrior.IsTapped);
        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [warrior.InstanceId] = 1 }));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(s3, warrior));

        // Szarel, Genesis Shepherd + Tiller Engine + Will of the Sultai
        var (e4, s4) = CreateMain1();
        s4.Players[0].BonusLandsThisTurn += 5;
        var szarel = s4.CreateCardInstance(Card("Szarel, Genesis Shepherd", "{2}{B}{R}{G}", ["Creature"], "2", "5"), 0, Zone.Battlefield, isCommander: true);
        s4.Players[0].CommanderIds.Add(szarel.InstanceId);
        var gyLand = s4.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        Run(e4, new PlayLandAction(0, gyLand.InstanceId));
        Assert.Equal(Zone.Battlefield, gyLand.CurrentZone);

        var otherCreature = s4.CreateCardInstance(Card("Ally", "{1}{G}", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var sacFodder = s4.CreateCardInstance(Card("Fodder", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        var sacEvents = new List<MtgEngine.Core.Events.GameEvent>();
        PermanentLifecycleHelper.SacrificePermanent(s4, sacFodder.InstanceId, sacEvents);
        new TriggerManager().QueueTriggers(s4, sacEvents, 0);
        DrainStackAndChoices(e4, s4, otherCreature.InstanceId);
        Assert.Equal(2, otherCreature.Counters[CounterType.PlusOnePlusOne]);

        // Tiller Engine: tapped land enters -> untaps it (mode 0) or taps opp nonland (mode 1)
        s4.CreateCardInstance(Card("Tiller Engine", "{2}", ["Artifact", "Creature"], "1", "3"), 0, Zone.Battlefield);
        var tapLand = s4.CreateCardInstance(Land("Festering Thicket", "This land enters tapped.\nCycling {2}", ["Swamp", "Forest"]), 0, Zone.Hand);
        Run(e4, new PlayLandAction(0, tapLand.InstanceId));
        while (s4.Stack.Count > 0 && !s4.HasPendingDecision) PassPriority(e4);
        var teOpt = Assert.Single(s4.PendingOptionChoices);
        Run(e4, new ResolveOptionChoiceAction(0, teOpt.ChoiceId, 0));
        Assert.False(tapLand.IsTapped);

        // Will of the Sultai: controls commander -> chooses both modes!
        var gyLand2 = s4.CreateCardInstance(Basic("Swamp"), 0, Zone.Graveyard);
        var will = s4.CreateCardInstance(Card("Will of the Sultai", "{4}{G}", ["Sorcery"]), 0, Zone.Hand);
        s4.Players[0].ManaPool.Add(ManaColor.Green, 5);
        var oppLibBefore = s4.Players[1].Library.Count;
        Run(e4, new CastSpellAction(0, will.InstanceId, [1, otherCreature.InstanceId], SelectedModes: [0, 1]));
        DrainStackAndChoices(e4, s4);
        Assert.Equal(oppLibBefore - 3, s4.Players[1].Library.Count);
        Assert.Equal(Zone.Battlefield, gyLand2.CurrentZone);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(s4, otherCreature, "Trample"));
        Assert.True(otherCreature.Counters[CounterType.PlusOnePlusOne] >= 4);
    }

    [Fact]
    public void P21_Windgrace_PreviouslyImplementedPermanentsAndSpells_ShouldAllWork()
    {
        // Avenger of Zendikar, Rampaging Baloths, Tireless Tracker, Titania, World Shaper, Azusa, Oracle, Prismatic Omen, Spelunking, Need for Speed
        var (engine, state) = CreateMain1();
        state.CreateCardInstance(Card("Azusa, Lost but Seeking", "{2}{G}", ["Creature"], "1", "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Oracle of Mul Daya", "{3}{G}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        Assert.Equal(4, LandEntryRules.GetEffectiveMaxLandsPerTurn(state, state.Players[0]));
        Assert.True(StaticPermissionRules.CanLookAtTopOfLibrary(state, 0));

        var prOmen = state.CreateCardInstance(Card("Prismatic Omen", "{1}{G}", ["Enchantment"]), 0, Zone.Battlefield);
        var waste = state.CreateCardInstance(Land("Plain Land", ""), 0, Zone.Battlefield);
        Assert.Contains("Island", CardCharacteristicEvaluator.GetEffectiveSubtypes(state, waste));

        // Spelunking: lands enter untapped + ETB draws 1 + puts Cave from hand for +4 life
        var cave = state.CreateCardInstance(Land("Hidden Cave", "This land enters tapped.", ["Cave"]), 0, Zone.Hand);
        var spelunking = state.CreateCardInstance(Card("Spelunking", "{2}{G}", ["Enchantment"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        var lifeBefore = state.Players[0].Life;
        Run(engine, new CastSpellAction(0, spelunking.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var spChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, spChoice.ChoiceId, [cave.InstanceId]));
        Assert.Equal(Zone.Battlefield, cave.CurrentZone);
        Assert.False(cave.IsTapped);
        Assert.Equal(lifeBefore + 4, state.Players[0].Life);

        // Avenger of Zendikar + Rampaging Baloths + Tireless Tracker
        var avenger = state.CreateCardInstance(Card("Avenger of Zendikar", "{5}{G}{G}", ["Creature"], "5", "5"), 0, Zone.Hand);
        state.CreateCardInstance(Card("Rampaging Baloths", "{4}{G}{G}", ["Creature"], "6", "6"), 0, Zone.Battlefield);
        var tracker = state.CreateCardInstance(Card("Tireless Tracker", "{2}{G}", ["Creature"], "3", "2"), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Green, 7);
        Run(engine, new CastSpellAction(0, avenger.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Plant") >= 2);
        var triggerLand = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, triggerLand.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Beast");
        var clue = state.Battlefield.Select(state.GetCard).First(c => c.Definition.Name == "Clue");
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, clue.InstanceId, 0));
        DrainStackAndChoices(engine, state);
        Assert.Equal(1, tracker.Counters[CounterType.PlusOnePlusOne]);

        // Need for Speed + Titania, Protector of Argoth + World Shaper
        var need = state.CreateCardInstance(Card("Need for Speed", "{R}", ["Enchantment"]), 0, Zone.Battlefield);
        var titania = state.CreateCardInstance(Card("Titania, Protector of Argoth", "{3}{G}{G}", ["Creature"], "5", "3"), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, need.InstanceId, 0, [titania.InstanceId], CostCardIds: [triggerLand.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, titania, "Haste"));
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Elemental");

        // World Shaper dies -> returns all graveyard lands tapped; Splendid Reclamation; Skyshroud Claim; Gaze of Granite; Torment of Hailfire
        var shaper = state.CreateCardInstance(Card("World Shaper", "{3}{G}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var gaze = state.CreateCardInstance(Card("Gaze of Granite", "{X}{B}{B}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 3);
        state.Players[0].ManaPool.Add(ManaColor.Green, 5);
        Run(engine, new CastSpellAction(0, gaze.InstanceId, XValue: 4));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, shaper.CurrentZone);
        Assert.Equal(Zone.Battlefield, triggerLand.CurrentZone);

        var gyReclaim = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var splendid = state.CreateCardInstance(Card("Splendid Reclamation", "{3}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, splendid.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, gyReclaim.CurrentZone);

        var claim = state.CreateCardInstance(Card("Skyshroud Claim", "{3}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, claim.InstanceId));
        ResolveTopOfStack(engine);
        var claimSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, claimSearch.SearchId, [claimSearch.EligibleCardInstanceIds[0]]));

        var oppLifeBefore = state.Players[1].Life;
        var torment = state.CreateCardInstance(Card("Torment of Hailfire", "{X}{B}{B}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(engine, new CastSpellAction(0, torment.InstanceId, XValue: 2));
        DrainStackAndChoices(engine, state);
        Assert.Equal(oppLifeBefore - 6, state.Players[1].Life);
    }

    [Fact]
    public void P21_Windgrace_Lands_DarkDepths_Maestros_Riveteers_MountainValley_RockyTarPit_And_GenericLands_ShouldWork()
    {
        // Dark Depths: enters with 10 Ice counters -> removing last creates 20/20 Marit Lage
        var (engine, state) = CreateMain1();
        state.Players[0].BonusLandsThisTurn += 20;
        var depths = state.CreateCardInstance(Land("Dark Depths", ""), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, depths.InstanceId));
        Assert.Equal(10, depths.Counters[CounterType.Ice]);
        depths.Counters[CounterType.Ice] = 1;
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new ActivateAbilityAction(0, depths.InstanceId, 0));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, depths.CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Marit Lage");

        // Maestros Theater & Riveteers Overlook: ETB sacrifice + search + gain 1 life
        foreach (var (name, sub) in new[] { ("Maestros Theater", "Island"), ("Riveteers Overlook", "Forest") })
        {
            state.CreateCardInstance(Basic(sub), 0, Zone.Library);
            var land = state.CreateCardInstance(Land(name, ""), 0, Zone.Hand);
            var lifeBefore = state.Players[0].Life;
            Run(engine, new PlayLandAction(0, land.InstanceId));
            ResolveTopOfStack(engine);
            var search = Assert.Single(state.PendingLibrarySearches);
            Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [search.EligibleCardInstanceIds[0]]));
            Assert.Equal(Zone.Graveyard, land.CurrentZone);
            Assert.Equal(lifeBefore + 1, state.Players[0].Life);
        }

        // Mountain Valley & Rocky Tar Pit: slow fetches
        foreach (var (name, sub) in new[] { ("Mountain Valley", "Mountain"), ("Rocky Tar Pit", "Swamp") })
        {
            state.CreateCardInstance(Basic(sub), 0, Zone.Library);
            var land = state.CreateCardInstance(Land(name, "This land enters tapped."), 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, land.InstanceId));
            Assert.True(land.IsTapped);
            land.IsTapped = false;
            Run(engine, new ActivateAbilityAction(0, land.InstanceId, 0));
            ResolveTopOfStack(engine);
            var search = Assert.Single(state.PendingLibrarySearches);
            Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [search.EligibleCardInstanceIds[0]]));
            Assert.Equal(Zone.Graveyard, land.CurrentZone);
        }

        // Festering Thicket, Ziatora's Proving Ground, Vernal Fen, Sulfurous Springs
        var thicket = state.CreateCardInstance(Land("Festering Thicket", "This land enters tapped.\nCycling {2}", ["Swamp", "Forest"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateHandAbilityAction(0, thicket.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, thicket.CurrentZone);

        var ziatora = state.CreateCardInstance(Land("Ziatora's Proving Ground", "This land enters tapped.\nCycling {3}", ["Swamp", "Mountain", "Forest"]), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, ziatora.InstanceId));
        Assert.True(ziatora.IsTapped);
        Assert.Contains(ManaColor.Red, ManaProductionRules.GetAvailableTapColors(state, ziatora));

        var (eVf, sVf) = CreateMain1();
        sVf.Players[0].BonusLandsThisTurn += 5;
        var vfDef = Land("Vernal Fen", "This land enters tapped unless you control two or more basic lands.", ["Swamp", "Forest"]);
        var vfTapped = sVf.CreateCardInstance(vfDef, 0, Zone.Hand);
        Run(eVf, new PlayLandAction(0, vfTapped.InstanceId));
        Assert.True(vfTapped.IsTapped);
        sVf.CreateCardInstance(Basic("Forest"), 0, Zone.Battlefield);
        sVf.CreateCardInstance(Basic("Swamp"), 0, Zone.Battlefield);
        var vfUntapped = sVf.CreateCardInstance(vfDef, 0, Zone.Hand);
        Run(eVf, new PlayLandAction(0, vfUntapped.InstanceId));
        Assert.False(vfUntapped.IsTapped);

        var springs = sVf.CreateCardInstance(Land("Sulfurous Springs", "{T}: Add {C}.\n{T}: Add {B} or {R}. This land deals 1 damage to you."), 0, Zone.Battlefield);
        var lifeSp = sVf.Players[0].Life;
        Run(eVf, new TapPermanentForManaAction(0, springs.InstanceId, ManaColor.Red));
        Assert.Equal(lifeSp - 1, sVf.Players[0].Life);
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
                Run(engine, new ResolveCardChoiceAction(cc.PlayerId, cc.ChoiceId, cc.EligibleCardInstanceIds.Take(cc.MinSelect).ToArray()));
                continue;
            }
            if (state.Stack.Count > 0) PassPriority(engine);
        }
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        for (var i = 0; i < 8; i++)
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

    private static CardDefinition Land(string name, string oracle, string[]? subtypes = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, Types = ["Land"], Subtypes = subtypes ?? [], OracleText = oracle
    };

    private static CardDefinition Basic(string subtype) => new()
    {
        OracleId = $"basic-{subtype.ToLowerInvariant()}",
        ScryfallId = $"basic-{subtype.ToLowerInvariant()}",
        Name = subtype, Supertypes = ["Basic"], Types = ["Land"], Subtypes = [subtype]
    };
}
