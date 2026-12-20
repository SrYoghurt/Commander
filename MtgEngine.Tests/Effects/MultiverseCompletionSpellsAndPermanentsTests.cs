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
/// P-21: Pruebas de cierre para los 16 hechizos y permanentes restantes de Multiverse_Reforged.txt.
/// </summary>
public sealed class MultiverseCompletionSpellsAndPermanentsTests
{
    [Fact]
    public void P21_Multiverse_BlasphemousEdict_ManaDrain_TalesEnd_RestorationSeminar_And_Elderspell_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        for (var i = 0; i < 13; i++)
            state.CreateCardInstance(Card($"Tok{i}", "", ["Creature"], "1", "1"), 1, Zone.Battlefield, isToken: true);
        var edict = state.CreateCardInstance(Card("Blasphemous Edict", "{3}{B}{B}", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, edict.InstanceId, CastOption: CastOptionKind.Alternative));
        ResolveTopOfStack(engine);
        Assert.DoesNotContain(state.Battlefield, id => state.GetCard(id).ControllerId == 1);

        var bigSpell = state.CreateCardInstance(Card("Big Legend", "{4}{U}", ["Creature"], "4", "4") with { Supertypes = ["Legendary"], ManaValue = 5 }, 0, Zone.Hand);
        var manaDrain = state.CreateCardInstance(Card("Mana Drain", "{U}{U}", ["Instant"]), 1, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 5);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Run(engine, new CastSpellAction(0, bigSpell.InstanceId));
        var bigStackId = state.Stack[^1].StackItemId;
        Run(engine, new PassPriorityAction(0));
        Run(engine, new CastSpellAction(1, manaDrain.InstanceId, [bigStackId]));
        PassUntil(engine, s => s.Stack.Count == 0, "Mana Drain resuelve y contrarresta");
        Assert.Equal(5, state.Players[1].PendingManaDrainColorless);
        AdvanceToTurnStep(engine, 2, TurnStep.Main1);
        Assert.Equal(5, state.Players[1].ManaPool.Colorless);

