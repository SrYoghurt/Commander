using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Controla la secuencia de turnos, fases, pasos y efectos automáticos de Untap/Draw/Cleanup.
/// </summary>
public sealed class TurnMachine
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
            card.HasActivatedOncePerTurnAbility = false;
            if (!card.IsTapped) continue;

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

    private void PerformCleanupAndStartNextTurn(GameState state, List<GameEvent> events)
    {
        state.CurrentPhase = TurnPhase.Ending;
        state.CurrentStep = TurnStep.Cleanup;
        events.Add(new PhaseChangedEvent(TurnPhase.Ending, TurnStep.Cleanup));

        foreach (var permanentId in state.Battlefield)
        {
            var perm = state.GetCard(permanentId);
            perm.DamageMarked = 0; perm.CantBlockThisTurn = false;
            perm.ExileIfDiesThisTurn = false;
            perm.ReturnToBattlefieldTappedOnDie = false;
            if (perm.ReturnControlAtEndOfTurnToPlayerId is int prevOwner)
            {
                perm.ControllerId = prevOwner;
                perm.ReturnControlAtEndOfTurnToPlayerId = null;
            }
            perm.UntilEndOfTurnPowerBonus = 0;
            perm.UntilEndOfTurnToughnessBonus = 0;
            perm.UntilEndOfTurnKeywords.Clear();
            if (perm.AnimationEffect?.ExpiresAtEndOfTurn == true) perm.AnimationEffect = null;
        }

        EmptyAllManaPools(state);
        var activePlayer = state.Players[state.ActivePlayerIndex];
        ExpireExilePlayPermissions(state, activePlayer.PlayerId);
        var excess = activePlayer.Hand.Count - PlayerState.DefaultMaxHandSize;
        if (!activePlayer.HasLost && excess > 0 && !StaticPermissionRules.HasNoMaximumHandSize(state, activePlayer.PlayerId))
        {
            CardChoiceManager.Queue(
                state, activePlayer.PlayerId, "Paso de Limpieza",
                $"Descarta {excess} carta(s) hasta tu límite de mano ({PlayerState.DefaultMaxHandSize})",
                Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
                CardChoiceOperation.Discard, excess, excess, events,
                CardChoiceContinuations.FinishCleanupAndStartNextTurnFor(activePlayer.PlayerId));
            return;
        }

        StartNextTurnAfterCleanup(state, events);
    }

    public static void FinishCleanupTransition(GameState state, List<GameEvent> events) =>
        new TurnMachine(new PriorityManager(), new CombatManager(), new StateBasedActionProcessor())
            .StartNextTurnAfterCleanup(state, events);

    private void StartNextTurnAfterCleanup(GameState state, List<GameEvent> events)
    {
        state.ActivePlayerIndex = ResolveNextActivePlayerIndex(state);
        state.TurnNumber++;
        StartTurn(state, events);
    }

    private int ResolveNextActivePlayerIndex(GameState state)
    {
        while (state.ExtraTurnPlayerIds.Count > 0)
        {
            var extraPlayerId = state.ExtraTurnPlayerIds[^1];
            state.ExtraTurnPlayerIds.RemoveAt(state.ExtraTurnPlayerIds.Count - 1);
            for (var i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].PlayerId == extraPlayerId && !state.Players[i].HasLost)
                {
                    return i;
                }
            }
        }

        return _priority.FindNextAlivePlayerIndex(state, state.ActivePlayerIndex);
    }

    private static void DrawTurnCard(GameState state, List<GameEvent> events) =>
        Effects.ResourceEffectHandlers.DrawSingleCard(state, state.Players[state.ActivePlayerIndex], events);

    private static void ResetTurnFlags(GameState state, PlayerState activePlayer)
    {
        activePlayer.LandsPlayedThisTurn = 0;
        activePlayer.LifeTotalCantChangeUntilNextTurn = false;
        activePlayer.HasProtectionFromEverythingUntilNextTurn = false;
        state.SpellsCantBeCastThisTurn = false;
        state.CreaturesDiedThisTurnCount = 0;
        state.HighTideCountThisTurn = 0;
        foreach (var player in state.Players)
        {
            player.BonusLandsThisTurn = 0;
            player.AutoPassTurn = false;
            player.LostLifeThisTurn = false;
            player.LifeLostThisTurn = 0;
            player.PermanentLeftBattlefieldThisTurn = false;
            player.SpellsCastThisTurn = 0;
            player.InstantSorceryCastThisTurn = 0;
            player.CastBlueOrBlackSpellThisTurn = false;
            player.SpellsCannotBeCounteredThisTurn = false;
            player.CantGainLifeThisTurn = false; player.PendingNextSpellCopiesThisTurn = 0;
            player.CardsDrawnThisTurn = 0;
        }
    }

    private static void ExpireExilePlayPermissions(GameState state, int activePlayerId)
    {
        foreach (var card in state.Cards.Values)
        {
            if (card.CurrentZone != Zone.Exile || card.ExilePlayPermission is not { } ep) continue;
            var expired = ep.Expiry == ExilePlayExpiry.EndOfCurrentTurn
                || (ep.Expiry == ExilePlayExpiry.EndOfAllowedPlayerNextTurn && activePlayerId == ep.AllowedPlayerId && state.TurnNumber > ep.GrantedOnTurnNumber);
            if (expired) card.ExilePlayPermission = null;
        }
    }

    private static void EmptyAllManaPools(GameState state)
    {
        foreach (var player in state.Players) player.ManaPool.Empty();
    }

    private static int FindStepIndex(TurnStep step) =>
        Math.Max(0, Array.FindIndex(StepOrder, s => s.Step == step));
}
