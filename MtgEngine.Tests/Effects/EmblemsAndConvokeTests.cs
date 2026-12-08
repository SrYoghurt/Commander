using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class EmblemsAndConvokeTests
{
    [Fact]
    public void ChandraAwakenedInferno_EmblemsMinusThreeAndMinusX_ShouldWork()
    {
        var (engine, state) = CreateMatch(playerCount: 3);
        var chandra = state.CreateCardInstance(
            Def("ch", "Chandra, Awakened Inferno", "{4}{R}{R}", ["Planeswalker"], ["Chandra"], "This spell can't be countered.", loyalty: "6", colors: ["R"]),
            0, Zone.Battlefield);
        chandra.Counters[CounterType.Loyalty] = 6;
        var bear = state.CreateCardInstance(Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 1, Zone.Battlefield);
        var elem = state.CreateCardInstance(Def("el", "Flamekin", "{1}{R}", ["Creature"], ["Elemental"], "", "2", "2", 2, ["R"]), 1, Zone.Battlefield);
        var titan = state.CreateCardInstance(Def("ti", "Colossal Dreadmaw", "{4}{G}{G}", ["Creature"], ["Dinosaur"], "", "6", "4", 6, ["G"]), 2, Zone.Battlefield);

        // +2: cada oponente (J1 y J2) recibe emblema de 1 daño en su upkeep
        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 0));
        var plusEvents = ResolveTopOfStack(engine);
        Assert.Equal(2, plusEvents.OfType<EmblemCreatedEvent>().Count());
        Assert.Equal(8, chandra.Counters[CounterType.Loyalty]);

        // Avanzar al upkeep de J1 -> su emblema dispara y le inflige 1 de daño
        Run(engine, new EndTurnAction(0));
        AdvanceToStep(engine, TurnStep.Upkeep);
        Assert.Equal(1, state.Players[state.ActivePlayerIndex].PlayerId);
        Assert.Single(state.Stack);
        var upkeepEvents = ResolveTopOfStack(engine);
        Assert.Single(upkeepEvents.OfType<DamageDealtEvent>(), e => e.TargetId == 1 && e.Amount == 1);
        Assert.Equal(39, state.Players[1].Life);

        // Volver a Main1 de J0 para probar -3 (solo daña no-Elementales)
        chandra.HasActivatedLoyaltyAbilityThisTurn = false;
        state.ActivePlayerIndex = 0;
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.PriorityPlayerIndex = 0;
        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, bear.CurrentZone);
        Assert.Equal(Zone.Battlefield, elem.CurrentZone);

        // -X (X=4): daña a titan (4 resistencia) y lo exilia al morir
        chandra.HasActivatedLoyaltyAbilityThisTurn = false;
        Run(engine, new ActivateAbilityAction(0, chandra.InstanceId, 2, [titan.InstanceId], XValue: 4));
        ResolveTopOfStack(engine);
        Assert.Equal(1, chandra.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Exile, titan.CurrentZone);
    }

    [Fact]
    public void NissaObNixilisAndWrenn_Emblems_ShouldTriggerAndRemoveMaxHandSize()
    {
        var (engine, state) = CreateMatch(playerCount: 2);
        var nissa = state.CreateCardInstance(Def("nv", "Nissa, Vital Force", "{3}{G}{G}", ["Planeswalker"], ["Nissa"], "", loyalty: "6"), 0, Zone.Battlefield);
        nissa.Counters[CounterType.Loyalty] = 6;
        var nixilis = state.CreateCardInstance(Def("ob", "Ob Nixilis Reignited", "{3}{B}{B}", ["Planeswalker"], ["Nixilis"], "", loyalty: "8"), 0, Zone.Battlefield);
        nixilis.Counters[CounterType.Loyalty] = 8;
        var wrenn = state.CreateCardInstance(Def("w7", "Wrenn and Seven", "{3}{G}{G}", ["Planeswalker"], ["Wrenn"], "", loyalty: "8"), 0, Zone.Battlefield);
        wrenn.Counters[CounterType.Loyalty] = 8;
        var gyBear = state.CreateCardInstance(Def("gb", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Graveyard);
        var forestId = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand).InstanceId;

        // 1) Nissa -6: emblema Landfall roba carta
        Run(engine, new ActivateAbilityAction(0, nissa.InstanceId, 2));
        ResolveTopOfStack(engine);

        // 2) Ob Nixilis -8 sobre J1: cada robo de cualquier jugador hace perder 2 vidas a J1
        Run(engine, new ActivateAbilityAction(0, nixilis.InstanceId, 2, [1]));
        ResolveTopOfStack(engine);

        // 3) Jugar tierra dispara Nissa (J0 roba 1) -> ese robo dispara Ob Nixilis (J1 pierde 2 vidas)
        var handBefore = state.Players[0].Hand.Count;
        Run(engine, new PlayLandAction(0, forestId));
        ResolveTopOfStack(engine); // Resuelve emblema de Nissa y en cadena el emblema de Ob Nixilis hasta vaciar la pila
        Assert.Equal(handBefore, state.Players[0].Hand.Count); // -1 tierra +1 robo
        Assert.Equal(38, state.Players[1].Life);

        // 4) Wrenn -8: devuelve permanentes del cementerio a mano + emblema sin límite de mano
        Run(engine, new ActivateAbilityAction(0, wrenn.InstanceId, 3));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, gyBear.CurrentZone);
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(state, 0));
    }

    [Fact]
    public void Convoke_CityOnFireLethalSchemeAndPileOn_ShouldTapCreaturesPayColorsAndConnive()
    {
        var (engine, state) = CreateMatch(playerCount: 2);
        var red1 = state.CreateCardInstance(Def("r1", "Goblin", "{R}", ["Creature"], ["Goblin"], "", "1", "1", 1, ["R"]), 0, Zone.Battlefield);
        red1.HasSummoningSickness = true; // CR 702.51a: summoning sickness no impide Convoke
        var red2 = state.CreateCardInstance(Def("r2", "Goblin", "{R}", ["Creature"], ["Goblin"], "", "1", "1", 1, ["R"]), 0, Zone.Battlefield);
        var red3 = state.CreateCardInstance(Def("r3", "Goblin", "{R}", ["Creature"], ["Goblin"], "", "1", "1", 1, ["R"]), 0, Zone.Battlefield);
        var grn1 = state.CreateCardInstance(Def("g1", "Elf", "{G}", ["Creature"], ["Elf"], "", "1", "1", 1, ["G"]), 0, Zone.Battlefield);
        var grn2 = state.CreateCardInstance(Def("g2", "Elf", "{G}", ["Creature"], ["Elf"], "", "1", "1", 1, ["G"]), 0, Zone.Battlefield);

        var cityId = state.CreateCardInstance(
            Def("cf", "City on Fire", "{5}{R}{R}{R}", ["Enchantment"], [], "Convoke", mv: 8, colors: ["R"], keywords: ["Convoke"]),
            0, Zone.Hand).InstanceId;

        // City on Fire ({5}{R}{R}{R}): 3 rojas pagan {R}{R}{R}, 2 verdes pagan {2}, solo faltan {3} del pool
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, cityId, ConvokeCreatureIds: [red1.InstanceId, red2.InstanceId, red3.InstanceId, grn1.InstanceId, grn2.InstanceId]));
        Assert.True(red1.IsTapped && grn2.IsTapped);
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, state.GetCard(cityId).CurrentZone);

        // Lethal Scheme ({2}{B}{B}) convokeado con 2 criaturas negras + 2 maná -> destruye PW y hace Connive x2
        var blk1 = state.CreateCardInstance(Def("b1", "Zombie", "{B}", ["Creature"], ["Zombie"], "", "2", "2", 2, ["B"]), 0, Zone.Battlefield);
        var blk2 = state.CreateCardInstance(Def("b2", "Zombie", "{B}", ["Creature"], ["Zombie"], "", "2", "2", 2, ["B"]), 0, Zone.Battlefield);
        var oppPw = state.CreateCardInstance(Def("pw", "Ob Nixilis Reignited", "{3}{B}{B}", ["Planeswalker"], ["Nixilis"], "", loyalty: "5"), 1, Zone.Battlefield);
        oppPw.Counters[CounterType.Loyalty] = 5;
        var nonlandDiscard = state.CreateCardInstance(Def("nl", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Hand);
        var landDiscard = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand);
        var schemeId = state.CreateCardInstance(
            Def("ls", "Lethal Scheme", "{2}{B}{B}", ["Instant"], [], "Convoke", mv: 4, colors: ["B"], keywords: ["Convoke"]),
            0, Zone.Hand).InstanceId;

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new CastSpellAction(0, schemeId, [oppPw.InstanceId], ConvokeCreatureIds: [blk1.InstanceId, blk2.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, oppPw.CurrentZone);
        Assert.Equal(2, state.PendingCardChoices.Count);

        // 1.er Connive (blk1): descarta no-tierra -> +1/+1
        var c1 = state.PendingCardChoices[0];
        Run(engine, new ResolveCardChoiceAction(0, c1.ChoiceId, [nonlandDiscard.InstanceId]));
        Assert.Equal(1, blk1.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));

        // 2.º Connive (blk2): descarta tierra -> sin contador
        var c2 = state.PendingCardChoices[0];
        Run(engine, new ResolveCardChoiceAction(0, c2.ChoiceId, [landDiscard.InstanceId]));
        Assert.Equal(0, blk2.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0));

        // Pile On ({3}{B}) convokeado con 1 criatura negra + 3 maná -> destruye criatura y abre Surveil 2
        var blk3 = state.CreateCardInstance(Def("b3", "Zombie", "{B}", ["Creature"], ["Zombie"], "", "2", "2", 2, ["B"]), 0, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Def("ob", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2, ["G"]), 1, Zone.Battlefield);
        var pileId = state.CreateCardInstance(
            Def("po", "Pile On", "{3}{B}", ["Instant"], [], "Convoke", mv: 4, colors: ["B"], keywords: ["Convoke"]),
            0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new CastSpellAction(0, pileId, [oppBear.InstanceId], ConvokeCreatureIds: [blk3.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);
        Assert.Single(state.PendingCardChoices); // Surveil 2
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
        string power = "", string toughness = "", decimal mv = 0, string[]? colors = null, string loyalty = "", string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        BaseLoyalty = string.IsNullOrEmpty(loyalty) ? null : loyalty,
        ColorIdentity = colors ?? [],
        Keywords = keywords ?? []
    };
}
