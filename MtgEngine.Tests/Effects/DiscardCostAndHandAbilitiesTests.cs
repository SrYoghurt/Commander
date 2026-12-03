using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class DiscardCostAndHandAbilitiesTests
{
    [Fact]
    public void ThrillAndGrabThePrize_ShouldPayDiscardAtCastTimeAndCheckNonland()
    {
        var thrill = Def("tp", "Thrill of Possibility", "{1}{R}", ["Instant"], [], "As an additional cost to cast this spell, discard a card.\nDraw two cards.", mv: 2);
        var grab = Def("gp", "Grab the Prize", "{1}{R}", ["Sorcery"], [], "As an additional cost to cast this spell, discard a card.\nDraw two cards.", mv: 2);
        var counter = Def("cs", "Counterspell", "{U}{U}", ["Instant"], [], "Counter target spell.", mv: 2);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var thrillId = state.CreateCardInstance(thrill, 0, Zone.Hand).InstanceId;
        var grabId = state.CreateCardInstance(grab, 0, Zone.Hand).InstanceId;
        var bearId = state.CreateCardInstance(bear, 0, Zone.Hand).InstanceId;
        var forestId = state.CreateCardInstance(forest, 0, Zone.Hand).InstanceId;
        var counterId = state.CreateCardInstance(counter, 1, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Red, 4);
        // Sin carta de descarte falla
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, thrillId)));
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, thrillId, AdditionalCostCardId: thrillId)));

        // Descartar forest ocurre al lanzar (antes de resolver). Si contrarrestan Thrill, forest sigue en cementerio.
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, thrillId, AdditionalCostCardId: forestId)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(forestId).CurrentZone);

        var thrillStackId = state.Stack[0].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counterId, [thrillStackId])).IsSuccess);
        PassRound(engine); // Thrill contrarrestado -> no roba cartas, forest ya fue descartado
        Assert.Equal(Zone.Graveyard, state.GetCard(forestId).CurrentZone);

        // Grab the Prize descartando no-tierra (bear) hace 2 de daño a cada oponente al resolver
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, grabId, AdditionalCostCardId: bearId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(38, state.Players[2].Life);
        Assert.Equal(38, state.Players[3].Life);
    }

    [Fact]
    public void SoulOfWindgrace_ShouldRequireLandDiscardAndTriggerGitrog()
    {
        var soul = Def("sw", "Soul of Windgrace", "{1}{B}{R}{G}", ["Creature"], ["Cat", "Avatar"], "", "5", "4", supertypes: ["Legendary"]);
        var gitrog = Def("gm", "The Gitrog Monster", "{3}{B}{G}", ["Creature"], ["Frog", "Horror"], "", "6", "6", supertypes: ["Legendary"]);
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");

        var state = CreateBaseState();
        var soulId = state.CreateCardInstance(soul, 0, Zone.Battlefield).InstanceId;
        state.CreateCardInstance(gitrog, 0, Zone.Battlefield);
        state.CreateCardInstance(forest, 0, Zone.Battlefield);
        var forestHand = state.CreateCardInstance(forest, 0, Zone.Hand).InstanceId;
        var bearHand = state.CreateCardInstance(bear, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();

        // El disparo de mantenimiento de Gitrog ahora pide elegir la tierra a sacrificar: se elige la primera elegible.
        while (state.CurrentStep != TurnStep.Main1) PassRoundResolvingCardChoices(engine);

        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, soulId, 0, CostCardIds: [bearHand])));
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, soulId, 0, CostCardIds: [forestHand])).IsSuccess);

        // En pila: habilidad de Soul abajo, trigger de Gitrog arriba (por descartar tierra)
        Assert.Equal(2, state.Stack.Count);
        var handBefore = state.Players[0].Hand.Count;
        PassRound(engine); // Resuelve Gitrog -> roba 1
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count);
        PassRound(engine); // Resuelve Soul -> +3 vidas
        Assert.Equal(43, state.Players[0].Life);
    }

    [Fact]
    public void CyclingAndBoseijuChannel_ShouldDiscardFromHandAndResolve()
    {
        var slough = Def("cs", "Canyon Slough", "", ["Land"], ["Swamp", "Mountain"], "This land enters tapped.\nCycling {2} ({2}, Discard this card: Draw a card.)");
        var boseiju = Def("bj", "Boseiju, Who Endures", "", ["Land"], [], "{T}: Add {G}.\nChannel — {1}{G}, Discard this card: Destroy target artifact, enchantment, or nonbasic land an opponent controls.");
        var legend = Def("lg", "Korvold, Fae-Cursed King", "{2}{B}{R}{G}", ["Creature"], ["Dragon"], "", "4", "4", supertypes: ["Legendary"]);
        var signet = Def("as", "Arcane Signet", "{2}", ["Artifact"], [], "");

        var state = CreateBaseState();
        var sloughId = state.CreateCardInstance(slough, 0, Zone.Hand).InstanceId;
        var boseijuId = state.CreateCardInstance(boseiju, 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(legend, 0, Zone.Battlefield);
        var oppSignetId = state.CreateCardInstance(signet, 1, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Cycling {2}
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        var handBefore = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new ActivateHandAbilityAction(0, sloughId, 0)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(sloughId).CurrentZone);
        PassRound(engine);
        Assert.Equal(handBefore, state.Players[0].Hand.Count); // -1 descartada +1 robada

        // Boseiju Channel reducido por Korvold legendario a solo {G}
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Assert.True(engine.ExecuteAction(new ActivateHandAbilityAction(0, boseijuId, 0, [oppSignetId])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(boseijuId).CurrentZone);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(oppSignetId).CurrentZone);

        // Round-trip JSON de ActivateHandAbilityAction
        var json = MatchJsonSerializer.SerializeAction(new ActivateHandAbilityAction(0, boseijuId, 0, [oppSignetId]));
        Assert.IsType<ActivateHandAbilityAction>(MatchJsonSerializer.DeserializeAction(json));
    }

    [Fact]
    public void Harrow_CullingTheWeak_And_InfernalPlunge_ShouldPaySacrificeCostBeforeStack()
    {
        var harrow = Def("ha", "Harrow", "{2}{G}", ["Instant"], [], "As an additional cost to cast this spell, sacrifice a land.", mv: 3);
        var culling = Def("cw", "Culling the Weak", "{B}", ["Instant"], [], "As an additional cost to cast this spell, sacrifice a creature.", mv: 1);
        var plunge = Def("ip", "Infernal Plunge", "{R}", ["Sorcery"], [], "As an additional cost to cast this spell, sacrifice a creature.", mv: 1);
        var counter = Def("cs", "Counterspell", "{U}{U}", ["Instant"], [], "Counter target spell.", mv: 2);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var harrowId = state.CreateCardInstance(harrow, 0, Zone.Hand).InstanceId;
        var cullingId = state.CreateCardInstance(culling, 0, Zone.Hand).InstanceId;
        var plungeId = state.CreateCardInstance(plunge, 0, Zone.Hand).InstanceId;
        var counterId = state.CreateCardInstance(counter, 1, Zone.Hand).InstanceId;
        var counter2Id = state.CreateCardInstance(counter, 1, Zone.Hand).InstanceId;
        var landCostId = state.CreateCardInstance(forest, 0, Zone.Battlefield).InstanceId;
        var creature1Id = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;
        var creature2Id = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);

        // Sin elegir carta de coste adicional o eligiendo tipo incorrecto, falla
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, harrowId)));
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, harrowId, AdditionalCostCardId: creature1Id)));

        // Harrow sacrifica la tierra antes de entrar a la pila; si se contrarresta, la tierra sigue en cementerio
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, harrowId, AdditionalCostCardId: landCostId)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(landCostId).CurrentZone);
        Assert.Single(state.Stack);
        var harrowStackId = state.Stack[0].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counterId, [harrowStackId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(landCostId).CurrentZone);

        // Culling the Weak sacrifica la criatura al lanzar; si se contrarresta, sigue sacrificada y no da maná
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.False(engine.CanExecuteAction(new CastSpellAction(0, cullingId, AdditionalCostCardId: landCostId)));
        var cullingCast = engine.ExecuteAction(new CastSpellAction(0, cullingId, AdditionalCostCardId: creature1Id));
        Assert.True(cullingCast.IsSuccess, cullingCast.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(creature1Id).CurrentZone);
        var cullingStackId = state.Stack[0].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counter2Id, [cullingStackId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(creature1Id).CurrentZone);
        Assert.Equal(0, state.Players[0].ManaPool.Black);

        // Infernal Plunge sacrifica la criatura antes de resolver y al resolver da {R}{R}{R}
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        var plungeCast = engine.ExecuteAction(new CastSpellAction(0, plungeId, AdditionalCostCardId: creature2Id));
        Assert.True(plungeCast.IsSuccess, plungeCast.ErrorReason);
        Assert.Equal(Zone.Graveyard, state.GetCard(creature2Id).CurrentZone);
        PassRound(engine);
        Assert.Equal(3, state.Players[0].ManaPool.Red);
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        foreach (var p in players)
        {
            for (var i = 0; i < 12; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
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

    /// <summary>
    /// Igual que PassRound, pero si aparece una elección de cartas pendiente la resuelve eligiendo la primera carta elegible.
    /// </summary>
    private static void PassRoundResolvingCardChoices(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            ResolvePendingCardChoices(engine);
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }

        ResolvePendingCardChoices(engine);
    }

    private static void ResolvePendingCardChoices(GameEngine engine)
    {
        while (engine.State.PendingCardChoices.Count > 0)
        {
            var choice = engine.State.PendingCardChoices[0];
            var res = engine.ExecuteAction(new ResolveCardChoiceAction(choice.PlayerId, choice.ChoiceId, [choice.EligibleCardInstanceIds[0]]));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string? power = null, string? toughness = null, string[]? supertypes = null, decimal mv = 0) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        OracleText = oracleText, BasePower = power, BaseToughness = toughness
    };
}
