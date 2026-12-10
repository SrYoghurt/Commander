using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class ProsperCreaturesTests
{
    [Fact]
    public void P24_RecklessFireweaverAndNadiersNightblade_ShouldTriggerOnArtifactEntryAndTokenLeave()
    {
        var (engine, state) = CreateMatch(3);
        state.CreateCardInstance(Def("fireweaver", "Reckless Fireweaver", ["Creature"], basePower: "1", baseToughness: "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("nightblade", "Nadier's Nightblade", ["Creature"], basePower: "1", baseToughness: "3"), 0, Zone.Battlefield);
        var artifact = state.CreateCardInstance(Def("petal", "Lotus Petal", ["Artifact"], "{0}"), 0, Zone.Hand);

        Run(engine, new CastSpellAction(0, artifact.InstanceId));
        ResolveTopOfStack(engine); // artifact enters + Fireweaver trigger resolves
        Assert.Equal(39, state.Players[1].Life);
        Assert.Equal(39, state.Players[2].Life);

        var treasure = state.CreateCardInstance(Def("tr", "Treasure", ["Artifact"], subtypes: ["Treasure"]), 0, Zone.Battlefield, isToken: true);
        Run(engine, new ActivateAbilityAction(0, treasure.InstanceId, 0, ManaChoice: ManaColor.Red));
        ResolveTopOfStack(engine); // Nightblade trigger
        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(38, state.Players[2].Life);
        Assert.Equal(41, state.Players[0].Life);
    }

    [Fact]
    public void P24_WinterTeamPlayerAndTheScarletWitch_ShouldConvokePumpAndReduceHighMvSpells()
    {
        var (engine, state) = CreateMatch();
        var redHelper = state.CreateCardInstance(Def("h1", "Red Helper", ["Creature"], colors: ["R"], basePower: "1", baseToughness: "1"), 0, Zone.Battlefield);
        var witch = state.CreateCardInstance(Def("witch", "The Scarlet Witch", ["Creature"], colors: ["R"], basePower: "2", baseToughness: "4"), 0, Zone.Battlefield);
        var winter = state.CreateCardInstance(Def("winter", "Winter, Team Player", ["Creature"], "{4}{R}",
            oracleText: "Convoke", keywords: ["Convoke"], colors: ["R"], basePower: "5", baseToughness: "4"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new CastSpellAction(0, winter.InstanceId, ConvokeCreatureIds: [redHelper.InstanceId, witch.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, winter.CurrentZone);

        var bigSorcery = state.CreateCardInstance(Def("big", "Big Sorcery", ["Sorcery"], "{3}{R}", manaValue: 4, colors: ["R"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2); // reduced by Scarlet Witch power 2 -> costs {1}{R}
        Run(engine, new CastSpellAction(0, bigSorcery.InstanceId));
        ResolveTopOfStack(engine); // Winter +1/+0 trigger
        Assert.Equal(3, LayerEvaluator.Evaluate(state, witch).Power);
        Assert.Equal(6, LayerEvaluator.Evaluate(state, winter).Power);
    }

    [Fact]
    public void P24_TreasonousOgreAndGrinningIgnus_ShouldDethronePayLifeAndBounceForMana()
    {
        var (engine, state) = CreateMatch(3);
        state.Players[1].Life = 45;
        state.Players[2].Life = 35;
        var ogre = state.CreateCardInstance(Def("ogre", "Treasonous Ogre", ["Creature"], basePower: "2", baseToughness: "3"), 0, Zone.Battlefield);
        var ignus = state.CreateCardInstance(Def("ignus", "Grinning Ignus", ["Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);

        Run(engine, new ActivateAbilityAction(0, ogre.InstanceId, 0));
        Assert.Equal(37, state.Players[0].Life);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        Run(engine, new ActivateAbilityAction(0, ignus.InstanceId, 0));
        Assert.Equal(Zone.Hand, ignus.CurrentZone);
        Assert.Equal(2, state.Players[0].ManaPool.Colorless);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        AdvanceToTurnStep(engine, 1, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [ogre.InstanceId] = 1 }));
        ResolveTopOfStack(engine);
        Assert.Equal(1, ogre.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
    }

    [Fact]
    public void P24_DragonsRageChanneler_ShouldSurveilAndGainDeliriumBonus()
    {
        var (engine, state) = CreateMatch();
        var drc = state.CreateCardInstance(Def("drc", "Dragon's Rage Channeler", ["Creature"], "{R}", basePower: "1", baseToughness: "1"), 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("inst", "Test Instant", ["Instant"]), 0, Zone.Hand);

        Assert.Equal(1, LayerEvaluator.Evaluate(state, drc).Power);
        Assert.DoesNotContain("Flying", LayerEvaluator.Evaluate(state, drc).Keywords);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine); // surveil 1
        var surveil = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, surveil.ChoiceId, surveil.EligibleCardInstanceIds));
        ResolveTopOfStack(engine);

        state.CreateCardInstance(Def("g1", "Art", ["Artifact"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("g2", "Cr", ["Creature"]), 0, Zone.Graveyard);
        state.CreateCardInstance(Def("g3", "En", ["Enchantment"]), 0, Zone.Graveyard);
        var stats = LayerEvaluator.Evaluate(state, drc);
        Assert.Equal(3, stats.Power);
        Assert.Equal(3, stats.Toughness);
        Assert.Contains("Flying", stats.Keywords);
    }

    [Fact]
    public void P24_GoldspanDragon_ShouldCreateTreasureOnAttackAndTargetAndDoubleTreasureMana()
    {
        var (engine, state) = CreateMatch();
        var dragon = state.CreateCardInstance(Def("goldspan", "Goldspan Dragon", ["Creature"], "{3}{R}{R}",
            keywords: ["Flying", "Haste"], basePower: "4", baseToughness: "4"), 0, Zone.Battlefield);
        var bolt = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], "{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, bolt.InstanceId, TargetIds: [dragon.InstanceId]));
        ResolveTopOfStack(engine); // goldspan_targeted -> Treasure
        ResolveTopOfStack(engine); // bolt deals 3 (dragon survives 4 toughness)

        AdvanceToTurnStep(engine, 1, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [dragon.InstanceId] = 1 }));
        ResolveTopOfStack(engine); // goldspan_attack -> second Treasure

        var treasures = state.Battlefield.Select(state.GetCard).Where(c => c.IsToken && c.Definition.Name == "Treasure").ToArray();
        Assert.Equal(2, treasures.Length);

        Run(engine, new ActivateAbilityAction(0, treasures[0].InstanceId, 0, ManaChoice: ManaColor.Black));
        Assert.Equal(2, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void P24_ProfessionalFaceBreaker_ShouldCreateOneTreasurePerDamagedPlayerAndImpulseSacrifice()
    {
        var (engine, state) = CreateMatch();
        var fb = state.CreateCardInstance(Def("fb", "Professional Face-Breaker", ["Creature"], basePower: "2", baseToughness: "3"), 0, Zone.Battlefield);
        var ally = state.CreateCardInstance(Def("ally", "Ally", ["Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);

        AdvanceToTurnStep(engine, 1, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [fb.InstanceId] = 1, [ally.InstanceId] = 1 }));
        AdvanceToTurnStep(engine, 1, TurnStep.CombatDamage);
        ResolveTopOfStack(engine); // single Treasure even though 2 creatures hit player 1

        var treasure = Assert.Single(state.Battlefield.Select(state.GetCard), c => c.IsToken && c.Definition.Name == "Treasure");
        Run(engine, new ActivateAbilityAction(0, fb.InstanceId, 0, CostCardIds: [treasure.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Single(state.Players[0].Exile, id => state.GetCard(id).ExilePlayPermission?.Expiry == ExilePlayExpiry.EndOfCurrentTurn);
    }

    [Fact]
    public void P24_BirgiAndHarnfel_ShouldRetainRedUntilEndOfTurnAndCastBackFaceForImpulse()
    {
        var (engine, state) = CreateMatch();
        var birgiDef = new CardDefinition
        {
            OracleId = "birgi", ScryfallId = "birgi",
            Name = "Birgi, God of Storytelling // Harnfel, Horn of Bounty",
            ManaCost = "{2}{R}", ManaValue = 3, TypeLine = "Legendary Creature — God",
            Supertypes = ["Legendary"], Types = ["Creature"], Subtypes = ["God"], Colors = ["R"],
            BasePower = "3", BaseToughness = "3",
            BackFace = new CardFaceDefinition
            {
                Name = "Harnfel, Horn of Bounty", ManaCost = "{4}{R}", TypeLine = "Legendary Artifact",
                Supertypes = ["Legendary"], Types = ["Artifact"],
                OracleText = "Discard a card: Exile the top two cards of your library. You may play those cards this turn."
            }
        };
        state.CreateCardInstance(birgiDef, 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("inst", "Test Instant", ["Instant"]), 0, Zone.Hand);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine); // Birgi adds {R}
        ResolveTopOfStack(engine);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        AdvanceToTurnStep(engine, 1, TurnStep.Main2);
        Assert.Equal(1, state.Players[0].ManaPool.Red); // retained across steps/phases

        AdvanceToTurnStep(engine, 2, TurnStep.Upkeep);
        Assert.Equal(0, state.Players[0].ManaPool.Red); // lost at end of turn cleanup

        AdvanceToTurnStep(engine, 3, TurnStep.Main1);
        var harnfelCard = state.CreateCardInstance(birgiDef, 0, Zone.Hand);
        var discard = state.CreateCardInstance(Def("disc", "Discard Card", ["Sorcery"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(engine, new CastSpellAction(0, harnfelCard.InstanceId, CastOption: CastOptionKind.BackFace));
        ResolveTopOfStack(engine); // Birgi trigger resolves
        ResolveTopOfStack(engine); // Harnfel resolves onto battlefield
        Assert.True(harnfelCard.IsTransformed);
        Assert.Equal("Harnfel, Horn of Bounty", CardFaceHelper.GetName(harnfelCard));

        Run(engine, new ActivateAbilityAction(0, harnfelCard.InstanceId, 0, CostCardIds: [discard.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(2, state.Players[0].Exile.Count(id => state.GetCard(id).ExilePlayPermission?.Expiry == ExilePlayExpiry.EndOfCurrentTurn));
    }

    [Fact]
    public void P24_ElectroAssaultingBattery_ShouldRetainRedAcrossTurnsAddOnSpellAndDischargeOnLeave()
    {
        var (engine, state) = CreateMatch();
        var electro = state.CreateCardInstance(Def("electro", "Electro, Assaulting Battery", ["Creature"], "{1}{R}{R}",
            keywords: ["Flying"], basePower: "2", baseToughness: "3"), 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("inst", "Test Instant", ["Instant"]), 0, Zone.Hand);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine); // Electro adds {R}
        ResolveTopOfStack(engine);
        Assert.Equal(1, state.Players[0].ManaPool.Red);

        AdvanceToTurnStep(engine, 2, TurnStep.Main1);
        Assert.Equal(1, state.Players[0].ManaPool.Red); // retained even across turns

        AdvanceToTurnStep(engine, 3, TurnStep.Main1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3); // total 4 red mana
        var bolt = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], "{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, bolt.InstanceId, TargetIds: [electro.InstanceId]));
        ResolveTopOfStack(engine); // electro_spell_mana (+1 R -> total 5)
        PassUntil(engine, s => s.PendingTargetChoices.Count > 0, "electro_leaves_discharge abre elección de jugador");

        var choice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, 1, TargetIsPlayer: true));
        Assert.Equal(0, state.Players[0].ManaPool.Total);
        Assert.Equal(35, state.Players[1].Life);
    }

    [Fact]
    public void P24_PartyThrasher_ShouldGrantConvokeFromExileAndImpulseAtMain1()
    {
        var (engine, state) = CreateMatch();
        var thrasher = state.CreateCardInstance(Def("pt", "Party Thrasher", ["Creature"], colors: ["R"], basePower: "1", baseToughness: "4"), 0, Zone.Battlefield);
        var exiledSpell = state.CreateCardInstance(Def("ex", "Exiled Sorcery", ["Sorcery"], "{1}{R}", colors: ["R"]), 0, Zone.Exile);
        exiledSpell.ExilePlayPermission = new PlayFromExilePermission(0, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, exiledSpell.InstanceId, ConvokeCreatureIds: [thrasher.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(thrasher.IsTapped);

        var handCard = state.CreateCardInstance(Def("hc", "Hand Card", ["Sorcery"]), 0, Zone.Hand);
        AdvanceToTurnStep(engine, 3, TurnStep.Main1);
        Assert.Contains(state.Stack, item => item.TriggerKey == "party_thrasher_main1");
        ResolveTopOfStack(engine);

        var discardChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, discardChoice.ChoiceId, [handCard.InstanceId]));
        var pickExileChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, pickExileChoice.EligibleCardInstanceIds.Count);
        var chosenId = pickExileChoice.EligibleCardInstanceIds[0];
        Run(engine, new ResolveCardChoiceAction(0, pickExileChoice.ChoiceId, [chosenId]));
        Assert.NotNull(state.GetCard(chosenId).ExilePlayPermission);
    }

    [Fact]
    public void P24_PyreRhymerMoltenTideAndStormKilnArtistPower_ShouldWorkCorrectly()
    {
        var (engine, state) = CreateMatch();
        var pyreDef = new CardDefinition
        {
            OracleId = "pyre", ScryfallId = "pyre",
            Name = "Pyre Rhymer // Molten Tide", ManaCost = "{1}{R}{R}", ManaValue = 3,
            TypeLine = "Creature — Elemental Sorcerer", Types = ["Creature"], Subtypes = ["Elemental", "Sorcerer"],
            Keywords = ["Prowess"], BasePower = "2", BaseToughness = "2",
            OracleText = "Prowess\nThis creature enters prepared.",
            BackFace = new CardFaceDefinition
            {
                Name = "Molten Tide", ManaCost = "{R}", TypeLine = "Instant", Types = ["Instant"],
                OracleText = "Until end of turn, whenever you tap a Mountain for mana, add an additional {R}."
            }
        };
        var pyreCard = state.CreateCardInstance(pyreDef, 0, Zone.Hand);
        var mountain = state.CreateCardInstance(Def("mtn", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        var ska = state.CreateCardInstance(Def("ska", "Storm-Kiln Artist", ["Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("art1", "Sol Ring", ["Artifact"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("art2", "Treasure", ["Artifact"], subtypes: ["Treasure"]), 0, Zone.Battlefield, isToken: true);
        Assert.Equal(4, LayerEvaluator.Evaluate(state, ska).Power);

        state.Players[0].ManaPool.Add(ManaColor.Red, 4);
        Run(engine, new CastSpellAction(0, pyreCard.InstanceId));
        ResolveTopOfStack(engine);
        Assert.True(pyreCard.IsPrepared);

        var moltenAbility = Assert.Single(ActivatedAbilityRegistry.GetAbilities(pyreCard));
        Run(engine, new ActivateAbilityAction(0, pyreCard.InstanceId, moltenAbility.Index));
        ResolveTopOfStack(engine);
        Assert.False(pyreCard.IsPrepared);

        Run(engine, new TapPermanentForManaAction(0, mountain.InstanceId, ManaColor.Red));
        Assert.Equal(2, state.Players[0].ManaPool.Red);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 2)
    {
        var state = new GameState(Enumerable.Range(0, playerCount).Select(index => new PlayerState(index, $"J{index + 1}")).ToList());
        foreach (var player in state.Players)
        {
            for (var index = 0; index < 10; index++)
                state.CreateCardInstance(Def($"forest-{player.PlayerId}-{index}", "Forest", ["Land"], subtypes: ["Forest"]), player.PlayerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id, string name, string[] types, string manaCost = "",
        string[]? subtypes = null, string oracleText = "", decimal manaValue = 0,
        string[]? keywords = null, string[]? colors = null,
        string? basePower = null, string? baseToughness = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = manaValue,
        TypeLine = string.Join(" ", types.Concat(subtypes ?? [])),
        Types = types, Subtypes = subtypes ?? [],
        BasePower = basePower, BaseToughness = baseToughness,
        Colors = colors ?? [], OracleText = oracleText, Keywords = keywords ?? []
    };
}
