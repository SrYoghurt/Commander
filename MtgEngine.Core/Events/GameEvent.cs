using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Events;

/// <summary>
/// Evento atómico e inmutable emitido por el motor tras ejecutar una acción válida.
/// </summary>
public abstract record GameEvent;

public sealed record TurnStartedEvent(int TurnNumber, int ActivePlayerId) : GameEvent;

public sealed record PhaseChangedEvent(TurnPhase Phase, TurnStep Step) : GameEvent;

public sealed record PriorityChangedEvent(int PlayerId) : GameEvent;

public sealed record AutoPassToggledEvent(int PlayerId, bool Enabled) : GameEvent;

public sealed record CardDrawnEvent(int PlayerId, int CardInstanceId) : GameEvent;

public sealed record ZoneChangedEvent(int CardInstanceId, Zone FromZone, Zone ToZone) : GameEvent;

public sealed record PermanentTappedEvent(int PermanentId, bool IsTapped) : GameEvent;

public sealed record ManaAddedEvent(int PlayerId, ManaColor Color, int Amount) : GameEvent;

public sealed record SpellPutOnStackEvent(
    int StackItemId,
    int CardInstanceId,
    int ControllerId,
    IReadOnlyList<int> TargetIds) : GameEvent;

public sealed record PermanentEnteredBattlefieldEvent(
    int PermanentId,
    string CardName,
    int ControllerId,
    bool Tapped) : GameEvent;

public sealed record StackItemResolvedEvent(int StackItemId, int SourceInstanceId) : GameEvent;

public sealed record AttackersDeclaredEvent(
    int ActivePlayerId,
    IReadOnlyDictionary<int, int> AttackerToDefenderMap) : GameEvent;

public sealed record BlockersDeclaredEvent(
    int DefendingPlayerId,
    IReadOnlyDictionary<int, int> BlockerToAttackerMap) : GameEvent;

public sealed record DamageDealtEvent(
    int SourceId,
    int TargetId,
    int Amount,
    bool IsCombatDamage,
    bool IsCommanderDamage) : GameEvent;

public sealed record LifeChangedEvent(int PlayerId, int OldLife, int NewLife) : GameEvent;

public sealed record PlayerLostEvent(int PlayerId, string Reason) : GameEvent;

public sealed record CommanderReplacementChoiceRequestedEvent(
    int PlayerId,
    int CardInstanceId,
    Zone FromZone) : GameEvent;
