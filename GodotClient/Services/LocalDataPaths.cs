using System;
using System.IO;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Resuelve las rutas locales de mazos (Data/decks) y caché de Scryfall (Data/cache).
/// </summary>
public sealed class LocalDataPaths
{
    public LocalDataPaths(string? explicitDataRoot = null)
    {
        DataRoot = string.IsNullOrWhiteSpace(explicitDataRoot)
            ? DiscoverDataRoot()
            : Path.GetFullPath(explicitDataRoot);
    }

    public string DataRoot { get; }
    public string DecksDirectory => Path.Combine(DataRoot, "decks");
    public string CacheDirectory => Path.Combine(DataRoot, "cache");
    public string CardsPoolPath => Path.Combine(CacheDirectory, "cards_pool.json");
    public string CardScriptsPath => Path.Combine(CacheDirectory, "card_scripts.json");

    /// <summary>
    /// Convierte una ruta relativa de cards_pool.json en ruta absoluta dentro de Data/cache/.
    /// </summary>
    public string ResolveCacheImagePath(string relativeImagePath)
    {
        if (string.IsNullOrWhiteSpace(relativeImagePath))
        {
            return string.Empty;
        }

        var normalized = relativeImagePath.Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(CacheDirectory, normalized);
    }

    private static string DiscoverDataRoot()
    {
        var isEditor = OS.HasFeature("editor");
        var executableDir = Path.GetDirectoryName(OS.GetExecutablePath()) ?? string.Empty;
        var candidates = isEditor
            ? new[]
            {
                ProjectSettings.GlobalizePath("res://../Data"),
                Path.Combine(Directory.GetCurrentDirectory(), "Data"),
                executableDir,
                AppContext.BaseDirectory
            }
            : new[]
            {
                Path.Combine(executableDir, "Data"),
                executableDir,
                AppContext.BaseDirectory,
                Path.Combine(Directory.GetCurrentDirectory(), "Data")
            };

        foreach (var candidate in candidates)
        {
            var found = SearchUpwardsForData(candidate);
            if (found is not null)
            {
                return found;
            }
        }

        return isEditor
            ? Path.GetFullPath(ProjectSettings.GlobalizePath("res://../Data"))
            : Path.Combine(string.IsNullOrWhiteSpace(executableDir) ? AppContext.BaseDirectory : executableDir, "Data");
    }

    private static string? SearchUpwardsForData(string startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath) || startPath.Contains("://", StringComparison.Ordinal))
        {
            return null;
        }

        var current = new DirectoryInfo(Path.GetFullPath(startPath));
        for (var depth = 0; depth < 6 && current is not null; depth++)
        {
            if (current.Name.Equals("Data", StringComparison.OrdinalIgnoreCase) && current.Exists)
            {
                return current.FullName;
            }

            var nestedData = Path.Combine(current.FullName, "Data");
            if (Directory.Exists(nestedData))
            {
                return nestedData;
            }

            current = current.Parent;
        }

        return null;
    }
}
