using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Persiste y ordena los mazos favoritos del Lobby en <c>user://favorite_decks.json</c>.
/// </summary>
public static class FavoriteDecksService
{
    public const string FavoritesFileName = "favorite_decks.json";
    public const string FavoritePrefix = "★ ";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string GetDefaultPath() =>
        ProjectSettings.GlobalizePath($"user://{FavoritesFileName}");

    public static HashSet<string> LoadFromPath(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return CreateEmptySet();

            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<List<string>>(json, JsonOptions);
            return NormalizeSet(parsed);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return CreateEmptySet();
        }
    }

    public static void SaveToPath(string path, IEnumerable<string> favorites)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

        var sorted = NormalizeSet(favorites)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        File.WriteAllText(path, JsonSerializer.Serialize(sorted, JsonOptions));
    }

    public static (HashSet<string> Updated, bool IsNowFavorite) ToggleFavorite(
        IReadOnlySet<string> current,
        string deckFileName)
    {
        var updated = NormalizeSet(current);
        var normalized = deckFileName?.Trim();
        if (string.IsNullOrWhiteSpace(normalized)) return (updated, false);

        if (updated.Remove(normalized)) return (updated, false);
        updated.Add(normalized);
        return (updated, true);
    }

    public static IReadOnlyList<string> OrderDecksWithFavoritesFirst(
        IReadOnlyList<string> deckFiles,
        IReadOnlySet<string> favorites)
    {
        if (deckFiles.Count == 0) return [];

        return deckFiles
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .OrderByDescending(name => favorites.Contains(name))
            .ThenBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string FormatOptionLabel(string deckFileName, bool isFavorite) =>
        isFavorite ? $"{FavoritePrefix}{deckFileName}" : deckFileName;

    public static (int Index, bool PreviousFound) ResolveSelectedIndex(
        IReadOnlyList<string> orderedDecks,
        string? previousDeck)
    {
        if (orderedDecks.Count == 0) return (-1, previousDeck is null);
        if (string.IsNullOrWhiteSpace(previousDeck)) return (0, true);

        for (var i = 0; i < orderedDecks.Count; i++)
        {
            if (orderedDecks[i].Equals(previousDeck, StringComparison.OrdinalIgnoreCase))
                return (i, true);
        }

        return (0, false);
    }

    private static HashSet<string> CreateEmptySet() => new(StringComparer.OrdinalIgnoreCase);

    private static HashSet<string> NormalizeSet(IEnumerable<string>? items)
    {
        var set = CreateEmptySet();
        if (items is null) return set;

        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item)) set.Add(item.Trim());
        }

        return set;
    }
}