        // Tale's End counters a triggered/activated ability on the stack
        var (e2, s2) = CreateMain1();
        var top = s2.CreateCardInstance(Card("Sensei's Divining Top", "{1}", ["Artifact"]), 0, Zone.Battlefield);
        var talesEnd = s2.CreateCardInstance(Card("Tale's End", "{1}{U}", ["Instant"]), 1, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        s2.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Run(e2, new ActivateAbilityAction(0, top.InstanceId, 0));
        var abilityStackId = s2.Stack[^1].StackItemId;
        Run(e2, new PassPriorityAction(0));
        Run(e2, new CastSpellAction(1, talesEnd.InstanceId, [abilityStackId]));
        PassUntil(e2, s => s.Stack.Count == 0, "Tale's End contrarresta habilidad");
        Assert.Empty(s2.Stack);

        // Restoration Seminar returns nonland permanent + exiles for Paradigm
        var deadArt = s2.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]), 0, Zone.Graveyard);
        var seminar = s2.CreateCardInstance(Card("Restoration Seminar", "{5}{W}{W}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.White, 7);
        Run(e2, new CastSpellAction(0, seminar.InstanceId, [deadArt.InstanceId]));
        ResolveTopOfStack(e2);
        Assert.Equal(Zone.Battlefield, deadArt.CurrentZone);
        Assert.Equal(Zone.Exile, seminar.CurrentZone);
        Assert.Contains(seminar.InstanceId, s2.Players[0].ParadigmExiledCardIds);

        // The Elderspell destroys target planeswalkers and puts +2 loyalty per destroyed on controlled PW
        var ownPw = CreatePw(s2, "Own Jace", 3, 0);
        var oppPw1 = CreatePw(s2, "Opp Chandra", 4, 1);
        var oppPw2 = CreatePw(s2, "Opp Nissa", 4, 1);
        var elderspell = s2.CreateCardInstance(Card("The Elderspell", "{B}{B}", ["Sorcery"]), 0, Zone.Hand);
        s2.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(e2, new CastSpellAction(0, elderspell.InstanceId));
        ResolveTopOfStack(e2);
        var destroyChoice = Assert.Single(s2.PendingCardChoices);
        Run(e2, new ResolveCardChoiceAction(0, destroyChoice.ChoiceId, [oppPw1.InstanceId, oppPw2.InstanceId]));
        Assert.Equal(Zone.Graveyard, oppPw1.CurrentZone);
        Assert.Equal(Zone.Graveyard, oppPw2.CurrentZone);
        Assert.Equal(7, ownPw.Counters[CounterType.Loyalty]);
    }

    [Fact]
    public void P21_Multiverse_AsForetold_AstralCornucopia_OneWithMultiverse_And_PhialOfGaladriel_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        var asForetold = state.CreateCardInstance(Card("As Foretold", "{2}{U}", ["Enchantment"]), 0, Zone.Battlefield);
        asForetold.Counters[CounterType.Time] = 3;
        var spell3 = state.CreateCardInstance(Card("Sol Ring", "{1}", ["Artifact"]) with { ManaValue = 1 }, 0, Zone.Hand);
        var spell4 = state.CreateCardInstance(Card("Big Spell", "{4}", ["Artifact"]) with { ManaValue = 4 }, 0, Zone.Hand);
        AssertRejected(engine, new CastSpellAction(0, spell4.InstanceId, CastOption: CastOptionKind.AsForetold), ActionErrorCode.CastRestrictionNotMet);
        Run(engine, new CastSpellAction(0, spell3.InstanceId, CastOption: CastOptionKind.AsForetold));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, spell3.CurrentZone);
        Assert.True(state.Players[0].UsedAsForetoldThisTurn);

        // Astral Cornucopia enters with X charge counters and taps for X colored mana
        var cornu = state.CreateCardInstance(Card("Astral Cornucopia", "{X}{X}{X}", ["Artifact"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 6);
        Run(engine, new CastSpellAction(0, cornu.InstanceId, XValue: 2));
        ResolveTopOfStack(engine);
        Assert.Equal(2, cornu.Counters[CounterType.Charge]);
        Run(engine, new ActivateAbilityAction(0, cornu.InstanceId, 0, ManaChoice: ManaColor.Blue));
        Assert.Equal(2, state.Players[0].ManaPool.Blue);

        // One with the Multiverse allows top-library free cast once on own turn
        state.CreateCardInstance(Card("One with the Multiverse", "{6}{U}{U}", ["Enchantment"]), 0, Zone.Battlefield);
        var topCard = state.CreateCardInstance(Card("Top Art", "{5}", ["Artifact"]) with { ManaValue = 5 }, 0, Zone.Library);
        Assert.True(StaticPermissionRules.CanLookAtTopOfLibrary(state, 0));
        Run(engine, new CastSpellAction(0, topCard.InstanceId, CastOption: CastOptionKind.OneWithMultiverse));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, topCard.CurrentZone);

        // Phial of Galadriel: draw 2 on empty hand + double life gain when <= 5 life
        var (e2, s2) = CreateMain1();
        s2.CreateCardInstance(Card("Phial of Galadriel", "{3}", ["Artifact"]) with { OracleText = "{T}: Add one mana of any color." }, 0, Zone.Battlefield);
        for (var i = 0; i < 3; i++) s2.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        s2.Players[0].Life = 5;
        var evs = new List<MtgEngine.Core.Events.GameEvent>();
        ResourceEffectHandlers.DrawSingleCard(s2, s2.Players[0], evs);
        Assert.Equal(2, s2.Players[0].Hand.Count);
        ResourceEffectHandlers.AdjustLife(s2, s2.Players[0], 3, evs);
        Assert.Equal(11, s2.Players[0].Life);
    }

    [Fact]
    public void P21_Multiverse_GideonsMemorial_Ichormoon_OathOfTeferi_Meathook_And_ThreeWays_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        var memorial = state.CreateCardInstance(Card("Gideon's Memorial", "{1}{W}", ["Artifact"]), 0, Zone.Battlefield);
        var token = state.CreateCardInstance(Card("Soldier", "", ["Creature"], "1", "1"), 0, Zone.Battlefield, isToken: true);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, token));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, token, "Vigilance"));
        Run(engine, new ActivateAbilityAction(0, memorial.InstanceId, 0, ManaChoice: ManaColor.White));
        Assert.Equal(1, state.Players[0].PlaneswalkerSpellManaPool.White);

        // Gideon's Memorial hand discard ability deals 4 damage to attacking creature
        var memorialInHand = state.CreateCardInstance(Card("Gideon's Memorial", "{1}{W}", ["Artifact"]), 0, Zone.Hand);
        var attacker = state.CreateCardInstance(Card("Attacker", "{2}{R}", ["Creature"], "4", "4"), 1, Zone.Battlefield);
        state.Combat.AttackerToDefender[attacker.InstanceId] = 0;
        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        Run(engine, new ActivateHandAbilityAction(0, memorialInHand.InstanceId, 0, [attacker.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, memorialInHand.CurrentZone);
        Assert.Equal(Zone.Graveyard, attacker.CurrentZone);
        state.Combat.Clear();

        // Oath of Teferi allows 2 loyalty activations/turn + flickers another controlled permanent
        var pw = CreatePw(state, "Own Jace", 12, 0);
        state.CreateCardInstance(Card("Ichormoon Gauntlet", "{2}{U}", ["Artifact"]), 0, Zone.Battlefield);
        var oath = state.CreateCardInstance(Card("Oath of Teferi", "{3}{W}{U}", ["Enchantment"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, oath.InstanceId));
        DrainStackAndResolveChoices(engine, state, memorial.InstanceId);
        Assert.Equal(Zone.Exile, memorial.CurrentZone);
        Assert.Contains(memorial.InstanceId, state.Players[0].OathOfTeferiReturnCardIds);

        // Ichormoon Gauntlet grants [0]: Proliferate and [-12]: Extra turn; Oath of Teferi allows 2 activations
        var granted = ActivatedAbilityRegistry.GetAbilities(state, pw);
        var prolif = granted.Single(a => a.Label.Contains("Proliferar"));
        var extraTurn = granted.Single(a => a.Label.Contains("Turno extra"));
        Run(engine, new ActivateAbilityAction(0, pw.InstanceId, prolif.Index));
        ResolveTopOfStack(engine);
        Run(engine, new ActivateAbilityAction(0, pw.InstanceId, extraTurn.Index));
        ResolveTopOfStack(engine);
        Assert.Equal(2, pw.LoyaltyActivationsThisTurn);
        Assert.Contains(0, state.ExtraTurnPlayerIds);

        // Way of the Mentor / Necromancer / Pyromancer empower Jace token & triggers
        var mentor = state.CreateCardInstance(Card("Way of the Mentor", "{2}{W}", ["Enchantment"]), 0, Zone.Hand);
        var necro = state.CreateCardInstance(Card("Way of the Necromancer", "{1}{B}", ["Enchantment"]), 0, Zone.Hand);
        var pyro = state.CreateCardInstance(Card("Way of the Pyromancer", "{1}{R}", ["Enchantment"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.White, 3);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        foreach (var way in new[] { mentor, necro, pyro })
        {
            Run(engine, new CastSpellAction(0, way.InstanceId));
            DrainStackAndResolveChoices(engine, state);
        }
        var jaceToken = state.Battlefield.Select(state.GetCard).Single(c => c.IsToken && c.Definition.Name == "Jace");
        Assert.True(jaceToken.Counters[CounterType.Loyalty] >= 9);
        Assert.Contains(ActivatedAbilityRegistry.GetAbilities(state, jaceToken), a => a.Label.Contains("Way of the Pyromancer"));

        // The Meathook Massacre: ETB -X/-X + death triggers (+ Way of the Mentor lifegain & Way of the Necromancer death trigger)
        var jaceLoyaltyBefore = jaceToken.Counters[CounterType.Loyalty];
        var oppBear = state.CreateCardInstance(Card("Opp Bear", "{1}{G}", ["Creature"], "2", "2"), 1, Zone.Battlefield);
        var meathook = state.CreateCardInstance(Card("The Meathook Massacre", "{X}{B}{B}", ["Enchantment"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 4);
        var lifeBefore = state.Players[0].Life;
        Run(engine, new CastSpellAction(0, meathook.InstanceId, XValue: 2));
        DrainStackAndResolveChoices(engine, state);
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);
        Assert.True(state.Players[0].Life > lifeBefore);
        Assert.True(jaceToken.Counters[CounterType.Loyalty] > jaceLoyaltyBefore);

        // Advance to End Step: Oath of Teferi returns exiled Gideon's Memorial to the battlefield
        AdvanceToStep(engine, TurnStep.EndStep);
        Assert.Equal(Zone.Battlefield, memorial.CurrentZone);
    }

    private static void DrainStackAndResolveChoices(GameEngine engine, GameState state, int? preferredTargetId = null)
    {
        for (var guard = 0; guard < 30 && (state.Stack.Count > 0 || state.HasPendingDecision); guard++)
        {
            if (state.PendingTargetChoices.Count > 0)
            {
                var tc = state.PendingTargetChoices[0];
                var pick = preferredTargetId is int pref && tc.EligibleCardIds.Contains(pref) ? pref : tc.EligibleCardIds[0];
                Run(engine, new ResolveTargetChoiceAction(tc.PlayerId, tc.ChoiceId, pick, false));
                continue;
            }
            if (state.Stack.Count > 0) PassPriority(engine);
        }
    }

    private static CardInstance CreatePw(GameState state, string name, int loyalty, int controllerId)
    {
        var pw = state.CreateCardInstance(Pw(name, loyalty), controllerId, Zone.Battlefield);
        pw.Counters[CounterType.Loyalty] = loyalty;
        return pw;
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        for (var i = 0; i < 5; i++)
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

    private static CardDefinition Card(string name, string cost, string[] types, string? p = null, string? t = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = cost, Types = types, BasePower = p, BaseToughness = t
    };

    private static CardDefinition Pw(string name, int loyalty) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, ManaCost = "{3}{U}", Supertypes = ["Legendary"], Types = ["Planeswalker"], BaseLoyalty = loyalty.ToString()
    };
}
