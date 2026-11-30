using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class RulingComplianceTests
{
    [Fact]
    public void AbruptDecay_ShouldRejectMvOver3AndCannotBeCountered()
    {
        var decay = Def("ad", "Abrupt Decay", "{B}{G}", ["Instant"], [], "This spell can't be countered.\nDestroy target nonland permanent with mana value 3 or less.", mv: 2);
        var counterspell = Def("cs", "Counterspell", "{U}{U}", ["Instant"], [], "Counter target spell.", mv: 2);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var bigCreature = Def("bg", "Colossal Dreadmaw", "{4}{G}{G}", ["Creature"], ["Dinosaur"], "", "6", "6", mv: 6);

        var state = CreateBaseState();
        var decayId = state.CreateCardInstance(decay, 0, Zone.Hand).InstanceId;
        var counterId = state.CreateCardInstance(counterspell, 1, Zone.Hand).InstanceId;
        var bearId = state.CreateCardInstance(bear, 1, Zone.Battlefield).InstanceId;
        var bigId = state.CreateCardInstance(bigCreature, 1, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, decayId, [bigId])).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, decayId, [bearId])).IsSuccess);

        // Counterspell intenta contrarrestar Abrupt Decay pero no puede por "can't be countered"
        var decayStackId = state.Stack[0].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counterId, [decayStackId])).IsSuccess);

        PassRound(engine); // Resuelve Counterspell -> Abrupt Decay sigue en la pila
        Assert.Single(state.Stack);
        PassRound(engine); // Resuelve Abrupt Decay -> destruye Grizzly Bears
        Assert.Equal(Zone.Graveyard, state.GetCard(bearId).CurrentZone);
    }

    [Fact]
    public void NaturesClaim_AssassinsTrophy_And_AngerOfTheGods_ShouldFollowExactRulings()
    {
        var claim = Def("nc", "Nature's Claim", "{G}", ["Instant"], [], "Destroy target artifact or enchantment. Its controller gains 4 life.", mv: 1);
        var trophy = Def("at", "Assassin's Trophy", "{B}{G}", ["Instant"], [], "Destroy target permanent an opponent controls. Its controller may search their library for a basic land card, put it onto the battlefield, then shuffle.", mv: 2);
        var anger = Def("ag", "Anger of the Gods", "{1}{R}{R}", ["Sorcery"], [], "Anger of the Gods deals 3 damage to each creature. If a creature dealt damage this way would die this turn, exile it instead.", mv: 3);
        var signet = Def("as", "Arcane Signet", "{2}", ["Artifact"], [], "{T}: Add one mana of any color.", mv: 2);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);

        var state = CreateBaseState();
        var claimId = state.CreateCardInstance(claim, 0, Zone.Hand).InstanceId;
        var trophyId = state.CreateCardInstance(trophy, 0, Zone.Hand).InstanceId;
        var angerId = state.CreateCardInstance(anger, 0, Zone.Hand).InstanceId;
        var p1Signet = state.CreateCardInstance(signet, 1, Zone.Battlefield).InstanceId;
        var p1Bear = state.CreateCardInstance(bear, 1, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, claimId, [p1Signet])).IsSuccess);
        PassRound(engine);
        Assert.Equal(44, state.Players[1].Life); // +4 vida al controlador del artefacto

        // Assassin's Trophy busca básica enderezada
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        var oppLandsBefore = state.Battlefield.Count(id => state.GetCard(id).ControllerId == 1 && CardTypeHelper.IsLand(state.GetCard(id).Definition));
        var newSignet2 = state.CreateCardInstance(signet, 1, Zone.Battlefield).InstanceId;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, trophyId, [newSignet2])).IsSuccess);
        PassRound(engine);
        var trophySearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(1, trophySearch.PlayerId);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(1, trophySearch.SearchId, [trophySearch.EligibleCardInstanceIds[0]])).IsSuccess);
        var p1Lands = state.Battlefield.Where(id => state.GetCard(id).ControllerId == 1 && CardTypeHelper.IsLand(state.GetCard(id).Definition)).ToArray();
        Assert.Equal(oppLandsBefore + 1, p1Lands.Length);
        Assert.False(state.GetCard(p1Lands[^1]).IsTapped);

        // Anger of the Gods exilia criaturas que mueran este turno
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, angerId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Exile, state.GetCard(p1Bear).CurrentZone);
    }

    [Fact]
    public void BounceLand_AncientTomb_And_Deekah_ShouldFollowExactManaAndTokenRulings()
    {
        var rotFarm = Def("grf", "Golgari Rot Farm", "", ["Land"], [], "This land enters tapped.\nWhen this land enters, return a land you control to its owner's hand.\n{T}: Add {B}{G}.");
        var tomb = Def("at", "Ancient Tomb", "", ["Land"], [], "{T}: Add {C}{C}. This land deals 2 damage to you.");
        var deekah = Def("dk", "Deekah, Fractal Theorist", "{4}{U}", ["Creature"], ["Human", "Wizard"], "", "3", "3", mv: 5);
        var opt = Def("op", "Opt", "{U}", ["Instant"], [], "Scry 1. Draw a card.", mv: 1);

        var state = CreateBaseState();
        var rotId = state.CreateCardInstance(rotFarm, 0, Zone.Battlefield).InstanceId;
        var tombId = state.CreateCardInstance(tomb, 0, Zone.Battlefield).InstanceId;
        state.CreateCardInstance(deekah, 0, Zone.Battlefield);
        var optId = state.CreateCardInstance(opt, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, rotId, ManaColor.Black)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Black);
        Assert.Equal(1, state.Players[0].ManaPool.Green);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, tombId, ManaColor.Colorless)).IsSuccess);
        Assert.Equal(2, state.Players[0].ManaPool.Colorless);
        Assert.Equal(38, state.Players[0].Life);

        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, optId)).IsSuccess);
        PassRound(engine); // Resuelve trigger de Deekah -> Fractal 0/0 con 1 contador +1/+1 (MV de Opt = 1, no 5 de Deekah)

        var fractal = state.Battlefield.Select(state.GetCard).First(c => c.Definition.Name == "Fractal");
        Assert.Equal(1, fractal.Counters[CounterType.PlusOnePlusOne]);
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(fractal));
    }

    [Fact]
    public void Unearth_NoncreatureCounters_And_AdditionalCostValidation_ShouldEnforceConstraints()
    {
        var unearth = Def("un", "Unearth", "{B}", ["Sorcery"], [], "Return target creature card with mana value 3 or less from your graveyard to the battlefield.", mv: 1);
        var veto = Def("dv", "Dovin's Veto", "{W}{U}", ["Instant"], [], "This spell can't be countered.\nCounter target noncreature spell.", mv: 2);
        var harrow = Def("ha", "Harrow", "{2}{G}", ["Instant"], [], "As an additional cost to cast this spell, sacrifice a land.", mv: 3);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var bigCreature = Def("bg", "Colossal Dreadmaw", "{4}{G}{G}", ["Creature"], ["Dinosaur"], "", "6", "6", mv: 6);

        var state = CreateBaseState();
        var unearthId = state.CreateCardInstance(unearth, 0, Zone.Hand).InstanceId;
        var vetoId = state.CreateCardInstance(veto, 1, Zone.Hand).InstanceId;
        var harrowId = state.CreateCardInstance(harrow, 0, Zone.Hand).InstanceId;
        var ownBigGy = state.CreateCardInstance(bigCreature, 0, Zone.Graveyard).InstanceId;
        var oppBearGy = state.CreateCardInstance(bear, 1, Zone.Graveyard).InstanceId;
        var ownBearGy = state.CreateCardInstance(bear, 0, Zone.Graveyard).InstanceId;
        var bearHand = state.CreateCardInstance(bear, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Harrow requiere controlar una tierra y seleccionarla como coste adicional
        var island = Def("is", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, harrowId)));
        var controlledLandId = state.CreateCardInstance(island, 0, Zone.Battlefield).InstanceId;
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, harrowId)));
        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, harrowId, AdditionalCostCardId: controlledLandId)));

        // Unearth rechaza criatura MV>3 o cementerio rival, acepta propia MV<=3
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, unearthId, [ownBigGy])));
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, unearthId, [oppBearGy])));
        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, unearthId, [ownBearGy])));

        // Dovin's Veto no puede hacer objetivo a hechizo de criatura
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bearHand)).IsSuccess);
        var bearStackId = state.Stack[0].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.White, 1);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 1);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(1, vetoId, [bearStackId])));
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        foreach (var p in players)
        {
            for (var i = 0; i < 12; i++)
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        }
        return state;
    }

    private static void AdvanceToMain1(GameEngine engine) { PassRound(engine); PassRound(engine); }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string? power = null, string? toughness = null, string[]? supertypes = null, decimal mv = 0) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = mv,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        OracleText = oracleText,
        BasePower = power,
        BaseToughness = toughness
    };
}
