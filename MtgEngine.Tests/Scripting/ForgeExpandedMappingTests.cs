using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Scripting;

[Collection("CompiledScriptRegistry")]
public sealed class ForgeExpandedMappingTests : IDisposable
{
    public void Dispose() => CompiledScriptRegistry.Clear();

    [Fact]
    public void CraterhoofAndFateUnraveler_ShouldExecuteDynamicPumpAllAndCardDrawnTrigger()
    {
        const string craterhoofTxt = """
            Name:Craterhoof Behemoth
            T:Mode$ ChangesZone | ValidCard$ Card.Self | Origin$ Any | Destination$ Battlefield | Execute$ BehemothPump
            SVar:BehemothPump:DB$ PumpAll | ValidCards$ Creature.YouCtrl | KW$ Trample | NumAtt$ +X | NumDef$ +X
            SVar:X:Count$Valid Creature.YouCtrl
            """;
        const string fateTxt = """
            Name:Fate Unraveler
            T:Mode$ Drawn | ValidCard$ Card.OppOwn | TriggerZones$ Battlefield | Execute$ TrigDamage
            SVar:TrigDamage:DB$ DealDamage | Defined$ TriggeredPlayer | NumDmg$ 1
            """;

        var hoof = ForgeScriptParser.Parse(craterhoofTxt).Script!;
        var fate = ForgeScriptParser.Parse(fateTxt).Script!;
        CompiledScriptRegistry.Load([hoof, fate]);

        var state = CreateTwoPlayerState();
        var bearId = state.CreateCardInstance(Def("b", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "2", "2"), 0, Zone.Battlefield).InstanceId;
        var hoofId = state.CreateCardInstance(Def("cb", "Craterhoof Behemoth", "{5}{G}{G}{G}", ["Creature"], ["Beast"], "5", "5"), 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(Def("fu", "Fate Unraveler", "{3}{B}", ["Enchantment", "Creature"], ["Hag"], "3", "4"), 0, Zone.Battlefield);

        var engine = StartToMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Green, 8);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, hoofId)).IsSuccess);
        PassRound(engine); // resuelve Craterhoof -> encola ETB
        PassRound(engine); // resuelve ETB PumpAll (+3/+3 porque hay 3 criaturas controladas)

        var bear = state.GetCard(bearId);
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectivePower(state, bear));
        Assert.Contains("Trample", bear.UntilEndOfTurnKeywords);

        // Avanzar hasta turno de J2 (Draw step) -> Fate Unraveler dispara y hace 1 daño a J2
        AdvanceUntilPlayerTurnStep(engine, playerId: 1, TurnStep.Draw);
        PassRound(engine); // resuelve trigger de Fate Unraveler
        Assert.Equal(39, state.Players[1].Life);
    }

    [Fact]
    public void ModalSpellAndPlaneswalkerLoyalty_ShouldParseAndResolveAccurately()
    {
        const string modalTxt = """
            Name:Scripted Restoration Magic
            A:SP$ Charm | Choices$ DBCure,DBCura
            SVar:DBCure:DB$ Pump | ValidTgts$ Permanent | KW$ Hexproof & Indestructible | SpellDescription$ Target permanent gains hexproof and indestructible.
            SVar:DBCura:DB$ Pump | ValidTgts$ Permanent | KW$ Hexproof & Indestructible | SubAbility$ DBGain | SpellDescription$ Target permanent gains hexproof and indestructible. Gain 3 life.
            SVar:DBGain:DB$ GainLife | LifeAmount$ 3
            """;
        const string obTxt = """
            Name:Ob Nixilis Reignited
            A:AB$ Draw | Cost$ AddCounter<1/LOYALTY> | NumCards$ 1 | SubAbility$ DBLose1 | Planeswalker$ True | SpellDescription$ Draw a card and lose 1 life.
            A:AB$ Destroy | Cost$ SubCounter<3/LOYALTY> | ValidTgts$ Creature | Planeswalker$ True | SpellDescription$ Destroy target creature.
            SVar:DBLose1:DB$ LoseLife | LifeAmount$ 1
            """;

        CompiledScriptRegistry.Load([ForgeScriptParser.Parse(modalTxt).Script!, ForgeScriptParser.Parse(obTxt).Script!]);

        var state = CreateTwoPlayerState();
        var bearId = state.CreateCardInstance(Def("b", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "2", "2"), 0, Zone.Battlefield).InstanceId;
        var oppBearId = state.CreateCardInstance(Def("ob", "Runeclaw Bear", "{1}{G}", ["Creature"], ["Bear"], "2", "2"), 1, Zone.Battlefield).InstanceId;
        var modalId = state.CreateCardInstance(Def("rm", "Scripted Restoration Magic", "{W}", ["Instant"], []), 0, Zone.Hand).InstanceId;
        var obCard = state.CreateCardInstance(Def("on", "Ob Nixilis Reignited", "{3}{B}{B}", ["Planeswalker"], ["Nixilis"]), 0, Zone.Battlefield);
        obCard.Counters[CounterType.Loyalty] = 5;

        var engine = StartToMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.White, 1);

        // Lanzar modo 1 de Restoration Magic (Hexproof + Indestructible + ganar 3 vidas)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, modalId, [bearId], SelectedModes: [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(43, state.Players[0].Life);
        Assert.Contains("Indestructible", state.GetCard(bearId).UntilEndOfTurnKeywords);

        // Activar -3 de Ob Nixilis Reignited sobre criatura rival
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, obCard.InstanceId, 1, [oppBearId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(2, obCard.Counters[CounterType.Loyalty]);
        Assert.Equal(Zone.Graveyard, state.GetCard(oppBearId).CurrentZone);
    }

    [Fact]
    public void GainControlEot_ExtraTurn_Deathrite_And_DigUntil_ShouldWorkEndToEnd()
    {
        const string conscriptsTxt = """
            Name:Zealous Conscripts
            T:Mode$ ChangesZone | Origin$ Any | Destination$ Battlefield | ValidCard$ Card.Self | Execute$ TrigChange
            SVar:TrigChange:DB$ GainControl | ValidTgts$ Permanent | LoseControl$ EOT | Untap$ True | AddKWs$ Haste
            """;
        const string nexusTxt = """
            Name:Nexus of Fate
            A:SP$ AddTurn | NumTurns$ 1
            """;
        const string deathriteTxt = """
            Name:Scripted Deathrite Shaman
            A:AB$ ChangeZone | Cost$ G T | Origin$ Graveyard | Destination$ Exile | ValidTgts$ Creature | SubAbility$ DBGain
            SVar:DBGain:DB$ GainLife | Defined$ You | LifeAmount$ 2
            """;
        const string regaliaTxt = """
            Name:The Regalia
            T:Mode$ Attacks | ValidCard$ Card.Self | Execute$ TrigDigUntil
            SVar:TrigDigUntil:DB$ DigUntil | Valid$ Land | FoundDestination$ Battlefield | Tapped$ True
            """;

        CompiledScriptRegistry.Load([
            ForgeScriptParser.Parse(conscriptsTxt).Script!,
            ForgeScriptParser.Parse(nexusTxt).Script!,
            ForgeScriptParser.Parse(deathriteTxt).Script!,
            ForgeScriptParser.Parse(regaliaTxt).Script!
        ]);

        var state = CreateTwoPlayerState();
        var oppCreature = state.CreateCardInstance(Def("oc", "Hill Giant", "{3}{R}", ["Creature"], ["Giant"], "3", "3"), 1, Zone.Battlefield);
        oppCreature.IsTapped = true;
        var gyCreature = state.CreateCardInstance(Def("gc", "Llanowar Elves", "{G}", ["Creature"], ["Elf"], "1", "1"), 1, Zone.Graveyard).InstanceId;
        var conscriptsId = state.CreateCardInstance(Def("zc", "Zealous Conscripts", "{4}{R}", ["Creature"], ["Human"], "3", "3"), 0, Zone.Hand).InstanceId;
        var nexusId = state.CreateCardInstance(Def("nf", "Nexus of Fate", "{5}{U}{U}", ["Instant"], []), 0, Zone.Hand).InstanceId;
        var drsId = state.CreateCardInstance(Def("drs", "Scripted Deathrite Shaman", "{B/G}", ["Creature"], ["Elf"], "1", "2"), 0, Zone.Battlefield).InstanceId;
        var regaliaId = state.CreateCardInstance(Def("tr", "The Regalia", "{3}", ["Creature"], ["Vehicle"], "4", "4"), 0, Zone.Battlefield).InstanceId;

        var engine = StartToMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 7);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);

        // 1) Deathrite Shaman exilia criatura de cementerio y gana 2 vidas
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, drsId, 0, [gyCreature])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Exile, state.GetCard(gyCreature).CurrentZone);
        Assert.Equal(42, state.Players[0].Life);

        // 2) Zealous Conscripts roba Hill Giant hasta fin de turno, lo endereza y le da Haste (elección interactiva)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, conscriptsId)).IsSuccess);
        PassRound(engine);
        PassRound(engine);
        var conscriptsChoice = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, conscriptsChoice.ChoiceId, oppCreature.InstanceId, TargetIsPlayer: false)).IsSuccess);
        Assert.Equal(0, oppCreature.ControllerId);
        Assert.False(oppCreature.IsTapped);
        Assert.Contains("Haste", oppCreature.UntilEndOfTurnKeywords);

        // 3) Nexus of Fate concede turno extra a J1
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, nexusId)).IsSuccess);
        PassRound(engine);

        // 4) The Regalia ataca y excava hasta encontrar Forest (entra girado)
        while (state.CurrentStep != TurnStep.DeclareAttackers)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));
        var landsBefore = state.Battlefield.Count(id => CardFaceHelper.IsLand(state.GetCard(id)));
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [regaliaId] = 1 })).IsSuccess);
        PassRound(engine); // resuelve DigUntil
        Assert.Equal(landsBefore + 1, state.Battlefield.Count(id => CardFaceHelper.IsLand(state.GetCard(id))));

        // 5) Al pasar de turno, Hill Giant vuelve a J2 y el turno extra es de J1 (Turn 2, ActivePlayer = 0)
        var initialTurn = state.TurnNumber;
        while (state.TurnNumber == initialTurn)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));

        Assert.Equal(0, state.Players[state.ActivePlayerIndex].PlayerId);
        Assert.Equal(1, oppCreature.ControllerId);
    }

    private static GameState CreateTwoPlayerState()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var forest = Def("f", "Forest", "", ["Land"], ["Forest"], supertypes: ["Basic"]);
        var bolt = Def("s", "Shock", "{R}", ["Instant"], []);
        for (var i = 0; i < 6; i++)
        {
            state.CreateCardInstance(i % 2 == 0 ? forest : bolt, 0, Zone.Library);
            state.CreateCardInstance(forest, 1, Zone.Library);
        }
        return state;
    }

    private static GameEngine StartToMain1(GameState state)
    {
        var engine = new GameEngine(state);
        engine.StartMatch();
        while (state.CurrentStep != TurnStep.Main1)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        return engine;
    }

    private static void AdvanceUntilPlayerTurnStep(GameEngine engine, int playerId, TurnStep step)
    {
        var guard = 0;
        while (guard++ < 100 && !(engine.State.Players[engine.State.ActivePlayerIndex].PlayerId == playerId && engine.State.CurrentStep == step))
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string? power = null, string? toughness = null, string[]? supertypes = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        BasePower = power, BaseToughness = toughness
    };
}
