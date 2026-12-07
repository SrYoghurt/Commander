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

public sealed class StaticAndReplacementCardsTests
{
    [Fact]
    public void AcademyManufactor_ShouldReplaceTreasureWithClueFoodAndTreasure()
    {
        var state = CreateBaseState();
        state.CreateCardInstance(Card("am", "Academy Manufactor", "{3}", ["Artifact", "Creature"], ["Assembly-Worker"], "1", "3"), 0, Zone.Battlefield);
        var events = new List<GameEvent>();

        ResourceEffectHandlers.CreateToken(state, 0, "Treasure", 0, 0, events, "Artifact Token — Treasure");

        var names = state.Battlefield.Select(id => state.GetCard(id).Definition.Name).ToList();
        Assert.Equal(1, names.Count(n => n == "Clue"));
        Assert.Equal(1, names.Count(n => n == "Food"));
        Assert.Equal(1, names.Count(n => n == "Treasure"));

        state.CreateCardInstance(Card("am2", "Academy Manufactor", "{3}", ["Artifact", "Creature"], ["Assembly-Worker"], "1", "3"), 0, Zone.Battlefield);
        ResourceEffectHandlers.CreateToken(state, 0, "Food", 0, 0, events, "Artifact Token — Food");
        var afterTwo = state.Battlefield.Select(id => state.GetCard(id).Definition.Name).ToList();
        Assert.True(afterTwo.Count(n => n == "Clue") == 4 && afterTwo.Count(n => n == "Food") == 4 && afterTwo.Count(n => n == "Treasure") == 4);
    }

    [Fact]
    public void FatedFirepowerAndCollectiveInferno_ShouldModifyDamageCorrectly()
    {
        var state = CreateBaseState();
        var engine = new GameEngine(state);
        var wizard = state.CreateCardInstance(Card("wiz", "Goblin Electromancer", "{U}{R}", ["Creature"], ["Goblin", "Wizard"], "2", "2"), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Card("bear", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "2", "2"), 0, Zone.Battlefield);
        var fated = state.CreateCardInstance(Card("ff", "Fated Firepower", "{X}{R}{R}{R}", ["Enchantment"], [], keywords: ["Flash"]), 0, Zone.Hand);
        var inferno = state.CreateCardInstance(Card("ci", "Collective Inferno", "{3}{R}{R}", ["Enchantment"], []), 0, Zone.Hand);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        state.Players[0].ManaPool.Add(ManaColor.Red, 11);
        Run(engine, new CastSpellAction(0, fated.InstanceId, XValue: 3));
        ResolveTopOfStack(engine);
        Assert.Equal(3, fated.Counters[CounterType.Fire]);

        Run(engine, new CastSpellAction(0, inferno.InstanceId));
        ResolveTopOfStack(engine);
        inferno.ChosenCreatureType = "Wizard";

        // Wizard hace 2 base -> x2 por Collective Inferno + 3 por Fated Firepower = 7 a oponente
        Assert.Equal(7, DamageReplacementCalculator.ComputeModifiedDamage(state, wizard, 1, 2, isCombatDamage: true));
        // Bear no es Wizard -> solo +3 por Fated Firepower = 5 a oponente; 2 sin bonus si se daña a sí mismo
        Assert.Equal(5, DamageReplacementCalculator.ComputeModifiedDamage(state, bear, 1, 2, isCombatDamage: true));
        Assert.Equal(2, DamageReplacementCalculator.ComputeModifiedDamage(state, bear, 0, 2, isCombatDamage: false));
    }

    [Fact]
    public void DosanTheFallingLeaf_ShouldPreventOpponentsFromCastingOnOtherTurns()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.State.CreateCardInstance(Card("dosan", "Dosan the Falling Leaf", "{1}{G}{G}", ["Creature"], ["Human", "Monk"], "2", "2"), 0, Zone.Battlefield);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        engine.State.Players[0].ManaPool.Add(ManaColor.Green, 2);
        engine.State.Players[1].ManaPool.Add(ManaColor.Blue, 1);

