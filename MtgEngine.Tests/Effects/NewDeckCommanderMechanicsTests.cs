using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class NewDeckCommanderMechanicsTests
{
    [Fact]
    public void Yshtola_ShouldDrainOnHighManaNoncreatureSpellAndDrawAfterFourLifeLost()
    {
        var (engine, state) = CreateMatch();
        var yshtola = state.CreateCardInstance(Def("ys", "Y'shtola, Night's Blessed", "{1}{W}{U}{B}",
            ["Creature"], ["Cat", "Warlock"], "Vigilance", "2", "4", 4, ["W", "U", "B"]), 0, Zone.Battlefield);
        var spellId = state.CreateCardInstance(Def("big", "Big Instant", "{2}{W}", ["Instant"], [], "", mv: 3), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(0, spellId));
        Assert.Contains(state.Stack, item => item.TriggerKey == "yshtola_spell");
        var triggerEvents = ResolveTopOfStack(engine);

        Assert.Equal(42, state.Players[0].Life);
        Assert.Equal(38, state.Players[1].Life);
        Assert.Empty(triggerEvents.OfType<DamageDealtEvent>());
        ResolveTopOfStack(engine);

        state.Players[1].LifeLostThisTurn = 4;
        AdvanceToTurnStep(engine, 1, TurnStep.EndStep);
        Assert.Contains(state.Stack, item => item.TriggerKey == "yshtola_end_step");
        var handCount = state.Players[0].Hand.Count;
        ResolveTopOfStack(engine);
        Assert.Equal(handCount + 1, state.Players[0].Hand.Count);
    }

    [Fact]
    public void Yshtola_EndStepShouldNotTriggerUntilAPlayerLostAtLeastFourLife()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("ys", "Y'shtola, Night's Blessed", "{1}{W}{U}{B}",
            ["Creature"], ["Cat", "Warlock"], "Vigilance", "2", "4", 4), 0, Zone.Battlefield);
        state.Players[1].LifeLostThisTurn = 3;

        AdvanceToTurnStep(engine, 1, TurnStep.EndStep);

        Assert.DoesNotContain(state.Stack, item => item.TriggerKey == "yshtola_end_step");
    }

    [Fact]
    public void Rootha_ShouldCreateFlyingHastyElementalEqualToLargestInstantSorceryManaValue()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("ro", "Rootha, Mastering the Moment", "{2}{U}{R}",
            ["Creature"], ["Orc", "Sorcerer"], "", "3", "4", 4, ["U", "R"]), 0, Zone.Battlefield);
        var smallSpellId = state.CreateCardInstance(Def("sm", "Small Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand).InstanceId;
        var bigSpellId = state.CreateCardInstance(Def("lg", "Large Sorcery", "{4}{R}{R}", ["Sorcery"], [], "", mv: 6), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 20);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 20);

        Run(engine, new CastSpellAction(0, smallSpellId));
        ResolveTopOfStack(engine);
        Run(engine, new CastSpellAction(0, bigSpellId));
        ResolveTopOfStack(engine);
        AdvanceToTurnStep(engine, 1, TurnStep.BeginningOfCombat);

        Assert.Contains(state.Stack, item => item.TriggerKey == "rootha_combat");
        ResolveTopOfStack(engine);
        var token = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Elemental");
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, token));
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectiveToughness(state, token));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, token, "Flying"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, token, "Haste"));
        Assert.Equal(new[] { "U", "R" }, token.Definition.ColorIdentity);
    }

    [Fact]
    public void Veyran_ShouldDoubleItsMagecraftAndArchmageEmeritusTriggers()
    {
        var (engine, state) = CreateMatch();
        var veyran = state.CreateCardInstance(Def("veyran", "Veyran, Voice of Duality", "{1}{U}{R}",
            ["Creature"], ["Efreet", "Wizard"], "", "2", "2", 3, ["U", "R"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("archmage", "Archmage Emeritus", "{3}{U}",
            ["Creature"], ["Human", "Wizard"], "Magecraft — Whenever you cast or copy an instant or sorcery spell, draw a card.", "2", "2", 4, ["U"]), 0, Zone.Battlefield);
        var spellId = state.CreateCardInstance(Def("instant", "Small Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        var handCount = state.Players[0].Hand.Count;

        Run(engine, new CastSpellAction(0, spellId));

        Assert.Equal(2, state.Stack.Count(item => item.TriggerKey == "veyran_spell_cast"));
        Assert.Equal(2, state.Stack.Count(item => item.TriggerKey == "archmage_cast"));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(2, veyran.UntilEndOfTurnPowerBonus);
        Assert.Equal(2, veyran.UntilEndOfTurnToughnessBonus);
        Assert.Equal(handCount + 1, state.Players[0].Hand.Count);
    }

    [Fact]
    public void Veyran_ShouldDoubleStormKilnTriggerForItsControllerInstantSorcery()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("veyran", "Veyran, Voice of Duality", "{1}{U}{R}",
            ["Creature"], ["Efreet", "Wizard"], "", "2", "2", 3, ["U", "R"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("storm-kiln", "Storm-Kiln Artist", "{3}{R}",
            ["Creature"], ["Goblin", "Artificer"], "", "2", "2", 4, ["R"]), 0, Zone.Battlefield);
        var instant = state.CreateCardInstance(Def("instant", "Storm Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, instant.InstanceId));

        Assert.Equal(2, state.Stack.Count(item => item.TriggerKey == "storm_kiln_artist_spell"));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);
        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Treasure"));
    }

    [Fact]
    public void DoubleVision_ShouldCopyOnlyTheFirstInstantOrSorceryCastEachTurn()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("double-vision", "Double Vision", "{2}{U}{R}", ["Enchantment"], [], ""), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("storm-kiln", "Storm-Kiln Artist", "{3}{R}",
            ["Creature"], ["Goblin", "Artificer"], "", "2", "2", 4, ["R"]), 0, Zone.Battlefield);
        var first = state.CreateCardInstance(Def("first", "First Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand);
        var second = state.CreateCardInstance(Def("second", "Second Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, first.InstanceId));
        Assert.Contains(state.Stack, item => item.TriggerKey == "double_vision_first_spell");
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);
        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Treasure"));

        Run(engine, new CastSpellAction(0, second.InstanceId));

        Assert.DoesNotContain(state.Stack, item => item.TriggerKey == "double_vision_first_spell");
    }

    [Fact]
    public void P21_ProsperousInnkeeperEtbCreatesTreasureWithoutGainingLifeFromItself()
    {
        var (engine, state) = CreateMatch();
        var innkeeper = state.CreateCardInstance(ProsperousInnkeeperDefinition(), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, innkeeper.InstanceId));
        var enterEvents = ResolveTopOfStack(engine);

        Assert.Contains(enterEvents.OfType<TriggerPutOnStackEvent>(), item => item.TriggerLabel.Contains("Treasure", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(40, state.GetPlayer(0).Life);

        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Treasure");
        Assert.Equal(40, state.GetPlayer(0).Life);
    }

    [Fact]
    public void P21_ProsperousInnkeeperGainsLifeOnlyWhenAnotherCreatureYouControlEnters()
    {
        var (engine, state) = CreateMatch();
        var innkeeper = state.CreateCardInstance(ProsperousInnkeeperDefinition(), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("bear", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Hand);
        var trigger = Assert.Single(TriggerRegistry.GetTriggers(innkeeper.Definition), item =>
            item.TriggerKey == "prosperous_innkeeper_another_creature_enters");
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, bear.InstanceId));
        var enterEvents = ResolveTopOfStack(engine);

        Assert.Contains(enterEvents.OfType<TriggerPutOnStackEvent>(), item =>
            item.TriggerLabel.Contains("Otra criatura propia entra", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(41, state.GetPlayer(0).Life);

        var opposingCreature = state.CreateCardInstance(Def("opponent-bear", "Opponent Bear", "{1}{G}",
            ["Creature"], ["Bear"], "", "2", "2", 2), 1, Zone.Battlefield);
        Assert.False(trigger.Matches(state, innkeeper,
            new PermanentEnteredBattlefieldEvent(opposingCreature.InstanceId, opposingCreature.Definition.Name, 1, false)));
        var food = CreateFood(state, 0);
        Assert.False(trigger.Matches(state, innkeeper,
            new PermanentEnteredBattlefieldEvent(food.InstanceId, food.Definition.Name, 0, false)));
    }

    [Fact]
    public void Ygra_ShouldMakeOtherCreaturesFoodsAndTheirSacrificeAbilityShouldTriggerCounters()
    {
        var (engine, state) = CreateMatch();
        var ygra = state.CreateCardInstance(Def("yg", "Ygra, Eater of All", "{3}{B}{G}",
            ["Creature"], ["Elemental", "Cat"], "Ward—Sacrifice a Food.", "6", "6", 5, ["B", "G"], ["Ward"]), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("cr", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        creature.HasSummoningSickness = false;

        Assert.Contains("Artifact", CardCharacteristicEvaluator.GetEffectiveTypeLine(state, creature));
        Assert.Contains("Food", CardCharacteristicEvaluator.GetEffectiveSubtypes(state, creature));
        Assert.True(SpellTargetValidator.IsTargetStillLegal(state, 1, TargetKind.Artifact, creature.InstanceId));
        var foodAbility = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, creature), ability => ability.SacrificeSelf);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new ActivateAbilityAction(0, creature.InstanceId, foodAbility.Index));
        ResolveTopOfStack(engine);
        Assert.Equal(2, ygra.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        ResolveTopOfStack(engine);

        Assert.Equal(43, state.Players[0].Life);
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
    }

    [Fact]
    public void YgraWard_ShouldOfferAnOpponentFoodToSacrificeInsteadOfCounteringTheSpell()
    {
        var (engine, state) = CreateMatch();
        var ygra = state.CreateCardInstance(Def("yg", "Ygra, Eater of All", "{3}{B}{G}",
            ["Creature"], ["Elemental", "Cat"], "Ward—Sacrifice a Food.", "6", "6", 5, ["B", "G"], ["Ward"]), 0, Zone.Battlefield);
        var foodCreature = state.CreateCardInstance(Def("cr", "Opponent Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 1, Zone.Battlefield);
        var terminateId = state.CreateCardInstance(Def("term", "Terminate", "{B}{R}", ["Instant"], [], "", mv: 2), 1, Zone.Hand).InstanceId;
        state.Players[1].ManaPool.Add(ManaColor.Black, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new PassPriorityAction(0));

        Run(engine, new CastSpellAction(1, terminateId, [ygra.InstanceId]));
        ResolveTopOfStack(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Contains(foodCreature.InstanceId, choice.EligibleCardInstanceIds);
        Run(engine, new ResolveCardChoiceAction(1, choice.ChoiceId, [foodCreature.InstanceId]));

        Assert.Equal(Zone.Graveyard, foodCreature.CurrentZone);
        Assert.Contains(state.Stack, item => item.IsSpell && item.SourceInstanceId == terminateId);
    }

    [Fact]
    public void YgraDeck_ShouldUsePhyrexianAltarAndResolveMazirekAndFoodTriggers()
    {
        var (engine, state) = CreateMatch();
        var ygra = state.CreateCardInstance(Def("yg", "Ygra, Eater of All", "{3}{B}{G}",
            ["Creature"], ["Elemental", "Cat"], "Ward—Sacrifice a Food.", "6", "6", 5, ["B", "G"], ["Ward"]), 0, Zone.Battlefield);
        var mazirek = state.CreateCardInstance(Def("ma", "Mazirek, Kraul Death Priest", "{3}{B}{G}",
            ["Creature"], ["Insect", "Shaman"], "Flying", "2", "2", 5), 0, Zone.Battlefield);
        var altar = state.CreateCardInstance(Def("pa", "Phyrexian Altar", "{3}", ["Artifact"], [], "", mv: 3), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("cr", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        var ability = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, altar));

        Run(engine, new ActivateAbilityAction(0, altar.InstanceId, ability.Index,
            ManaChoice: ManaColor.Blue, CostCardIds: [creature.InstanceId]));

        Assert.Equal(1, state.Players[0].ManaPool.Blue);
        Assert.Contains(state.Stack, item => item.TriggerKey == "ygra_food_dies");
        Assert.Contains(state.Stack, item => item.TriggerKey == "mazirek_sacrifice");
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(3, ygra.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(1, mazirek.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
    }

    [Fact]
    public void YgraFoodToken_ShouldTriggerMirkwoodBatsAndDiscipleWhenSacrificed()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("yg", "Ygra, Eater of All", "{3}{B}{G}",
            ["Creature"], ["Elemental", "Cat"], "Ward—Sacrifice a Food.", "6", "6", 5, ["B", "G"], ["Ward"]), 0, Zone.Battlefield);
        var bats = state.CreateCardInstance(Def("bats", "Mirkwood Bats", "{3}{B}", ["Creature"], ["Bat"], "Flying", "2", "3", 4), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("disciple", "Disciple of the Vault", "{B}", ["Creature"], ["Human", "Cleric"], "", "1", "1", 1), 0, Zone.Battlefield);
        var food = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "token:food",
            ScryfallId = string.Empty,
            Name = "Food",
            TypeLine = "Artifact Token — Food",
            Types = ["Artifact"],
            Subtypes = ["Food"]
        }, 0, Zone.Battlefield, isToken: true);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        var foodAbility = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, food));

        Run(engine, new ActivateAbilityAction(0, food.InstanceId, foodAbility.Index));
        Assert.Contains(state.Stack, item => item.TriggerKey == "mirkwood_bats_token_sacrificed");
        Assert.Contains(state.Stack, item => item.TriggerKey == "disciple_artifact_dies");

        var resolvedEvents = new List<GameEvent>();
        while (state.PendingTargetChoices.Count == 0 && state.Stack.Count > 0) resolvedEvents.AddRange(ResolveTopOfStack(engine));
        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(1, targetChoice.EligiblePlayerIds);
        Run(engine, new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, 1, TargetIsPlayer: true));
        while (state.Stack.Count > 0) resolvedEvents.AddRange(ResolveTopOfStack(engine));

        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(43, state.Players[0].Life);
        Assert.Single(resolvedEvents.OfType<DamageDealtEvent>(), damage => damage.SourceId == bats.InstanceId);
        Assert.Equal(Zone.Graveyard, food.CurrentZone);
    }

    [Fact]
    public void Greta_ShouldCreateFoodOnEntryAndSpendItForACounter()
    {
        var (engine, state) = CreateMatch();
        var bats = state.CreateCardInstance(Def("bats", "Mirkwood Bats", "{3}{B}", ["Creature"], ["Bat"], "Flying", "2", "3", 4), 0, Zone.Battlefield);
        var greta = state.CreateCardInstance(Def("greta", "Greta, Sweettooth Scourge", "{1}{B}{G}",
            ["Creature"], ["Human", "Warrior"], "When Greta enters, create a Food token.", "3", "3", 3, ["B", "G"]), 0, Zone.Hand);
        var target = state.CreateCardInstance(Def("bear", "Grizzly Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, greta.InstanceId));
        var entryEvents = ResolveTopOfStack(engine);
        var food = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Food");
        Assert.Equal(40, state.Players[0].Life);
        Assert.Equal(39, state.Players[1].Life);
        var damageEvent = Assert.Single(entryEvents.OfType<DamageDealtEvent>());
        Assert.Equal(bats.InstanceId, damageEvent.SourceId);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new ActivateAbilityAction(0, greta.InstanceId, 0,
            TargetIds: [target.InstanceId], CostCardIds: [food.InstanceId]));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(1, target.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(Zone.Graveyard, food.CurrentZone);
    }

    [Fact]
    public void SavvyHunter_ShouldSacrificeTwoFoodsAndQueueOneCamelliaAndTwoApprenticeTriggers()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("camellia", "Camellia, the Seedmiser", "{2}{G}", ["Creature"], ["Squirrel", "Druid"], "", "3", "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("apprentice", "Marionette Apprentice", "{1}{B}", ["Creature"], ["Human", "Artificer"], "", "1", "2"), 0, Zone.Battlefield);
        var savvy = state.CreateCardInstance(Def("savvy", "Savvy Hunter", "{1}{B}{G}", ["Creature"], ["Human", "Warrior"], "", "3", "3"), 0, Zone.Battlefield);
        var foodA = CreateFood(state, 0);
        var foodB = CreateFood(state, 0);
        var handCount = state.Players[0].Hand.Count;

        Run(engine, new ActivateAbilityAction(0, savvy.InstanceId, 0, CostCardIds: [foodA.InstanceId, foodB.InstanceId]));

        Assert.Single(state.Stack, item => item.TriggerKey == "camellia_food_sacrificed");
        Assert.Equal(2, state.Stack.Count(item => item.TriggerKey == "marionette_apprentice_artifact_dies"));
        Assert.Equal(40, state.Players[1].Life);
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(handCount + 1, state.Players[0].Hand.Count);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Squirrel");
    }

    [Fact]
    public void PeregrinTookAndAcademyManufactor_ShouldReplaceTheWholeFoodCreationBatch()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        state.CreateCardInstance(Def("peregrin", "Peregrin Took", "{2}{G}", ["Creature"], ["Halfling", "Citizen"], "", "2", "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("manufactor", "Academy Manufactor", "{3}", ["Artifact", "Creature"], ["Assembly-Worker"], "", "1", "3"), 0, Zone.Battlefield);
        var events = new List<GameEvent>();

        ResourceEffectHandlers.CreateTokens(state, 0, 2, "Food", 0, 0, events, "Artifact Token — Food");

        var tokens = state.Battlefield.Select(state.GetCard).Where(card => card.IsToken).ToArray();
        Assert.Equal(9, tokens.Length);
        Assert.Equal(3, tokens.Count(card => card.Definition.Name == "Clue"));
        Assert.Equal(3, tokens.Count(card => card.Definition.Name == "Food"));
        Assert.Equal(3, tokens.Count(card => card.Definition.Name == "Treasure"));
    }

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(1, 0, 1)]
    public void MarionetteApprentice_ShouldResolveFabricateChoice(int optionIndex, int expectedCounters, int expectedServos)
    {
        var (engine, state) = CreateMatch();
        var apprentice = state.CreateCardInstance(Def("apprentice", "Marionette Apprentice", "{1}{B}", ["Creature"], ["Human", "Artificer"], "Fabricate 1.", "1", "2", 2), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, apprentice.InstanceId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, choice.ChoiceId, optionIndex));

        Assert.Equal(expectedCounters, apprentice.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        var servos = state.Battlefield.Select(state.GetCard).Where(card => card.IsToken && card.Definition.Name == "Servo").ToArray();
        Assert.Equal(expectedServos, servos.Length);
        Assert.All(servos, servo =>
        {
            Assert.True(CardTypeHelper.HasType(servo.Definition, "Artifact"));
            Assert.True(CardTypeHelper.IsCreature(servo.Definition));
        });
    }

    [Fact]
    public void MarionetteMaster_ShouldResolveFabricateThreeCounters()
    {
        var (engine, state) = CreateMatch();
        var master = state.CreateCardInstance(Def("master", "Marionette Master", "{4}{B}{B}", ["Creature"], ["Human", "Artificer"],
            "Fabricate 3.", "1", "3", 6, ["B"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 4);

        Run(engine, new CastSpellAction(0, master.InstanceId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, choice.ChoiceId, 0));

        Assert.Equal(3, master.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.DoesNotContain(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Servo");
    }

    [Fact]
    public void PeregrinTook_ShouldDrawBySacrificingThreeFoods()
    {
        var (engine, state) = CreateMatch();
        var peregrin = state.CreateCardInstance(Def("peregrin", "Peregrin Took", "{2}{G}", ["Creature"], ["Halfling", "Citizen"],
            "", "2", "3", 3, ["G"]), 0, Zone.Battlefield);
        var foods = Enumerable.Range(0, 3).Select(_ => CreateFood(state, 0).InstanceId).ToArray();
        var handCount = state.Players[0].Hand.Count;

        Run(engine, new ActivateAbilityAction(0, peregrin.InstanceId, 0, CostCardIds: foods));
        ResolveTopOfStack(engine);

        Assert.Equal(handCount + 1, state.Players[0].Hand.Count);
        Assert.All(foods, foodId => Assert.Equal(Zone.Graveyard, state.GetCard(foodId).CurrentZone));
    }

    [Fact]
    public void MarionetteMaster_ShouldMakeEachOpponentLoseLifeEqualToItsPowerForEachArtifactSacrificed()
    {
        var (engine, state) = CreateMatch();
        var master = state.CreateCardInstance(Def("master", "Marionette Master", "{4}{B}{B}", ["Creature"], ["Human", "Artificer"], "", "1", "3", 6), 0, Zone.Battlefield);
        master.Counters[CounterType.PlusOnePlusOne] = 3;
        var savvy = state.CreateCardInstance(Def("savvy", "Savvy Hunter", "{1}{B}{G}", ["Creature"], ["Human", "Warrior"], "", "3", "3"), 0, Zone.Battlefield);
        var foodA = CreateFood(state, 0);
        var foodB = CreateFood(state, 0);

        Run(engine, new ActivateAbilityAction(0, savvy.InstanceId, 0, CostCardIds: [foodA.InstanceId, foodB.InstanceId]));
        Assert.Equal(2, state.Stack.Count(item => item.TriggerKey == "marionette_master_artifact_dies"));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(32, state.Players[1].Life);
    }

    [Fact]
    public void HaywireMite_ShouldExileTargetAndItsDeathTriggerShouldGainLife()
    {
        var (engine, state) = CreateMatch();
        var mite = state.CreateCardInstance(Def("mite", "Haywire Mite", "{1}", ["Artifact", "Creature"], ["Insect"], "When this creature dies, you gain 2 life.", "1", "1", 1), 0, Zone.Battlefield);
        var target = state.CreateCardInstance(Def("rock", "Mana Rock", "{2}", ["Artifact"], [], "", mv: 2), 1, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);

        Run(engine, new ActivateAbilityAction(0, mite.InstanceId, 0, TargetIds: [target.InstanceId]));
        Assert.Contains(state.Stack, item => item.TriggerKey == "haywire_mite_dies");
        ResolveTopOfStack(engine);
        Assert.Equal(42, state.Players[0].Life);
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, target.CurrentZone);
        Assert.Equal(Zone.Graveyard, mite.CurrentZone);
    }

    [Fact]
    public void Skullclamp_ShouldModifyEquippedCreatureAndDrawWhenItDies()
    {
        var (engine, state) = CreateMatch();
        var clamp = state.CreateCardInstance(Def("clamp", "Skullclamp", "{1}", ["Artifact"], ["Equipment"],
            "Equipped creature gets +1/-1. Whenever equipped creature dies, draw two cards. Equip {1}.", "", "", 1), 0, Zone.Battlefield);
        var creature = state.CreateCardInstance(Def("bear", "Squirrel", "{G}", ["Creature"], ["Squirrel"], "", "1", "2", 1), 0, Zone.Battlefield);
        var feeder = state.CreateCardInstance(Def("feeder", "Carrion Feeder", "{B}", ["Creature"], ["Zombie", "Chandler"], "", "1", "1", 1), 0, Zone.Battlefield);
        var handCount = state.Players[0].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new ActivateAbilityAction(0, clamp.InstanceId, 0, TargetIds: [creature.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, creature));
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectiveToughness(state, creature));

        Run(engine, new ActivateAbilityAction(0, feeder.InstanceId, 0, CostCardIds: [creature.InstanceId]));
        Assert.Contains(clamp.InstanceId, creature.LastBattlefieldAttachmentIds);
        Assert.Contains(state.Stack, item => item.TriggerKey == "skullclamp_equipped_creature_dies");
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
        Assert.Equal(handCount + 2, state.Players[0].Hand.Count);
    }

    [Fact]
    public void HazelRootbloom_ShouldCopyTwoTokensWhenItsChosenTargetIsASquirrel()
    {
        var (engine, state) = CreateMatch();
        var hazel = state.CreateCardInstance(Def("hazel", "Hazel of the Rootbloom", "{1}{G}{G}",
            ["Creature"], ["Squirrel", "Druid"], "", "3", "3", 3, ["G"]), 0, Zone.Battlefield);
        var squirrel = CreateSquirrelToken(state, 0);
        CreateFood(state, 0);
        var opponentSquirrel = CreateSquirrelToken(state, 1);

        AdvanceToTurnStep(engine, 1, TurnStep.EndStep);
        Assert.Contains(state.Stack, item => item.TriggerKey == "hazel_rootbloom_end_step");
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(squirrel.InstanceId, choice.EligibleCardIds);
        Assert.DoesNotContain(opponentSquirrel.InstanceId, choice.EligibleCardIds);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, squirrel.InstanceId, TargetIsPlayer: false));

        Assert.Equal(3, state.Battlefield.Select(state.GetCard).Count(card => card.ControllerId == 0
            && card.IsToken && card.Definition.Name == "Squirrel"));
        Assert.Same(hazel, state.GetCard(hazel.InstanceId));
    }

    [Fact]
    public void HazelRootbloom_ShouldHaveItsCreatureOnlyManaAbility()
    {
        var (engine, state) = CreateMatch();
        var hazel = state.CreateCardInstance(Def("hazel", "Hazel of the Rootbloom", "{1}{G}{G}",
            ["Creature"], ["Squirrel", "Druid"], "{T}: Add X mana in any combination of colors, where X is the number of tokens you control. Spend this mana only to cast creature spells.", "3", "3", 3, ["G"]), 0, Zone.Battlefield);
        hazel.HasSummoningSickness = false;
        CreateFood(state, 0);
        CreateSquirrelToken(state, 0);
        CreateSquirrelToken(state, 1);

        var ability = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, hazel));

        Assert.Contains("fichas que controlas", ability.Label, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ability.ResolveManaChoices);
        Assert.Equal(2, ability.ManaChoiceCount?.Invoke(state, hazel));

        AssertRejected(engine, new ActivateAbilityAction(0, hazel.InstanceId, ability.Index,
            ManaChoices: [ManaColor.Green]), ActionErrorCode.InvalidAbilityActivation);
        AssertRejected(engine, new ActivateAbilityAction(0, hazel.InstanceId, ability.Index,
            ManaChoices: [ManaColor.Green, ManaColor.Colorless]), ActionErrorCode.InvalidAbilityActivation);

        Run(engine, new ActivateAbilityAction(0, hazel.InstanceId, ability.Index,
            ManaChoices: [ManaColor.Green, ManaColor.Red]));

        Assert.Equal(1, state.Players[0].CreatureSpellManaPool.Green);
        Assert.Equal(1, state.Players[0].CreatureSpellManaPool.Red);
        Assert.Equal(0, state.Players[0].ManaPool.Total);
        Assert.Equal(2, PlayerViewStateBuilder.Build(state, 0).ViewerManaPool.Total);
        Assert.Equal(1, state.Clone().GetPlayer(0).CreatureSpellManaPool.Green);

        var instant = state.CreateCardInstance(Def("instant", "Test Instant", "{R}", ["Instant"], [], "", mv: 1), 0, Zone.Hand);
        AssertRejected(engine, new CastSpellAction(0, instant.InstanceId), ActionErrorCode.InsufficientMana);

        var creature = state.CreateCardInstance(Def("creature", "Test Creature", "{R}{G}",
            ["Creature"], ["Elf"], "", "2", "2", 2, ["R", "G"]), 0, Zone.Hand);
        Assert.True(AutoTapSolver.SolveForSpell(state, state.GetPlayer(0), creature, Zone.Hand).CanAfford);
        Run(engine, new CastSpellAction(0, creature.InstanceId));

        Assert.Equal(Zone.Stack, creature.CurrentZone);
        Assert.Equal(0, state.Players[0].CreatureSpellManaPool.Total);
        Assert.Equal(0, state.Players[0].ManaPool.Total);
    }

    [Fact]
    public void HazelBrewmaster_ShouldExileCreatureAndGrantItsActivatedAbilityToFood()
    {
        var (engine, state) = CreateMatch();
        var brew = state.CreateCardInstance(Def("brew", "Hazel's Brewmaster", "{3}{B}", ["Creature"], ["Squirrel", "Warlock"],
            "Menace. Whenever this creature enters or attacks, exile up to one target card from a graveyard and create a Food token.", "3", "4", 4, ["B"], ["Menace"]), 0, Zone.Hand);
        var feeder = state.CreateCardInstance(Def("feeder", "Carrion Feeder", "{B}", ["Creature"], ["Zombie", "Horror"],
            "Sacrifice another creature: Put a +1/+1 counter on Carrion Feeder.", "1", "1", 1, ["B"]), 0, Zone.Graveyard);
        var creature = state.CreateCardInstance(Def("bear", "Grizzly Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new CastSpellAction(0, brew.InstanceId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(feeder.InstanceId, choice.EligibleCardIds);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, feeder.InstanceId, TargetIsPlayer: false));

        Assert.Equal(Zone.Exile, feeder.CurrentZone);
        Assert.Contains(feeder.InstanceId, brew.HazelBrewmasterExiledCreatureIds);
        var food = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Food");
        var granted = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, food), ability => ability.Label.Contains("Sacrificar otra criatura", StringComparison.OrdinalIgnoreCase));

        Run(engine, new ActivateAbilityAction(0, food.InstanceId, granted.Index, CostCardIds: [creature.InstanceId]));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(1, food.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        state.MoveCardZone(feeder.InstanceId, Zone.Graveyard);
        Assert.DoesNotContain(ActivatedAbilityRegistry.GetAbilities(state, food), ability => ability.Label.Contains("Sacrificar otra criatura", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void HazelBrewmaster_ShouldStillCreateFoodWhenOptionalGraveyardTargetIsDeclined()
    {
        var (engine, state) = CreateMatch();
        var brew = state.CreateCardInstance(Def("brew", "Hazel's Brewmaster", "{3}{B}", ["Creature"], ["Squirrel", "Warlock"],
            "Menace. Whenever this creature enters or attacks, exile up to one target card from a graveyard and create a Food token.", "3", "4", 4, ["B"], ["Menace"]), 0, Zone.Hand);
        var bear = state.CreateCardInstance(Def("bear", "Grizzly Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new CastSpellAction(0, brew.InstanceId));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, TargetId: null, TargetIsPlayer: false));

        Assert.Contains(bear.InstanceId, state.GetPlayer(0).Graveyard);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");
        Assert.Empty(brew.HazelBrewmasterExiledCreatureIds);
    }

    [Fact]
    public void Kambal_ShouldDrainOpponentForCastingNoncreatureSpell()
    {
        var (engine, state) = CreateMatch();
        var kambal = state.CreateCardInstance(Def("kambal", "Kambal, Consul of Allocation", "{2}{W}{B}",
            ["Creature"], ["Human", "Advisor"], "", "2", "3", 4, ["W", "B"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("veyran", "Veyran, Voice of Duality", "{1}{U}{R}",
            ["Creature"], ["Efreet", "Wizard"], "", "2", "2", 3, ["U", "R"]), 0, Zone.Battlefield);
        var instant = state.CreateCardInstance(Def("opponent-instant", "Opponent Instant", "{0}",
            ["Instant"], [], "", mv: 0), 1, Zone.Hand);

        PassPriority(engine);
        var castEvents = Run(engine, new CastSpellAction(1, instant.InstanceId));

        Assert.Single(castEvents.OfType<TriggerPutOnStackEvent>(), ev => ev.TriggerLabel.Contains("Oponente lanza", StringComparison.OrdinalIgnoreCase));
        ResolveTopOfStack(engine);

        Assert.Equal(38, state.GetPlayer(1).Life);
        Assert.Equal(42, state.GetPlayer(0).Life);
        var trigger = Assert.Single(TriggerRegistry.GetTriggers(kambal.Definition));
        var ownNoncreature = state.CreateCardInstance(Def("own-instant", "Own Instant", "{0}", ["Instant"], [], ""), 0, Zone.Hand);
        Assert.False(trigger.Matches(state, kambal,
            new SpellPutOnStackEvent(900, ownNoncreature.InstanceId, 0, [])));
    }

    [Fact]
    public void Lotho_ShouldRewardOnlyTheFirstOpponentSpellOfTheTurn()
    {
        var (engine, state) = CreateMatch();
        var lotho = state.CreateCardInstance(Def("lotho", "Lotho, Corrupt Shirriff", "{1}{W}{B}",
            ["Creature"], ["Halfling", "Rogue"], "", "2", "1", 3, ["W", "B"]), 0, Zone.Battlefield);
        var firstSpell = state.CreateCardInstance(Def("first-spell", "First Instant", "{0}", ["Instant"], [], ""), 1, Zone.Hand);

        PassPriority(engine);
        Run(engine, new CastSpellAction(1, firstSpell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(39, state.GetPlayer(0).Life);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Treasure");
        Assert.Equal(1, state.GetPlayer(1).SpellsCastThisTurn);
        var trigger = Assert.Single(TriggerRegistry.GetTriggers(lotho.Definition));
        var secondSpell = state.CreateCardInstance(Def("second-spell", "Second Instant", "{0}", ["Instant"], [], ""), 1, Zone.Hand);
        var laterCast = new SpellPutOnStackEvent(901, secondSpell.InstanceId, 1, []);
        state.GetPlayer(1).SpellsCastThisTurn = 2;
        Assert.False(trigger.Matches(state, lotho, laterCast));
    }

    [Fact]
    public void Narset_ShouldLimitEachOpponentToOneDrawPerTurn()
    {
        var (_, state) = CreateMatch();
        state.CreateCardInstance(Def("narset", "Narset, Parter of Veils", "{1}{U}{U}",
            ["Planeswalker"], ["Narset"], "", mv: 3, colors: ["U"]), 0, Zone.Battlefield);
        var opponent = state.GetPlayer(1);
        var events = new List<GameEvent>();

        ResourceEffectHandlers.DrawCards(state, opponent.PlayerId, 3, 0, events);

        Assert.Single(events.OfType<CardDrawnEvent>(), ev => ev.PlayerId == opponent.PlayerId);
        Assert.Equal(1, opponent.CardsDrawnThisTurn);
        Assert.Equal(14, opponent.Library.Count);

        events.Clear();
        ResourceEffectHandlers.DrawCards(state, 0, 3, 0, events);
        Assert.Equal(3, events.OfType<CardDrawnEvent>().Count(ev => ev.PlayerId == 0));
    }

    [Fact]
    public void PsychosisCrawler_ShouldDrainOpponentsWhenItsControllerDraws()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("crawler", "Psychosis Crawler", "{5}",
            ["Artifact", "Creature"], ["Phyrexian", "Horror"], "", "5", "5", 5), 0, Zone.Battlefield);
        var mastermind = state.CreateCardInstance(Def("faerie", "Faerie Mastermind", "{1}{U}",
            ["Creature"], ["Faerie", "Rogue"], "", "2", "1", 2, ["U"]), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new ActivateAbilityAction(0, mastermind.InstanceId, 0));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(39, state.GetPlayer(1).Life);
        Assert.Equal(40, state.GetPlayer(0).Life);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Camellia_ShouldForageBySacrificingFoodOrExilingThreeCards(bool exileFromGraveyard)
    {
        var (engine, state) = CreateMatch();
        var camellia = state.CreateCardInstance(Def("camellia", "Camellia, the Seedmiser", "{2}{G}",
            ["Creature"], ["Squirrel", "Druid"], "", "3", "3", 3, ["G"]), 0, Zone.Battlefield);
        var squirrelA = CreateSquirrelToken(state, 0);
        var squirrelB = CreateSquirrelToken(state, 0);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        var costs = new List<int>();

        if (exileFromGraveyard)
        {
            for (var i = 0; i < 3; i++)
                costs.Add(state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard).InstanceId);
        }
        else
        {
            costs.Add(CreateFood(state, 0).InstanceId);
        }

        Run(engine, new ActivateAbilityAction(0, camellia.InstanceId, 0, CostCardIds: costs));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);

        Assert.Equal(1, squirrelA.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(1, squirrelB.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(exileFromGraveyard ? 2 : 3,
            state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Squirrel"));
        Assert.DoesNotContain(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");
        Assert.Equal(exileFromGraveyard ? 3 : 0, state.Players[0].Exile.Count);
        if (!exileFromGraveyard) Assert.Equal(Zone.Graveyard, state.GetCard(costs[0]).CurrentZone);
    }

    [Fact]
    public void AltarOfTheBrood_ShouldMillOpponentsWhenAnotherPermanentEnters()
    {
        var (engine, state) = CreateMatch();
        var altar = state.CreateCardInstance(Def("altar", "Altar of the Brood", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Battlefield);
        Assert.Contains(TriggerRegistry.GetTriggers(altar.Definition), trigger => trigger.TriggerKey == "altar_of_the_brood_etb");
        var ygra = state.CreateCardInstance(Def("yg", "Ygra, Eater of All", "{3}{B}{G}",
            ["Creature"], ["Elemental", "Cat"], "Ward—Sacrifice a Food.", "6", "6", 5, ["B", "G"], ["Ward"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);

        Run(engine, new CastSpellAction(0, ygra.InstanceId));
        var resolveEvents = ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, ygra.CurrentZone);
        Assert.Contains(resolveEvents.OfType<TriggerPutOnStackEvent>(), ev => ev.TriggerLabel.Contains("muele", StringComparison.OrdinalIgnoreCase));
        Assert.Single(state.Players[1].Graveyard);
        Assert.Equal(14, state.Players[1].Library.Count);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 2)
    {
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        foreach (var player in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(TestCards.Forest(), player.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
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
        string[]? colors = null,
        string[]? keywords = null) => new()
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
        Keywords = keywords ?? [],
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colors ?? []
    };

    private static CardDefinition ProsperousInnkeeperDefinition() => Def(
        "prosperous-innkeeper", "Prosperous Innkeeper", "{1}{G}", ["Creature"], ["Halfling", "Citizen"],
        "When this creature enters, create a Treasure token. Whenever another creature you control enters, you gain 1 life.",
        "1", "1", 2, ["G"]);

    private static CardInstance CreateFood(GameState state, int controllerId) => state.CreateCardInstance(new CardDefinition
    {
        OracleId = "token:food",
        ScryfallId = string.Empty,
        Name = "Food",
        TypeLine = "Artifact Token — Food",
        Types = ["Artifact"],
        Subtypes = ["Food"]
    }, controllerId, Zone.Battlefield, isToken: true);

    private static CardInstance CreateSquirrelToken(GameState state, int controllerId) => state.CreateCardInstance(new CardDefinition
    {
        OracleId = "token:squirrel",
        ScryfallId = string.Empty,
        Name = "Squirrel",
        TypeLine = "Creature Token — Squirrel",
        Types = ["Creature"],
        Subtypes = ["Squirrel"],
        BasePower = "1",
        BaseToughness = "1"
    }, controllerId, Zone.Battlefield, isToken: true);
}