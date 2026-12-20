using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Controla la secuencia de turnos, fases, pasos y efectos automáticos de Untap/Draw/Cleanup.
/// </summary>
public sealed partial class TurnMachine
{
    private static readonly (TurnPhase Phase, TurnStep Step)[] StepOrder =
    [
        (TurnPhase.Beginning, TurnStep.Untap),
        (TurnPhase.Beginning, TurnStep.Upkeep),
        (TurnPhase.Beginning, TurnStep.Draw),
        (TurnPhase.PrecombatMain, TurnStep.Main1),
        (TurnPhase.Combat, TurnStep.BeginningOfCombat),
        (TurnPhase.Combat, TurnStep.DeclareAttackers),
        (TurnPhase.Combat, TurnStep.DeclareBlockers),
        (TurnPhase.Combat, TurnStep.CombatDamage),
        (TurnPhase.Combat, TurnStep.EndOfCombat),
        (TurnPhase.PostcombatMain, TurnStep.Main2),
        (TurnPhase.Ending, TurnStep.EndStep),
        (TurnPhase.Ending, TurnStep.Cleanup)
    ];

    private readonly PriorityManager _priority;
    private readonly CombatManager _combat;
    private readonly StateBasedActionProcessor _sba;

    public TurnMachine(PriorityManager priority, CombatManager combat, StateBasedActionProcessor sba)
    {
        _priority = priority ?? throw new ArgumentNullException(nameof(priority));
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        _sba = sba ?? throw new ArgumentNullException(nameof(sba));
    }

    public void StartTurn(GameState state, List<GameEvent> events)
    {
        var activePlayer = state.Players[state.ActivePlayerIndex];
        activePlayer.TurnsTaken++;
        ResetTurnFlags(state, activePlayer);

        state.CurrentPhase = TurnPhase.Beginning;
        state.CurrentStep = TurnStep.Untap;
        state.ConsecutivePasses = 0;

        events.Add(new TurnStartedEvent(state.TurnNumber, activePlayer.PlayerId));
        events.Add(new PhaseChangedEvent(state.CurrentPhase, state.CurrentStep));

        PerformUntap(state, activePlayer.PlayerId, events);
        AdvanceToStep(state, TurnPhase.Beginning, TurnStep.Upkeep, events);
    }

    public void AdvanceStep(GameState state, List<GameEvent> events)
    {
        EmptyAllManaPools(state);
        state.ConsecutivePasses = 0;

        if (state.CurrentStep == TurnStep.EndOfCombat)
        {
            state.Combat.Clear();
            if (state.ExtraCombatPhasesAfterMain > 0)
            {
                state.ExtraCombatPhasesAfterMain--;
                UntapActivePlayerCreatures(state, events);
                AdvanceToStep(state, TurnPhase.Combat, TurnStep.BeginningOfCombat, events);
                return;
            }
        }
        else if (state.CurrentStep == TurnStep.Main2 && state.ExtraCombatPhasesAfterMain > 0)
        {
            state.ExtraCombatPhasesAfterMain--;
            UntapActivePlayerCreatures(state, events);
            AdvanceToStep(state, TurnPhase.Combat, TurnStep.BeginningOfCombat, events);
            return;
        }

        var currentIndex = FindStepIndex(state.CurrentStep);
        if (currentIndex + 1 >= StepOrder.Length || StepOrder[currentIndex + 1].Step == TurnStep.Cleanup)
        {
            PerformCleanupAndStartNextTurn(state, events);
            return;
        }

        var nextIndex = currentIndex + 1;
        if (state.TurnNumber == 1 && state.Players.Count == 2 && StepOrder[nextIndex].Step == TurnStep.Draw)
        {
            nextIndex++;
        }
        else if (state.CurrentStep == TurnStep.DeclareAttackers && state.Combat.AttackerToDefender.Count == 0)
        {
            nextIndex = FindStepIndex(TurnStep.EndOfCombat);
        }
        else if (state.CurrentStep == TurnStep.DeclareAttackers && !CombatValidator.AnyDefenderHasLegalBlocker(state))
        {
            nextIndex = FindStepIndex(TurnStep.CombatDamage);
        }

        var (nextPhase, nextStep) = StepOrder[nextIndex];
        AdvanceToStep(state, nextPhase, nextStep, events);
    }

    private void AdvanceToStep(GameState state, TurnPhase phase, TurnStep step, List<GameEvent> events)
    {
        state.CurrentPhase = phase;
        state.CurrentStep = step;
        events.Add(new PhaseChangedEvent(phase, step));

        if (step == TurnStep.Draw)
        {
            DrawTurnCard(state, events);
        }
        else if (step == TurnStep.Main1)
        {
            var active = state.Players[state.ActivePlayerIndex];
            if (active.PendingManaDrainColorless > 0)
            {
                Effects.ResourceEffectHandlers.AddMana(state, active.PlayerId, Mana.ManaColor.Colorless, active.PendingManaDrainColorless, events);
                active.PendingManaDrainColorless = 0;
            }
        }
        else if (step == TurnStep.CombatDamage)
        {
            _combat.ResolveCombatDamage(state, _sba, events);
        }

        _sba.Process(state, events);
        _priority.GrantPriorityToActivePlayer(state, events);
    }

    private void PerformUntap(GameState state, int activePlayerId, List<GameEvent> events)
    {
        foreach (var permanentId in state.Battlefield)
        {
            var card = state.GetCard(permanentId);
            if (card.AnimationEffect?.ExpiresAtControllerTurnStartPlayerId == activePlayerId) card.AnimationEffect = null;
            if (card.ControllerId != activePlayerId) continue;

            card.HasSummoningSickness = false;
            card.HasActivatedLoyaltyAbilityThisTurn = false;
            card.LoyaltyActivationsThisTurn = 0;
            card.HasActivatedOncePerTurnAbility = false;
            if (!card.IsTapped || AuraRules.PreventsUntap(state, card)) continue;

            var stun = card.Counters.GetValueOrDefault(CounterType.Stun, 0);
            if (stun > 0)
            {
                if (stun == 1) card.Counters.Remove(CounterType.Stun);
                else card.Counters[CounterType.Stun] = stun - 1;
                continue;
            }

            card.IsTapped = false;
            events.Add(new PermanentTappedEvent(permanentId, false));
        }
    }

    private static void DrawTurnCard(GameState state, List<GameEvent> events)
    {
        var active = state.Players[state.ActivePlayerIndex];
        if (Effects.YgraCompletionPermanentRules.SkipsDrawStep(state, active.PlayerId)) return;
        Effects.ResourceEffectHandlers.DrawSingleCard(state, active, events);
    }

    private static void UntapActivePlayerCreatures(GameState state, List<GameEvent> events)
    {
        var activeId = state.Players[state.ActivePlayerIndex].PlayerId;
        foreach (var id in state.Battlefield)
        {
            var card = state.GetCard(id);
            if (card.ControllerId != activeId || !card.IsTapped || !CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            card.IsTapped = false;
            events.Add(new PermanentTappedEvent(id, false));
        }
    }

    private static int FindStepIndex(TurnStep step) =>
        Math.Max(0, Array.FindIndex(StepOrder, s => s.Step == step));
}
