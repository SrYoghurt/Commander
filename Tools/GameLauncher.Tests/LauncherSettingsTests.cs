using GameLauncher.Core;

namespace GameLauncher.Tests;

public sealed class LauncherSettingsTests
{
    [Fact]
    public void P26_SettingsStore_RoundTripsManifestUrl()
    {
        using var temp = new TemporaryDirectory();
        var path = System.IO.Path.Combine(temp.Path, "launcher-settings.json");

        LauncherSettingsStore.Save(path, new LauncherSettings { ManifestUrl = "https://updates.example.test/manifest.json" });
        var loaded = LauncherSettingsStore.Load(path);

        Assert.Equal("https://updates.example.test/manifest.json", loaded.ManifestUrl);
    }
}