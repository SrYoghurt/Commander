using System.Net;
using System.Text;
using MtgEngine.Core.Cards;
using ScryfallImporter;

namespace MtgEngine.Tests.Cards;

public sealed class ImportPipelineTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"mtg_import_test_{Guid.NewGuid():N}");

    [Fact]
    public async Task RunAsync_ShouldFilterCardsDownloadImagesAndSkipCachedOnRerun()
    {
        var decksDir = Path.Combine(_tempRoot, "decks");
        var cacheDir = Path.Combine(_tempRoot, "cache");
        Directory.CreateDirectory(decksDir);
        await File.WriteAllTextAsync(Path.Combine(decksDir, "deck1.txt"), "1 Sol Ring\n");

        var handler = new FakeScryfallHandler();
        using var httpClient = new HttpClient(handler);
        var pipeline = new ImportPipeline(new ScryfallApiClient(httpClient), TextWriter.Null);
        var options = new ImporterOptions(decksDir, cacheDir, DownloadDelayMs: 0);

        var firstRun = await pipeline.RunAsync(options);

        Assert.Equal(1, firstRun.DeckFilesRead);
        Assert.Equal(1, firstRun.CardsMatched);
        Assert.Equal(1, firstRun.ImagesDownloaded);
        Assert.True(File.Exists(options.CardsPoolPath));
        Assert.True(File.Exists(Path.Combine(cacheDir, "images", "sol-1.jpg")));

        var loaded = await CardsPoolSerializer.LoadAsync(options.CardsPoolPath);
        Assert.Single(loaded);
        Assert.Equal("Sol Ring", loaded[0].Name);

        var secondRun = await pipeline.RunAsync(options);
        Assert.Equal(0, secondRun.ImagesDownloaded);
        Assert.Equal(1, secondRun.ImagesSkippedExisting);
        Assert.Equal(3, handler.RequestCount);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private sealed class FakeScryfallHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var url = request.RequestUri?.ToString() ?? string.Empty;

            if (url.EndsWith("/bulk-data/oracle-cards", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse("""{"download_uri":"https://data.scryfall.test/oracle.json"}"""));
            }

            if (url.EndsWith("/oracle.json", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse("""
                    [
                      {
                        "id": "sol-1",
                        "oracle_id": "oracle-sol",
                        "name": "Sol Ring",
                        "layout": "normal",
                        "mana_cost": "{1}",
                        "cmc": 1,
                        "type_line": "Artifact",
                        "image_uris": { "normal": "https://cards.scryfall.test/sol-1.jpg" }
                      }
                    ]
                    """));
            }

            if (url.EndsWith("/sol-1.jpg", StringComparison.Ordinal))
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xD9])
                };
                return Task.FromResult(response);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage JsonResponse(string json)
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
