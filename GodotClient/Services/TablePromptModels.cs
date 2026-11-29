using System.Collections.Generic;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Modelos de estado temporal para prompts multi-paso (descarte como coste y habilidades desde mano).
/// </summary>
public sealed record PendingAbilityTargetPrompt(
    CardView Card,
    ActivatedAbilityView Ability,
    bool IsHandAbility,
    int[]? CostCardIds = null);

public sealed record PendingAbilityDiscardPrompt(
    CardView Card,
    ActivatedAbilityView Ability,
    List<int> ChosenCardIds);
