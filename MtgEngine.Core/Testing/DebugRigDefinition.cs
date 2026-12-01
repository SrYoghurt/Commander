namespace MtgEngine.Core.Testing;

/// <summary>
/// Metadatos descriptivos de un escenario determinista de prueba (Debug Rig).
/// </summary>
public sealed record DebugRigDefinition(
    string Id,
    string DisplayName,
    string Description,
    int PlayerCount);
