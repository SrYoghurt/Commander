using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class MultiDeckStapleSpellsTests
{
    [Fact]
    public void P21_AnguishedUnmaking_UtterEnd_Vindicate_And_VoidRend_ShouldRemoveTargetsWithExactRules()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var oppArt = state.CreateCardInstance(Def("art", "Sol Ring", "{1}", ["Artifact"], []), 1, Zone.Battlefield);
        var oppEnc = state.CreateCardInstance(Def("enc", "Rhystic Study", "{2}{U}", ["Enchantment"], []), 1, Zone.Battlefield);
        var oppLand = state.CreateCardInstance(Def("land", "Island", "", ["Land"], ["Island"]), 1, Zone.Battlefield);
        var oppCreature = state.CreateCardInstance(Def("cr", "Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 1, Zone.Battlefield);

        var anguished = state.CreateCardInstance(Def("au", "Anguished Unmaking", "{1}{W}{B}", ["Instant"], []), 0, Zone.Hand);
        var utter = state.CreateCardInstance(Def("ue", "Utter End", "{2}{W}{B}", ["Instant"], []), 0, Zone.Hand);
        var vindicate = state.CreateCardInstance(Def("vn", "Vindicate", "{1}{W}{B}", ["Sorcery"], []), 0, Zone.Hand);
        var voidRend = state.CreateCardInstance(Def("vr", "Void Rend", "{W}{U}{B}", ["Instant"], [], "This spell can't be countered."), 0, Zone.Hand);
        var counter = state.CreateCardInstance(Def("cs", "Counterspell", "{U}{U}", ["Instant"], []), 1, Zone.Hand);

        AddMana(state, 0, w: 6, u: 2, b: 6, c: 6);
        AddMana(state, 1, u: 2);

        // Anguished Unmaking exilia no tierra y resta 3 vidas
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, anguished.InstanceId, [oppArt.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Exile, oppArt.CurrentZone);
        Assert.Equal(37, state.Players[0].Life);

        // Utter End exilia no tierra sin pérdida de vida
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, utter.InstanceId, [oppEnc.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Exile, oppEnc.CurrentZone);
        Assert.Equal(37, state.Players[0].Life);

        // Vindicate destruye incluso tierras
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, vindicate.InstanceId, [oppLand.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Graveyard, oppLand.CurrentZone);

        // Void Rend no puede ser contrarrestado por Counterspell
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, voidRend.InstanceId, [oppCreature.InstanceId])).IsSuccess);
        var vrStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counter.InstanceId, [vrStackId])).IsSuccess);
        ResolveTop(engine); // Counterspell intenta contrarrestar pero falla
        ResolveTop(engine); // Void Rend resuelve y destruye
        Assert.Equal(Zone.Graveyard, oppCreature.CurrentZone);
    }

    [Fact]
    public void P21_Mortify_Unsummon_Overkill_And_SupernaturalStamina_ShouldResolveAccurately()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var oppArt = state.CreateCardInstance(Def("art", "Sol Ring", "{1}", ["Artifact"], []), 1, Zone.Battlefield);
        var oppEnc = state.CreateCardInstance(Def("enc", "Asceticism", "{3}{G}{G}", ["Enchantment"], []), 1, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Def("b1", "Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 1, Zone.Battlefield);
        var indest = state.CreateCardInstance(Def("ind", "Darksteel Myr", "{3}", ["Creature"], ["Myr"], power: "0", toughness: "1", keywords: ["Indestructible"]), 1, Zone.Battlefield);
        var ownBear = state.CreateCardInstance(Def("b2", "Own Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 0, Zone.Battlefield);

        var mortify = state.CreateCardInstance(Def("mt", "Mortify", "{1}{W}{B}", ["Instant"], []), 0, Zone.Hand);
        var unsummon = state.CreateCardInstance(Def("us", "Unsummon", "{U}", ["Instant"], []), 0, Zone.Hand);
        var overkill = state.CreateCardInstance(Def("ok", "Overkill", "{2}{B}", ["Instant"], []), 0, Zone.Hand);
        var stamina = state.CreateCardInstance(Def("ss", "Supernatural Stamina", "{B}", ["Instant"], []), 0, Zone.Hand);
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], []), 0, Zone.Hand);

        AddMana(state, 0, w: 2, u: 2, b: 6, r: 2, c: 6);

        // Mortify rechaza artefacto y destruye encantamiento
        var badTarget = engine.ExecuteAction(new CastSpellAction(0, mortify.InstanceId, [oppArt.InstanceId]));
        Assert.False(badTarget.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidTarget, badTarget.ErrorCode);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, mortify.InstanceId, [oppEnc.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Graveyard, oppEnc.CurrentZone);

        // Unsummon devuelve criatura a la mano de su dueño
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, unsummon.InstanceId, [oppBear.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Hand, oppBear.CurrentZone);

        // Overkill mata incluso criatura Indestructible por resistencia <= 0 (SBA)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, overkill.InstanceId, [indest.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Graveyard, indest.CurrentZone);

        // Supernatural Stamina da +2/+0 y retorna girada al morir
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, stamina.InstanceId, [ownBear.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, ownBear));
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt.InstanceId, [ownBear.InstanceId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Battlefield, ownBear.CurrentZone);
        Assert.True(ownBear.IsTapped);
    }

    [Fact]
    public void P21_FinalJudgment_CleansingNova_And_Fog_ShouldWorkInBoardWipeAndCombat()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var bear = state.CreateCardInstance(Def("b1", "Bear", "{1}{G}", ["Creature"], ["Bear"], power: "3", toughness: "3"), 1, Zone.Battlefield);
        var ring = state.CreateCardInstance(Def("sr", "Sol Ring", "{1}", ["Artifact"], []), 1, Zone.Battlefield);
        var enc = state.CreateCardInstance(Def("en", "Enchantment", "{2}{W}", ["Enchantment"], []), 1, Zone.Battlefield);
        var nova = state.CreateCardInstance(Def("cn", "Cleansing Nova", "{3}{W}{W}", ["Sorcery"], []), 0, Zone.Hand);
        var fj = state.CreateCardInstance(Def("fj", "Final Judgment", "{4}{W}{W}", ["Sorcery"], []), 0, Zone.Hand);
        AddMana(state, 0, w: 6, c: 10);

        // Cleansing Nova modo 1 destruye artefactos y encantamientos, preserva criatura
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, nova.InstanceId, SelectedModes: [1])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Graveyard, ring.CurrentZone);
        Assert.Equal(Zone.Graveyard, enc.CurrentZone);
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);

        // Final Judgment exilia todas las criaturas
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, fj.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Exile, bear.CurrentZone);

        // Fog previene todo el daño de combate este turno
        var attacker = state.CreateCardInstance(Def("atk", "Giant", "{3}{G}", ["Creature"], ["Giant"], power: "5", toughness: "5"), 0, Zone.Battlefield);
        attacker.HasSummoningSickness = false;
        var fog = state.CreateCardInstance(Def("fg", "Fog", "{G}", ["Instant"], []), 0, Zone.Hand);
        AddMana(state, 0, g: 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, fog.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.True(state.PreventCombatDamageThisTurn);

        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [attacker.InstanceId] = 1 })).IsSuccess);
        ResolveTop(engine); // DeclareBlockers -> CombatDamage
        Assert.Equal(40, state.Players[1].Life);
    }

    [Fact]
    public void P21_EssenceScatter_SinisterSabotage_And_MentalMisstep_ShouldEnforceFiltersAndSurveil()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var bear = state.CreateCardInstance(Def("b1", "Bear", "{1}{G}", ["Creature"], ["Bear"], mv: 2, power: "2", toughness: "2"), 0, Zone.Hand);
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], mv: 1), 0, Zone.Hand);
        var scatter = state.CreateCardInstance(Def("es", "Essence Scatter", "{1}{U}", ["Instant"], []), 1, Zone.Hand);
        var sabotage = state.CreateCardInstance(Def("ss", "Sinister Sabotage", "{1}{U}{U}", ["Instant"], []), 1, Zone.Hand);
        var misstep = state.CreateCardInstance(Def("mm", "Mental Misstep", "{U/P}", ["Instant"], []), 1, Zone.Hand);

        AddMana(state, 0, g: 2, r: 2, c: 2);
        AddMana(state, 1, u: 5, c: 3);

        // Essence Scatter rechaza Instant y contrarresta Creature; Mental Misstep paga 2 vidas y contrarresta MV 1
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt.InstanceId, [1])).IsSuccess);
        var boltStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        var badScatter = engine.ExecuteAction(new CastSpellAction(1, scatter.InstanceId, [boltStackId]));
        Assert.False(badScatter.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidTarget, badScatter.ErrorCode);

        // Mental Misstep con vida ({U/P}) contrarresta Bolt (MV 1)
        state.Players[1].ManaPool.Empty();
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, misstep.InstanceId, [boltStackId])).IsSuccess);
        Assert.Equal(38, state.Players[1].Life);
        var res = ResolveTop(engine);
        Assert.Contains(res.Events, e => e is SpellCounteredEvent sc && sc.CounteredStackItemId == boltStackId);

        // Sinister Sabotage contrarresta y dispara Surveil 1
        AddMana(state, 1, u: 2, c: 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bear.InstanceId)).IsSuccess);
        var bearStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, sabotage.InstanceId, [bearStackId])).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Graveyard, bear.CurrentZone);
        Assert.Single(state.PendingCardChoices);
        Assert.Equal("Sinister Sabotage", state.PendingCardChoices[0].SourceName);
    }

    [Fact]
    public void P21_CutADeal_BrasssBounty_BigScore_ReturnToLightRealms_And_WisdomOfAges_ShouldResolve()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("l1", "Mountain", "", ["Land"], ["Mountain"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("l2", "Island", "", ["Land"], ["Island"]), 0, Zone.Battlefield);
        var gyPerm = state.CreateCardInstance(Def("gp", "Angel", "{4}{W}", ["Creature"], ["Angel"], power: "4", toughness: "4"), 0, Zone.Graveyard);
        var gyLand = state.CreateCardInstance(Def("gl", "Plains", "", ["Land"], ["Plains"]), 0, Zone.Graveyard);
        var gyInst = state.CreateCardInstance(Def("gi", "Opt", "{U}", ["Instant"], []), 0, Zone.Graveyard);
        var discardFodder = state.CreateCardInstance(Def("df", "Fodder", "{1}", ["Artifact"], []), 0, Zone.Hand);

        var cut = state.CreateCardInstance(Def("cd", "Cut a Deal", "{2}{W}", ["Sorcery"], []), 0, Zone.Hand);
        var bounty = state.CreateCardInstance(Def("bb", "Brass's Bounty", "{6}{R}", ["Sorcery"], []), 0, Zone.Hand);
        var bigScore = state.CreateCardInstance(Def("bs", "Big Score", "{3}{R}", ["Instant"], []), 0, Zone.Hand);
        var returnRealms = state.CreateCardInstance(Def("rl", "Return to the Light Realms", "{7}{W}{W}", ["Sorcery"], []), 0, Zone.Hand);
        var wisdom = state.CreateCardInstance(Def("wa", "Wisdom of Ages", "{4}{U}{U}{U}", ["Sorcery"], []), 0, Zone.Hand);

        AddMana(state, 0, w: 6, u: 6, r: 6, c: 25);

        // Cut a Deal: 1 oponente roba 1 -> lanzador roba 1
        var p0HandBefore = state.Players[0].Hand.Count;
        var p1HandBefore = state.Players[1].Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, cut.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(p1HandBefore + 1, state.Players[1].Hand.Count);
        Assert.Equal(p0HandBefore, state.Players[0].Hand.Count); // -1 carta lanzada + 1 robada

        // Brass's Bounty: 2 tierras -> 2 Treasures
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bounty.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Treasure"));

        // Big Score: descarta 1 como coste, roba 2 y crea 2 Treasures
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bigScore.InstanceId, AdditionalCostCardId: discardFodder.InstanceId)).IsSuccess);
        Assert.Equal(Zone.Graveyard, discardFodder.CurrentZone);
        ResolveTop(engine);
        Assert.Equal(4, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Treasure"));

        // Return to the Light Realms: devuelve permanentes no tierra, deja tierras e instantáneos
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, returnRealms.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Battlefield, gyPerm.CurrentZone);
        Assert.Equal(Zone.Graveyard, gyLand.CurrentZone);
        Assert.Equal(Zone.Graveyard, gyInst.CurrentZone);

        // Wisdom of Ages: devuelve instantáneos/conjuros, otorga mano sin límite y se exilia
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wisdom.InstanceId)).IsSuccess);
        ResolveTop(engine);
        Assert.Equal(Zone.Hand, gyInst.CurrentZone);
        Assert.Equal(Zone.Exile, wisdom.CurrentZone);
        Assert.True(StaticPermissionRules.HasNoMaximumHandSize(state, 0));
    }

    private static (GameEngine Engine, GameState State) CreateTwoPlayerMain1()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = Def("f", "Plains", "", ["Land"], ["Plains"]);
        foreach (var p in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return (engine, state);
    }

    private static ActionExecutionResult ResolveTop(GameEngine engine)
    {
        ActionExecutionResult last = null!;
        for (var i = 0; i < 2; i++)
            last = engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
        return last;
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep step)
    {
        var guard = 0;
        while (engine.State.CurrentStep != step && guard++ < 40)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
        Assert.Equal(step, engine.State.CurrentStep);
    }

    private static void AddMana(GameState state, int playerId, int w = 0, int u = 0, int b = 0, int r = 0, int g = 0, int c = 0)
    {
        var pool = state.GetPlayer(playerId).ManaPool;
        if (w > 0) pool.Add(ManaColor.White, w);
        if (u > 0) pool.Add(ManaColor.Blue, u);
        if (b > 0) pool.Add(ManaColor.Black, b);
        if (r > 0) pool.Add(ManaColor.Red, r);
        if (g > 0) pool.Add(ManaColor.Green, g);
        if (c > 0) pool.Add(ManaColor.Colorless, c);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string oracleText = "", decimal mv = 0, string? power = null, string? toughness = null, string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = subtypes.Length == 0 ? string.Join(" ", types) : $"{string.Join(" ", types)} — {string.Join(" ", subtypes)}",
        Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = power, BaseToughness = toughness, Keywords = keywords ?? []
    };
}
