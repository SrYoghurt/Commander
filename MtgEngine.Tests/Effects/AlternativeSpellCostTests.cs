using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class AlternativeSpellCostTests
{
    [Fact]
    public void P25_ForceOfWill_ShouldPayManaAndLifeAndExileAnotherBlueCard()
    {
        var (engine, state) = CreateMatch();
        var force = state.CreateCardInstance(Def("force", "Force of Will", ["Instant"], "{3}{U}{U}", ["U"]), 0, Zone.Hand);
        var pitch = state.CreateCardInstance(Def("pitch", "Blue Card", ["Instant"], "{U}", ["U"]), 0, Zone.Hand);
        var redCard = state.CreateCardInstance(Def("red", "Red Card", ["Instant"], "{R}", ["R"]), 0, Zone.Hand);
        var target = AddSpellToStack(state, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        AssertRejected(engine, new CastSpellAction(0, force.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative), ActionErrorCode.InvalidAdditionalCost);
        AssertRejected(engine, new CastSpellAction(0, force.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: redCard.InstanceId), ActionErrorCode.InvalidAdditionalCost);
        var events = Run(engine, new CastSpellAction(0, force.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: pitch.InstanceId));

        Assert.Equal(39, state.Players[0].Life);
        Assert.Equal(0, state.Players[0].ManaPool.Total);
        Assert.Equal(Zone.Exile, pitch.CurrentZone);
        Assert.Contains(events, item => item is ZoneChangedEvent change && change.CardInstanceId == pitch.InstanceId && change.ToZone == Zone.Exile);
        PassUntil(engine, match => match.Stack.Count == 0, "Force of Will y el hechizo objetivo resueltos");
        Assert.Equal(Zone.Graveyard, state.GetCard(target.SourceInstanceId).CurrentZone);
    }

    [Fact]
    public void P25_ForceOfNegation_ShouldRequireOpponentTurnAndPitchBlueCard()
    {
        var (engine, state) = CreateMatch();
        var force = state.CreateCardInstance(Def("negation", "Force of Negation", ["Instant"], "{1}{U}{U}", ["U"]), 1, Zone.Hand);
        var pitch = state.CreateCardInstance(Def("pitch", "Blue Card", ["Instant"], "{U}", ["U"]), 1, Zone.Hand);
        var target = AddSpellToStack(state, 0);
        state.ActivePlayerIndex = 1;
        state.PriorityPlayerIndex = 1;

        AssertRejected(engine, new CastSpellAction(1, force.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: pitch.InstanceId), ActionErrorCode.CastRestrictionNotMet);

        state.ActivePlayerIndex = 0;
        Run(engine, new CastSpellAction(1, force.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: pitch.InstanceId));

        Assert.Equal(40, state.Players[1].Life);
        Assert.Equal(Zone.Exile, pitch.CurrentZone);
        PassUntil(engine, match => match.Stack.Count == 0, "Force of Negation y el hechizo objetivo resueltos");
        Assert.Equal(Zone.Exile, state.GetCard(target.SourceInstanceId).CurrentZone);
    }

    [Fact]
    public void P25_FlareOfDenial_ShouldSacrificeBlueCreatureAsItsAlternativeCost()
    {
        var (engine, state) = CreateMatch();
        var flare = state.CreateCardInstance(Def("flare", "Flare of Denial", ["Instant"], "{1}{U}{U}", ["U"]), 0, Zone.Hand);
        var creature = state.CreateCardInstance(Def("blue-creature", "Blue Creature", ["Creature"], "{U}", ["U"], "1", "1"), 0, Zone.Battlefield);
        var redCreature = state.CreateCardInstance(Def("red-creature", "Red Creature", ["Creature"], "{R}", ["R"], "1", "1"), 0, Zone.Battlefield);
        var target = AddSpellToStack(state, 1);

        AssertRejected(engine, new CastSpellAction(0, flare.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative), ActionErrorCode.InvalidAdditionalCost);
        AssertRejected(engine, new CastSpellAction(0, flare.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: redCreature.InstanceId), ActionErrorCode.InvalidAdditionalCost);
        Run(engine, new CastSpellAction(0, flare.InstanceId, [target.StackItemId], CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: creature.InstanceId));

        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
        PassUntil(engine, match => match.Stack.Count == 0, "Flare of Denial y el hechizo objetivo resueltos");
        Assert.Equal(Zone.Graveyard, state.GetCard(target.SourceInstanceId).CurrentZone);
    }

    [Fact]
    public void P25_DeadlyRollick_ShouldBeFreeOnlyWhileItsCasterControlsACommander()
    {
        var (engine, state) = CreateMatch();
        var rollick = state.CreateCardInstance(Def("rollick", "Deadly Rollick", ["Instant"], "{3}{B}", ["B"]), 0, Zone.Hand);
        var target = state.CreateCardInstance(Def("target", "Opponent Creature", ["Creature"], "{G}", ["G"], "2", "2"), 1, Zone.Battlefield);
        var action = new CastSpellAction(0, rollick.InstanceId, [target.InstanceId], CastOption: CastOptionKind.Alternative);

        AssertRejected(engine, action, ActionErrorCode.CastRestrictionNotMet);
        var commander = state.CreateCardInstance(Def("commander", "Test Commander", ["Creature"], "{B}", ["B"], "2", "2"),
            0, Zone.Battlefield, isCommander: true);
        Run(engine, action);

        Assert.Equal(0, state.Players[0].ManaPool.Total);
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, target.CurrentZone);
        Assert.Equal(Zone.Battlefield, commander.CurrentZone);
    }

    [Fact]
    public void P25_SnuffOut_ShouldPayFourLifeOnlyWithASwampAndRejectLifePaymentLock()
    {
        var (engine, state) = CreateMatch();
        var snuff = state.CreateCardInstance(Def("snuff", "Snuff Out", ["Instant"], "{3}{B}", ["B"]), 0, Zone.Hand);
        var target = state.CreateCardInstance(Def("target", "Green Creature", ["Creature"], "{G}", ["G"], "2", "2"), 1, Zone.Battlefield);
        state.Players[0].Life = 10;
        var action = new CastSpellAction(0, snuff.InstanceId, [target.InstanceId], CastOption: CastOptionKind.Alternative);

        AssertRejected(engine, action, ActionErrorCode.CastRestrictionNotMet);
        state.CreateCardInstance(Def("swamp", "Swamp", ["Land"], subtypes: ["Swamp"]), 0, Zone.Battlefield);
        state.Players[0].LifeTotalCantChangeUntilNextTurn = true;
        AssertRejected(engine, action, ActionErrorCode.CastRestrictionNotMet);
        state.Players[0].LifeTotalCantChangeUntilNextTurn = false;

        Run(engine, action);
        Assert.Equal(6, state.Players[0].Life);
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, target.CurrentZone);
    }

    [Fact]
    public void P25_GutShot_ShouldPayTwoLifeAndRejectInsufficientLife()
    {
        var (engine, state) = CreateMatch();
        var gutShot = state.CreateCardInstance(Def("gut-shot", "Gut Shot", ["Instant"], "{R/P}", ["R"]), 0, Zone.Hand);
        state.Players[0].Life = 1;
        var action = new CastSpellAction(0, gutShot.InstanceId, [1], CastOption: CastOptionKind.Alternative);

        AssertRejected(engine, action, ActionErrorCode.InsufficientLife);
        state.Players[0].Life = 10;
        Run(engine, action);

        Assert.Equal(8, state.Players[0].Life);
        ResolveTopOfStack(engine);
        Assert.Equal(39, state.Players[1].Life);
    }

    [Fact]
    public void P25_ForceOfDespair_ShouldExileBlackCardOnOpponentTurnAndDestroyCreaturesThatEnteredThisTurn()
    {
        var (engine, state) = CreateMatch();
        var force = state.CreateCardInstance(Def("force-despair", "Force of Despair", ["Instant"], "{1}{B}{B}", ["B"]), 1, Zone.Hand);
        var pitch = state.CreateCardInstance(Def("pitch", "Black Card", ["Instant"], "{B}", ["B"]), 1, Zone.Hand);
        var existing = state.CreateCardInstance(Def("old", "Existing Creature", ["Creature"], "{G}", ["G"], "2", "2"), 0, Zone.Battlefield);
        existing.EnteredBattlefieldTurnNumber = state.TurnNumber - 1;
        var entered = state.CreateCardInstance(Def("new", "New Creature", ["Creature"], "{G}", ["G"], "2", "2"), 1, Zone.Hand);
        state.MoveCardZone(entered.InstanceId, Zone.Battlefield);
        state.ActivePlayerIndex = 1;
        state.PriorityPlayerIndex = 1;

        AssertRejected(engine, new CastSpellAction(1, force.InstanceId, CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: pitch.InstanceId), ActionErrorCode.CastRestrictionNotMet);
        state.ActivePlayerIndex = 0;
        Run(engine, new CastSpellAction(1, force.InstanceId, CastOption: CastOptionKind.Alternative,
            AlternativeCostCardId: pitch.InstanceId));

        Assert.Equal(Zone.Exile, pitch.CurrentZone);
        PassUntil(engine, match => match.Stack.Count == 0, "Force of Despair resuelto");
        Assert.Equal(Zone.Battlefield, existing.CurrentZone);
        Assert.Equal(Zone.Graveyard, entered.CurrentZone);
    }

    [Fact]
    public void P25_Gush_ShouldReturnTwoIslandsAsCostAndDrawTwoCards()
    {
        var (engine, state) = CreateMatch();
        var gush = state.CreateCardInstance(Def("gush", "Gush", ["Instant"], "{4}{U}", ["U"]), 0, Zone.Hand);
        var firstIsland = state.CreateCardInstance(Def("island-1", "Island", ["Land"], subtypes: ["Island"]), 0, Zone.Battlefield);
        var secondIsland = state.CreateCardInstance(Def("island-2", "Island", ["Land"], subtypes: ["Island"]), 0, Zone.Battlefield);
        var mountain = state.CreateCardInstance(Def("mountain", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Battlefield);
        var handCountBeforeCast = state.Players[0].Hand.Count;

        AssertRejected(engine, new CastSpellAction(0, gush.InstanceId, CastOption: CastOptionKind.Alternative,
            AlternativeCostCardIds: [firstIsland.InstanceId]), ActionErrorCode.InvalidAdditionalCost);
        AssertRejected(engine, new CastSpellAction(0, gush.InstanceId, CastOption: CastOptionKind.Alternative,
            AlternativeCostCardIds: [firstIsland.InstanceId, mountain.InstanceId]), ActionErrorCode.InvalidAdditionalCost);
        Run(engine, new CastSpellAction(0, gush.InstanceId, CastOption: CastOptionKind.Alternative,
            AlternativeCostCardIds: [firstIsland.InstanceId, secondIsland.InstanceId]));

        Assert.Equal(Zone.Hand, firstIsland.CurrentZone);
        Assert.Equal(Zone.Hand, secondIsland.CurrentZone);
        Assert.Equal(Zone.Battlefield, mountain.CurrentZone);
        Assert.Equal(handCountBeforeCast + 1, state.Players[0].Hand.Count);
        ResolveTopOfStack(engine);
        Assert.Equal(handCountBeforeCast + 3, state.Players[0].Hand.Count);
    }

    private static (GameEngine Engine, GameState State) CreateMatch()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        for (var playerId = 0; playerId < 2; playerId++)
        {
            for (var index = 0; index < 8; index++)
                state.CreateCardInstance(Def($"land-{playerId}-{index}", "Forest", ["Land"], subtypes: ["Forest"]), playerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return (engine, state);
    }

    private static StackItem AddSpellToStack(GameState state, int controllerId)
    {
        var card = state.CreateCardInstance(Def($"stack-{controllerId}", "Target Spell", ["Instant"], "{U}", ["U"]), controllerId, Zone.Stack);
        var item = new StackItem
        {
            StackItemId = 1000 + controllerId,
            SourceInstanceId = card.InstanceId,
            ControllerId = controllerId
        };
        state.Stack.Add(item);
        return item;
    }

    private static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string manaCost = "",
        string[]? colors = null,
        string? power = null,
        string? toughness = null,
        string[]? subtypes = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = manaCost.Contains("{", StringComparison.Ordinal) ? 1 : 0,
        TypeLine = string.Join(" ", types.Concat(subtypes ?? [])),
        Types = types,
        Subtypes = subtypes ?? [],
        BasePower = power,
        BaseToughness = toughness,
        Colors = colors ?? []
    };
}