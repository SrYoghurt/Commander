using MtgEngine.Core.Effects;

namespace MtgEngine.Core.State;

/// <summary>
/// Efecto autoritativo que se aplica al objetivo seleccionado en una elección de objetivo pendiente.
/// </summary>
public enum TargetChoiceEffectKind
{
    ExilePlayerGraveyard,
    DealDamage
}

/// <summary>
/// Decisión pendiente de elegir un jugador o criatura objetivo al resolver un disparador (Host-autoritativo).
/// Mantiene IDs de jugadores y cartas separados para evitar colisiones.
/// </summary>
public sealed record PendingTargetChoice(
    int ChoiceId,
    int PlayerId,
    int SourceInstanceId,
    string SourceName,
    string PromptText,
    TargetKind TargetKind,
    TargetChoiceEffectKind EffectKind,
    int Amount,
    bool IsOptional,
    IReadOnlyList<int> EligiblePlayerIds,
    IReadOnlyList<int> EligibleCardIds);
