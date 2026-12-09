using GameLauncher.Core;

namespace GameLauncher.Tests;

public sealed class ReleaseManifestTests
{
    private static readonly Uri ManifestUri = new("https://updates.example.test/manifest.json");

    [Fact]
    public void P26_ValidManifest_ParsesNumericVersionAndArchiveRoot()
    {
        var manifest = new ReleaseManifest
        {
            Version = "0.1.2",
            PackageUrl = "https://downloads.example.test/game.zip",
            Sha256 = new string('a', 64),
            ArchiveRoot = "Salen_Mesitas",
            ReleaseNotes = "Mejoras"
        };

        var version = ReleaseManifestValidator.Validate(manifest, ManifestUri);

        Assert.Equal(new Version(0, 1, 2), version);
    }

    [Theory]
    [InlineData("http://updates.example.test/manifest.json", "https://downloads.example.test/game.zip", "0.1.0", "Salen_Mesitas")]
    [InlineData("https://updates.example.test/manifest.json", "http://downloads.example.test/game.zip", "0.1.0", "Salen_Mesitas")]
    [InlineData("https://updates.example.test/manifest.json", "https://downloads.example.test/game.zip", "v0.1.0", "Salen_Mesitas")]
    [InlineData("https://updates.example.test/manifest.json", "https://downloads.example.test/game.zip", "0.1.0", "../outside")]
    public void P26_InvalidUrlsVersionsOrArchiveRoots_AreRejected(string manifestUrl, string packageUrl, string version, string archiveRoot)
    {
        var manifest = new ReleaseManifest
        {
            Version = version,
            PackageUrl = packageUrl,
            Sha256 = new string('a', 64),
            ArchiveRoot = archiveRoot
        };

        Assert.Throws<InvalidDataException>(() => ReleaseManifestValidator.Validate(manifest, new Uri(manifestUrl)));
    }

    [Theory]
    [InlineData("../Salen_Mesitas.exe")]
    [InlineData("C:/Windows/game.exe")]
    [InlineData("NUL.txt")]
    public void P26_UnsafeExecutablePaths_AreRejected(string path)
    {
        Assert.Throws<InvalidDataException>(() => ReleaseManifestValidator.NormalizeRelativePath(path));
    }
}