        // Jugador activo puede lanzar en su turno, pero oponente no puede responder con Instantáneo
        Run(engine, new CastSpellAction(0, match.Player0CreatureId));
        Run(engine, new PassPriorityAction(0));
        AssertRejected(engine, new CastSpellAction(1, match.Player1InstantId), ActionErrorCode.CastRestrictionNotMet);
    }

    [Fact]
    public void RakdosLordOfRiots_ShouldRequireOpponentLifeLossAndReduceCreatureCost()
    {
        var state = CreateBaseState();
        var rakdos = state.CreateCardInstance(Card("rak", "Rakdos, Lord of Riots", "{B}{B}{R}{R}", ["Creature"], ["Demon"], "6", "6"), 0, Zone.Hand);
        var bolt = state.CreateCardInstance(Card("bolt", "Lightning Bolt", "{R}", ["Instant"], []), 0, Zone.Hand);
        var wurm = state.CreateCardInstance(Card("wurm", "Craw Wurm", "{4}{G}{G}", ["Creature"], ["Wurm"], "6", "4"), 0, Zone.Hand);
        var engine = new GameEngine(state);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var pool = state.Players[0].ManaPool;
        pool.Add(ManaColor.Black, 2);
        pool.Add(ManaColor.Red, 3);
        AssertRejected(engine, new CastSpellAction(0, rakdos.InstanceId), ActionErrorCode.CastRestrictionNotMet);

        // Tras dañar 3 vidas a J2 con Lightning Bolt, Rakdos es legal
        Run(engine, new CastSpellAction(0, bolt.InstanceId, [1]));
        ResolveTopOfStack(engine);
        Assert.Equal(3, state.Players[1].LifeLostThisTurn);

        Run(engine, new CastSpellAction(0, rakdos.InstanceId));
        ResolveTopOfStack(engine);

        // Craw Wurm ({4}{G}{G}) con 3 vidas perdidas por oponentes cuesta {1}{G}{G} = 3 manás
        pool.Add(ManaColor.Green, 2);
        AssertRejected(engine, new CastSpellAction(0, wurm.InstanceId), ActionErrorCode.InsufficientMana);
        pool.Add(ManaColor.Colorless, 1);
        Run(engine, new CastSpellAction(0, wurm.InstanceId));
    }

    [Fact]
    public void Propaganda_ShouldRequireTwoManaPerAttackerAndDeductFromPool()
    {
        var match = CombatMatch.Create("3", "3");
        var engine = match.Engine;
        engine.State.CreateCardInstance(Card("prop", "Propaganda", "{2}{U}", ["Enchantment"], []), 1, Zone.Battlefield);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);

        // Atacar a J2 sin maná o con 1 maná falla; con {2} paga el impuesto y entra el ataque
        engine.State.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        AssertRejected(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [match.CommanderId] = 1 }),
            ActionErrorCode.InvalidAttackDeclaration);

        engine.State.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int>
        {
            [match.CommanderId] = 1,
            [match.BearId] = 2 // J3 no tiene Propaganda -> coste 0
        }));
        Assert.Equal(0, engine.State.Players[0].ManaPool.Total);
    }

    [Fact]
    public void CrucibleOfWorlds_ShouldAllowPlayingLandFromGraveyard()
    {
        var state = CreateBaseState();
        var gyForest = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var engine = new GameEngine(state);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        AssertRejected(engine, new PlayLandAction(0, gyForest.InstanceId), ActionErrorCode.CardNotAvailable);

        state.CreateCardInstance(Card("cruc", "Crucible of Worlds", "{3}", ["Artifact"], []), 0, Zone.Battlefield);
        var events = Run(engine, new PlayLandAction(0, gyForest.InstanceId));
        Assert.Contains(new ZoneChangedEvent(gyForest.InstanceId, Zone.Graveyard, Zone.Battlefield), events);
        Assert.Equal(Zone.Battlefield, gyForest.CurrentZone);
    }

    [Fact]
    public void IcetillExplorer_ShouldAllowPlayingLandFromGraveyard()
    {
        var state = CreateBaseState();
        var gyForest = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var engine = new GameEngine(state);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        AssertRejected(engine, new PlayLandAction(0, gyForest.InstanceId), ActionErrorCode.CardNotAvailable);

        state.CreateCardInstance(Card("icetill", "Icetill Explorer", "{2}{G}", ["Creature"], ["Elf", "Scout"], "2", "3"), 0, Zone.Battlefield);
        var events = Run(engine, new PlayLandAction(0, gyForest.InstanceId));

        Assert.Contains(new ZoneChangedEvent(gyForest.InstanceId, Zone.Graveyard, Zone.Battlefield), events);
        Assert.Equal(Zone.Battlefield, gyForest.CurrentZone);
    }

    [Fact]
    public void PlayerView_ShouldProjectGraveyardLandPermissionSourcesAndFlashback()
    {
        var state = CreateBaseState();
        var gyForest = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Graveyard);
        var flashbackCard = state.CreateCardInstance(Card("fb", "Faithless Salvaging", "{1}{R}", ["Instant"], []) with
        {
            OracleText = "Draw a card, then discard a card. Flashback {2}{R}"
        }, 0, Zone.Graveyard);
        state.CreateCardInstance(Card("cruc", "Crucible of Worlds", "{3}", ["Artifact"], []), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("greenwarden", "Ancient Greenwarden", "{4}{G}{G}", ["Creature"], ["Elemental"], "5", "7"), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("six", "Six", "{1}{G}", ["Creature"], ["Treefolk", "Bard"], "2", "4"), 0, Zone.Battlefield);
        state.CreateCardInstance(Card("icetill", "Icetill Explorer", "{2}{G}", ["Creature"], ["Elf", "Scout"], "2", "3"), 0, Zone.Battlefield);

        var viewer = PlayerViewStateBuilder.Build(state, 0);
        var graveyard = viewer.Players.Single(p => p.PlayerId == 0).Graveyard;
        var landView = Assert.Single(graveyard, c => c.InstanceId == gyForest.InstanceId);
        var flashbackView = Assert.Single(graveyard, c => c.InstanceId == flashbackCard.InstanceId);

        Assert.Equal(new[] { "Crucible of Worlds", "Ancient Greenwarden", "Six", "Icetill Explorer" }, landView.GraveyardLandPlayPermissionSources);
        Assert.True(flashbackView.CanCastWithFlashbackFromGraveyard);
        Assert.Contains(flashbackView.GraveyardCastPermissions, permission => permission.CastOption == CastOptionKind.Flashback);
        Assert.Empty(flashbackView.GraveyardLandPlayPermissionSources);

        state.ActivePlayerIndex = 1;
        var opponentTurnView = PlayerViewStateBuilder.Build(state, 0).Players.Single(p => p.PlayerId == 0).Graveyard
            .Single(c => c.InstanceId == gyForest.InstanceId);
        Assert.Equal(new[] { "Crucible of Worlds", "Ancient Greenwarden", "Icetill Explorer" }, opponentTurnView.GraveyardLandPlayPermissionSources);
    }

    [Fact]
    public void AugurOfAutumn_ShouldRevealTopPlayLandAndCastCreatureWithCoven()
    {
        var state = CreateBaseState();
        var augur = state.CreateCardInstance(Card("aug", "Augur of Autumn", "{1}{G}{G}", ["Creature"], ["Human", "Druid"], "2", "3"), 0, Zone.Battlefield);
        var topCreature = state.CreateCardInstance(TestCards.Creature("topc", "Elvish Mystic", "1", "1", manaCost: "{G}"), 0, Zone.Library);
        var topLand = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var engine = new GameEngine(state);

        // Solo el controlador ve ViewerTopLibraryCard (nunca los rivales)
        Assert.Equal(topLand.InstanceId, PlayerViewStateBuilder.Build(state, 0).ViewerTopLibraryCard?.InstanceId);
        Assert.Null(PlayerViewStateBuilder.Build(state, 1).ViewerTopLibraryCard);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        // En Draw se robó topLand; ponemos otra tierra arriba y probamos jugar tierra + Coven
        var deckLand = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        Run(engine, new PlayLandAction(0, deckLand.InstanceId));
        Assert.Equal(Zone.Battlefield, deckLand.CurrentZone);

        // Ahora topCreature está en el tope; sin Coven (<3 fuerzas distintas) no se puede lanzar
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        AssertRejected(engine, new CastSpellAction(0, topCreature.InstanceId), ActionErrorCode.CardNotAvailable);

        // Con 3 criaturas de fuerzas distintas (2, 1, 4) se activa Coven y se lanza desde el tope
        state.CreateCardInstance(TestCards.Creature("c1", "Llanowar Elves", "1", "1"), 0, Zone.Battlefield);
        state.CreateCardInstance(TestCards.Creature("c4", "Watchwolf", "4", "4"), 0, Zone.Battlefield);
        _ = augur;
        Run(engine, new CastSpellAction(0, topCreature.InstanceId));
        Assert.Equal(Zone.Stack, topCreature.CurrentZone);
    }

    [Fact]
    public void Vesuva_ShouldEnterTappedAsCopyOfLandAndRevertOnLeavingBattlefield()
    {
        var state = CreateBaseState();
        var mountain = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "mtn", ScryfallId = "mtn", Name = "Mountain",
            TypeLine = "Basic Land — Mountain", Types = ["Land"], Subtypes = ["Mountain"]
        }, 1, Zone.Battlefield);
        var bear = state.CreateCardInstance(TestCards.Creature("b", "Bear", "2", "2"), 1, Zone.Battlefield);
        var vesuva = state.CreateCardInstance(Card("ves", "Vesuva", "", ["Land"], []), 0, Zone.Hand);
        var engine = new GameEngine(state);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        AssertRejected(engine, new PlayLandAction(0, vesuva.InstanceId, CopyTargetPermanentId: bear.InstanceId), ActionErrorCode.InvalidTarget);

        Run(engine, new PlayLandAction(0, vesuva.InstanceId, CopyTargetPermanentId: mountain.InstanceId));
        Assert.Equal("Mountain", vesuva.Definition.Name);
        Assert.True(vesuva.IsTapped);
        Assert.Contains(ManaColor.Red, ManaProductionRules.GetAvailableTapColors(state, vesuva));

        state.MoveCardZone(vesuva.InstanceId, Zone.Graveyard);
        Assert.Equal("Vesuva", vesuva.Definition.Name);
    }

    [Fact]
    public void Abundance_ShouldReplaceDrawWithLandOrNonlandAndBottomRevealedCards()
    {
        var state = CreateBaseState();
        var abundance = state.CreateCardInstance(Card("ab", "Abundance", "{2}{G}{G}", ["Enchantment"], []), 0, Zone.Battlefield);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        // Preparamos tope de biblioteca: arriba 2 Forests, debajo 1 Grizzly Bears
        state.Players[0].Library.Clear();
        var bear = state.CreateCardInstance(TestCards.Creature("b", "Grizzly Bears", "2", "2"), 0, Zone.Library);
        var f1 = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var f2 = state.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);

        // Elegimos "No-Tierra" en Abundance (habilidad índice 1)
        Run(engine, new ActivateAbilityAction(0, abundance.InstanceId, 1));
        Assert.Equal(AbundanceDrawMode.Nonland, state.Players[0].AbundancePreference);

        var drawEvents = new List<GameEvent>();
        ResourceEffectHandlers.DrawCards(state, 0, 1, 0, drawEvents);

        Assert.Equal(Zone.Hand, bear.CurrentZone);
        Assert.DoesNotContain(drawEvents, e => e is CardDrawnEvent);
        Assert.Equal(2, state.Players[0].Library.Count);
        Assert.Contains(f1.InstanceId, state.Players[0].Library);
        Assert.Contains(f2.InstanceId, state.Players[0].Library);
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var forest = TestCards.Forest();
        foreach (var p in players) for (var i = 0; i < 8; i++) state.CreateCardInstance(forest, p.PlayerId, Zone.Library);
        return state;
    }

    private static CardDefinition Card(string id, string name, string manaCost, string[] types, string[] subtypes,
        string? power = null, string? toughness = null, string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, TypeLine = string.Join(" ", types),
        Types = types, Subtypes = subtypes, BasePower = power, BaseToughness = toughness, Keywords = keywords ?? []
    };
}
