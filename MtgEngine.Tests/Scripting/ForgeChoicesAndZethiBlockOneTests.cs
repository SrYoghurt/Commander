using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Scripting;

[Collection("CompiledScriptRegistry")]
public sealed class ForgeChoicesAndZethiBlockOneTests : IDisposable
{
    public void Dispose() => CompiledScriptRegistry.Clear();

    [Fact]
    public void ForgeInterpreter_SurveilDiscardAndPutLand_ShouldUseCardChoiceManager()
    {
        const string surveilTxt = "Name:Spyglass Test\nA:SP$ Surveil | Amount$ 2";
        const string discardTxt = "Name:Forced Discard Test\nA:SP$ Discard | Defined$ You | NumCards$ 1 | Mode$ TgtChoose";
        const string putLandTxt = "Name:Burgeoning Test\nA:SP$ ChangeZone | Origin$ Hand | Destination$ Battlefield | ChangeType$ Land | Tapped$ True";

        CompiledScriptRegistry.Load([
            ForgeScriptParser.Parse(surveilTxt).Script!,
            ForgeScriptParser.Parse(discardTxt).Script!,
            ForgeScriptParser.Parse(putLandTxt).Script!
        ]);

        var state = CreateTwoPlayerState();
        var topA = state.CreateCardInstance(Def("ta", "Top Card A", "{U}", ["Instant"], []), 0, Zone.Library).InstanceId;
        var topB = state.CreateCardInstance(Def("tb", "Top Card B", "{U}", ["Instant"], []), 0, Zone.Library).InstanceId;
        var surveilId = state.CreateCardInstance(Def("sv", "Spyglass Test", "{U}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var discardId = state.CreateCardInstance(Def("ds", "Forced Discard Test", "{B}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var putLandId = state.CreateCardInstance(Def("pl", "Burgeoning Test", "{G}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var forestHand = state.CreateCardInstance(Def("fh", "Forest", "", ["Land"], ["Forest"]), 0, Zone.Hand).InstanceId;
        var islandHand = state.CreateCardInstance(Def("ih", "Island", "", ["Land"], ["Island"]), 0, Zone.Hand).InstanceId;

        var engine = StartAtMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);

        // 1) Surveil 2 debe abrir PendingCardChoice (enviar solo topA al cementerio y dejar topB arriba)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, surveilId)).IsSuccess);
        PassRound(engine);
        var surveilChoice = Assert.Single(state.PendingCardChoices);
        Assert.Contains(topA, surveilChoice.EligibleCardInstanceIds);
        Assert.Contains(topB, surveilChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, surveilChoice.ChoiceId, [topA])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(topA).CurrentZone);
        Assert.Equal(Zone.Library, state.GetCard(topB).CurrentZone);

        // 2) Discard 1 debe abrir PendingCardChoice para elegir carta de la mano
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, discardId)).IsSuccess);
        PassRound(engine);
        var discardChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, discardChoice.MinSelect);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, discardChoice.ChoiceId, [islandHand])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(islandHand).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(forestHand).CurrentZone);

        // 3) PutLandFromHand debe abrir PendingCardChoice (0..1 tierra de mano) y permitir poner Forest girado
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, putLandId)).IsSuccess);
        PassRound(engine);
        var landChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(0, landChoice.MinSelect);
        Assert.Contains(forestHand, landChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, landChoice.ChoiceId, [forestHand])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(forestHand).CurrentZone);
        Assert.True(state.GetCard(forestHand).IsTapped);
    }

    [Fact]
    public void ForgeInterpreter_TargetedTrigger_ShouldPromptTargetChoiceInsteadOfAutoPicking()
    {
        const string scrapshooterTxt = """
            Name:Scrapshooter Test
            T:Mode$ ChangesZone | Origin$ Any | Destination$ Battlefield | ValidCard$ Card.Self | Execute$ TrigDestroy
            SVar:TrigDestroy:DB$ Destroy | ValidTgts$ Artifact,Enchantment
            """;

        CompiledScriptRegistry.Load([ForgeScriptParser.Parse(scrapshooterTxt).Script!]);

        var state = CreateTwoPlayerState();
        var solRing = state.CreateCardInstance(Def("sr", "Sol Ring", "{1}", ["Artifact"], []), 1, Zone.Battlefield).InstanceId;
        var rhystic = state.CreateCardInstance(Def("rs", "Rhystic Study", "{2}{U}", ["Enchantment"], []), 1, Zone.Battlefield).InstanceId;
        var shooterId = state.CreateCardInstance(Def("ss", "Scrapshooter Test", "{1}{G}{G}", ["Creature"], ["Raccoon"], "4", "4"), 0, Zone.Hand).InstanceId;

        var engine = StartAtMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, shooterId)).IsSuccess);
        PassRound(engine); // resuelve Scrapshooter -> encola ETB
        PassRound(engine); // resuelve ETB -> abre PendingTargetChoice

        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(solRing, targetChoice.EligibleCardIds);
        Assert.Contains(rhystic, targetChoice.EligibleCardIds);

        // Elegir específicamente Rhystic Study en vez del primer permanente
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, rhystic, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(rhystic).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(solRing).CurrentZone);
    }

    [Fact]
    public void ForgeInterpreter_DestroyAllCreatures_ShouldDestroyAnimatedLandsViaLayers()
    {
        const string wrathTxt = "Name:Script Wrath Test\nA:SP$ DestroyAll | ValidCards$ Creature";
        CompiledScriptRegistry.Load([ForgeScriptParser.Parse(wrathTxt).Script!]);

        var state = CreateTwoPlayerState();
        var animLand = state.CreateCardInstance(Def("al", "Forest", "", ["Land"], ["Forest"]), 1, Zone.Battlefield);
        animLand.AnimationEffect = new PermanentAnimationEffect(5, 5, ["Elemental"], ["Haste"], ExpiresAtEndOfTurn: false);
        var wrathId = state.CreateCardInstance(Def("wr", "Script Wrath Test", "{2}{W}{W}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;

        var engine = StartAtMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.White, 4);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, wrathId)).IsSuccess);
        PassRound(engine);

        Assert.Equal(Zone.Graveyard, animLand.CurrentZone);
    }

    [Fact]
    public void ZethiAttack_ShouldCopyTargetedExiledInstantsViaTargetChoiceAndKeepOriginalInExile()
    {
        var state = CreateTwoPlayerState();
        var zethi = state.CreateCardInstance(
            Def("z", "Zethi, Arcane Blademaster", "{1}{W}{U}", ["Creature"], ["Human", "Soldier"], "3", "3", ["Legendary"]),
            0, Zone.Battlefield);
        var prowessAlly = state.CreateCardInstance(
            Def("p", "Monastery Swiftspear", "{R}", ["Creature"], ["Human", "Monk"], "1", "2", keywords: ["Prowess"]),
            0, Zone.Battlefield);
        var oppCreatureA = state.CreateCardInstance(Def("oa", "Hill Giant", "{3}{R}", ["Creature"], ["Giant"], "3", "3"), 1, Zone.Battlefield).InstanceId;
        var oppCreatureB = state.CreateCardInstance(Def("ob", "Serra Angel", "{3}{W}{W}", ["Creature"], ["Angel"], "4", "4"), 1, Zone.Battlefield).InstanceId;

        var swords = state.CreateCardInstance(Def("stp", "Swords to Plowshares", "{W}", ["Instant"], []), 0, Zone.Exile);
        swords.Counters[CounterType.Kick] = 1;

        var engine = StartAtMain1(state);
        while (state.CurrentStep != TurnStep.DeclareAttackers)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);

        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [zethi.InstanceId] = 1 })).IsSuccess);
        PassRound(engine); // resuelve trigger de ataque de Zethi -> abre elección opcional de objetivo para la copia

        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Assert.True(targetChoice.IsOptional);
        Assert.Contains(oppCreatureA, targetChoice.EligibleCardIds);
        Assert.Contains(oppCreatureB, targetChoice.EligibleCardIds);

        // Elegir Serra Angel (4/4): pone la copia en la pila, dispara Prowess y la resuelve
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, oppCreatureB, TargetIsPlayer: false)).IsSuccess);
        PassRound(engine); // resuelve trigger Prowess
        PassRound(engine); // resuelve copia de Swords to Plowshares

        Assert.Equal(Zone.Exile, state.GetCard(oppCreatureB).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(oppCreatureA).CurrentZone);
        Assert.Equal(44, state.Players[1].Life);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, prowessAlly));
        // La carta original de Swords to Plowshares sigue en el exilio con su contador Kick
        Assert.Equal(Zone.Exile, swords.CurrentZone);
        Assert.Equal(1, swords.Counters.GetValueOrDefault(CounterType.Kick, 0));
    }

    private static GameState CreateTwoPlayerState()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var filler = Def("fill", "Plains", "", ["Land"], ["Plains"], supertypes: ["Basic"]);
        for (var i = 0; i < 6; i++)
        {
            state.CreateCardInstance(filler, 0, Zone.Library);
            state.CreateCardInstance(filler, 1, Zone.Library);
        }
        return state;
    }

    private static GameEngine StartAtMain1(GameState state)
    {
        var engine = new GameEngine(state);
        engine.StartMatch();
        while (state.CurrentStep != TurnStep.Main1)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        return engine;
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string? power = null, string? toughness = null, string[]? supertypes = null, string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        Keywords = keywords ?? [], BasePower = power, BaseToughness = toughness
    };
}
