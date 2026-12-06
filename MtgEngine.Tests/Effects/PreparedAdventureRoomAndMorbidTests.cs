using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class PreparedAdventureRoomAndMorbidTests
{
    [Fact]
    public void PreparedSoulTether_HeartwoodCrafterAndWoodworkProdigy_ShouldPrepareCreateHeartwoodAndReprepare()
    {
        var (engine, state) = CreateMatch();
        var soulTetherBack = new CardFaceDefinition
        {
            Name = "Soul Tether", ManaCost = "{2}{R/G}", TypeLine = "Sorcery", Types = ["Sorcery"],
            OracleText = "Create a Heartwood token."
        };
        var crafterDef = Def("hc", "Heartwood Crafter // Soul Tether", "{G}", ["Creature"], ["Elf", "Artificer"],
            "This creature enters prepared.", "1", "1", 1, ["G"], backFace: soulTetherBack);
        var prodigyDef = Def("wp", "Woodwork Prodigy // Soul Tether", "{2}{R/G}", ["Creature"], ["Cat", "Druid"],
            "At the beginning of your upkeep, if this creature isn't prepared, it becomes prepared.", "3", "3", 3, ["R", "G"], backFace: soulTetherBack);

        // 1) Heartwood Crafter entra preparado y puede activar Soul Tether ({2}{R/G}) para crear token Heartwood
        var crafterId = state.CreateCardInstance(crafterDef, 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, crafterId));
        ResolveTopOfStack(engine);
        var crafter = state.GetCard(crafterId);
        Assert.True(crafter.IsPrepared);

        Run(engine, new ActivateAbilityAction(0, crafterId, 0));
        ResolveTopOfStack(engine);
        Assert.False(crafter.IsPrepared);
        var heartwood = Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Heartwood");
        Run(engine, new ActivateAbilityAction(0, heartwood.InstanceId, 0, ManaChoice: ManaColor.Red));
        Assert.Equal(1, state.Players[0].ManaPool.GetAmount(ManaColor.Red));

        // 2) Woodwork Prodigy no entra preparado, pero se prepara automáticamente en el upkeep de su controlador
        var prodigy = state.CreateCardInstance(prodigyDef, 0, Zone.Battlefield);
        Assert.False(prodigy.IsPrepared);
        Run(engine, new EndTurnAction(0));
        AdvanceToTurnStep(engine, 3, TurnStep.Upkeep);
        Assert.Equal(0, state.Players[state.ActivePlayerIndex].PlayerId);
        ResolveTopOfStack(engine);
        Assert.True(prodigy.IsPrepared);
    }

    [Fact]
    public void Adventure_BrambleFamiliarFetchQuest_ShouldMillPutPermanentAndAllowCastFromExile()
    {
        var (engine, state) = CreateMatch();
        var creatureInLib = state.CreateCardInstance(Def("cr", "Giant Spider", "{3}{G}", ["Creature"], ["Spider"], "", "2", "4", 4), 0, Zone.Library);
        var brambleDef = Def("bf", "Bramble Familiar // Fetch Quest", "{1}{G}", ["Creature"], ["Elemental", "Raccoon"],
            "{T}: Add {G}.", "2", "2", 2, ["G"],
            backFace: new CardFaceDefinition
            {
                Name = "Fetch Quest", ManaCost = "{5}{G}{G}", TypeLine = "Sorcery — Adventure",
                Types = ["Sorcery"], Subtypes = ["Adventure"],
                OracleText = "Mill seven cards. Then put a creature, enchantment, or land card from among the milled cards onto the battlefield."
            });
        var brambleId = state.CreateCardInstance(brambleDef, 0, Zone.Hand).InstanceId;

        state.Players[0].ManaPool.Add(ManaColor.Green, 7);
        Run(engine, new CastSpellAction(0, brambleId, CastOption: CastOptionKind.Adventure));
        ResolveTopOfStack(engine);

        // Bramble Familiar queda en exilio jugable ("On an Adventure") y ofrece elegir de las milheadas
        var bramble = state.GetCard(brambleId);
        Assert.Equal(Zone.Exile, bramble.CurrentZone);
        Assert.NotNull(bramble.ExilePlayPermission);
        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [creatureInLib.InstanceId]));
        Assert.Equal(Zone.Battlefield, creatureInLib.CurrentZone);

        // Ahora puede lanzar Bramble Familiar como criatura desde el exilio
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, brambleId));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, bramble.CurrentZone);
    }

    [Fact]
    public void Room_SpikedCorridorTorturePit_ShouldUnlockDoorsCreateDevilsAndAddTwoNoncombatOpponentDamage()
    {
        var (engine, state) = CreateMatch();
        var roomDef = Def("sc", "Spiked Corridor // Torture Pit", "{3}{R}", ["Enchantment"], ["Room"],
            "When you unlock this door, create three 1/1 red Devil creature tokens.", mv: 4, colors: ["R"],
            backFace: new CardFaceDefinition
            {
                Name = "Torture Pit", ManaCost = "{3}{R}", TypeLine = "Enchantment — Room",
                Types = ["Enchantment"], Subtypes = ["Room"],
                OracleText = "If a source you control would deal noncombat damage to an opponent, it deals that much damage plus 2 instead."
            });
        var roomId = state.CreateCardInstance(roomDef, 0, Zone.Hand).InstanceId;
        var boltToPlayer = state.CreateCardInstance(Def("b1", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var boltToCreature = state.CreateCardInstance(Def("b2", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var oppBear = state.CreateCardInstance(Def("ob", "Giant Spider", "{3}{G}", ["Creature"], ["Spider"], "", "2", "5", 4), 1, Zone.Battlefield);

        // 1) Lanzar lado izquierdo (Spiked Corridor) -> desbloquea puerta izquierda y crea 3 Devils 1/1
        state.Players[0].ManaPool.Add(ManaColor.Red, 10);
        Run(engine, new CastSpellAction(0, roomId));
        ResolveTopOfStack(engine);
        var room = state.GetCard(roomId);
        Assert.True(room.LeftDoorUnlocked);
        Assert.False(room.RightDoorUnlocked);
        Assert.Equal(3, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Devil"));

        // 2) Desbloquear puerta derecha (Torture Pit, habilidad 1) -> Lightning Bolt a J1 hace 3 + 2 = 5, pero a criatura hace 3 exacto
        Run(engine, new ActivateAbilityAction(0, roomId, 1));
        ResolveTopOfStack(engine);
        Assert.True(room.RightDoorUnlocked);

        Run(engine, new CastSpellAction(0, boltToPlayer, [1]));
        var playerEvents = ResolveTopOfStack(engine);
        Assert.Single(playerEvents.OfType<DamageDealtEvent>(), e => e.TargetId == 1 && e.Amount == 5);
        Assert.Equal(35, state.Players[1].Life);

        Run(engine, new CastSpellAction(0, boltToCreature, [oppBear.InstanceId]));
        var creatureEvents = ResolveTopOfStack(engine);
        Assert.Single(creatureEvents.OfType<DamageDealtEvent>(), e => e.TargetId == oppBear.InstanceId && e.Amount == 3);
        Assert.Equal(3, oppBear.DamageMarked);
    }

    [Fact]
    public void Morbid_SeanceBoardAndPrimalWellspring_ShouldAccumulateSoulsAndCopyNextSpell()
    {
        var (engine, state) = CreateMatch();
        var board = state.CreateCardInstance(Def("sb", "Séance Board", "{2}", ["Artifact"], [], "Morbid", mv: 2), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("br", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 1, Zone.Battlefield);
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var wellspring = state.CreateCardInstance(
            Def("pw", "Primal Amulet // Primal Wellspring", "{4}", ["Artifact"], [], "", mv: 4,
                backFace: new CardFaceDefinition { Name = "Primal Wellspring", TypeLine = "Land", Types = ["Land"] }),
            0, Zone.Battlefield);
        wellspring.IsTransformed = true;

        // 1) Primal Wellspring genera {R} y programa 1 copia del próximo instant/sorcery -> Bolt mata bear y copia daña J1
        Run(engine, new ActivateAbilityAction(0, wellspring.InstanceId, 0, ManaChoice: ManaColor.Red));
        Assert.Equal(1, state.Players[0].PendingNextSpellCopiesThisTurn);
        Run(engine, new CastSpellAction(0, boltId, [bear.InstanceId]));
        var copyTarget = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, copyTarget.ChoiceId, 1, TargetIsPlayer: true));
        PassUntil(engine, s => s.Stack.Count == 0, "Bolt + copia de Primal Wellspring");
        Assert.Equal(Zone.Graveyard, bear.CurrentZone);
        Assert.Equal(37, state.Players[1].Life);

        // 2) En EndStep, como murió una criatura este turno, Séance Board suma 1 contador Soul y produce maná
        AdvanceToStep(engine, TurnStep.EndStep);
        Assert.Single(state.Stack);
        ResolveTopOfStack(engine);
        Assert.Equal(1, board.Counters[CounterType.Soul]);
        Run(engine, new ActivateAbilityAction(0, board.InstanceId, 0, ManaChoice: ManaColor.Black));
        Assert.Equal(1, state.Players[0].ManaPool.GetAmount(ManaColor.Black));
    }

    private static (GameEngine Engine, GameState State) CreateMatch()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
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
        string power = "", string toughness = "", decimal mv = 0, string[]? colors = null, CardFaceDefinition? backFace = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colors ?? [],
        BackFace = backFace
    };
}
