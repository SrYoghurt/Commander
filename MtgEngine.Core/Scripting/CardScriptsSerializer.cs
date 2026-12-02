using System.Text.Json;
using System.Text.Json.Serialization;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Serializa y carga scripts declarativos de cartas compilados (Data/cache/card_scripts.json).
/// </summary>
public static class CardScriptsSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task SaveAsync(
        string filePath,
        IReadOnlyList<CompiledCardScript> scripts,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(scripts);

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, scripts, JsonOptions, cancellationToken);
    }

    public static async Task<IReadOnlyList<CompiledCardScript>> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath)) return [];

        await using var stream = File.OpenRead(filePath);
        var loaded = await JsonSerializer.DeserializeAsync<List<CompiledCardScript>>(stream, JsonOptions, cancellationToken);
        return loaded ?? [];
    }

    public static string Serialize(IReadOnlyList<CompiledCardScript> scripts) =>
        JsonSerializer.Serialize(scripts, JsonOptions);

    public static IReadOnlyList<CompiledCardScript> Deserialize(string json) =>
        JsonSerializer.Deserialize<List<CompiledCardScript>>(json, JsonOptions) ?? [];
}
