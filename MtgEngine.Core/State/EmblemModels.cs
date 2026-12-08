namespace MtgEngine.Core.State;

/// <summary>
/// Tipos de emblemas soportados en la zona de mando (CR 114).
/// </summary>
public enum EmblemKind
{
    ChandraUpkeepDamage,
    NissaLandfallDraw,
    ObNixilisDrawLoseLife,
    WrennNoMaxHandSize
}

/// <summary>
/// Emblema inmutable activo en la zona de mando (CR 114), clonable en snapshots de Undo.
/// </summary>
public sealed record EmblemState(
    int EmblemId,
    int ControllerId,
    EmblemKind Kind,
    string SourceName,
    string Text);
