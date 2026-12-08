using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class StackManipulationAndCopyTests
{
    [Fact]
    public void BoltBendAndImpsMischief_ShouldDiscountAndRedirectSingleTargetSpell()
    {
        var (engine, state) = CreateMatch(playerCount: 3);
        state.CreateCardInstance(Def("bg", "Beast", "{3}{G}", ["Creature"], ["Beast"], "", "4", "4", 4), 0, Zone.Battlefield);
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 1, Zone.Hand).InstanceId;
        var boltBendId = state.CreateCardInstance(Def("bb", "Bolt Bend", "{3}{R}", ["Instant"], [], "", mv: 4, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var impsId = state.CreateCardInstance(Def("im", "Imp's Mischief", "{1}{B}", ["Instant"], [], "", mv: 2, colors: ["B"]), 0, Zone.Hand).InstanceId;

        // 1) J1 lanza Lightning Bolt a J0; J0 responde con Bolt Bend por solo {R} (descuento {3} por fuerza >= 4) y redirige a J2
        Run(engine, new PassPriorityAction(0));
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(1, boltId, [0]));
        var boltStackId = state.Stack[^1].StackItemId;

        Run(engine, new PassPriorityAction(1));
        Run(engine, new PassPriorityAction(2));
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, boltBendId, [boltStackId]));
        ResolveTopOfStack(engine); // Resuelve Bolt Bend -> pide nuevo objetivo (distinto de J0)
        var redirectChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, redirectChoice.ChoiceId, 2, TargetIsPlayer: true));
        ResolveTopOfStack(engine); // Resuelve Bolt redirigido a J2

        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(37, state.Players[2].Life);

        // 2) Imp's Mischief: redirige Lightning Bolt (MV=1) y hace perder 1 vida al lanzador
        var bolt2Id = state.CreateCardInstance(Def("lb2", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 1, Zone.Hand).InstanceId;
        Run(engine, new PassPriorityAction(0));
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(1, bolt2Id, [0]));
        var bolt2StackId = state.Stack[^1].StackItemId;
        Run(engine, new PassPriorityAction(1));
        Run(engine, new PassPriorityAction(2));
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, impsId, [bolt2StackId]));
        ResolveTopOfStack(engine);
        var impChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, impChoice.ChoiceId, 1, TargetIsPlayer: true));
        ResolveTopOfStack(engine);

        Assert.Equal(39, state.Players[0].Life); // Perdió 1 vida por MV de Bolt
        Assert.Equal(37, state.Players[1].Life); // Bolt redirigido a J1
    }

    [Fact]
    public void UntimelyMalfunctionAndChefsKiss_ShouldBlockAndCopyReselect()
    {
        var (engine, state) = CreateMatch(playerCount: 2);
        var atk = state.CreateCardInstance(Def("a", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        var blk = state.CreateCardInstance(Def("b", "Wall", "{1}{W}", ["Creature"], ["Wall"], "", "2", "4", 2), 1, Zone.Battlefield);
        var umId = state.CreateCardInstance(Def("um", "Untimely Malfunction", "{1}{R}", ["Instant"], [], "", mv: 2, colors: ["R"]), 0, Zone.Hand).InstanceId;

        // Untimely Malfunction modo 2: blk no puede bloquear este turno
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(engine, new CastSpellAction(0, umId, [blk.InstanceId], SelectedModes: [2]));
        ResolveTopOfStack(engine);
        Assert.True(blk.CantBlockThisTurn);

        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [atk.InstanceId] = 1 }));
        // Como el único bloqueador no puede bloquear, salta DeclareBlockers y daña directamente
        AdvanceToStep(engine, TurnStep.CombatDamage);
        Assert.Equal(38, state.Players[1].Life);

        // Chef's Kiss sobre un Lightning Bolt de J1 dirigido a J0 -> toma control, lo copia y ambos re-eligen objetivo rival (J1 o blk)
        AdvanceToStep(engine, TurnStep.Main2);
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 1, Zone.Hand).InstanceId;
        var kissId = state.CreateCardInstance(Def("ck", "Chef's Kiss", "{1}{R}{R}", ["Instant"], [], "", mv: 3, colors: ["R"]), 0, Zone.Hand).InstanceId;
        Run(engine, new PassPriorityAction(0));
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(1, boltId, [0]));
        var boltStackId = state.Stack[^1].StackItemId;
        Run(engine, new PassPriorityAction(1));
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, kissId, [boltStackId]));
        PassUntil(engine, s => s.Stack.Count == 0, "pila vacía tras Chef's Kiss y copias");
        Assert.Equal(40, state.Players[0].Life); // Ninguno de los dos Bolts pudo apuntar a J0
    }

    [Fact]
    public void CopySpell_RepeatedReverberationZadaDualCastingAndSpelldancer_ShouldCopySpells()
    {
        var (engine, state) = CreateMatch(playerCount: 2);

        // 1) Repeated Reverberation: el próximo Lightning Bolt se copia 2 veces (3 Bolts = 9 daño a J1)
        var repId = state.CreateCardInstance(Def("rr", "Repeated Reverberation", "{2}{R}{R}", ["Instant"], [], "", mv: 4, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(engine, new CastSpellAction(0, repId));
        ResolveTopOfStack(engine);
        Assert.Equal(2, state.Players[0].PendingNextSpellCopiesThisTurn);

        Run(engine, new CastSpellAction(0, boltId, [1]));
        Assert.Equal(3, state.Stack.Count); // Original + 2 copias
        while (state.PendingTargetChoices.Count > 0)
            Run(engine, new ResolveTargetChoiceAction(0, state.PendingTargetChoices[0].ChoiceId, null, TargetIsPlayer: false));
        PassUntil(engine, s => s.Stack.Count == 0, "3 Lightning Bolts resueltos");
        Assert.Equal(31, state.Players[1].Life);

        // 2) Zada, Hedron Grinder: lanzar un buff sobre Zada lo copia a las demás criaturas controladas
        var zada = state.CreateCardInstance(Def("zd", "Zada, Hedron Grinder", "{3}{R}", ["Creature"], ["Goblin", "Ally"], "", "3", "3", 4, ["R"]), 0, Zone.Battlefield);
        var ally = state.CreateCardInstance(Def("al", "Goblin", "{R}", ["Creature"], ["Goblin"], "", "1", "1", 1, ["R"]), 0, Zone.Battlefield);
        var pumpId = state.CreateCardInstance(Def("op", "Overprotect", "{1}{G}", ["Instant"], [], "", mv: 2, colors: ["G"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, pumpId, [zada.InstanceId]));
        PassUntil(engine, s => s.Stack.Count == 0, "Zada + Overprotect copias");
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, zada));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, ally));

        // 3) Dual Casting anexado otorga habilidad {R}, {T}: copiar instant/sorcery propio
        var dualCasting = state.CreateCardInstance(Def("dc", "Dual Casting", "{1}{R}", ["Enchantment"], ["Aura"], "Enchant creature", mv: 2, colors: ["R"]), 0, Zone.Battlefield);
        dualCasting.AttachedToId = ally.InstanceId;
        ally.Attachments.Add(dualCasting.InstanceId);
        var bolt2Id = state.CreateCardInstance(Def("lb2", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(engine, new CastSpellAction(0, bolt2Id, [1]));
        var bolt2Stack = state.Stack[^1].StackItemId;
        Run(engine, new ActivateAbilityAction(0, ally.InstanceId, 0, [bolt2Stack]));
        PassUntil(engine, s => s.PendingTargetChoices.Count > 0, "elección de objetivo de copia de Dual Casting");
        while (state.PendingTargetChoices.Count > 0)
            Run(engine, new ResolveTargetChoiceAction(0, state.PendingTargetChoices[0].ChoiceId, null, TargetIsPlayer: false));
        PassUntil(engine, s => s.Stack.Count == 0, "Bolt + copia de Dual Casting");
        Assert.Equal(25, state.Players[1].Life);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount)
    {
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        foreach (var p in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(TestCards.Forest(), p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string power = "", string toughness = "", decimal mv = 0, string[]? colors = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colors ?? []
    };
}
