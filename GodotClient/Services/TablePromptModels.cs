using System;
using System.Collections.Generic;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Modelos de estado temporal para prompts multi-paso (casteo con modos/{X}, coste adicional y habilidades).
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

public sealed record PendingSpellCastPrompt(
    CardView Card,
    int? ChosenModeIndex = null,
    int? ChosenXValue = null,
    int? ChosenCostCardId = null,
    int DraftXValue = 0)
{
    public TargetKind EffectiveTargetKind =>
        ChosenModeIndex is int idx && idx >= 0 && idx < Card.AvailableModes.Count
            ? Card.AvailableModes[idx].RequiredTargetKind
            : Card.RequiredTargetKind;
}

public sealed record PromptOption(
    string Text,
    Func<PlayerAction?> Execute,
    bool Disabled = false,
    ManaColor? AccentMana = null);

public sealed record ActionPromptContent(
    string Title,
    IReadOnlyList<PromptOption> Options);
