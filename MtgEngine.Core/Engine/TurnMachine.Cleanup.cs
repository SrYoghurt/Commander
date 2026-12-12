using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public sealed partial class TurnMachine
{
    private void PerformCleanupAndStartNextTurn(GameState state, List<GameEvent> events)
    {
        state.CurrentPhase = TurnPhase.Ending;
        state.CurrentStep = TurnStep.Cleanup;
        events.Add(new PhaseChangedEvent(TurnPhase.Ending, TurnStep.Cleanup));
        foreach (var permanentId in state.Battlefield
                     .Where(id => state.GetCard(id).SacrificeAtNextCleanup).ToArray())
            PermanentLifecycleHelper.SacrificePermanent(state, permanentId, events);

        foreach (var permanentId in state.Battlefield)
        {
            var permanent = state.GetCard(permanentId);
            permanent.DamageMarked = 0;
            permanent.CantBlockThisTurn = false;
            permanent.ExileIfDiesThisTurn = false;
            permanent.ReturnToBattlefieldTappedOnDie = false;
            if (permanent.ReturnControlAtEndOfTurnToPlayerId is int previousControllerId)
            {
                permanent.ControllerId = previousControllerId;
                permanent.ReturnControlAtEndOfTurnToPlayerId = null;
            }
            permanent.UntilEndOfTurnPowerBonus = 0;
            permanent.UntilEndOfTurnToughnessBonus = 0;
            permanent.UntilEndOfTurnKeywords.Clear();
            permanent.UntilEndOfTurnAddedTypes.Clear();
            permanent.RegenerationShields = 0;
            permanent.UntilEndOfTurnTripleGreenMana = false;
            if (permanent.AnimationEffect?.ExpiresAtEndOfTurn == true) permanent.AnimationEffect = null;
        }

        foreach (var card in state.Cards.Values) card.GrantedFlashbackUntilEndOfTurn = false;
        EmptyAllManaPools(state, isCleanup: true);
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
            for (var index = 0; index < state.Players.Count; index++)
            {
                if (state.Players[index].PlayerId == extraPlayerId && !state.Players[index].HasLost)
                    return index;
            }
        }

        return _priority.FindNextAlivePlayerIndex(state, state.ActivePlayerIndex);
    }

    private static void ResetTurnFlags(GameState state, PlayerState activePlayer)
    {
        activePlayer.LandsPlayedThisTurn = 0;
        activePlayer.LifeTotalCantChangeUntilNextTurn = false;
        activePlayer.HasProtectionFromEverythingUntilNextTurn = false;
        state.SpellsCantBeCastThisTurn = false;
        state.PreventCombatDamageThisTurn = false;
        state.CreaturesDiedThisTurnCount = 0;
        state.HighTideCountThisTurn = 0;
        state.BubblingMuckCountThisTurn = 0;
        state.BonusRoundCountThisTurn = 0;
        foreach (var player in state.Players)
        {
            player.BonusLandsThisTurn = 0;
            player.AutoPassTurn = false;
            player.LostLifeThisTurn = false;
            player.LifeLostThisTurn = 0;
            player.PermanentLeftBattlefieldThisTurn = false;
            player.SpellsCastThisTurn = 0;
            player.InstantSorceryCastThisTurn = 0;
            player.MaxInstantSorceryManaValueThisTurn = 0;
            player.CastBlueOrBlackSpellThisTurn = false;
            player.SpellsCannotBeCounteredThisTurn = false;
            player.CantGainLifeThisTurn = false;
            player.PendingNextSpellCopiesThisTurn = 0;
            player.CanCastSpellsAsThoughTheyHadFlashThisTurn = false;
            player.KeepsRedManaUntilEndOfTurn = false;
            player.MoltenTideCountThisTurn = 0;
            player.CardsDrawnThisTurn = 0;
            player.CardsDrawnThisTurnIds.Clear();
            player.ManaSpentOnSpellsThisTurn = 0;
            player.PathOfAncestryManaActive = false;
        }
    }

    private static void ExpireExilePlayPermissions(GameState state, int activePlayerId)
    {
        foreach (var card in state.Cards.Values)
        {
            if (card.CurrentZone != Zone.Exile || card.ExilePlayPermission is not { } permission) continue;
            var expired = permission.Expiry == ExilePlayExpiry.EndOfCurrentTurn
                || (permission.Expiry == ExilePlayExpiry.EndOfAllowedPlayerNextTurn
                    && activePlayerId == permission.AllowedPlayerId
                    && state.TurnNumber > permission.GrantedOnTurnNumber);
            if (expired) card.ExilePlayPermission = null;
        }
    }

    private static void EmptyAllManaPools(GameState state, bool isCleanup = false)
    {
        foreach (var player in state.Players)
        {
            var retainedRed = StaticPermissionRules.KeepsUnspentRedMana(state, player, isCleanup) ? player.ManaPool.Red : 0;
            player.ManaPool.Empty();
            if (retainedRed > 0) player.ManaPool.Add(Mana.ManaColor.Red, retainedRed);
            player.CreatureSpellManaPool.Empty();
            player.ArtifactSpellManaPool.Empty();
            player.PathOfAncestryManaActive = false;
        }
    }
}