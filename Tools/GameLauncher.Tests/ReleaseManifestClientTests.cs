using System.Net;
using System.Security.Cryptography;
using GameLauncher.Core;

namespace GameLauncher.Tests;

public sealed class ReleaseManifestClientTests
{
    private static readonly Uri ManifestUri = new("https://updates.example.test/manifest.json");

    [Fact]
    public async Task P26_DownloadedPackage_MustMatchManifestSha256()
    {
        using var temp = new TemporaryDirectory();
        var packageBytes = "release package"u8.ToArray();
        var expectedHash = Convert.ToHexString(SHA256.HashData(packageBytes));
        using var httpClient = CreateClient(packageBytes);
        var client = new ReleaseManifestClient(httpClient);

        var path = await client.DownloadPackageAsync(CreateManifest(expectedHash), ManifestUri, temp.Path);

        Assert.Equal(packageBytes, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task P26_Sha256Mismatch_DeletesDownloadedPackage()
    {
        using var temp = new TemporaryDirectory();
        using var httpClient = CreateClient("different package"u8.ToArray());
        var client = new ReleaseManifestClient(httpClient);

        await Assert.ThrowsAsync<InvalidDataException>(() => client.DownloadPackageAsync(
            CreateManifest(new string('0', 64)), ManifestUri, temp.Path));

        Assert.Empty(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public async Task P26_ManifestClient_ParsesJsonFromHttpsResponse()
    {
        const string json = """
            {"version":"1.2.3","packageUrl":"https://downloads.example.test/game.zip","sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}
            """;
        using var httpClient = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        }));

        var manifest = await new ReleaseManifestClient(httpClient).GetManifestAsync(ManifestUri);

        Assert.Equal("1.2.3", manifest.Version);
    }

    private static HttpClient CreateClient(byte[] packageBytes)
    {
        return new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(packageBytes)
        }));
    }

    private static ReleaseManifest CreateManifest(string hash) => new()
    {
        Version = "0.1.0",
        PackageUrl = "https://downloads.example.test/game.zip",
        Sha256 = hash
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = responseFactory(request);
            response.RequestMessage = request;
            return Task.FromResult(response);
        }
    }
}