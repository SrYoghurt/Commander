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

public sealed class StationAndGiftTests
{
    [Fact]
    public void ExplorationBroodship_ShouldCastPermanentFromGraveyardBySacrificingLand()
    {
        var (engine, state) = CreateMatch(playerCount: 2);
        var broodship = state.CreateCardInstance(
            Def("eb", "Exploration Broodship", "{G}", ["Artifact"], ["Spacecraft"], "Station", "4", "4", 1, ["G"], ["Station"]),
            0, Zone.Battlefield);
        var relic = state.CreateCardInstance(Def("relic", "Graveyard Relic", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Graveyard);
        var forest = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("bear", "Test Bear", "{1}{G}", ["Creature"], ["Bear"], "2", "2", mv: 2), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        var invalidCost = engine.ExecuteAction(new CastSpellAction(
            0, relic.InstanceId, CastOption: CastOptionKind.ExplorationBroodship, AdditionalCostCardId: bear.InstanceId));

        Assert.False(invalidCost.IsSuccess);
        Assert.Equal(ActionErrorCode.InvalidAdditionalCost, invalidCost.ErrorCode);
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);
        Assert.Equal(Zone.Battlefield, forest.CurrentZone);

        var result = engine.ExecuteAction(new CastSpellAction(
            0, relic.InstanceId, CastOption: CastOptionKind.ExplorationBroodship, AdditionalCostCardId: forest.InstanceId));

        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.Equal(Zone.Graveyard, forest.CurrentZone);
        Assert.Equal(Zone.Stack, relic.CurrentZone);
        Assert.True(broodship.HasActivatedOncePerTurnAbility);
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, relic.CurrentZone);

        var secondRelic = state.CreateCardInstance(Def("relic2", "Second Relic", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Graveyard);
        var secondForest = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var secondCast = engine.ExecuteAction(new CastSpellAction(
            0, secondRelic.InstanceId, CastOption: CastOptionKind.ExplorationBroodship, AdditionalCostCardId: secondForest.InstanceId));

        Assert.False(secondCast.IsSuccess);
        Assert.Equal(ActionErrorCode.CardNotAvailable, secondCast.ErrorCode);
        Assert.Equal(Zone.Battlefield, secondForest.CurrentZone);
        Assert.Equal(Zone.Graveyard, secondRelic.CurrentZone);
    }

    [Fact]
    public void ExplorationBroodshipPermission_ShouldBeVisibleOnlyForPermanentSpellsOnYourTurn()
    {
        var (_, state) = CreateMatch(playerCount: 2);
        state.CreateCardInstance(
            Def("eb", "Exploration Broodship", "{G}", ["Artifact"], ["Spacecraft"], "Station", "4", "4", 1, ["G"], ["Station"]),
            0, Zone.Battlefield);
        var permanent = state.CreateCardInstance(Def("artifact", "Graveyard Artifact", "{2}", ["Artifact"], [], "", mv: 2), 0, Zone.Graveyard);
        var sorcery = state.CreateCardInstance(Def("sorcery", "Graveyard Sorcery", "{2}{G}", ["Sorcery"], [], "", mv: 3), 0, Zone.Graveyard);
        var land = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);

