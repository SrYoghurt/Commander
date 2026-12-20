using System;
using System.Collections.Generic;
using System.IO;
using GodotClient.Services;

namespace GodotClient.Tests.Services;

[Trait("Task", "P-12")]
public sealed class FavoriteDecksServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"commander-favs-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void P12_SaveAndLoad_ShouldRoundTripDeduplicateAndFallbackOnCorruptFile()
    {
        var path = Path.Combine(_tempDir, "favorite_decks.json");
        Assert.Empty(FavoriteDecksService.LoadFromPath(path));

        FavoriteDecksService.SaveToPath(path, [" prosper.txt ", "Bello The bard.txt", "PROSPER.TXT", ""]);
        var loaded = FavoriteDecksService.LoadFromPath(path);

        Assert.Equal(2, loaded.Count);
        Assert.Contains("prosper.txt", loaded);
        Assert.Contains("Bello The bard.txt", loaded);

        File.WriteAllText(path, "{ json roto");
        Assert.Empty(FavoriteDecksService.LoadFromPath(path));
    }

    [Fact]
    public void P12_OrderDecksWithFavoritesFirst_ShouldSortFavoritesBeforeOthers()
    {
        var decks = new[] { "ygra_beatdown.txt", "Aminatou_control_B3.txt", "prosper.txt", "Bello The bard.txt" };
        var favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "prosper.txt", "Bello The bard.txt" };

        var ordered = FavoriteDecksService.OrderDecksWithFavoritesFirst(decks, favorites);

        Assert.Equal(
            ["Bello The bard.txt", "prosper.txt", "Aminatou_control_B3.txt", "ygra_beatdown.txt"],
            ordered);
    }

    [Fact]
    public void P12_ToggleFavorite_AndFormatting_ShouldUpdateStateAndKeepSelection()
    {
        var empty = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var (added, isFavAfterAdd) = FavoriteDecksService.ToggleFavorite(empty, "prosper.txt");
        Assert.True(isFavAfterAdd);
        Assert.Contains("prosper.txt", added);
        Assert.Equal("★ prosper.txt", FavoriteDecksService.FormatOptionLabel("prosper.txt", isFavAfterAdd));

        var (removed, isFavAfterRemove) = FavoriteDecksService.ToggleFavorite(added, "PROSPER.TXT");
        Assert.False(isFavAfterRemove);
        Assert.Empty(removed);
        Assert.Equal("prosper.txt", FavoriteDecksService.FormatOptionLabel("prosper.txt", isFavAfterRemove));

        var ordered = new[] { "Bello The bard.txt", "prosper.txt", "Korvold.txt" };
        Assert.Equal((1, true), FavoriteDecksService.ResolveSelectedIndex(ordered, "prosper.txt"));
        Assert.Equal((0, false), FavoriteDecksService.ResolveSelectedIndex(ordered, "borrado.txt"));
        Assert.Equal((0, true), FavoriteDecksService.ResolveSelectedIndex(ordered, null));
    }
}
