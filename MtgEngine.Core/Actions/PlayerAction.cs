using System.Text.Json.Serialization;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Actions;

/// <summary>
/// Contrato base e inmutable para toda intención enviada por un jugador al motor.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(PassPriorityAction), "pass_priority")]
[JsonDerivedType(typeof(EndTurnAction), "end_turn")]
[JsonDerivedType(typeof(ConcedeAction), "concede")]
[JsonDerivedType(typeof(ToggleAutoPassTurnAction), "toggle_autopass")]
[JsonDerivedType(typeof(PlayLandAction), "play_land")]
[JsonDerivedType(typeof(TapPermanentForManaAction), "tap_mana")]
[JsonDerivedType(typeof(CastSpellAction), "cast_spell")]
[JsonDerivedType(typeof(ActivateAbilityAction), "activate_ability")]
[JsonDerivedType(typeof(ActivateHandAbilityAction), "activate_hand_ability")]
[JsonDerivedType(typeof(DeclareAttackersAction), "declare_attackers")]
[JsonDerivedType(typeof(DeclareBlockersAction), "declare_blockers")]
[JsonDerivedType(typeof(ChooseCommanderZoneReplacementAction), "choose_commander_zone")]
[JsonDerivedType(typeof(RefereeAdjustLifeAction), "ref_adjust_life")]
[JsonDerivedType(typeof(RefereeAdjustPermanentCounterAction), "ref_adjust_perm_counter")]
[JsonDerivedType(typeof(RefereeAdjustPoisonAction), "ref_adjust_poison")]
[JsonDerivedType(typeof(RefereeCreateTokenAction), "ref_create_token")]
[JsonDerivedType(typeof(RefereeMoveCardZoneAction), "ref_move_zone")]
[JsonDerivedType(typeof(RefereeAddManaAction), "ref_add_mana")]
[JsonDerivedType(typeof(RefereeSpawnCardAction), "ref_spawn_card")]
[JsonDerivedType(typeof(RefereeUntapAllAction), "ref_untap_all")]
[JsonDerivedType(typeof(RefereeSetAutoPassAction), "ref_set_autopass")]
[JsonDerivedType(typeof(TakeMulliganAction), "take_mulligan")]
[JsonDerivedType(typeof(KeepOpeningHandAction), "keep_opening_hand")]
[JsonDerivedType(typeof(UndoManaAction), "undo_mana")]
[JsonDerivedType(typeof(ResolveLibrarySearchAction), "resolve_library_search")]
[JsonDerivedType(typeof(ResolveCardChoiceAction), "resolve_card_choice")]
[JsonDerivedType(typeof(ResolveOptionChoiceAction), "resolve_option_choice")]
[JsonDerivedType(typeof(ResolveTargetChoiceAction), "resolve_target_choice")]
public abstract record PlayerAction(int PlayerId);

public sealed record PassPriorityAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record EndTurnAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record UndoManaAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record ConcedeAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record ToggleAutoPassTurnAction(int PlayerId, bool Enabled) : PlayerAction(PlayerId);

public sealed record PlayLandAction(
    int PlayerId,
    int CardInstanceId,
    bool PayLifeToEnterUntapped = false,
    bool PlayBackFace = false,
    int? CopyTargetPermanentId = null) : PlayerAction(PlayerId);

public sealed record TapPermanentForManaAction(
    int PlayerId,
    int PermanentId,
    ManaColor ManaChoice) : PlayerAction(PlayerId);

/// <summary>
/// Opción de lanzamiento unificada para costes alternativos o adicionales (Kicker, Overload, Flashback, Spectacle, Spree).
/// </summary>
public enum CastOptionKind
{
    Normal = 0,
    Kicker = 1,
    Overload = 2,
    Flashback = 3,
    Spectacle = 4,
    Spree = 5,
    Gift = 6,
    Escape = 7,
    Retrace = 8,
    Adventure = 9,
    RoomBackHalf = 10,
    ExplorationBroodship = 11,
    Alternative = 12,
    Harmonize = 13,
    BackFace = 14,
    Offspring = 15,
    Prototype = 16,
    Impending = 17,
    AsForetold = 18,
    OneWithMultiverse = 19
}

