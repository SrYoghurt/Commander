using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Valida y ejecuta correcciones manuales de Modo Árbitro solicitadas por el Host.
/// </summary>
public sealed class RefereeActionHandler
{
    public const int HostPlayerId = 0;

    public bool IsRefereeAction(PlayerAction action) => action is
        RefereeAdjustLifeAction
        or RefereeAdjustPermanentCounterAction
        or RefereeAdjustPoisonAction
        or RefereeCreateTokenAction
        or RefereeMoveCardZoneAction;

    public string? Validate(GameState state, PlayerAction action)
    {
        if (action.PlayerId != HostPlayerId)
        {
            return "Solo el Host puede usar el Modo Árbitro.";
        }

        return action switch
        {
            RefereeAdjustLifeAction life => PlayerExists(state, life.TargetPlayerId),
            RefereeAdjustPoisonAction poison => PlayerExists(state, poison.TargetPlayerId),
            RefereeAdjustPermanentCounterAction perm => PermanentOnBattlefield(state, perm.PermanentId),
            RefereeCreateTokenAction token => ValidateCreateToken(state, token),
            RefereeMoveCardZoneAction move => ValidateMoveZone(state, move),
            _ => "Acción de árbitro no soportada."
        };
    }

    public void Execute(GameState state, PlayerAction action, List<GameEvent> events)
    {
        switch (action)
        {
            case RefereeAdjustLifeAction life:
                AdjustLife(state, life, events);
                break;
            case RefereeAdjustPoisonAction poison:
                AdjustPoison(state, poison, events);
                break;
            case RefereeAdjustPermanentCounterAction counter:
                AdjustPermanentCounter(state, counter, events);
                break;
            case RefereeCreateTokenAction token:
                CreateToken(state, token, events);
                break;
            case RefereeMoveCardZoneAction move:
                MoveZone(state, move, events);
                break;
        }
    }

    private static string? PlayerExists(GameState state, int playerId) =>
        state.Players.Any(p => p.PlayerId == playerId) ? null : $"Jugador {playerId} no existe.";

    private static string? PermanentOnBattlefield(GameState state, int permanentId) =>
        state.Cards.TryGetValue(permanentId, out var c) && c.CurrentZone == Zone.Battlefield
            ? null
            : $"El permanente {permanentId} no está en el campo.";

    private static string? ValidateCreateToken(GameState state, RefereeCreateTokenAction action)
    {
        if (string.IsNullOrWhiteSpace(action.Name))
        {
            return "El token requiere un nombre.";
        }

        return PlayerExists(state, action.ControllerId);
    }

    private static string? ValidateMoveZone(GameState state, RefereeMoveCardZoneAction action)
    {
        if (!state.Cards.ContainsKey(action.CardInstanceId))
        {
            return $"Carta {action.CardInstanceId} no encontrada.";
        }

        return action.Destination == Zone.Stack
            ? "Modo Árbitro no mueve cartas directamente a la pila."
            : null;
    }

    private static void AdjustLife(GameState state, RefereeAdjustLifeAction action, List<GameEvent> events)
    {
        var target = state.GetPlayer(action.TargetPlayerId);
        var oldLife = target.Life;
        target.Life += action.Delta;
        events.Add(new LifeChangedEvent(target.PlayerId, oldLife, target.Life));
        events.Add(new RefereeOverrideAppliedEvent($"Vida de {target.Name}: {oldLife} -> {target.Life}"));
    }

    private static void AdjustPoison(GameState state, RefereeAdjustPoisonAction action, List<GameEvent> events)
    {
        var target = state.GetPlayer(action.TargetPlayerId);
        target.PoisonCounters = Math.Max(0, target.PoisonCounters + action.Delta);
        events.Add(new RefereeOverrideAppliedEvent($"Veneno de {target.Name}: {target.PoisonCounters}"));
    }

    private static void AdjustPermanentCounter(
        GameState state,
        RefereeAdjustPermanentCounterAction action,
        List<GameEvent> events)
    {
        var card = state.GetCard(action.PermanentId);
        var updated = Math.Max(0, card.Counters.GetValueOrDefault(action.CounterType, 0) + action.Delta);
        if (updated == 0)
        {
            card.Counters.Remove(action.CounterType);
        }
        else
        {
            card.Counters[action.CounterType] = updated;
        }

        events.Add(new RefereeOverrideAppliedEvent($"Contador {action.CounterType} en {card.Definition.Name}: {updated}"));
    }

    private static void CreateToken(GameState state, RefereeCreateTokenAction action, List<GameEvent> events)
    {
        var name = action.Name.Trim();
        var slug = name.ToLowerInvariant().Replace(' ', '_');
        var def = new CardDefinition
        {
            OracleId = $"token:{name}",
            ScryfallId = $"token:{name}",
            Name = name,
            TypeLine = "Token Creature",
            Types = ["Creature"],
            BasePower = action.Power.ToString(),
            BaseToughness = action.Toughness.ToString(),
            Keywords = action.Keywords ?? [],
            ImagePath = $"images/tokens/{slug}.jpg"
        };

        var token = state.CreateCardInstance(def, action.ControllerId, Zone.Battlefield, isToken: true);
        token.HasSummoningSickness = !CardCharacteristicEvaluator.HasKeyword(token, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
        events.Add(new RefereeOverrideAppliedEvent($"Token creado: {token.Definition.Name} {action.Power}/{action.Toughness}"));
    }

    private static void MoveZone(GameState state, RefereeMoveCardZoneAction action, List<GameEvent> events)
    {
        var card = state.GetCard(action.CardInstanceId);
        var fromZone = card.CurrentZone;
        state.MoveCardZone(card.InstanceId, action.Destination);
        events.Add(new ZoneChangedEvent(card.InstanceId, fromZone, action.Destination));
        events.Add(new RefereeOverrideAppliedEvent($"Movida {card.Definition.Name}: {fromZone} -> {action.Destination}"));
    }
}
