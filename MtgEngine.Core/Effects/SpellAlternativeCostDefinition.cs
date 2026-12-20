namespace MtgEngine.Core.Effects;

public enum SpellAlternativeCostCardPaymentKind
{
    None = 0,
    ExileFromHand = 1,
    SacrificeCreature = 2,
    ReturnToHand = 3
}

/// <summary>
/// Coste alternativo declarativo: sustituye el coste de maná impreso y conserva los impuestos/reglas adicionales.
/// </summary>
public sealed record SpellAlternativeCostDefinition(
    string ManaCost,
    int LifeCost = 0,
    SpellAlternativeCostCardPaymentKind CardPaymentKind = SpellAlternativeCostCardPaymentKind.None,
    string? RequiredCardColor = null,
    string? RequiredPermanentSubtype = null,
    bool RequiresControlledCommander = false,
    bool OpponentTurnOnly = false,
    int RequiredCardCount = 1,
    string? RequiredCardSubtype = null,
    int MinimumOpponentSpellsCastThisTurn = 0,
    int MinimumCreaturesOnBattlefield = 0);