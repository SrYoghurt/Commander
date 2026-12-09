using System.IO.Compression;
using GameLauncher.Core;

namespace GameLauncher.Tests;

public sealed class GameInstallServiceTests
{
    private static readonly Uri ManifestUri = new("https://updates.example.test/manifest.json");

    [Fact]
    public async Task P26_ValidArchive_ReplacesInstallAndWritesVersion()
    {
        using var temp = new TemporaryDirectory();
        var installPath = Path.Combine(temp.Path, "Game");
        Directory.CreateDirectory(installPath);
        await File.WriteAllTextAsync(Path.Combine(installPath, "old.txt"), "old");
        var packagePath = Path.Combine(temp.Path, "release.zip");
        CreateZip(packagePath, ("Salen_Mesitas/Salen_Mesitas.exe", "new game"), ("Salen_Mesitas/Data/decks/test.txt", "deck"));
        var manifest = CreateManifest("Salen_Mesitas");

        await new GameInstallService().InstallAsync(packagePath, installPath, manifest, "Salen_Mesitas.exe", ManifestUri);

        Assert.Equal("new game", await File.ReadAllTextAsync(Path.Combine(installPath, "Salen_Mesitas.exe")));
        Assert.Equal("deck", await File.ReadAllTextAsync(Path.Combine(installPath, "Data", "decks", "test.txt")));
        Assert.Equal("0.1.0", await File.ReadAllTextAsync(Path.Combine(installPath, ".launcher-version")));
        Assert.False(File.Exists(Path.Combine(installPath, "old.txt")));
    }

    [Fact]
    public async Task P26_ZipSlipArchive_IsRejectedAndExistingInstallRemains()
    {
        using var temp = new TemporaryDirectory();
        var installPath = Path.Combine(temp.Path, "Game");
        Directory.CreateDirectory(installPath);
        await File.WriteAllTextAsync(Path.Combine(installPath, "keep.txt"), "keep");
        var packagePath = Path.Combine(temp.Path, "malicious.zip");
        CreateZip(packagePath, ("../escaped.txt", "no"), ("Salen_Mesitas.exe", "game"));

        await Assert.ThrowsAsync<InvalidDataException>(() => new GameInstallService().InstallAsync(
            packagePath, installPath, CreateManifest(), "Salen_Mesitas.exe", ManifestUri));

        Assert.Equal("keep", await File.ReadAllTextAsync(Path.Combine(installPath, "keep.txt")));
        Assert.False(File.Exists(Path.Combine(temp.Path, "escaped.txt")));
    }

    [Fact]
    public async Task P26_ArchiveWithoutExpectedExecutable_IsRejectedWithoutReplacingInstall()
    {
        using var temp = new TemporaryDirectory();
        var installPath = Path.Combine(temp.Path, "Game");
        Directory.CreateDirectory(installPath);
        await File.WriteAllTextAsync(Path.Combine(installPath, "keep.txt"), "keep");
        var packagePath = Path.Combine(temp.Path, "incomplete.zip");
        CreateZip(packagePath, ("readme.txt", "not a game"));

        await Assert.ThrowsAsync<InvalidDataException>(() => new GameInstallService().InstallAsync(
            packagePath, installPath, CreateManifest(), "Salen_Mesitas.exe", ManifestUri));

        Assert.Equal("keep", await File.ReadAllTextAsync(Path.Combine(installPath, "keep.txt")));
    }

    private static ReleaseManifest CreateManifest(string? archiveRoot = null) => new()
    {
        Version = "0.1.0",
        PackageUrl = "https://downloads.example.test/game.zip",
        Sha256 = new string('a', 64),
        ArchiveRoot = archiveRoot
    };

    private static void CreateZip(string path, params (string Name, string Content)[] files)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var file in files)
        {
            using var entry = archive.CreateEntry(file.Name).Open();
            using var writer = new StreamWriter(entry);
            writer.Write(file.Content);
        }
    }
}