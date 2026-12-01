namespace MtgEngine.Core.Lobby;

/// <summary>
/// Versión de protocolo de red y evaluación de compatibilidad de catálogo entre Host y clientes.
/// </summary>
public static class MatchProtocolInfo
{
    public const string CurrentProtocolVersion = "1.1";

    public static (bool IsCompatible, string Warning) EvaluateCompatibility(
        string hostProtocolVersion,
        string hostCatalogFingerprint,
        string clientProtocolVersion,
        string clientCatalogFingerprint)
    {
        if (!string.IsNullOrWhiteSpace(hostProtocolVersion)
            && !string.IsNullOrWhiteSpace(clientProtocolVersion)
            && !hostProtocolVersion.Equals(clientProtocolVersion, StringComparison.OrdinalIgnoreCase))
        {
            return (false, $"Versión distinta (Host v{hostProtocolVersion} vs v{clientProtocolVersion})");
        }

        if (HasRealFingerprint(hostCatalogFingerprint)
            && HasRealFingerprint(clientCatalogFingerprint)
            && !hostCatalogFingerprint.Equals(clientCatalogFingerprint, StringComparison.OrdinalIgnoreCase))
        {
            return (false, $"Catálogo distinto (Host {hostCatalogFingerprint} vs {clientCatalogFingerprint})");
        }

        return (true, string.Empty);
    }

    private static bool HasRealFingerprint(string fingerprint) =>
        !string.IsNullOrWhiteSpace(fingerprint)
        && !fingerprint.Equals("empty", StringComparison.OrdinalIgnoreCase);
}
