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
    private const string SymbologyUrl = "https://api.scryfall.com/symbology";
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

    /// <summary>
    /// Resuelve la URL de imagen normal de un objeto/token de Scryfall a partir de su URI de API.
    /// </summary>
    public async Task<string?> FetchCardImageUrlAsync(string cardApiUri, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cardApiUri)) return null;
        using var response = await _httpClient.GetAsync(cardApiUri, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;
        if (root.TryGetProperty("image_uris", out var uris) && uris.ValueKind == JsonValueKind.Object)
        {
            if (uris.TryGetProperty("normal", out var n) && n.ValueKind == JsonValueKind.String) return n.GetString();
            if (uris.TryGetProperty("large", out var l) && l.ValueKind == JsonValueKind.String) return l.GetString();
        }
        return null;
    }

    /// <summary>
    /// Descarga el catálogo oficial de símbolos de maná (/symbology) para uso offline en el cliente.
    /// </summary>
    public Task DownloadSymbologyAsync(string destinationPath, CancellationToken cancellationToken = default) =>
        DownloadStreamToFileAsync(SymbologyUrl, destinationPath, cancellationToken);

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
