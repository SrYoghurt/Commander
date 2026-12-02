using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Paso atómico declarativo traducido desde un script de carta (ej. Forge SP$/AB$/DB$).
/// </summary>
public sealed record ScriptStep
{
    public required ScriptVerb Verb { get; init; }
    public TargetKind TargetKind { get; init; } = TargetKind.None;
    public string TargetPrompt { get; init; } = string.Empty;
    public int Amount { get; init; } = 1;
    public ScriptDynamicAmount DynamicAmount { get; init; } = ScriptDynamicAmount.Fixed;
    public string DynamicSubtype { get; init; } = string.Empty;
    public int PowerDelta { get; init; }
    public int ToughnessDelta { get; init; }
    public int MinToughnessFilter { get; init; }
    public IReadOnlyList<string> Keywords { get; init; } = [];
    public CounterType CounterType { get; init; } = CounterType.PlusOnePlusOne;
    public ScriptPermanentFilter PermanentFilter { get; init; } = ScriptPermanentFilter.Any;
    public bool TargetSelf { get; init; }
    public bool TargetTriggeredObject { get; init; }
    public bool TargetTriggeredPlayer { get; init; }
    public bool EntersTapped { get; init; }
    public bool UntapOnGainControl { get; init; }
    public bool LoseControlAtEndOfTurn { get; init; }
    public string TokenName { get; init; } = string.Empty;
    public string TokenTypeLine { get; init; } = "Creature Token";
    public LibrarySearchFilterKind SearchFilterKind { get; init; } = LibrarySearchFilterKind.AnyCard;
    public LibrarySearchDestination SearchDestination { get; init; } = LibrarySearchDestination.Hand;
    public IReadOnlyList<string> SearchSubtypes { get; init; } = [];
    public int SearchMaxNumericValue { get; init; }
    public int SearchMaxSelect { get; init; } = 1;
    public bool SearchRequireDifferentNames { get; init; }
    public ManaColor ManaColor { get; init; } = ManaColor.Colorless;
    public bool AffectsEachOpponent { get; init; }
    public bool AffectsAllPlayers { get; init; }
    public IReadOnlyList<ScriptStep> SubSteps { get; init; } = [];
}

/// <summary>
/// Modo seleccionable dentro de un hechizo modal (Forge SP$ Charm).
/// </summary>
public sealed record CompiledSpellMode
{
    public required string Label { get; init; }
    public TargetKind TargetKind { get; init; } = TargetKind.None;
    public string TargetPrompt { get; init; } = string.Empty;
    public IReadOnlyList<ScriptStep> Steps { get; init; } = [];
}

/// <summary>
/// Habilidad activada compilada desde script declarativo.
/// </summary>
public sealed record CompiledActivatedAbility
{
    public required string Label { get; init; }
    public string ManaCost { get; init; } = string.Empty;
    public bool RequiresTap { get; init; }
    public bool SacrificeSelf { get; init; }
    public int LifeCost { get; init; }
    public int LoyaltyDelta { get; init; }
    public bool SorcerySpeedOnly { get; init; }
    public bool OncePerTurn { get; init; }
    public int DiscardFromHandCount { get; init; }
    public bool DiscardLandOnly { get; init; }
    public string? SacrificeControlledType { get; init; }
    public bool SacrificeCannotBeSelf { get; init; }
    public bool ExileSelf { get; init; }
    public bool IsManaAbility { get; init; }
    public TargetKind TargetKind { get; init; } = TargetKind.None;
    public IReadOnlyList<ScriptStep> Steps { get; init; } = [];
}

/// <summary>
/// Disparador automático compilado desde script declarativo.
/// </summary>
public sealed record CompiledTrigger
{
    public required string TriggerKey { get; init; }
    public required TriggerKind Kind { get; init; }
    public required string Label { get; init; }
    public bool SelfOnly { get; init; } = true;
    public bool OwnLandOnly { get; init; }
    public bool OwnInstantOrSorceryOnly { get; init; }
    public TriggerPlayerScope PlayerScope { get; init; } = TriggerPlayerScope.Any;
    public TriggerCardFilter CardFilter { get; init; } = TriggerCardFilter.Any;
    public string FilterSubtype { get; init; } = string.Empty;
    public bool RequiresRedSource { get; init; }
    public bool RequiresRedPermanentControlled { get; init; }
    public bool RequiresYourTurn { get; init; }
    public bool RequiresCombatDamage { get; init; }
    public bool RequiresExactLifeLossOne { get; init; }
    public int ExactSpellCountThisTurn { get; init; }
    public IReadOnlyList<ScriptStep> Steps { get; init; } = [];
}

/// <summary>
/// Definición declarativa compilada de una carta (hechizo, modos, habilidades activadas y triggers).
/// </summary>
public sealed record CompiledCardScript
{
    public required string CardName { get; init; }
    public IReadOnlyList<ScriptStep> SpellSteps { get; init; } = [];
    public IReadOnlyList<CompiledSpellMode> SpellModes { get; init; } = [];
    public IReadOnlyList<CompiledActivatedAbility> ActivatedAbilities { get; init; } = [];
    public IReadOnlyList<CompiledTrigger> Triggers { get; init; } = [];

    public bool HasAnyBehavior =>
        SpellSteps.Count > 0 || SpellModes.Count > 0 || ActivatedAbilities.Count > 0 || Triggers.Count > 0;
}
