using MtgEngine.Core.Cards;

namespace MtgEngine.Tests.Cards;

public sealed class CardsPoolImageIntegrityTests
{
    [Fact]
    public async Task LocalCardsPoolAudit_AllCardFacesHaveDownloadedImagesWhenCacheIsPresent()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var cacheDirectory = Path.Combine(root, "Data", "cache");
        var poolPath = Path.Combine(cacheDirectory, "cards_pool.json");
        if (!File.Exists(poolPath)) return;

        var cards = await CardsPoolSerializer.LoadAsync(poolPath);
        Assert.NotEmpty(cards);

        var imageReferences = cards.Select(card => (Name: card.Name, Face: "front", ImagePath: card.ImagePath))
            .Concat(cards.Where(card => card.BackFace is { ImagePath.Length: > 0 })
                .Select(card => (Name: card.Name, Face: "back", ImagePath: card.BackFace!.ImagePath)));
        Assert.Contains(imageReferences, image => image.Face == "back");
        var missingImages = imageReferences
            .Where(image => !File.Exists(Path.Combine(cacheDirectory,
                image.ImagePath.Replace('/', Path.DirectorySeparatorChar))))
            .Select(image => $"{image.Name} ({image.Face}): {image.ImagePath}")
            .ToArray();

        Assert.Empty(missingImages);
    }
}