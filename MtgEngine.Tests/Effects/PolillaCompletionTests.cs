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
/// P-21: Pruebas de cierre para las cartas pendientes de polilla.txt
/// (8 cartas nuevas + Sulfuric Vortex/The Lord of Pain triggers + 11 cartas implementadas + 4 tierras).
/// </summary>
public sealed class PolillaCompletionTests
{
    [Fact]
    public void P21_Polilla_NewCards_EnchantersBane_FateUnraveler_Karazikar_Mogis_PainfulQuandary_Constrictor_Pestilence_RedTerror_ShouldWork()
    {
        // Mogis devotion + upkeep, Persistent Constrictor upkeep + Persist, Fate Unraveler, Sulfuric Vortex, Painful Quandary, Enchanter's Bane
        var (engine, state) = CreateMain1(2);
        var mogis = state.CreateCardInstance(Card("Mogis, God of Slaughter", "{2}{B}{R}", ["Enchantment", "Creature"], "7", "5"), 0, Zone.Battlefield);
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, mogis)); // devotion = 2 < 7

        var constrictor = state.CreateCardInstance(Card("Persistent Constrictor", "{4}{B}", ["Creature"], "5", "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Fate Unraveler", "{3}{B}", ["Enchantment", "Creature"], "3", "4"), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Painful Quandary", "{3}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Enchanter's Bane", "{1}{R}", ["Enchantment"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Sulfuric Vortex", "{1}{R}{R}", ["Enchantment"]), 0, Zone.Battlefield);

        var oppEnch = state.CreateCardInstance(Card("Opp Ench", "{3}{W}", ["Enchantment"]) with { ManaValue = 4 }, 1, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Card("Opp Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var oppLifeBeforeEnd = state.Players[1].Life;

        // End Step: Enchanter's Bane targets oppEnch -> opponent declines sacrifice -> takes 4 damage
        AdvanceToStep(engine, TurnStep.EndStep);
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var ebTarget = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, ebTarget.ChoiceId, oppEnch.InstanceId, false));
        var ebOpt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(1, ebOpt.ChoiceId, 1));
        Assert.Equal(oppLifeBeforeEnd - 4, state.Players[1].Life);

        // Turn 2 Upkeep (P1): Mogis + Persistent Constrictor + Sulfuric Vortex all trigger!
        var p1LifeT2 = state.Players[1].Life;
        AdvanceToTurnStep(engine, 2, TurnStep.Upkeep);
        DrainStackAndChoices(engine, state, preferredTargetId: oppBear.InstanceId, optionIndex: 1);
        Assert.True(state.Players[1].Life <= p1LifeT2 - 5); // 2 Mogis + 1 Constrictor + 2 Vortex
        Assert.Equal(1, oppBear.Counters[CounterType.MinusOneMinusOne]);

        // Turn 2 Draw triggers Fate Unraveler (1 damage to P1)
        var p1LifeDraw = state.Players[1].Life;
        AdvanceToStep(engine, TurnStep.Draw);
        DrainStackAndChoices(engine, state);
        Assert.Equal(p1LifeDraw - 1, state.Players[1].Life);

        // Turn 2 Main1: P1 casts spell -> Painful Quandary triggers (choose lose 5 life)
        AdvanceToStep(engine, TurnStep.Main1);
        var oppSpell = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 1, Zone.Hand);
        state.Players[1].ManaPool.Add(ManaColor.Colorless, 1);
        var p1LifePQ = state.Players[1].Life;
        Run(engine, new CastSpellAction(1, oppSpell.InstanceId));
        DrainStackAndChoices(engine, state, optionIndex: 1);
        Assert.Equal(p1LifePQ - 5, state.Players[1].Life);

        // Persistent Constrictor dies without -1/-1 -> Persist returns it with -1/-1!
        var kill = state.CreateCardInstance(Card("Infernal Grasp", "{1}{B}", ["Instant"]), 1, Zone.Hand);
        state.Players[1].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(1, kill.InstanceId, [constrictor.InstanceId]));
        DrainStackAndChoices(engine, state, optionIndex: 1);
        Assert.Equal(Zone.Battlefield, constrictor.CurrentZone);
        Assert.Equal(1, constrictor.Counters[CounterType.MinusOneMinusOne]);

        // Karazikar (3P), Pestilence, The Red Terror, The Lord of Pain
        var (e3, s3) = CreateMain1(3);
        var kara = s3.CreateCardInstance(Card("Karazikar, the Eye Tyrant", "{3}{B}{R}", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        var redTerror = s3.CreateCardInstance(Card("The Red Terror", "{3}{R}", ["Creature"], "4", "3") with { Colors = ["R"] }, 0, Zone.Battlefield);
        var pest = s3.CreateCardInstance(Card("Pestilence", "{2}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        var lord = s3.CreateCardInstance(Card("The Lord of Pain", "{3}{B}{R}", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        var p1Blocker = s3.CreateCardInstance(Card("P1 Guard", "{1}{W}", ["Creature"], "2", "2"), 1, Zone.Battlefield);

        // The Lord of Pain: first spell of turn deals MV damage to another chosen player
        var bolt = s3.CreateCardInstance(Card("Lightning Bolt", "{R}", ["Instant"]) with { ManaValue = 1, Colors = ["R"] }, 0, Zone.Hand);
        s3.Players[0].ManaPool.Add(ManaColor.Red, 1);
        var p2LifeBefore = s3.Players[2].Life;
        Run(e3, new CastSpellAction(0, bolt.InstanceId, [1]));
        DrainStackAndChoices(e3, s3, preferredPlayerId: 2);
        Assert.Equal(p2LifeBefore - 1, s3.Players[2].Life);
        Assert.True(redTerror.Counters[CounterType.PlusOnePlusOne] >= 1);

        // Pestilence deals 1 to each creature and each player
        s3.Players[0].ManaPool.Add(ManaColor.Black, 1);
        var p1LifePest = s3.Players[1].Life;
        Run(e3, new ActivateAbilityAction(0, pest.InstanceId, 0));
        ResolveTopOfStack(e3);
        Assert.Equal(p1LifePest - 1, s3.Players[1].Life);
        Assert.Equal(1, p1Blocker.DamageMarked);

        // Karazikar taps defender's creature when controller attacks
        AdvanceToStep(e3, TurnStep.DeclareAttackers);
        Run(e3, new DeclareAttackersAction(0, new Dictionary<int, int> { [kara.InstanceId] = 1 }));
        DrainStackAndChoices(e3, s3, preferredTargetId: p1Blocker.InstanceId);
        Assert.True(p1Blocker.IsTapped);

        // Pestilence sacrifices itself at End Step when 0 creatures remain
        var (ePest, sPest) = CreateMain1(2);
        var lonelyPest = sPest.CreateCardInstance(Card("Pestilence", "{2}{B}{B}", ["Enchantment"]), 0, Zone.Battlefield);
        AdvanceToStep(ePest, TurnStep.EndStep);
        DrainStackAndChoices(ePest, sPest);
        Assert.Equal(Zone.Graveyard, lonelyPest.CurrentZone);
    }

    [Fact]
    public void P21_Polilla_PreviouslyImplementedCards_And_Lands_ShouldAllWork()
    {
        var (engine, state) = CreateMain1(2);
        state.Players[0].BonusLandsThisTurn += 15;
        var cmd = state.CreateCardInstance(Card("Valgavoth", "{2}{B}{R}", ["Creature"], "4", "4") with { Supertypes = ["Legendary"], Colors = ["B", "R"] }, 0, Zone.Battlefield, isCommander: true);
        state.Players[0].CommanderIds.Add(cmd.InstanceId);

        // Basilisk Collar (Equip grants Deathtouch + Lifelink), Thought Vessel (no max hand), Jet Medallion (-1 black)
        var collar = state.CreateCardInstance(Card("Basilisk Collar", "{1}", ["Artifact"], oracle: "Equip {2}") with { Subtypes = ["Equipment"] }, 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Thought Vessel", "{2}", ["Artifact"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("Jet Medallion", "{2}", ["Artifact"]), 0, Zone.Battlefield);
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(state, 0));
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, collar.InstanceId, 0, [cmd.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, cmd, "Deathtouch"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, cmd, "Lifelink"));

        // Falkenrath Noble + Scorpion's Sting + Withering Torment (with Jet Medallion -1 generic!)
        state.CreateCardInstance(Card("Falkenrath Noble", "{3}{B}", ["Creature"], "2", "2") with { Colors = ["B"] }, 0, Zone.Battlefield);
        var oppC = state.CreateCardInstance(Card("Opp C", "{1}{G}", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var sting = state.CreateCardInstance(Card("Scorpion's Sting", "{1}{B}", ["Instant"]) with { Colors = ["B"] }, 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1); // reduced from {1}{B} to {B} by Jet Medallion!
        var oppLife = state.Players[1].Life;
        Run(engine, new CastSpellAction(0, sting.InstanceId, [oppC.InstanceId]));
        DrainStackAndChoices(engine, state, preferredPlayerId: 1);
        Assert.Equal(Zone.Graveyard, oppC.CurrentZone);
        Assert.Equal(oppLife - 1, state.Players[1].Life); // Falkenrath Noble drained 1!

        var oppEnch = state.CreateCardInstance(Card("Opp E", "{2}{W}", ["Enchantment"]), 1, Zone.Battlefield);
        var withering = state.CreateCardInstance(Card("Withering Torment", "{2}{B}", ["Instant"]) with { Colors = ["B"] }, 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2); // reduced from {2}{B} to {1}{B}
        var p0LifeW = state.Players[0].Life;
        Run(engine, new CastSpellAction(0, withering.InstanceId, [oppEnch.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, oppEnch.CurrentZone);
        Assert.Equal(p0LifeW - 2, state.Players[0].Life);

        // Lands: Leechridden Swamp, Shivan Gorge, Witch's Clinic, Spinerock Knoll, Temple of Malice, Ash Barrens, Blackcleave Cliffs, Geothermal Bog
        var leech = state.CreateCardInstance(Land("Leechridden Swamp", "This land enters tapped.", ["Swamp"]), 0, Zone.Battlefield);
        var gorge = state.CreateCardInstance(Land("Shivan Gorge", "{T}: Add {C}."), 0, Zone.Battlefield);
        var clinic = state.CreateCardInstance(Land("Witch's Clinic", "{T}: Add {C}."), 0, Zone.Battlefield);
        var oppLifeLands = state.Players[1].Life;
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new ActivateAbilityAction(0, leech.InstanceId, 0));
        ResolveTopOfStack(engine);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new ActivateAbilityAction(0, gorge.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(oppLifeLands - 2, state.Players[1].Life);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, clinic.InstanceId, 0, [cmd.InstanceId]));
        ResolveTopOfStack(engine);

        // Spinerock Knoll Hideaway 4
        var knoll = state.CreateCardInstance(Land("Spinerock Knoll", "Hideaway 4\nThis land enters tapped."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, knoll.InstanceId));
        Assert.True(knoll.IsTapped);
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var hideChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, hideChoice.ChoiceId, [hideChoice.EligibleCardInstanceIds[0]]));
        Assert.Contains(state.Players[0].Exile, id => state.GetCard(id).AttachedToId == knoll.InstanceId);

        // Temple of Malice Scry 1
        var temple = state.CreateCardInstance(Land("Temple of Malice", "This land enters tapped.\nWhen this land enters, scry 1.\n{T}: Add {B} or {R}."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, temple.InstanceId));
        Assert.True(temple.IsTapped);
        while (state.Stack.Count > 0 && !state.HasPendingDecision) PassPriority(engine);
        var scry = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, scry.ChoiceId, []));

        // Geothermal Bog (tapped Swamp/Mountain), Ash Barrens (Basic landcycling {1}), Blackcleave Cliffs (fastland)
        var bog = state.CreateCardInstance(Land("Geothermal Bog", "This land enters tapped.", ["Swamp", "Mountain"]), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, bog.InstanceId));
        Assert.True(bog.IsTapped);

        state.CreateCardInstance(new CardDefinition { OracleId = "bf", ScryfallId = "bf", Name = "Swamp", Supertypes = ["Basic"], Types = ["Land"], Subtypes = ["Swamp"] }, 0, Zone.Library);
        var ash = state.CreateCardInstance(Land("Ash Barrens", "{T}: Add {C}.\nBasic landcycling {1}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new ActivateHandAbilityAction(0, ash.InstanceId, 0));
        ResolveTopOfStack(engine);
        var ashSearch = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, ashSearch.SearchId, [ashSearch.EligibleCardInstanceIds[0]]));

        var (eFast, sFast) = CreateMain1(2);
        var cliffs = sFast.CreateCardInstance(Land("Blackcleave Cliffs", "This land enters tapped unless you control two or fewer other lands.\n{T}: Add {B} or {R}."), 0, Zone.Hand);
        Run(eFast, new PlayLandAction(0, cliffs.InstanceId));
        Assert.False(cliffs.IsTapped);
    }

    private static void DrainStackAndChoices(GameEngine engine, GameState state, int? preferredTargetId = null, int? preferredPlayerId = null, int optionIndex = 0)
    {
        for (var guard = 0; guard < 50 && (state.Stack.Count > 0 || state.HasPendingDecision); guard++)
        {
            if (state.PendingOptionChoices.Count > 0)
            {
                var oc = state.PendingOptionChoices[0];
                Run(engine, new ResolveOptionChoiceAction(oc.PlayerId, oc.ChoiceId, Math.Min(optionIndex, oc.Options.Count - 1)));
                continue;
            }
            if (state.PendingTargetChoices.Count > 0)
            {
                var tc = state.PendingTargetChoices[0];
                if (preferredPlayerId is int pp && tc.EligiblePlayerIds.Contains(pp))
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, pp, TargetIsPlayer: true));
                else if (tc.EligibleCardIds.Count > 0)
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId,
                        preferredTargetId is int pref && tc.EligibleCardIds.Contains(pref) ? pref : tc.EligibleCardIds[0], false));
                else if (tc.EligiblePlayerIds.Count > 0)
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, tc.EligiblePlayerIds[0], true));
                else
                    Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, null, false));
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
            for (var i = 0; i < 10; i++)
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
}
