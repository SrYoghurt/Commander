using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ScryfallImporter;

/// <summary>
/// Cliente HTTP para descargar el archivo Oracle Cards y las imágenes desde Scryfall respetando su política de uso.
/// </summary>
public sealed class ScryfallApiClient
{
    private const string OracleBulkMetadataUrl = "https://api.scryfall.com/bulk-data/oracle-cards";
    private readonly HttpClient _httpClient;

    public ScryfallApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        EnsureRequiredHeaders(_httpClient);
    }

    /// <summary>
    /// Descarga el archivo Oracle Cards de Scryfall en la ruta destino indicada.
    /// </summary>
    public async Task DownloadOracleBulkAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);

        var downloadUri = await FetchBulkDownloadUriAsync(cancellationToken);
        await DownloadStreamToFileAsync(downloadUri, destinationPath, cancellationToken);
    }

    /// <summary>
    /// Descarga una imagen desde Scryfall hacia disco de forma atómica.
    /// </summary>
    public async Task DownloadImageAsync(
        string imageUrl,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(imageUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);

        await DownloadStreamToFileAsync(imageUrl, destinationPath, cancellationToken);
    }

    private async Task<string> FetchBulkDownloadUriAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(OracleBulkMetadataUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var downloadUri = ReadBulkUri(document.RootElement);
        if (string.IsNullOrWhiteSpace(downloadUri))
        {
            throw new InvalidDataException(
                "La respuesta de Scryfall bulk-data no contiene 'jsonl_download_uri' ni 'download_uri'.");
        }

        return downloadUri;
    }

    private static string? ReadBulkUri(JsonElement root)
    {
        if (root.TryGetProperty("jsonl_download_uri", out var jsonlProp) &&
            jsonlProp.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(jsonlProp.GetString()))
        {
            return jsonlProp.GetString();
        }

        if (root.TryGetProperty("download_uri", out var uriProp) &&
            uriProp.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(uriProp.GetString()))
        {
            return uriProp.GetString();
        }

        return null;
    }

    private async Task DownloadStreamToFileAsync(
        string url,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{destinationPath}.tmp";
        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using (var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var sourceStream = WrapIfGzipped(url, remoteStream))
        await using (var fileStream = File.Create(tempPath))
        {
            await sourceStream.CopyToAsync(fileStream, cancellationToken);
        }

        File.Move(tempPath, destinationPath, overwrite: true);
    }

    private static Stream WrapIfGzipped(string url, Stream remoteStream)
    {
        return url.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(remoteStream, CompressionMode.Decompress)
            : remoteStream;
    }

    private static void EnsureRequiredHeaders(HttpClient client)
    {
        if (client.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MtgCommanderImporter", "1.0"));
        }

        if (client.DefaultRequestHeaders.Accept.Count == 0)
        {
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }
    }
}