public sealed record CastSpellAction(
    int PlayerId,
    int CardInstanceId,
    IReadOnlyList<int>? TargetIds = null,
    IReadOnlyList<int>? SelectedModes = null,
    int XValue = 0,
    int? AdditionalCostCardId = null,
    CastOptionKind CastOption = CastOptionKind.Normal,
    int KickerCount = 0,
    IReadOnlyList<int>? ConvokeCreatureIds = null,
    int? GiftRecipientPlayerId = null,
    IReadOnlyList<int>? AdditionalCostCardIds = null,
    int? AlternativeCostCardId = null,
    IReadOnlyList<int>? AlternativeCostCardIds = null,
    bool AutoTap = false) : PlayerAction(PlayerId);

public sealed record ActivateAbilityAction(
    int PlayerId,
    int PermanentId,
    int AbilityIndex,
    IReadOnlyList<int>? TargetIds = null,
    ManaColor? ManaChoice = null,
    IReadOnlyList<int>? CostCardIds = null,
    int XValue = 0,
    IReadOnlyList<ManaColor>? ManaChoices = null) : PlayerAction(PlayerId);

public sealed record ActivateHandAbilityAction(
    int PlayerId,
    int CardInstanceId,
    int AbilityIndex,
    IReadOnlyList<int>? TargetIds = null) : PlayerAction(PlayerId);

public sealed record DeclareAttackersAction(
    int PlayerId,
    IReadOnlyDictionary<int, int> AttackerToDefenderMap,
    IReadOnlyDictionary<int, int>? AttackerToPlaneswalkerMap = null) : PlayerAction(PlayerId);

public sealed record DeclareBlockersAction(
    int PlayerId,
    IReadOnlyDictionary<int, int> BlockerToAttackerMap) : PlayerAction(PlayerId);

public sealed record ChooseCommanderZoneReplacementAction(
    int PlayerId,
    int CardInstanceId,
    bool MoveToCommandZone) : PlayerAction(PlayerId);

public sealed record RefereeAdjustLifeAction(
    int PlayerId,
    int TargetPlayerId,
    int Delta) : PlayerAction(PlayerId);

public sealed record RefereeAdjustPermanentCounterAction(
    int PlayerId,
    int PermanentId,
    CounterType CounterType,
    int Delta) : PlayerAction(PlayerId);

public sealed record RefereeAdjustPoisonAction(
    int PlayerId,
    int TargetPlayerId,
    int Delta) : PlayerAction(PlayerId);

public sealed record RefereeCreateTokenAction(
    int PlayerId,
    int ControllerId,
    string Name,
    int Power,
    int Toughness,
    IReadOnlyList<string>? Keywords = null) : PlayerAction(PlayerId);

public sealed record RefereeMoveCardZoneAction(
    int PlayerId,
    int CardInstanceId,
    Zone Destination) : PlayerAction(PlayerId);

public sealed record RefereeAddManaAction(
    int PlayerId,
    int TargetPlayerId,
    int AmountPerColor) : PlayerAction(PlayerId);

public sealed record RefereeSpawnCardAction(
    int PlayerId,
    int ControllerId,
    string CardName,
    Zone Destination) : PlayerAction(PlayerId);

public sealed record RefereeUntapAllAction(
    int PlayerId,
    int TargetPlayerId,
    bool ClearSummoningSickness = true) : PlayerAction(PlayerId);

public sealed record RefereeSetAutoPassAction(
    int PlayerId,
    int TargetPlayerId,
    bool Enabled) : PlayerAction(PlayerId);

public sealed record TakeMulliganAction(int PlayerId) : PlayerAction(PlayerId);

public sealed record KeepOpeningHandAction(
    int PlayerId,
    IReadOnlyList<int> BottomCardInstanceIds) : PlayerAction(PlayerId);

public sealed record ResolveLibrarySearchAction(
    int PlayerId,
    int SearchId,
    IReadOnlyList<int> SelectedCardIds,
    bool PayLifeForShocklands = false) : PlayerAction(PlayerId);

public sealed record ResolveCardChoiceAction(
    int PlayerId,
    int ChoiceId,
    IReadOnlyList<int> SelectedCardIds) : PlayerAction(PlayerId);

public sealed record ResolveOptionChoiceAction(
    int PlayerId,
    int ChoiceId,
    int SelectedOptionIndex) : PlayerAction(PlayerId);

public sealed record ResolveTargetChoiceAction(
    int PlayerId,
    int ChoiceId,
    int? TargetId,
    bool TargetIsPlayer) : PlayerAction(PlayerId);