        var noLandView = PlayerViewStateBuilder.Build(state, 0).Players.Single(player => player.PlayerId == 0);
        Assert.DoesNotContain(noLandView.Graveyard.Single(card => card.InstanceId == permanent.InstanceId).GraveyardCastPermissions,
            permission => permission.CastOption == CastOptionKind.ExplorationBroodship);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Battlefield);

        var viewer = PlayerViewStateBuilder.Build(state, 0).Players.Single(player => player.PlayerId == 0);
        var permanentPermission = Assert.Single(viewer.Graveyard.Single(card => card.InstanceId == permanent.InstanceId)
            .GraveyardCastPermissions);
        var sorceryView = viewer.Graveyard.Single(card => card.InstanceId == sorcery.InstanceId);
        var landView = viewer.Graveyard.Single(card => card.InstanceId == land.InstanceId);

        Assert.Equal(CastOptionKind.ExplorationBroodship, permanentPermission.CastOption);
        Assert.Equal(SpellAdditionalCostKind.SacrificeLand, permanentPermission.AdditionalCost);
        Assert.DoesNotContain(sorceryView.GraveyardCastPermissions, permission => permission.CastOption == CastOptionKind.ExplorationBroodship);
        Assert.Empty(landView.GraveyardCastPermissions);

        state.ActivePlayerIndex = 1;
        var opponentTurn = PlayerViewStateBuilder.Build(state, 0).Players.Single(player => player.PlayerId == 0);
        Assert.DoesNotContain(opponentTurn.Graveyard.Single(card => card.InstanceId == permanent.InstanceId).GraveyardCastPermissions,
            permission => permission.CastOption == CastOptionKind.ExplorationBroodship);
    }

    [Fact]
    public void Station_SpacecraftAndPlanetThresholds_ShouldAnimateProduceManaAndTrigger()
    {
        var (engine, state) = CreateMatch(playerCount: 3);
        var broodship = state.CreateCardInstance(
            Def("eb", "Exploration Broodship", "{G}", ["Artifact"], ["Spacecraft"], "Station (Tap another creature)", "4", "4", 1, ["G"], ["Station"]),
            0, Zone.Battlefield);
        var beast1 = state.CreateCardInstance(Def("c1", "Beast", "{3}{G}", ["Creature"], ["Beast"], "", "4", "4", 4, ["G"]), 0, Zone.Battlefield);
        var beast2 = state.CreateCardInstance(Def("c2", "Beast", "{3}{G}", ["Creature"], ["Beast"], "", "4", "4", 4, ["G"]), 0, Zone.Battlefield);

        // Station #1 con beast1 (4/4) -> 4 Charge: desbloquea +1 land drop (3+), pero aún NO es criatura (< 8)
        Run(engine, new ActivateAbilityAction(0, broodship.InstanceId, 0));
        ResolveTopOfStack(engine);
        var choice1 = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice1.ChoiceId, [beast1.InstanceId]));
        Assert.Equal(4, broodship.Counters[CounterType.Charge]);
        Assert.True(beast1.IsTapped);
        Assert.Equal(2, LandEntryRules.GetEffectiveMaxLandsPerTurn(state, state.Players[0]));
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, broodship));

        // Station #2 con beast2 (única criatura enderezada -> auto-seleccionada por CardChoiceManager): llega a 8 Charge (Criatura 4/4 Flying)
        Run(engine, new ActivateAbilityAction(0, broodship.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(8, broodship.Counters[CounterType.Charge]);
        Assert.True(beast2.IsTapped);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, broodship));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, broodship, "Flying"));

        // Hearthhull (8+ Charge): {1}, {T}, Sacrificar tierra -> roba 2, +1 tierra y cada oponente pierde 2 vidas
        var hearthhull = state.CreateCardInstance(
            Def("hh", "Hearthhull, the Worldseed", "{1}{B}{R}{G}", ["Artifact"], ["Spacecraft"], "Station", "6", "7", 4, ["B", "R", "G"], ["Station"]),
            0, Zone.Battlefield);
        hearthhull.Counters[CounterType.Charge] = 8;
        var sacLand = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Battlefield);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var handBefore = state.Players[0].Hand.Count;
        Run(engine, new ActivateAbilityAction(0, hearthhull.InstanceId, 0, CostCardIds: [sacLand.InstanceId]));
        ResolveTopOfStack(engine); // Trigger de 8+: cada oponente pierde 2 vidas
        ResolveTopOfStack(engine); // Habilidad activada: roba 2 y BonusLandsThisTurn++
        Assert.Equal(38, state.Players[1].Life);
        Assert.Equal(38, state.Players[2].Life);
        Assert.Equal(handBefore + 2, state.Players[0].Hand.Count);
        Assert.Equal(1, state.Players[0].BonusLandsThisTurn);

        // Evendo (12+ Charge) y Eternity Elevator (20+ Charge) producen maná escalado
        var evendo = state.CreateCardInstance(
            Def("ev", "Evendo, Waking Haven", "", ["Land"], ["Planet"], "Station", keywords: ["Station"]),
            0, Zone.Battlefield);
        evendo.Counters[CounterType.Charge] = 12;
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new ActivateAbilityAction(0, evendo.InstanceId, 0)); // 4 criaturas controladas (beast1, beast2, broodship, hearthhull)
        Assert.Equal(4, state.Players[0].ManaPool.GetAmount(ManaColor.Green));

        var elevator = state.CreateCardInstance(
            Def("ee", "The Eternity Elevator", "{5}", ["Artifact"], ["Spacecraft"], "Station", mv: 5, keywords: ["Station"]),
            0, Zone.Battlefield);
        elevator.Counters[CounterType.Charge] = 20;
        Run(engine, new ActivateAbilityAction(0, elevator.InstanceId, 1, ManaChoice: ManaColor.Red));
        Assert.Equal(20, state.Players[0].ManaPool.GetAmount(ManaColor.Red));
    }

    [Fact]
    public void Station_DiscoveryAndPrometheus_ShouldDiscover5AndSplashCombatDamage()
    {
        var (engine, state) = CreateMatch(playerCount: 3);
        var boltInLib = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Library);
        state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library); // Tierra encima de bolt

        var discoveryId = state.CreateCardInstance(
            Def("ud", "U.S.S. Discovery, at Black Alert", "{3}{G}{G}", ["Artifact"], ["Spacecraft"], "Station", "5", "5", 5, ["G"], ["Station"]),
            0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Green, 5);
        Run(engine, new CastSpellAction(0, discoveryId));
        ResolveTopOfStack(engine); // Entra al campo y resuelve Discover 5 -> pregunta si lanzar gratis o poner en mano
        Assert.Equal(Zone.Exile, boltInLib.CurrentZone);
        var discoverPrompt = Assert.Single(state.PendingOptionChoices);
        Assert.Equal("Discover 5", discoverPrompt.SourceName);
        Assert.Contains("sin pagar", discoverPrompt.Options[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mano", discoverPrompt.Options[1], StringComparison.OrdinalIgnoreCase);

        // Elegir lanzar Lightning Bolt sin pagar su coste -> pide objetivo -> hace 3 daño a J1
        Run(engine, new ResolveOptionChoiceAction(0, discoverPrompt.ChoiceId, 0));
        var boltTarget = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, boltTarget.ChoiceId, 1, TargetIsPlayer: true));
        ResolveTopOfStack(engine);
        Assert.Equal(37, state.Players[1].Life);
        Assert.Equal(Zone.Graveyard, boltInLib.CurrentZone);

        // Si se declina Discover 5, la carta exiliada va a la mano del jugador
        var relicInLib = state.CreateCardInstance(Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Library);
        StationRules.ResolveDiscover(state, 0, 5, []);
        var declinePrompt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, declinePrompt.ChoiceId, 1));
        Assert.Equal(Zone.Hand, relicInLib.CurrentZone);

        // U.S.S. Prometheus con 8+ Charge ataca a J1 -> salpica 6 daño a J2
        var prom = state.CreateCardInstance(
            Def("up", "U.S.S. Prometheus, Prototype", "{5}", ["Artifact"], ["Spacecraft"], "Station", "6", "6", 5, keywords: ["Station"]),
            0, Zone.Battlefield);
        prom.Counters[CounterType.Charge] = 8;
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [prom.InstanceId] = 1 }));
        AdvanceToStep(engine, TurnStep.CombatDamage);
        Assert.Equal(31, state.Players[1].Life);
        Assert.Single(state.Stack);
        var splashEvents = ResolveTopOfStack(engine);
        Assert.Single(splashEvents.OfType<DamageDealtEvent>(), e => e.SourceId == prom.InstanceId && e.TargetId == 2 && e.Amount == 6);
        Assert.Equal(34, state.Players[2].Life);
    }

    [Fact]
    public void Gift_BilbosGambitWearDownPeerlessAndSazacap_ShouldDeliverGiftAndUpgradeEffect()
    {
        var (engine, state) = CreateMatch(playerCount: 2);

        // 1) Wear Down con Gift a J1: J1 roba 1 carta y destruye 2 artefactos/encantamientos
        var art1 = state.CreateCardInstance(Def("a1", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1), 1, Zone.Battlefield);
        var art2 = state.CreateCardInstance(Def("a2", "Arcane Signet", "{2}", ["Artifact"], [], "", mv: 2), 1, Zone.Battlefield);
        var wearId = state.CreateCardInstance(Def("wd", "Wear Down", "{1}{G}", ["Sorcery"], [], "Gift a card", mv: 2, colors: ["G"]), 0, Zone.Hand).InstanceId;
        var oppHandBefore = state.Players[1].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, wearId, [art1.InstanceId, art2.InstanceId], CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Equal(oppHandBefore + 1, state.Players[1].Hand.Count);
        Assert.Equal(Zone.Graveyard, art1.CurrentZone);
        Assert.Equal(Zone.Graveyard, art2.CurrentZone);

        // 2) Peerless Recycling con Gift a J1: J1 roba 1 y devuelve 2 permanentes del cementerio propio
        var perm1 = state.CreateCardInstance(Def("p1", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1), 0, Zone.Graveyard);
        var perm2 = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var peerId = state.CreateCardInstance(Def("pr", "Peerless Recycling", "{1}{G}", ["Instant"], [], "Gift a card", mv: 2, colors: ["G"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new CastSpellAction(0, peerId, [perm1.InstanceId, perm2.InstanceId], CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Hand, perm1.CurrentZone);
        Assert.Equal(Zone.Hand, perm2.CurrentZone);

        // 3) Sazacap's Brew con Gift a J1: J1 recibe Fish 1/1 girado, J0 roba 2 y su criatura gana +2/+0
        var ownBear = state.CreateCardInstance(Def("ob", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 0, Zone.Battlefield);
        var discardId = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Hand).InstanceId;
        var brewId = state.CreateCardInstance(Def("sb", "Sazacap's Brew", "{1}{R}", ["Instant"], [], "Gift a tapped Fish", mv: 2, colors: ["R"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Run(engine, new CastSpellAction(0, brewId, [0, ownBear.InstanceId], AdditionalCostCardId: discardId, CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Contains(state.Battlefield.Select(state.GetCard), c => c.ControllerId == 1 && c.Definition.Name == "Fish" && c.IsTapped);
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, ownBear));

        // 4) Bilbo's Gambit con Gift a J1 en respuesta a un hechizo: J1 crea Treasure, rebota hechizo y nadie puede castear más este turno
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colors: ["R"]), 0, Zone.Hand).InstanceId;
        var bilboId = state.CreateCardInstance(Def("bg", "Bilbo's Gambit", "{1}{W}", ["Instant"], [], "Gift a Treasure", mv: 2, colors: ["W"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        Run(engine, new CastSpellAction(0, boltId, [1]));
        var boltStackId = state.Stack[^1].StackItemId;
        Run(engine, new CastSpellAction(0, bilboId, [boltStackId], CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        PassUntil(engine, s => s.Stack.Count == 0, "pila vacía tras rebote de Bilbo's Gambit");
        Assert.Equal(Zone.Hand, state.GetCard(boltId).CurrentZone);
        Assert.Contains(state.Battlefield.Select(state.GetCard), c => c.ControllerId == 1 && c.Definition.Name == "Treasure");
        var blockedCast = engine.ExecuteAction(new CastSpellAction(0, boltId, [1]));
        Assert.False(blockedCast.IsSuccess);
        Assert.Equal(ActionErrorCode.CastRestrictionNotMet, blockedCast.ErrorCode);
    }

    [Fact]
    public void Gift_PerchProtectionStarfallAndScrapshooter_ShouldResolveAllGiftEffects()
    {
        var (engine, state) = CreateMatch(playerCount: 2);

        // 1) Scrapshooter con Gift a J1: al entrar J1 roba 1 y destruye artefacto/encantamiento rival
        var oppRing = state.CreateCardInstance(Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1), 1, Zone.Battlefield);
        var scrapId = state.CreateCardInstance(Def("ss", "Scrapshooter", "{1}{G}{G}", ["Creature"], ["Raccoon", "Archer"], "Gift a card", "4", "4", 3, ["G"], ["Reach"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Run(engine, new CastSpellAction(0, scrapId, CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine); // Entra al campo, dispara y resuelve ETB Gift (único objetivo rival -> destruye oppRing)
        Assert.Equal(Zone.Graveyard, oppRing.CurrentZone);

        // 2) Starfall Invocation con Gift a J1: barre criaturas y permite reanimar criatura propia que murió
        var oppBear = state.CreateCardInstance(Def("ob", "Bear", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", 2), 1, Zone.Battlefield);
        var starfallId = state.CreateCardInstance(Def("si", "Starfall Invocation", "{3}{W}{W}", ["Sorcery"], [], "Gift a card", mv: 5, colors: ["W"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.White, 5);
        Run(engine, new CastSpellAction(0, starfallId, CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);
        var reanimateChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, reanimateChoice.ChoiceId, [scrapId]));
        Assert.Equal(Zone.Battlefield, state.GetCard(scrapId).CurrentZone);

        // 3) Perch Protection con Gift a J1: J1 gana turno extra, J0 crea 4 Birds 2/2 Flying, se exilia y protege vida de J0
        var perchId = state.CreateCardInstance(Def("pp", "Perch Protection", "{4}{W}{W}", ["Instant"], [], "Gift an extra turn", mv: 6, colors: ["W"]), 0, Zone.Hand).InstanceId;
        state.Players[0].ManaPool.Add(ManaColor.White, 6);
        Run(engine, new CastSpellAction(0, perchId, CastOption: CastOptionKind.Gift, GiftRecipientPlayerId: 1));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, state.GetCard(perchId).CurrentZone);
        Assert.Contains(1, state.ExtraTurnPlayerIds);
        Assert.Equal(4, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Bird" && state.GetCard(id).ControllerId == 0));
        Assert.True(state.Players[0].LifeTotalCantChangeUntilNextTurn);
        Assert.True(state.Players[0].HasProtectionFromEverythingUntilNextTurn);
        ResourceEffectHandlers.AdjustLife(state.Players[0], -10, []);
        Assert.Equal(40, state.Players[0].Life);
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
        string power = "", string toughness = "", decimal mv = 0, string[]? colors = null, string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colors ?? [],
        Keywords = keywords ?? []
    };
}
