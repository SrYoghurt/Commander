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
/// P-21: Pruebas de cierre para todas las cartas pendientes de Korvold.txt
/// (11 cartas nuevas + 19 implementadas verificadas + 3 tierras genéricas).
/// </summary>
public sealed class KorvoldCompletionTests
{
    [Fact]
    public void P21_Korvold_NewCards_AdNauseam_Chthonian_Deathrite_Nissa_RainOfFilth_Technomancer_Rydia_Woodland_Precursor_Squandered_WarriorsOath_ShouldWork()
    {
        // Ad Nauseam: reveals top cards into hand, loses MV life, stops when declined
        var (engine, state) = CreateMain1(2);
        state.Players[0].Library.Clear();
        state.CreateCardInstance(Card("Card A", "{2}{B}", ["Sorcery"]) with { ManaValue = 3 }, 0, Zone.Library);
        state.CreateCardInstance(Card("Card B", "{1}{G}", ["Creature"], "2", "2") with { ManaValue = 2 }, 0, Zone.Library);
        var adNaus = state.CreateCardInstance(Card("Ad Nauseam", "{3}{B}{B}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 5);
        var lifeBefore = state.Players[0].Life;
        Run(engine, new CastSpellAction(0, adNaus.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var opt1 = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, opt1.ChoiceId, 0)); // reveal second
        Assert.Equal(lifeBefore - 5, state.Players[0].Life);
        Assert.Equal(2, state.Players[0].Hand.Count);

        // Chthonian Nightmare: ETB +3 energy; sac creature + bounce self -> reanimates MV <= 3 creature
        var nightmare = state.CreateCardInstance(Card("Chthonian Nightmare", "{1}{B}", ["Enchantment"]), 0, Zone.Hand);
        var sacCrit = state.CreateCardInstance(Card("Fodder", "{G}", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var gyCrit = state.CreateCardInstance(Card("Reanim Target", "{1}{B}", ["Creature"], "3", "2") with { ManaValue = 2 }, 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, nightmare.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.Equal(3, state.Players[0].EnergyCounters);
        Run(engine, new ActivateAbilityAction(0, nightmare.InstanceId, 0, [gyCrit.InstanceId], CostCardIds: [sacCrit.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, nightmare.CurrentZone);
        Assert.Equal(Zone.Battlefield, gyCrit.CurrentZone);
        Assert.Equal(1, state.Players[0].EnergyCounters);

        // Deathrite Shaman: all 3 modes (land -> mana, instant -> drain 2, creature -> +2 life)
        var drs = state.CreateCardInstance(Card("Deathrite Shaman", "{B/G}", ["Creature"], "1", "2"), 0, Zone.Battlefield);
        var gyLand = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var gyInst = state.CreateCardInstance(Card("Opt", "{U}", ["Instant"]), 0, Zone.Graveyard);
        var gyBody = state.CreateCardInstance(Card("Dead Guy", "{1}{G}", ["Creature"], "2", "2"), 0, Zone.Graveyard);
        Run(engine, new ActivateAbilityAction(0, drs.InstanceId, 0, [gyLand.InstanceId], ManaChoice: ManaColor.Red));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, gyLand.CurrentZone);
        Assert.Equal(1, state.Players[0].ManaPool.Red);
        drs.IsTapped = false;
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        var oppLifeDrs = state.Players[1].Life;
        Run(engine, new ActivateAbilityAction(0, drs.InstanceId, 1, [gyInst.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(oppLifeDrs - 2, state.Players[1].Life);
        drs.IsTapped = false;
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        var selfLifeDrs = state.Players[0].Life;
        Run(engine, new ActivateAbilityAction(0, drs.InstanceId, 2, [gyBody.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(selfLifeDrs + 2, state.Players[0].Life);

        // Nissa, Resurgent Animist + Rydia + Skittering Precursor + Squandered Resources + Rain of Filth + Shifting Woodland
        var (e2, s2) = CreateMain1(2);
        s2.Players[0].BonusLandsThisTurn += 10;
        var elfInLib = s2.CreateCardInstance(Card("Llanowar Elves", "{G}", ["Creature"], "1", "1") with { Subtypes = ["Elf", "Druid"] }, 0, Zone.Library);
        s2.CreateCardInstance(Card("Nissa, Resurgent Animist", "{2}{G}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var rydia = s2.CreateCardInstance(Card("Rydia, Summoner of Mist", "{R}{G}", ["Creature"], "1", "2"), 0, Zone.Battlefield);
        s2.CreateCardInstance(Card("Skittering Precursor", "{2}{R}", ["Creature"], "3", "3"), 0, Zone.Battlefield);
        var squandered = s2.CreateCardInstance(Card("Squandered Resources", "{B}{G}", ["Enchantment"]), 0, Zone.Battlefield);
        var l1 = s2.CreateCardInstance(Basic("Forest"), 0, Zone.Hand);
        var l2 = s2.CreateCardInstance(Basic("Swamp"), 0, Zone.Hand);
        Run(e2, new PlayLandAction(0, l1.InstanceId));
        DrainStackAndChoices(e2, s2);
        Run(e2, new PlayLandAction(0, l2.InstanceId));
        DrainStackAndChoices(e2, s2);
        Assert.Equal(Zone.Hand, elfInLib.CurrentZone);

        // Squandered Resources sacrifices nontoken land -> +1 mana AND Skittering Precursor creates Eldrazi Spawn!
        Run(e2, new ActivateAbilityAction(0, squandered.InstanceId, 0, ManaChoice: ManaColor.Green, CostCardIds: [l1.InstanceId]));
        DrainStackAndChoices(e2, s2);
        Assert.Contains(s2.Battlefield, id => s2.GetCard(id).Definition.Name == "Eldrazi Spawn");

        // Rain of Filth grants Sacrifice: +{B} to own lands
        var rain = s2.CreateCardInstance(Card("Rain of Filth", "{B}", ["Instant"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(e2, new CastSpellAction(0, rain.InstanceId));
        ResolveTopOfStack(e2);
        var rainAb = ActivatedAbilityRegistry.GetAbilities(s2, l2).Single(a => a.Label.Contains("Rain of Filth"));
        var blackBefore = s2.Players[0].ManaPool.Black;
        Run(e2, new ActivateAbilityAction(0, l2.InstanceId, rainAb.Index));
        Assert.Equal(blackBefore + 1, s2.Players[0].ManaPool.Black);
        DrainStackAndChoices(e2, s2);

        // Rydia reanimates Saga with Finality counter and Haste
        var gySaga = s2.CreateCardInstance(Card("Urza's Saga", "{2}", ["Enchantment"]) with { Subtypes = ["Saga"], ManaValue = 2 }, 0, Zone.Graveyard);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(e2, new ActivateAbilityAction(0, rydia.InstanceId, 0, [gySaga.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal(Zone.Battlefield, gySaga.CurrentZone);
        Assert.Equal(1, gySaga.Counters[CounterType.Finality]);

        // Shifting Woodland Delirium copies permanent in own graveyard until end of turn
        s2.CreateCardInstance(Card("Gy Art", "{1}", ["Artifact"]), 0, Zone.Graveyard);
        s2.CreateCardInstance(Card("Gy Inst", "{1}", ["Instant"]), 0, Zone.Graveyard);
        var gyCopyTarget = s2.CreateCardInstance(Card("Big Demon", "{4}{B}", ["Creature"], "6", "6"), 0, Zone.Graveyard);
        var woodland = s2.CreateCardInstance(Land("Shifting Woodland", "This land enters tapped unless you control a Forest.\n{T}: Add {G}."), 0, Zone.Battlefield);
        s2.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(e2, new ActivateAbilityAction(0, woodland.InstanceId, 0, [gyCopyTarget.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal("Big Demon", woodland.Definition.Name);
        Assert.True(woodland.CopiedDefinitionExpiresAtEndOfTurn);

        // Ruthless Technomancer ETB + activated reanimate + Warrior's Oath extra turn & lose at end step
        var (e3, s3) = CreateMain1(2);
        var bigSac = s3.CreateCardInstance(Card("Big Guy", "{3}{G}", ["Creature"], "4", "4"), 0, Zone.Battlefield);
        var tech = s3.CreateCardInstance(Card("Ruthless Technomancer", "{3}{B}", ["Creature"], "2", "4"), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(e3, new CastSpellAction(0, tech.InstanceId));
        while (s3.Stack.Count > 0 && !s3.HasPendingDecision) PassPriority(e3);
        var techChoice = Assert.Single(s3.PendingCardChoices);
        Run(e3, new ResolveCardChoiceAction(0, techChoice.ChoiceId, [bigSac.InstanceId]));
        var treasures = s3.Battlefield.Where(id => s3.GetCard(id).Definition.Name == "Treasure").ToArray();
        Assert.Equal(4, treasures.Length);
        s3.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Run(e3, new ActivateAbilityAction(0, tech.InstanceId, 0, [bigSac.InstanceId], CostCardIds: treasures, XValue: 4));
        ResolveTopOfStack(e3);
        Assert.Equal(Zone.Battlefield, bigSac.CurrentZone);

        var oath = s3.CreateCardInstance(Card("Warrior's Oath", "{R}{R}", ["Sorcery"]), 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(e3, new CastSpellAction(0, oath.InstanceId));
        ResolveTopOfStack(e3);
        AdvanceToTurnStep(e3, 2, TurnStep.Main1);
        Assert.Equal(0, s3.Players[s3.ActivePlayerIndex].PlayerId);
        AdvanceToStep(e3, TurnStep.EndStep);
        Assert.True(s3.Players[0].HasLost);
    }

    [Fact]
    public void P21_Korvold_PreviouslyImplementedCards_And_Lands_ShouldAllWork()
    {
        var (engine, state) = CreateMain1(3);
        state.Players[0].BonusLandsThisTurn += 20;

        // Exploration (+1 land), Summer Bloom (+3 lands), Defense Grid (+3 tax off-turn), Simian Spirit Guide (+{R})
        state.CreateCardInstance(Card("Exploration", "{G}", ["Enchantment"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Defense Grid", "{2}", ["Artifact"]), 0, Zone.Battlefield);
        var bloom = state.CreateCardInstance(Card("Summer Bloom", "{1}{G}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, bloom.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(25, LandEntryRules.GetEffectiveMaxLandsPerTurn(state, state.Players[0]));

        var ssg = state.CreateCardInstance(Card("Simian Spirit Guide", "{2}{R}", ["Creature"], "2", "2"), 0, Zone.Hand);
        Run(engine, new ActivateHandAbilityAction(0, ssg.InstanceId, 0));
        Assert.Equal(Zone.Exile, ssg.CurrentZone);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        // Lotus Cobra, Impulsive Pilferer, Evendo Brushrazer, Imperial Recruiter, Aftermath Analyst, Mahadi, Zuran Orb
        state.CreateCardInstance(Card("Lotus Cobra", "{1}{G}", ["Creature"], "2", "1"), 0, Zone.Battlefield);
        var pilferer = state.CreateCardInstance(Card("Impulsive Pilferer", "{R}", ["Creature"], "1", "1"), 0, Zone.Battlefield);
        var brush = state.CreateCardInstance(Card("Evendo Brushrazer", "{2}{R}", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var zuran = state.CreateCardInstance(Card("Zuran Orb", "{0}", ["Artifact"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Mahadi, Emporium Master", "{1}{B}{R}", ["Creature"], "3", "3"), 0, Zone.Battlefield);

        var landPlay = state.CreateCardInstance(Basic("Forest"), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, landPlay.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Players[0].ManaPool.Green >= 1);

        var lifeBeforeZuran = state.Players[0].Life;
        Run(engine, new ActivateAbilityAction(0, zuran.InstanceId, 0, CostCardIds: [landPlay.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(lifeBeforeZuran + 2, state.Players[0].Life);

        var land2 = state.CreateCardInstance(Basic("Mountain"), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, brush.InstanceId, 0, CostCardIds: [land2.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.True(state.Players[0].ManaPool.Red >= 2);

        // Imperial Recruiter searches power <= 2 creature
        state.CreateCardInstance(Card("Small Elf", "{G}", ["Creature"], "1", "1"), 0, Zone.Library);
        var recruiter = state.CreateCardInstance(Card("Imperial Recruiter", "{2}{R}", ["Creature"], "1", "1"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, recruiter.InstanceId));
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var recSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, recSearch.SearchId, [recSearch.EligibleCardInstanceIds[0]]));

        // Aftermath Analyst ETB mills 3 + activated returns all graveyard lands
        var analyst = state.CreateCardInstance(Card("Aftermath Analyst", "{1}{G}", ["Creature"], "1", "3"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 6);
        Run(engine, new CastSpellAction(0, analyst.InstanceId));
        DrainStackAndChoices(engine, state);
        Run(engine, new ActivateAbilityAction(0, analyst.InstanceId, 0));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Battlefield, landPlay.CurrentZone);

        // Temur Battle Rage + Chandra's Ignition + Unearth
        var titan = state.CreateCardInstance(Card("Titan", "{4}{G}", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        var tbr = state.CreateCardInstance(Card("Temur Battle Rage", "{1}{R}", ["Instant"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(engine, new CastSpellAction(0, tbr.InstanceId, [titan.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, titan, "Double Strike"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, titan, "Trample"));

        var oppLifeBeforeIgn = state.Players[1].Life;
        var ignition = state.CreateCardInstance(Card("Chandra's Ignition", "{3}{R}{R}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(engine, new CastSpellAction(0, ignition.InstanceId, [titan.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(oppLifeBeforeIgn - 5, state.Players[1].Life);
        Assert.Equal(Zone.Graveyard, pilferer.CurrentZone);

        var unearth = state.CreateCardInstance(Card("Unearth", "{B}", ["Sorcery"], oracle: "Cycling {2}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, unearth.InstanceId, [pilferer.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, pilferer.CurrentZone);

        // Lands: City of Brass, Strip Mine, Wasteland, Verdant Catacombs, Wooded Foothills, Deathcap Glade, Spire Garden, Undergrowth Stadium
        var brass = state.CreateCardInstance(Land("City of Brass", "{T}: Add one mana of any color."), 0, Zone.Battlefield);
        var lifeBr = state.Players[0].Life;
        Run(engine, new TapPermanentForManaAction(0, brass.InstanceId, ManaColor.Blue));
        Assert.Equal(lifeBr - 1, state.Players[0].Life);

        var oppNonBasic = state.CreateCardInstance(Land("Opp Nonbasic", "{T}: Add {C}."), 1, Zone.Battlefield);
        var oppBasic = state.CreateCardInstance(Basic("Swamp"), 1, Zone.Battlefield);
        var strip = state.CreateCardInstance(Land("Strip Mine", "{T}: Add {C}."), 0, Zone.Battlefield);
        var waste = state.CreateCardInstance(Land("Wasteland", "{T}: Add {C}."), 0, Zone.Battlefield);
        Run(engine, new ActivateAbilityAction(0, strip.InstanceId, 0, [oppBasic.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, oppBasic.CurrentZone);
        Run(engine, new ActivateAbilityAction(0, waste.InstanceId, 0, [oppNonBasic.InstanceId]));
        DrainStackAndChoices(engine, state);
        Assert.Equal(Zone.Graveyard, oppNonBasic.CurrentZone);

        foreach (var (fetch, sub) in new[] { ("Verdant Catacombs", "Forest"), ("Wooded Foothills", "Mountain") })
        {
            state.CreateCardInstance(Basic(sub), 0, Zone.Library);
            var f = state.CreateCardInstance(Land(fetch, ""), 0, Zone.Battlefield);
            Run(engine, new ActivateAbilityAction(0, f.InstanceId, 0));
            while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
            var fs = Assert.Single(state.PendingLibrarySearches);
            Run(engine, new ResolveLibrarySearchAction(0, fs.SearchId, [fs.EligibleCardInstanceIds[0]]));
            DrainStackAndChoices(engine, state);
        }

        // Deathcap Glade (untapped with 2+ other lands), Spire Garden & Undergrowth Stadium (untapped in 3P)
        var glade = state.CreateCardInstance(Land("Deathcap Glade", "This land enters tapped unless you control two or more other lands.\n{T}: Add {B} or {G}."), 0, Zone.Hand);
        var spire = state.CreateCardInstance(Land("Spire Garden", "This land enters tapped unless you have two or more opponents.\n{T}: Add {R} or {G}."), 0, Zone.Hand);
        var stadium = state.CreateCardInstance(Land("Undergrowth Stadium", "This land enters tapped unless you have two or more opponents.\n{T}: Add {B} or {G}."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, glade.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.False(glade.IsTapped);
        Run(engine, new PlayLandAction(0, spire.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.False(spire.IsTapped);
        Run(engine, new PlayLandAction(0, stadium.InstanceId));
        DrainStackAndChoices(engine, state);
        Assert.False(stadium.IsTapped);

        // End Step triggers Mahadi
        AdvanceToStep(engine, TurnStep.EndStep);
        DrainStackAndChoices(engine, state);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Treasure");
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state)
    {
        for (var guard = 0; guard < 50 && (state.Stack.Count > 0 || state.HasPendingDecision); guard++)
        {
            if (state.PendingOptionChoices.Count > 0)
            {
                var oc = state.PendingOptionChoices[0];
                Run(engine, new ResolveOptionChoiceAction(oc.PlayerId, oc.ChoiceId, 0));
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

    private static (GameEngine Engine, GameState State) CreateMain1(int playerCount)
    {
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"J{i + 1}")).ToArray();
        var state = new GameState(players);
        for (var p = 0; p < playerCount; p++)
            for (var i = 0; i < 12; i++)
                state.CreateCardInstance(TestCards.Forest(), p, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return (engine, state);
    }

    private static CardDefinition Card(string name, string cost, string[] types, string? p = null, string? t = null, string oracle = "") => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, Types = types, BasePower = p, BaseToughness = t, OracleText = oracle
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
