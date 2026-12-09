using System.Text.Json;

namespace GameLauncher.Core;

public sealed record LauncherSettings
{
    public const string DefaultManifestUrl = "https://github.com/SrYoghurt/Commander/releases/latest/download/manifest.json";

    public string ManifestUrl { get; init; } = DefaultManifestUrl;
}

public static class LauncherSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static LauncherSettings Load(string path)
    {
        if (!File.Exists(path))
            return new LauncherSettings();

        return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(path))
            ?? throw new InvalidDataException("El archivo de configuración del launcher no es válido.");
    }

    public static void Save(string path, LauncherSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}