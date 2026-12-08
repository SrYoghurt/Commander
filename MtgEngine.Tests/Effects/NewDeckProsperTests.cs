using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class NewDeckProsperTests
{
    [Fact]
    public async Task P24_ProsperDeck_ShouldHaveDefinitionsAndImagesForEveryCardWhenLocalCacheExists()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var cache = Path.Combine(root, "Data", "cache");
        var poolPath = Path.Combine(cache, "cards_pool.json");
        if (!File.Exists(poolPath)) return;

        var cards = await CardsPoolSerializer.LoadAsync(poolPath);
        var deckPath = Path.Combine(root, "Data", "decks", "prosper.txt");
        var deck = new DeckTxtParser().Parse(File.ReadAllText(deckPath), Path.GetFileName(deckPath));
        var result = new DeckValidator(new CardCatalog(cards), cache).Validate(deck);

        Assert.Equal(100, result.TotalMainAndCommanders);
        Assert.Empty(result.MissingDefinitions);
        Assert.Empty(result.MissingImages);
        Assert.Equal("Prosper, Tome-Bound", Assert.Single(result.Commanders).Name);
    }

    [Fact]
    public void P24_Prosper_ShouldExileTheTopCardAtEndStepAndCreateTreasureForItsSpellFromExile()
    {
        var (engine, state) = CreateMatch();
        var prosper = state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"],
            subtypes: ["Tiefling", "Warlock"], basePower: "1", baseToughness: "4"), 0, Zone.Battlefield);
        var exiledSpell = state.CreateCardInstance(Def("exiled", "Exiled Instant", ["Instant"], manaCost: "{R}", manaValue: 1), 0, Zone.Library);

        AdvanceToTurnStep(engine, 1, TurnStep.EndStep);
        Assert.Contains(state.Stack, item => item.TriggerKey == "prosper_end_step");
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, exiledSpell.CurrentZone);
        Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, exiledSpell.ExilePlayPermission?.Expiry);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, exiledSpell.InstanceId));

        Assert.Contains(state.Stack, item => item.TriggerKey == "prosper_play_from_exile");
        ResolveTopOfStack(engine);
        var treasure = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Treasure");
        Assert.Equal(0, treasure.ControllerId);
        Assert.Same(prosper, state.GetCard(prosper.InstanceId));
    }

    [Fact]
    public void P24_Prosper_ShouldCreateTreasureForLandPlayedFromExileButNotForAHandSpell()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"],
            subtypes: ["Tiefling", "Warlock"], basePower: "1", baseToughness: "4"), 0, Zone.Battlefield);
        var handSpell = state.CreateCardInstance(Def("hand", "Hand Instant", ["Instant"], manaCost: "{R}", manaValue: 1), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, handSpell.InstanceId));
        Assert.DoesNotContain(state.Stack, item => item.TriggerKey == "prosper_play_from_exile");
        ResolveTopOfStack(engine);

        var exiledLand = state.CreateCardInstance(Def("land", "Exiled Land", ["Land"]), 0, Zone.Exile);
        exiledLand.ExilePlayPermission = new PlayFromExilePermission(0, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber);
        Run(engine, new PlayLandAction(0, exiledLand.InstanceId));

        Assert.Contains(state.Stack, item => item.TriggerKey == "prosper_play_from_exile");
        ResolveTopOfStack(engine);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Treasure");
    }

    [Fact]
    public void P24_CommuneWithLava_ShouldGrantNextTurnPermissionToExactlyXTopCards()
    {
        var (engine, state) = CreateMatch();
        var first = state.CreateCardInstance(Def("first", "First Exiled Card", ["Sorcery"]), 0, Zone.Library);
        var second = state.CreateCardInstance(Def("second", "Second Exiled Card", ["Sorcery"]), 0, Zone.Library);
        var spell = state.CreateCardInstance(Def("commune", "Commune with Lava", ["Instant"], "{X}{R}{R}", manaValue: 2), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 4);

        Run(engine, new CastSpellAction(0, spell.InstanceId, XValue: 2));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, first.CurrentZone);
        Assert.Equal(Zone.Exile, second.CurrentZone);
        Assert.All([first, second], card => Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, card.ExilePlayPermission?.Expiry));
    }

    [Fact]
    public void P24_RecklessImpulse_ShouldGrantPermissionOnlyUntilTheCurrentTurnEnds()
    {
        var (engine, state) = CreateMatch();
        var first = state.CreateCardInstance(Def("first", "First Impulse Card", ["Sorcery"]), 0, Zone.Library);
        var second = state.CreateCardInstance(Def("second", "Second Impulse Card", ["Sorcery"]), 0, Zone.Library);
        var spell = state.CreateCardInstance(Def("impulse", "Reckless Impulse", ["Sorcery"], "{1}{R}", manaValue: 2), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, first.CurrentZone);
        Assert.Equal(Zone.Exile, second.CurrentZone);
        Assert.All([first, second], card => Assert.Equal(ExilePlayExpiry.EndOfCurrentTurn, card.ExilePlayPermission?.Expiry));
    }

    [Fact]
    public void P24_MarchOfRecklessJoy_ShouldExileRedCostAndLetMeChooseUpToTwoPlayableCards()
    {
        var (engine, state) = CreateMatch();
        var topCards = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"march-{index}", $"March Card {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();
        var redCost = state.CreateCardInstance(Def("red-cost", "Red Card Cost", ["Instant"], colors: ["R"]), 0, Zone.Hand);
        var spell = state.CreateCardInstance(Def("march", "March of Reckless Joy", ["Instant"], "{X}{R}", manaValue: 1), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, spell.InstanceId, XValue: 3, AdditionalCostCardIds: [redCost.InstanceId]));
        Assert.Equal(Zone.Exile, redCost.CurrentZone);
        ResolveTopOfStack(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.MaxSelect);
        Assert.Equal(topCards.Select(card => card.InstanceId).Reverse(), choice.EligibleCardInstanceIds);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [topCards[0].InstanceId, topCards[2].InstanceId]));

        Assert.NotNull(topCards[0].ExilePlayPermission);
        Assert.Null(topCards[1].ExilePlayPermission);
        Assert.NotNull(topCards[2].ExilePlayPermission);
    }

    [Fact]
    public void P24_MarchOfRecklessJoy_ShouldRejectNonRedAdditionalCostCards()
    {
        var (engine, state) = CreateMatch();
        var nonred = state.CreateCardInstance(Def("nonred", "Blue Cost", ["Instant"], colors: ["U"]), 0, Zone.Hand);
        var spell = state.CreateCardInstance(Def("march", "March of Reckless Joy", ["Instant"], "{X}{R}", manaValue: 1), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);

        AssertRejected(engine, new CastSpellAction(0, spell.InstanceId, AdditionalCostCardIds: [nonred.InstanceId]), ActionErrorCode.InvalidAdditionalCost);
        Assert.Equal(Zone.Hand, nonred.CurrentZone);
    }

    [Fact]
    public void P24_GalvanicRelay_ShouldCopyOnlyForSpellsCastBeforeIt()
    {
        var (engine, state) = CreateMatch();
        PassPriority(engine);
        var opponentEarlier = state.CreateCardInstance(Def("opponent-earlier", "Opponent Earlier Instant", ["Instant"]), 1, Zone.Hand);
        Run(engine, new CastSpellAction(1, opponentEarlier.InstanceId));
        ResolveTopOfStack(engine);
        var ownEarlier = state.CreateCardInstance(Def("own-earlier", "Own Earlier Instant", ["Instant"]), 0, Zone.Hand);
        Run(engine, new CastSpellAction(0, ownEarlier.InstanceId));
        ResolveTopOfStack(engine);

        var relayCards = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"relay-{index}", $"Relay Card {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();
        var relay = state.CreateCardInstance(Def("relay", "Galvanic Relay", ["Sorcery"], "{2}{R}", manaValue: 3), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, relay.InstanceId));

        var storm = Assert.Single(state.Stack, item => item.TriggerKey == "galvanic_relay_storm");
        Assert.Equal(2, storm.TriggerValue);
        var laterSpell = state.CreateCardInstance(Def("later", "Later Instant", ["Instant"], "{U}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        Run(engine, new CastSpellAction(0, laterSpell.InstanceId));
        ResolveTopOfStack(engine);
        var stormResolution = ResolveTopOfStack(engine);
        var copiesCreated = stormResolution.OfType<SpellPutOnStackEvent>()
            .Count(gameEvent => gameEvent.CardInstanceId == relay.InstanceId && gameEvent.FromZone == Zone.Stack);
        Assert.Equal(2, copiesCreated);
        ResolveTopOfStack(engine);
        Assert.All(relayCards, card =>
        {
            Assert.Equal(Zone.Exile, card.CurrentZone);
            Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, card.ExilePlayPermission?.Expiry);
        });
    }

    [Fact]
    public void P24_GlimpseTheImpossible_ShouldCleanUpOnlyCardsStillExiledAndCreateSpawnTokens()
    {
        var (engine, state) = CreateMatch();
        var exiledCards = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"glimpse-{index}", $"Glimpse Card {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();
        var glimpse = state.CreateCardInstance(Def("glimpse", "Glimpse the Impossible", ["Sorcery"], "{2}{R}", manaValue: 3), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, glimpse.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Single(state.PendingDelayedEffects);
        state.MoveCardZone(exiledCards[1].InstanceId, Zone.Graveyard);
        AdvanceToTurnStep(engine, 1, TurnStep.EndStep);

        Assert.Contains(state.Stack, item => item.TriggerKey == "glimpse_delayed_cleanup");
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, exiledCards[0].CurrentZone);
        Assert.Equal(Zone.Graveyard, exiledCards[1].CurrentZone);
        Assert.Equal(Zone.Graveyard, exiledCards[2].CurrentZone);
        var spawns = state.Battlefield.Select(state.GetCard).Where(card => card.Definition.Name == "Eldrazi Spawn").ToArray();
        Assert.Equal(2, spawns.Length);
        var spawnAbility = Assert.Single(ActivatedAbilityRegistry.GetAbilities(spawns[0]));
        Run(engine, new ActivateAbilityAction(0, spawns[0].InstanceId, spawnAbility.Index));
        Assert.Equal(Zone.Graveyard, spawns[0].CurrentZone);
        Assert.Equal(1, state.Players[0].ManaPool.Colorless);
    }

    [Fact]
    public void P24_IgniteTheFuture_FlashbackShouldGrantFreePlayUntilTheNextTurnEnds()
    {
        var (engine, state) = CreateMatch();
        var first = state.CreateCardInstance(Def("first", "First Ignite Card", ["Sorcery"]), 0, Zone.Library);
        var second = state.CreateCardInstance(Def("second", "Second Ignite Card", ["Sorcery"]), 0, Zone.Library);
        var third = state.CreateCardInstance(Def("third", "Third Ignite Card", ["Sorcery"]), 0, Zone.Library);
        var spell = state.CreateCardInstance(Def("ignite", "Ignite the Future", ["Sorcery"], "{3}{R}", manaValue: 4,
            oracleText: "Flashback {7}{R}", keywords: ["Flashback"]), 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Red, 8);

        Run(engine, new CastSpellAction(0, spell.InstanceId, CastOption: CastOptionKind.Flashback));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, spell.CurrentZone);
        Assert.All([first, second, third], card =>
        {
            Assert.Equal(Zone.Exile, card.CurrentZone);
            Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, card.ExilePlayPermission?.Expiry);
            Assert.True(card.ExilePlayPermission?.FreeCast);
        });
    }

    [Fact]
    public void P24_InspiredTinkering_ShouldExileThreeCardsAndCreateThreeTreasures()
    {
        var (engine, state) = CreateMatch();
        var exiled = Enumerable.Range(0, 3)
            .Select(index => state.CreateCardInstance(Def($"card-{index}", $"Tinkering Card {index}", ["Sorcery"]), 0, Zone.Library))
            .ToArray();
        var spell = state.CreateCardInstance(Def("tinkering", "Inspired Tinkering", ["Sorcery"], "{4}{R}", manaValue: 5), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.All(exiled, card =>
        {
            Assert.Equal(Zone.Exile, card.CurrentZone);
            Assert.Equal(ExilePlayExpiry.EndOfAllowedPlayerNextTurn, card.ExilePlayPermission?.Expiry);
        });
        Assert.Equal(3, state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Treasure"));
    }

    [Fact]
    public void P24_Xorn_ShouldAddOneTreasurePerControlledCopyToEachCreationBatch()
    {
        var (_, state) = CreateMatch(3);
        state.CreateCardInstance(Def("xorn-a", "Xorn", ["Creature"], basePower: "3", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("xorn-b", "Xorn", ["Creature"], basePower: "3", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("xorn-opponent", "Xorn", ["Creature"], basePower: "3", baseToughness: "2"), 1, Zone.Battlefield);
        var treasure = state.CreateCardInstance(
            Def("treasure-template", "Treasure", ["Artifact"], subtypes: ["Treasure"]), 0, Zone.Battlefield, isToken: true);
        var events = new List<GameEvent>();

        ResourceEffectHandlers.CreateTokens(state, 0, 2, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        ResourceEffectHandlers.CreateTokenCopies(state, 0, treasure, 2, events);
        ResourceEffectHandlers.CreateTokens(state, 0, 3, "Food", 0, 0, events, "Artifact Token — Food");
        ResourceEffectHandlers.CreateTokens(state, 1, 1, "Treasure", 0, 0, events, "Artifact Token — Treasure");

        var tokens = state.Battlefield.Select(state.GetCard).Where(card => card.IsToken).ToArray();
        Assert.Equal(9, tokens.Count(card => card.ControllerId == 0 && card.Definition.Name == "Treasure"));
        Assert.Equal(3, tokens.Count(card => card.ControllerId == 0 && card.Definition.Name == "Food"));
        Assert.Equal(2, tokens.Count(card => card.ControllerId == 1 && card.Definition.Name == "Treasure"));
    }

    [Fact]
    public void P24_XornWithInspiredTinkering_ShouldReplaceTheWholeTreasureBatchOnce()
    {
        var (engine, state) = CreateMatch();
        var xorn = state.CreateCardInstance(
            Def("xorn", "Xorn", ["Creature"], basePower: "3", baseToughness: "2"), 0, Zone.Battlefield);
        for (var index = 0; index < 3; index++)
            state.CreateCardInstance(Def($"card-{index}", $"Tinkering Card {index}", ["Sorcery"]), 0, Zone.Library);
        var spell = state.CreateCardInstance(Def("tinkering", "Inspired Tinkering", ["Sorcery"], "{4}{R}", manaValue: 5), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 4);

        Run(engine, new CastSpellAction(0, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Battlefield, xorn.CurrentZone);
        Assert.Equal(4, state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Treasure"));
    }

    [Fact]
    public void P24_AetherfluxReservoir_ShouldGainLifeForEachSpellBasedOnCumulativeSpellCount()
    {
        var (engine, state) = CreateMatch(3);
        state.CreateCardInstance(Def("reservoir", "Aetherflux Reservoir", ["Artifact"]), 0, Zone.Battlefield);
        var first = state.CreateCardInstance(Def("first", "First Spell", ["Instant"]), 0, Zone.Hand);
        var second = state.CreateCardInstance(Def("second", "Second Spell", ["Instant"]), 0, Zone.Hand);

        Run(engine, new CastSpellAction(0, first.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(41, state.Players[0].Life);
        ResolveTopOfStack(engine);

        Run(engine, new CastSpellAction(0, second.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(43, state.Players[0].Life);
    }

    [Fact]
    public void P24_AetherfluxReservoir_ShouldPayFiftyLifeAndDamageAnyTarget()
    {
        var (engine, state) = CreateMatch(3);
        var reservoir = state.CreateCardInstance(Def("reservoir", "Aetherflux Reservoir", ["Artifact"]), 0, Zone.Battlefield);
        var planeswalker = state.CreateCardInstance(Def("walker", "Test Planeswalker", ["Planeswalker"]), 1, Zone.Battlefield);
        planeswalker.Counters[CounterType.Loyalty] = 60;
        var creature = state.CreateCardInstance(Def("creature", "Test Creature", ["Creature"], basePower: "2", baseToughness: "2"), 1, Zone.Battlefield);
        var land = state.CreateCardInstance(Def("land", "Test Land", ["Land"]), 1, Zone.Battlefield);
        state.Players[1].Life = 60;

        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [1])));
        state.Players[0].Life = 55;

        Assert.True(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [1])));
        Assert.True(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [planeswalker.InstanceId])));
        Assert.True(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [creature.InstanceId])));
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [land.InstanceId])));
        state.Players[1].HasProtectionFromEverythingUntilNextTurn = true;
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [1])));
        state.Players[1].HasProtectionFromEverythingUntilNextTurn = false;

        state.Players[0].LifeTotalCantChangeUntilNextTurn = true;
        Assert.False(engine.CanExecuteAction(new ActivateAbilityAction(0, reservoir.InstanceId, 0, [planeswalker.InstanceId])));
        state.Players[0].LifeTotalCantChangeUntilNextTurn = false;

        Run(engine, new ActivateAbilityAction(0, reservoir.InstanceId, 0, [1]));
        Assert.Equal(5, state.Players[0].Life);
        Assert.True(reservoir.IsTapped);
        ResolveTopOfStack(engine);

        Assert.Equal(10, state.Players[1].Life);
        Assert.Equal(60, planeswalker.Counters.GetValueOrDefault(CounterType.Loyalty));
    }

    [Theory]
    [InlineData(Zone.Hand, 10)]
    [InlineData(Zone.Exile, 0)]
    public void P24_ApexOfPower_ShouldAddTenRedOnlyWhenCastFromHand(Zone sourceZone, int expectedRed)
    {
        var (engine, state) = CreateMatch();
        var spells = Enumerable.Range(0, 7)
            .Select(index => state.CreateCardInstance(Def($"top-{index}", $"Top Spell {index}", ["Instant"]), 0, Zone.Library))
            .ToArray();
        var apex = state.CreateCardInstance(Def("apex", "Apex of Power", ["Sorcery"], "{7}{R}{R}{R}", manaValue: 10), 0, sourceZone);
        if (sourceZone == Zone.Exile)
            apex.ExilePlayPermission = new PlayFromExilePermission(0, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber, FreeCast: true);
        else
            state.Players[0].ManaPool.Add(ManaColor.Red, 10);

        Run(engine, new CastSpellAction(0, apex.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(expectedRed, state.Players[0].ManaPool.Red);
        Assert.All(spells, card =>
        {
            Assert.Equal(Zone.Exile, card.CurrentZone);
            Assert.True(card.ExilePlayPermission?.FreeCast);
        });
    }

    [Fact]
    public void P24_WishclawTalisman_ShouldSearchThenTransferControlAndSpendAWishCounter()
    {
        var (engine, state) = CreateMatch(3);
        var target = state.CreateCardInstance(Def("target", "Tutored Card", ["Instant"], manaValue: 1), 0, Zone.Library);
        var talisman = state.CreateCardInstance(Def("wishclaw", "Wishclaw Talisman", ["Artifact"], "{1}{B}", manaValue: 2), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, talisman.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(3, talisman.Counters.GetValueOrDefault(CounterType.Wish));
        var ability = Assert.Single(ActivatedAbilityRegistry.GetAbilities(talisman));
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new ActivateAbilityAction(0, talisman.InstanceId, ability.Index));
        Assert.Equal(2, talisman.Counters.GetValueOrDefault(CounterType.Wish));
        ResolveTopOfStack(engine);
        var search = Assert.Single(state.PendingLibrarySearches);
        Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [target.InstanceId]));

        Assert.Equal(Zone.Hand, target.CurrentZone);
        var transfer = Assert.Single(state.PendingTargetChoices);
        Assert.Equal([1, 2], transfer.EligiblePlayerIds);
        Run(engine, new ResolveTargetChoiceAction(0, transfer.ChoiceId, 2, TargetIsPlayer: true));
        Assert.Equal(2, talisman.ControllerId);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 2)
    {
        var state = new GameState(Enumerable.Range(0, playerCount).Select(index => new PlayerState(index, $"J{index + 1}")).ToList());
        foreach (var player in state.Players)
        {
            for (var index = 0; index < 15; index++)
                state.CreateCardInstance(Def($"forest-{player.PlayerId}-{index}", "Forest", ["Land"]), player.PlayerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string manaCost = "",
        string[]? subtypes = null,
        string oracleText = "",
        decimal manaValue = 0,
        string[]? keywords = null,
        string[]? colors = null,
        string? basePower = null,
        string? baseToughness = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = manaValue,
        TypeLine = string.Join(" ", types.Concat(subtypes ?? [])),
        Types = types,
        Subtypes = subtypes ?? [],
        BasePower = basePower,
        BaseToughness = baseToughness,
        Colors = colors ?? [],
        OracleText = oracleText,
        Keywords = keywords ?? []
    };
}