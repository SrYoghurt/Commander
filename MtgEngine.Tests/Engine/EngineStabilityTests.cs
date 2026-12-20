using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

/// <summary>
/// Pruebas de estabilidad del motor para Bloque A (P-01 a P-05).
/// </summary>
public sealed class EngineStabilityTests
{
    [Fact]
    public void P01_InvalidOperationException_ShouldRestoreUndoSnapshotAndReturnTypedError()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var candidate = match.State.CreateCardInstance(
            TestCards.Creature("c", "Grizzly Bears", "2", "2"), 0, Zone.Hand);
        var events = new List<GameEvent>();
        CardChoiceManager.Queue(
            match.State, 0, "Prueba P-01", "Elige 1 carta",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, 1, 1, events,
            new CardChoiceContinuation("continuacion_inexistente_p01", 0, []));

        var choice = Assert.Single(match.State.PendingCardChoices);
        var undoBefore = engine.UndoCount;

        var result = engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [candidate.InstanceId]));

        Assert.False(result.IsSuccess);
        Assert.Equal(ActionErrorCode.InternalInvariantViolation, result.ErrorCode);
        Assert.Equal(undoBefore, engine.UndoCount);
        Assert.Equal(Zone.Hand, engine.State.GetCard(candidate.InstanceId).CurrentZone);
        Assert.Single(engine.State.PendingCardChoices);
    }

    [Fact]
    public void P02_SpellWithIllegalTargetOnResolution_ShouldEmitSpellFizzledEventNotCountered()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var target = match.State.CreateCardInstance(
            TestCards.Creature("t", "Runeclaw Bear", "2", "2"), 1, Zone.Battlefield);
        var pool = match.State.Players[0].ManaPool;
        pool.Add(ManaColor.Black, 1);
        pool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, match.Player0TerminateId, [target.InstanceId]));
        var stackItemId = Assert.Single(match.State.Stack).StackItemId;

        // El objetivo deja el campo antes de la resolución
        match.State.MoveCardZone(target.InstanceId, Zone.Graveyard);

        var events = ResolveTopOfStack(engine);
        var fizzled = Assert.Single(events.OfType<SpellFizzledEvent>());
        Assert.Equal(stackItemId, fizzled.StackItemId);
        Assert.Equal(match.Player0TerminateId, fizzled.SourceInstanceId);
        Assert.Equal("Terminate", fizzled.CardName);
        Assert.DoesNotContain(events, e => e is SpellCounteredEvent);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(match.Player0TerminateId).CurrentZone);
    }

    [Fact]
    public void P02_ModalSpellWithOnlyIllegalTargetedMode_ShouldEmitSpellFizzledEvent()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var artifact = match.State.CreateCardInstance(
            new CardDefinition { OracleId = "sr", ScryfallId = "sr", Name = "Sol Ring", Types = ["Artifact"], ManaCost = "{1}", ManaValue = 1 },
            1, Zone.Battlefield);
        var charm = match.State.CreateCardInstance(
            TestCards.Spell("rc", "Rakdos Charm", "{B}{R}", "Instant"), 0, Zone.Hand);
        var pool = match.State.Players[0].ManaPool;
        pool.Add(ManaColor.Black, 1);
        pool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, charm.InstanceId, [artifact.InstanceId], SelectedModes: [1]));
        var stackItemId = Assert.Single(match.State.Stack).StackItemId;
        match.State.MoveCardZone(artifact.InstanceId, Zone.Exile);

        var events = ResolveTopOfStack(engine);
        var fizzled = Assert.Single(events.OfType<SpellFizzledEvent>());
        Assert.Equal(stackItemId, fizzled.StackItemId);
        Assert.Equal("Rakdos Charm", fizzled.CardName);
        Assert.DoesNotContain(events, e => e is SpellCounteredEvent);
    }

    [Fact]
    public void P03_Registries_ShouldResolveNormalizedAndFrontFaceNamesWithoutLeakingToTransformedBackFace()
    {
        Assert.True(SpellEffectRegistry.HasManualDefinition("A-Lightning Bolt"));
        Assert.NotNull(SpellEffectRegistry.GetDefinition("lightning bolt!"));
        Assert.True(TriggerRegistry.HasManualTriggers("Korvold, Fae-Cursed King"));
        Assert.True(TriggerRegistry.HasManualTriggers("Korvold Fae-Cursed King"));
        Assert.True(ActivatedAbilityRegistry.HasManualAbilities("A-Phyrexian Altar"));

        var def = new CardDefinition
        {
            OracleId = "nissa-p03",
            ScryfallId = "nissa-p03",
            Name = "Sol Ring // Back Side",
            Types = ["Artifact"],
            BackFace = new CardFaceDefinition
            {
                Name = "Unregistered Back Face",
                Types = ["Land"]
            }
        };

        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var card = state.CreateCardInstance(def, 0, Zone.Battlefield);
        card.IsTransformed = true;

        Assert.Empty(ActivatedAbilityRegistry.GetAbilities(card));
    }

    [Fact]
    public void P04_PutHandAbilityOnStack_ShouldEmitActualSourceZone()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var guide = match.State.CreateCardInstance(
            TestCards.Creature("esg", "Elvish Spirit Guide", "2", "2"), 0, Zone.Exile);

        var events = new List<GameEvent>();
        var resolver = new StackResolver(new PriorityManager());
        resolver.PutHandAbilityOnStack(match.State, new ActivateHandAbilityAction(0, guide.InstanceId, 0), events);

        var zoneChanged = Assert.Single(events.OfType<ZoneChangedEvent>());
        Assert.Equal(Zone.Exile, zoneChanged.FromZone);
        Assert.Equal(Zone.Exile, zoneChanged.ToZone);
    }

    [Fact]
    public void P05_ActivatedAbility_ShouldResolveEvenIfSourceLeavesBattlefieldBeforeResolution()
    {
        var match = StandardMatch.Create();
        var engine = match.Engine;
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);

        var mastermind = match.State.CreateCardInstance(
            TestCards.Creature("fm", "Faerie Mastermind", "2", "1", manaCost: "{1}{U}"), 0, Zone.Battlefield);
        var pool = match.State.Players[0].ManaPool;
        pool.Add(ManaColor.Blue, 1);
        pool.Add(ManaColor.Colorless, 3);

        var p0HandBefore = match.State.Players[0].Hand.Count;
        Run(engine, new ActivateAbilityAction(0, mastermind.InstanceId, 0));
        match.State.MoveCardZone(mastermind.InstanceId, Zone.Graveyard);

        var events = ResolveTopOfStack(engine);
        Assert.Contains(events, e => e is StackItemResolvedEvent r && r.SourceInstanceId == mastermind.InstanceId);
        Assert.Equal(p0HandBefore + 1, match.State.Players[0].Hand.Count);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(mastermind.InstanceId).CurrentZone);
    }
}
