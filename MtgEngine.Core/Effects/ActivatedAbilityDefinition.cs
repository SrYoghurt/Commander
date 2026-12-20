using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Define el coste, restricciones y resolución de una habilidad activada en mesa.
/// </summary>
public sealed record ActivatedAbilityDefinition(
    int Index,
    string Label,
    string ManaCost = "",
    bool RequiresTap = false,
    bool SacrificeSelf = false,
    int LifeCost = 0,
    int LoyaltyDelta = 0,
    bool SorcerySpeedOnly = false,
    bool IsManaAbility = false,
    bool RequiresManaColorChoice = false,
    bool CannotTargetSelf = false,
    int DiscardFromHandCount = 0,
    bool DiscardLandOnly = false,
    string? SacrificeControlledType = null,
    bool SacrificeCannotBeSelf = false,
    bool OncePerTurn = false,
    bool ExileSelf = false,
    bool IsVariableLoyaltyX = false,
    TargetKind TargetKind = TargetKind.None,
    Func<GameState, CardInstance, string?>? ExtraValidator = null,
    Action<GameState, StackItem, ManaColor?, List<GameEvent>>? Resolve = null,
    bool IsGrantedFoodAbility = false,
    int SacrificeControlledCount = 1,
    bool ForageCost = false,
    Func<GameState, CardInstance, int>? ManaChoiceCount = null,
    Action<GameState, StackItem, IReadOnlyList<ManaColor>, List<GameEvent>>? ResolveManaChoices = null,
    CounterType? CounterCostType = null,
    int CounterCostAmount = 0,
    bool ReturnSelfToHand = false,
    bool TapControlledCreatureCost = false,
    string? TapControlledTypeCost = null,
    int TapControlledTypeCount = 1,
    string[]? ExileFromOwnGraveyardTypes = null,
    bool SacrificeCountEqualsX = false,
    int ExileFromOwnGraveyardCount = 1);
