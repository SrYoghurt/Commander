using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Administra la fase previa de Mulligan Commander (1.er mulligan gratis + London Mulligan).
/// </summary>
public sealed class MulliganManager
{
    private readonly TurnMachine _turnMachine;
    private readonly Random _rng;

    public MulliganManager(TurnMachine turnMachine, Random? rng = null)
    {
        _turnMachine = turnMachine ?? throw new ArgumentNullException(nameof(turnMachine));
        _rng = rng ?? new Random();
    }

    public static int GetRequiredBottomCount(PlayerState player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var required = Math.Max(0, player.MulligansTaken - 1);
        return Math.Min(required, player.Hand.Count);
    }

    public void BeginMulliganPhase(
        GameState state,
        List<GameEvent> events,
        IReadOnlyCollection<int>? autoKeepPlayerIds = null)
    {
        state.IsInMulliganPhase = true;
        foreach (var player in state.Players)
        {
            player.MulligansTaken = 0;
            player.HasKeptOpeningHand = false;
        }

        events.Add(new MulliganPhaseStartedEvent());
        ApplyAutoKeeps(state, events, autoKeepPlayerIds);
    }

    public static string? ValidateTakeMulligan(GameState state, PlayerState player)
    {
        if (!state.IsInMulliganPhase)
        {
            return "La fase de Mulligan ya finalizó.";
        }

        if (player.HasKeptOpeningHand)
        {
            return "Ya conservaste tu mano inicial.";
        }

        if (player.Hand.Count == 0 || GetRequiredBottomCount(player) >= player.Hand.Count)
        {
            return "Ya alcanzaste el máximo de mulligans permitidos.";
        }

        return null;
    }

    public static string? ValidateKeepOpeningHand(GameState state, PlayerState player, KeepOpeningHandAction action)
    {
        if (!state.IsInMulliganPhase)
        {
            return "La fase de Mulligan ya finalizó.";
        }

        if (player.HasKeptOpeningHand)
        {
            return "Ya conservaste tu mano inicial.";
        }

        var bottomIds = action.BottomCardInstanceIds;
        var expectedCount = GetRequiredBottomCount(player);
        if (bottomIds is null || bottomIds.Count != expectedCount)
        {
            return $"Debes elegir exactamente {expectedCount} carta(s) para el fondo de la biblioteca.";
        }

        if (bottomIds.Distinct().Count() != expectedCount)
        {
            return "No puedes repetir cartas al enviarlas al fondo de la biblioteca.";
        }

        return HasAllCardsInHand(state, player, bottomIds)
            ? null
            : "Todas las cartas enviadas al fondo deben estar en tu mano.";
    }

    public void ExecuteTakeMulligan(GameState state, PlayerState player, List<GameEvent> events)
    {
        player.MulligansTaken++;
        var isFree = player.MulligansTaken == 1;

        ReturnHandToLibrary(state, player);
        ShuffleLibrary(player.Library);
        DrawOpeningHand(state, player);

        events.Add(new MulliganTakenEvent(player.PlayerId, player.MulligansTaken, isFree));
    }

    public void ExecuteKeepOpeningHand(
        GameState state,
        PlayerState player,
        KeepOpeningHandAction action,
        List<GameEvent> events)
    {
        var bottomIds = action.BottomCardInstanceIds ?? [];
        MoveCardsToBottomOfLibrary(state, player, bottomIds);
        player.HasKeptOpeningHand = true;
        events.Add(new OpeningHandKeptEvent(player.PlayerId, bottomIds.Count));

        TryFinishMulliganPhase(state, events);
    }

    private void ApplyAutoKeeps(
        GameState state,
        List<GameEvent> events,
        IReadOnlyCollection<int>? autoKeepPlayerIds)
    {
        if (autoKeepPlayerIds is null || autoKeepPlayerIds.Count == 0)
        {
            return;
        }

        foreach (var player in state.Players)
        {
            if (player.HasLost || !autoKeepPlayerIds.Contains(player.PlayerId))
            {
                continue;
            }

            player.HasKeptOpeningHand = true;
            events.Add(new OpeningHandKeptEvent(player.PlayerId, 0));
        }

        TryFinishMulliganPhase(state, events);
    }

    private void TryFinishMulliganPhase(GameState state, List<GameEvent> events)
    {
        var allReady = state.Players.All(p => p.HasLost || p.HasKeptOpeningHand);
        if (!allReady)
        {
            return;
        }

        state.IsInMulliganPhase = false;
        _turnMachine.StartTurn(state, events);
    }

    private static bool HasAllCardsInHand(GameState state, PlayerState player, IReadOnlyList<int> cardIds)
    {
        foreach (var cardId in cardIds)
        {
            if (!state.Cards.TryGetValue(cardId, out var card) ||
                card.OwnerId != player.PlayerId ||
                card.CurrentZone != Zone.Hand)
            {
                return false;
            }
        }

        return true;
    }

    private static void ReturnHandToLibrary(GameState state, PlayerState player)
    {
        foreach (var cardId in player.Hand.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Library);
        }
    }

    private void ShuffleLibrary(List<int> library)
    {
        for (var i = library.Count - 1; i > 0; i--)
        {
            var j = _rng.Next(i + 1);
            (library[i], library[j]) = (library[j], library[i]);
        }
    }

    private static void DrawOpeningHand(GameState state, PlayerState player)
    {
        var toDraw = Math.Min(GameStateFactory.OpeningHandSize, player.Library.Count);
        for (var i = 0; i < toDraw; i++)
        {
            var topCardId = player.Library[^1];
            state.MoveCardZone(topCardId, Zone.Hand);
        }
    }

    private static void MoveCardsToBottomOfLibrary(
        GameState state,
        PlayerState player,
        IReadOnlyList<int> bottomCardIds)
    {
        for (var i = bottomCardIds.Count - 1; i >= 0; i--)
        {
            var cardId = bottomCardIds[i];
            state.MoveCardZone(cardId, Zone.Library);
            player.Library.RemoveAt(player.Library.Count - 1);
            player.Library.Insert(0, cardId);
        }
    }
}
