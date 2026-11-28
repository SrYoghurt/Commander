using System.Text.Json;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Serializa y carga el catálogo local filtrado de cartas (cards_pool.json).
/// </summary>
public static class CardsPoolSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    /// <summary>
    /// Guarda la lista de definiciones de cartas en formato JSON legible.
    /// </summary>
    public static async Task SaveAsync(
        string filePath,
        IReadOnlyList<CardDefinition> cards,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(cards);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, cards, JsonOptions, cancellationToken);
    }

    /// <summary>
    /// Carga la lista de definiciones de cartas desde un archivo JSON local.
    /// </summary>
    public static async Task<IReadOnlyList<CardDefinition>> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(filePath);
        var cards = await JsonSerializer.DeserializeAsync<List<CardDefinition>>(stream, JsonOptions, cancellationToken);
        return cards ?? [];
    }
}
