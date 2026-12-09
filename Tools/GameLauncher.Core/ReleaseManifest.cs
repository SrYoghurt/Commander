using System.Text.Json.Serialization;

namespace GameLauncher.Core;

public sealed record ReleaseManifest
{
    [JsonPropertyName("version")]
    public required string Version { get; init; }

    [JsonPropertyName("packageUrl")]
    public required string PackageUrl { get; init; }

    [JsonPropertyName("sha256")]
    public required string Sha256 { get; init; }

    [JsonPropertyName("archiveRoot")]
    public string? ArchiveRoot { get; init; }

    [JsonPropertyName("releaseNotes")]
    public string? ReleaseNotes { get; init; }
}