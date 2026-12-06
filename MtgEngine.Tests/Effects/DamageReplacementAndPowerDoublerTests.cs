using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class DamageReplacementAndPowerDoublerTests
{
    [Fact]
    public void TomikIzzetSparkmage_ShouldAddOneOnlyToNonCombatOpponentDamageAndStackWithSolphim()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("tk", "Tomik, Izzet Sparkmage", "{1}{U}{R}", ["Creature"], ["Human", "Wizard"], "Prowess", "2", "3", 3, ["U", "R"]), 0, Zone.Battlefield);
        var bearId = state.CreateCardInstance(Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 0, Zone.Battlefield).InstanceId;
        var bolt1 = state.CreateCardInstance(Def("b1", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var bolt2 = state.CreateCardInstance(Def("b2", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var boltSelf = state.CreateCardInstance(Def("b3", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;

        state.Players[0].ManaPool.Add(ManaColor.Red, 3);

        // 1) Solo Tomik: Lightning Bolt a oponente hace 3 + 1 = 4
        Run(engine, new CastSpellAction(0, bolt1, [1]));
        var bolt1Events = ResolveTopOfStack(engine);
        Assert.Single(bolt1Events.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(bolt1, 1, 4, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Equal(36, state.Players[1].Life);

        // 2) Tomik + Solphim: (3 * 2) + 1 = 7 según CR 616.1
        state.CreateCardInstance(Def("sm", "Solphim, Mayhem Dominus", "{2}{R}{R}", ["Creature"], ["Horror"], "", "5", "4", 4, ["R"]), 0, Zone.Battlefield);
        Run(engine, new CastSpellAction(0, bolt2, [1]));
        var bolt2Events = ResolveTopOfStack(engine);
        Assert.Single(bolt2Events.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(bolt2, 1, 7, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Equal(29, state.Players[1].Life);

        // 3) Daño propio: ni Tomik ni Solphim aumentan daño a uno mismo (3 exacto)
        Run(engine, new CastSpellAction(0, boltSelf, [0]));
        var selfEvents = ResolveTopOfStack(engine);
        Assert.Single(selfEvents.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(boltSelf, 0, 3, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Equal(37, state.Players[0].Life);

        // 4) Daño de combate: Tomik y Solphim no modifican combate (Grizzly Bears hace 2 exacto)
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [bearId] = 1 }));
        var combatEvents = AdvanceToStep(engine, TurnStep.CombatDamage);
        Assert.Single(combatEvents.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(bearId, 1, 2, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Equal(27, state.Players[1].Life);
    }

    [Fact]
    public void RakdosCharmMode3_And_PainlandSelfDamage_ShouldApplyDamageReplacementModifiers()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("cf", "City on Fire", "{5}{R}{R}{R}", ["Enchantment"], [], "", mv: 8, colors: ["R"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("gv", "Gratuitous Violence", "{2}{R}{R}{R}", ["Enchantment"], [], "", mv: 5, colors: ["R"]), 1, Zone.Battlefield);

        var tombId = state.CreateCardInstance(
            Def("at", "Ancient Tomb", "", ["Land"], [], "{T}: Add {C}{C}. This land deals 2 damage to you."),
            0, Zone.Battlefield).InstanceId;
        var ownBear = state.CreateCardInstance(Def("b0", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 0, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Def("b1", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 1, Zone.Battlefield);
        var charmId = state.CreateCardInstance(Def("rc", "Rakdos Charm", "{B}{R}", ["Instant"], [], "", mv: 2, colors: ["B", "R"]), 0, Zone.Hand).InstanceId;

        // 1) Ancient Tomb (2 autodaño) con City on Fire (x3) => 6 de daño a J0
        var tapEvents = Run(engine, new TapPermanentForManaAction(0, tombId, ManaColor.Colorless));
        Assert.Single(tapEvents.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(tombId, 0, 6, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Equal(34, state.Players[0].Life);

        // 2) Rakdos Charm modo 2 (cada criatura hace 1 daño a su controlador):
        //    ownBear x3 (City on Fire de J0) = 3 daño a J0; oppBear x2 (Gratuitous Violence de J1) = 2 daño a J1
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, charmId, SelectedModes: [2]));
        var charmEvents = ResolveTopOfStack(engine);
        var charmHits = charmEvents.OfType<DamageDealtEvent>().ToList();

        Assert.Single(charmHits, new DamageDealtEvent(ownBear.InstanceId, 0, 3, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Single(charmHits, new DamageDealtEvent(oppBear.InstanceId, 1, 2, IsCombatDamage: false, IsCommanderDamage: false));
        Assert.Equal(31, state.Players[0].Life);
        Assert.Equal(38, state.Players[1].Life);
    }

    [Fact]
    public void ForgeFightScript_ShouldApplyDamageReplacementCalculator()
    {
        var (_, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("cf", "City on Fire", "{5}{R}{R}{R}", ["Enchantment"], [], "", mv: 8, colors: ["R"]), 0, Zone.Battlefield);
        var fighterA = state.CreateCardInstance(Def("fa", "Alpine Grizzly", "{2}{G}", ["Creature"], ["Bear"], "", "2", "5", 3, ["G"]), 0, Zone.Battlefield);
        var fighterB = state.CreateCardInstance(Def("fb", "Hill Giant", "{3}{R}", ["Creature"], ["Giant"], "", "3", "3", 4, ["R"]), 1, Zone.Battlefield);

        var step = new ScriptStep { Verb = ScriptVerb.FightTarget, TargetKind = TargetKind.Creature };
        var item = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = fighterA.InstanceId,
            ControllerId = 0,
            IsSpell = false,
            DisplayLabel = "Fight",
            TargetIds = [fighterB.InstanceId]
        };

        var events = new List<GameEvent>();
        ScriptStepExecutor.ExecuteSteps(state, item, "Fight", [step], events);

        Assert.Equal(6, fighterB.DamageMarked); // 2 * 3 (City on Fire)
        Assert.Equal(3, fighterA.DamageMarked); // 3 base de J1
        Assert.Contains(new DamageDealtEvent(fighterA.InstanceId, fighterB.InstanceId, 6, false, false), events);
        Assert.Contains(new DamageDealtEvent(fighterB.InstanceId, fighterA.InstanceId, 3, false, false), events);
    }

    [Fact]
    public void MightformHarmonizer_And_UnnaturalGrowth_ShouldDoublePowerAndStatsUntilEndOfTurn()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("mh", "Mightform Harmonizer", "{2}{G}{G}", ["Creature"], ["Insect"], "", "3", "4", 4, ["G"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("ug", "Unnatural Growth", "{1}{G}{G}{G}{G}", ["Enchantment"], [], "", mv: 5, colors: ["G"]), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 0, Zone.Battlefield);
        var forestId = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand).InstanceId;

        // 1) Landfall de Mightform Harmonizer abre elección de criatura controlada y duplica solo su fuerza (2/2 -> 4/2)
        Run(engine, new PlayLandAction(0, forestId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Equal(TargetChoiceEffectKind.DoubleCreaturePower, choice.EffectKind);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, bear.InstanceId, TargetIsPlayer: false));

        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectiveToughness(state, bear));

        // 2) Al iniciar combate, Unnatural Growth duplica F/R actuales (4/2 -> 8/4)
        AdvanceToStep(engine, TurnStep.BeginningOfCombat);
        Assert.Single(state.Stack);
        ResolveTopOfStack(engine);

        Assert.Equal(8, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, bear));

        // 3) Al pasar al turno del oponente (Cleanup ejecutado), los bonos hasta fin de turno expiran (vuelve a 2/2)
        Run(engine, new EndTurnAction(0));
        AdvanceToStep(engine, TurnStep.Main1);
        Assert.Equal(1, state.Players[state.ActivePlayerIndex].PlayerId);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectiveToughness(state, bear));

        // 4) Unnatural Growth dispara al inicio de CADA combate (también en el turno del oponente: 2/2 -> 4/4)
        AdvanceToStep(engine, TurnStep.BeginningOfCombat);
        Assert.Single(state.Stack);
        ResolveTopOfStack(engine);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, bear));
    }

    [Fact]
    public void ForgePumpScript_ShouldDoubleTargetPowerWhenUsingDoubleCurrentPower()
    {
        var (_, state) = CreateTwoPlayerMain1();
        var bear = state.CreateCardInstance(Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "3", "2", 2, ["G"]), 0, Zone.Battlefield);
        var parsed = ForgeScriptParser.Parse("""
            Name:Mightform Harmonizer
            T:Mode$ ChangesZone | Origin$ Any | Destination$ Battlefield | ValidCard$ Land.YouCtrl | Execute$ TrigPump
            SVar:TrigPump:DB$ Pump | ValidTgts$ Creature.YouCtrl | NumAtt$ +X
            SVar:X:Targeted$CardPower
            """);

        Assert.NotNull(parsed.Script);
        var trigger = Assert.Single(parsed.Script!.Triggers);
        var step = Assert.Single(trigger.Steps);
        Assert.Equal(ScriptDynamicAmount.DoubleCurrentPower, step.DynamicAmount);

        var item = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = bear.InstanceId,
            ControllerId = 0,
            IsSpell = false,
            DisplayLabel = "DoublePower",
            TargetIds = [bear.InstanceId]
        };
        ScriptStepExecutor.ExecuteSteps(state, item, "Mightform Harmonizer", [step], []);

        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectiveToughness(state, bear));
    }

    private static (GameEngine Engine, GameState State) CreateTwoPlayerMain1()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = TestCards.Forest();
        foreach (var p in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string oracleText,
        string power = "",
        string toughness = "",
        decimal mv = 0,
        string[]? colors = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = mv,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colors ?? []
    };
}
