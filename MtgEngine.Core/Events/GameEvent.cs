using System.Text.Json.Serialization;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Events;

/// <summary>
/// Evento atómico e inmutable emitido por el motor tras ejecutar una acción válida.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(TurnStartedEvent), "turn_started")]
[JsonDerivedType(typeof(PhaseChangedEvent), "phase_changed")]
[JsonDerivedType(typeof(PriorityChangedEvent), "priority_changed")]
[JsonDerivedType(typeof(AutoPassToggledEvent), "autopass_toggled")]
[JsonDerivedType(typeof(CardDrawnEvent), "card_drawn")]
[JsonDerivedType(typeof(ZoneChangedEvent), "zone_changed")]
[JsonDerivedType(typeof(PermanentTappedEvent), "permanent_tapped")]
[JsonDerivedType(typeof(PermanentControlChangedEvent), "permanent_control_changed")]
[JsonDerivedType(typeof(ManaAddedEvent), "mana_added")]
[JsonDerivedType(typeof(SpellPutOnStackEvent), "spell_on_stack")]
[JsonDerivedType(typeof(PermanentEnteredBattlefieldEvent), "permanent_entered")]
[JsonDerivedType(typeof(StackItemResolvedEvent), "stack_resolved")]
[JsonDerivedType(typeof(AttackersDeclaredEvent), "attackers_declared")]
[JsonDerivedType(typeof(BlockersDeclaredEvent), "blockers_declared")]
[JsonDerivedType(typeof(DamageDealtEvent), "damage_dealt")]
[JsonDerivedType(typeof(LifeChangedEvent), "life_changed")]
[JsonDerivedType(typeof(PlayerLostEvent), "player_lost")]
[JsonDerivedType(typeof(CommanderReplacementChoiceRequestedEvent), "commander_choice_requested")]
[JsonDerivedType(typeof(RefereeOverrideAppliedEvent), "referee_override")]
[JsonDerivedType(typeof(MulliganPhaseStartedEvent), "mulligan_started")]
[JsonDerivedType(typeof(MulliganTakenEvent), "mulligan_taken")]
[JsonDerivedType(typeof(OpeningHandKeptEvent), "opening_hand_kept")]
[JsonDerivedType(typeof(AbilityActivatedEvent), "ability_activated")]
[JsonDerivedType(typeof(TriggerPutOnStackEvent), "trigger_on_stack")]
[JsonDerivedType(typeof(PermanentSacrificedEvent), "permanent_sacrificed")]
[JsonDerivedType(typeof(EquipmentAttachedEvent), "equipment_attached")]
[JsonDerivedType(typeof(PermanentTransformedEvent), "permanent_transformed")]
[JsonDerivedType(typeof(ManaUndoneEvent), "mana_undone")]
[JsonDerivedType(typeof(LibrarySearchRequestedEvent), "library_search_requested")]
[JsonDerivedType(typeof(LibrarySearchResolvedEvent), "library_search_resolved")]
[JsonDerivedType(typeof(SpellCounteredEvent), "spell_countered")]
[JsonDerivedType(typeof(CountersAddedEvent), "counters_added")]
[JsonDerivedType(typeof(EmblemCreatedEvent), "emblem_created")]
[JsonDerivedType(typeof(CardsRevealedEvent), "cards_revealed")]
[JsonDerivedType(typeof(LandPlayedFromExileEvent), "land_played_from_exile")]
[JsonDerivedType(typeof(ManaExpendedEvent), "mana_expended")]
[JsonDerivedType(typeof(SpellFizzledEvent), "spell_fizzled")]
public abstract record GameEvent;

public sealed record TurnStartedEvent(int TurnNumber, int ActivePlayerId) : GameEvent;

public sealed record PhaseChangedEvent(TurnPhase Phase, TurnStep Step) : GameEvent;

public sealed record PriorityChangedEvent(int PlayerId) : GameEvent;

public sealed record AutoPassToggledEvent(int PlayerId, bool Enabled) : GameEvent;

public sealed record CardDrawnEvent(int PlayerId, int CardInstanceId) : GameEvent;

public sealed record ZoneChangedEvent(int CardInstanceId, Zone FromZone, Zone ToZone) : GameEvent;

public sealed record PermanentTappedEvent(int PermanentId, bool IsTapped) : GameEvent;

public sealed record PermanentControlChangedEvent(int PermanentId, int OldControllerId, int NewControllerId) : GameEvent;

public sealed record ManaAddedEvent(int PlayerId, ManaColor Color, int Amount) : GameEvent;

public sealed record SpellPutOnStackEvent(
    int StackItemId,
    int CardInstanceId,
    int ControllerId,
    IReadOnlyList<int> TargetIds,
    Zone FromZone = Zone.Hand,
    bool NoManaSpent = false) : GameEvent;

public sealed record PermanentEnteredBattlefieldEvent(
    int PermanentId,
    string CardName,
    int ControllerId,
    bool Tapped,
    bool PlayedAsLand = false) : GameEvent;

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

public sealed record RefereeOverrideAppliedEvent(string Description) : GameEvent;

public sealed record MulliganPhaseStartedEvent() : GameEvent;

public sealed record MulliganTakenEvent(int PlayerId, int MulliganCount, bool IsFreeMulligan) : GameEvent;

public sealed record OpeningHandKeptEvent(int PlayerId, int BottomedCardsCount) : GameEvent;

public sealed record AbilityActivatedEvent(
    int StackItemId,
    int SourceInstanceId,
    int ControllerId,
    string AbilityLabel,
    IReadOnlyList<int> TargetIds) : GameEvent;

public sealed record TriggerPutOnStackEvent(
    int StackItemId,
    int SourceInstanceId,
    int ControllerId,
    string TriggerLabel) : GameEvent;

public sealed record PermanentSacrificedEvent(
    int PermanentId,
    int ControllerId,
    string CardName,
    bool WasLand,
    bool WasFood = false,
    int BatchId = 0) : GameEvent;

public sealed record EquipmentAttachedEvent(
    int EquipmentId,
    int TargetCreatureId) : GameEvent;

public sealed record PermanentTransformedEvent(
    int PermanentId,
    string NewName) : GameEvent;

public sealed record ManaUndoneEvent(int PlayerId) : GameEvent;

public sealed record LibrarySearchRequestedEvent(
    int PlayerId,
    int SearchId,
    string SourceName,
    int MaxSelect) : GameEvent;

public sealed record LibrarySearchResolvedEvent(
    int PlayerId,
    int SearchId,
    int SelectedCount) : GameEvent;

public sealed record SpellCounteredEvent(
    int CounteredStackItemId,
    int CounteredByControllerId) : GameEvent;

public sealed record CountersAddedEvent(
    int TargetPermanentId,
    int ControllerId,
    CounterType CounterType,
    int Amount) : GameEvent;

public sealed record EmblemCreatedEvent(
    int EmblemId,
    int ControllerId,
    string SourceName,
    string Text) : GameEvent;

public sealed record CardsRevealedEvent(
    int PlayerId,
    IReadOnlyList<int> CardInstanceIds,
    IReadOnlyList<string> CardNames) : GameEvent;

public sealed record LandPlayedFromExileEvent(int PlayerId, int CardInstanceId) : GameEvent;

public sealed record ManaExpendedEvent(int PlayerId, int PreviousTotal, int NewTotal) : GameEvent;

public sealed record SpellFizzledEvent(int StackItemId, int SourceInstanceId, string CardName) : GameEvent;
