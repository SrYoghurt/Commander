using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Valida y ejecuta correcciones manuales de Modo Árbitro y utilidades de Sandbox solicitadas por el Host.
/// </summary>
public sealed class RefereeActionHandler
{
    public const int HostPlayerId = 0;

    public CardCatalog? Catalog { get; set; }

    public bool IsRefereeAction(PlayerAction action) => action is
        RefereeAdjustLifeAction
        or RefereeAdjustPermanentCounterAction
        or RefereeAdjustPoisonAction
        or RefereeCreateTokenAction
        or RefereeMoveCardZoneAction
        or RefereeAddManaAction
        or RefereeSpawnCardAction
        or RefereeUntapAllAction
        or RefereeSetAutoPassAction;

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
            RefereeAddManaAction mana => ValidateAddMana(state, mana),
            RefereeSpawnCardAction spawn => ValidateSpawnCard(state, spawn),
            RefereeUntapAllAction untap => PlayerExists(state, untap.TargetPlayerId),
            RefereeSetAutoPassAction autoPass => PlayerExists(state, autoPass.TargetPlayerId),
            _ => "Acción de árbitro no soportada."
        };
    }

    public void Execute(GameState state, PlayerAction action, List<GameEvent> events)
    {
        switch (action)
        {
            case RefereeAdjustLifeAction life: AdjustLife(state, life, events); break;
            case RefereeAdjustPoisonAction poison: AdjustPoison(state, poison, events); break;
            case RefereeAdjustPermanentCounterAction counter: AdjustPermanentCounter(state, counter, events); break;
            case RefereeCreateTokenAction token: CreateToken(state, token, events); break;
            case RefereeMoveCardZoneAction move: MoveZone(state, move, events); break;
            case RefereeAddManaAction mana: AddMana(state, mana, events); break;
            case RefereeSpawnCardAction spawn: SpawnCard(state, spawn, events); break;
            case RefereeUntapAllAction untap: UntapAll(state, untap, events); break;
            case RefereeSetAutoPassAction autoPass: SetAutoPass(state, autoPass, events); break;
        }
    }

    private static string? PlayerExists(GameState state, int playerId) =>
        state.Players.Any(p => p.PlayerId == playerId) ? null : $"Jugador {playerId} no existe.";

    private static string? PermanentOnBattlefield(GameState state, int permanentId) =>
        state.Cards.TryGetValue(permanentId, out var c) && c.CurrentZone == Zone.Battlefield
            ? null
            : $"El permanente {permanentId} no está en el campo.";

    private static string? ValidateCreateToken(GameState state, RefereeCreateTokenAction action) =>
        string.IsNullOrWhiteSpace(action.Name) ? "El token requiere un nombre." : PlayerExists(state, action.ControllerId);

    private static string? ValidateMoveZone(GameState state, RefereeMoveCardZoneAction action)
    {
        if (!state.Cards.ContainsKey(action.CardInstanceId)) return $"Carta {action.CardInstanceId} no encontrada.";
        return action.Destination == Zone.Stack ? "Modo Árbitro no mueve cartas directamente a la pila." : null;
    }

    private static string? ValidateAddMana(GameState state, RefereeAddManaAction action) =>
        action.AmountPerColor <= 0 ? "La cantidad de maná debe ser positiva." : PlayerExists(state, action.TargetPlayerId);

    private string? ValidateSpawnCard(GameState state, RefereeSpawnCardAction action)
    {
        if (PlayerExists(state, action.ControllerId) is { } err) return err;
        if (action.Destination == Zone.Stack) return "Modo Árbitro no crea cartas directamente en la pila.";
        if (string.IsNullOrWhiteSpace(action.CardName)) return "Debes indicar el nombre de la carta.";
        if (Catalog is null) return "No hay catálogo de cartas cargado en el Host.";
        return Catalog.TryGetByName(action.CardName, out _) ? null : $"Carta no encontrada en el catálogo: '{action.CardName}'.";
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
        GameState state, RefereeAdjustPermanentCounterAction action, List<GameEvent> events)
    {
        var card = state.GetCard(action.PermanentId);
        var updated = Math.Max(0, card.Counters.GetValueOrDefault(action.CounterType, 0) + action.Delta);
        if (updated == 0) card.Counters.Remove(action.CounterType);
        else card.Counters[action.CounterType] = updated;
        events.Add(new RefereeOverrideAppliedEvent($"Contador {action.CounterType} en {card.Definition.Name}: {updated}"));
    }

    private static void CreateToken(GameState state, RefereeCreateTokenAction action, List<GameEvent> events)
    {
        var name = action.Name.Trim();
        var keywords = action.Keywords is { Count: > 0 } kws ? kws.ToArray() : null;
        ResourceEffectHandlers.CreateToken(state, action.ControllerId, name, action.Power, action.Toughness, events, "Creature Token", keywords);
        events.Add(new RefereeOverrideAppliedEvent($"Token creado: {name} {action.Power}/{action.Toughness}"));
    }

    private static void MoveZone(GameState state, RefereeMoveCardZoneAction action, List<GameEvent> events)
    {
        var card = state.GetCard(action.CardInstanceId);
        var fromZone = card.CurrentZone;
        state.MoveCardZone(card.InstanceId, action.Destination);
        events.Add(new ZoneChangedEvent(card.InstanceId, fromZone, action.Destination));
        events.Add(new RefereeOverrideAppliedEvent($"Movida {card.Definition.Name}: {fromZone} -> {action.Destination}"));
    }

    private static void AddMana(GameState state, RefereeAddManaAction action, List<GameEvent> events)
    {
        var target = state.GetPlayer(action.TargetPlayerId);
        foreach (var color in Enum.GetValues<ManaColor>())
        {
            target.ManaPool.Add(color, action.AmountPerColor);
            events.Add(new ManaAddedEvent(target.PlayerId, color, action.AmountPerColor));
        }
        events.Add(new RefereeOverrideAppliedEvent($"Sandbox: +{action.AmountPerColor} WUBRGC para {target.Name}"));
    }

    private void SpawnCard(GameState state, RefereeSpawnCardAction action, List<GameEvent> events)
    {
        if (Catalog is null || !Catalog.TryGetByName(action.CardName, out var def)) return;
        var card = state.CreateCardInstance(def, action.ControllerId, action.Destination);
        if (action.Destination == Zone.Battlefield)
        {
            card.HasSummoningSickness = CardFaceHelper.IsCreature(card) && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
            PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, 0, state);
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped));
        }
        events.Add(new RefereeOverrideAppliedEvent($"Sandbox: {def.Name} añadida a {action.Destination} ({state.GetPlayer(action.ControllerId).Name})"));
    }

    private static void UntapAll(GameState state, RefereeUntapAllAction action, List<GameEvent> events)
    {
        var affected = 0;
        foreach (var id in state.Battlefield)
        {
            var card = state.GetCard(id);
            if (card.ControllerId != action.TargetPlayerId) continue;
            if (card.IsTapped)
            {
                card.IsTapped = false;
                events.Add(new PermanentTappedEvent(id, false));
                affected++;
            }
            if (action.ClearSummoningSickness && card.HasSummoningSickness)
            {
                card.HasSummoningSickness = false;
                affected++;
            }
        }
        events.Add(new RefereeOverrideAppliedEvent($"Sandbox: enderezados/sin mareo para {state.GetPlayer(action.TargetPlayerId).Name} ({affected} cambios)"));
    }

    private static void SetAutoPass(GameState state, RefereeSetAutoPassAction action, List<GameEvent> events)
    {
        var target = state.GetPlayer(action.TargetPlayerId);
        target.AutoPassTurn = action.Enabled;
        events.Add(new AutoPassToggledEvent(target.PlayerId, action.Enabled));
        events.Add(new RefereeOverrideAppliedEvent($"Sandbox: Auto-Pass de {target.Name} = {(action.Enabled ? "ON" : "OFF")}"));
    }
}
