using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;

namespace GameLauncher.Core;

public sealed class ReleaseManifestClient(HttpClient httpClient)
{
    private const int MaxManifestBytes = 64 * 1024;
    private const long MaxPackageBytes = 1_500_000_000;

    public async Task<ReleaseManifest> GetManifestAsync(Uri manifestUri, CancellationToken cancellationToken = default)
    {
        ReleaseManifestValidator.ValidateHttpsUri(manifestUri, "El manifiesto");
        using var response = await httpClient.GetAsync(manifestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        ValidateFinalUri(response.RequestMessage?.RequestUri, "El manifiesto");
        if (response.Content.Headers.ContentLength > MaxManifestBytes)
            throw new InvalidDataException("El manifiesto es demasiado grande.");

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        await CopyLimitedAsync(input, buffer, MaxManifestBytes, cancellationToken);
        var manifest = JsonSerializer.Deserialize<ReleaseManifest>(buffer.ToArray())
            ?? throw new InvalidDataException("El manifiesto está vacío o no tiene el formato esperado.");
        ReleaseManifestValidator.Validate(manifest, manifestUri);
        return manifest;
    }

    public async Task<string> DownloadPackageAsync(
        ReleaseManifest manifest,
        Uri manifestUri,
        string destinationDirectory,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ReleaseManifestValidator.Validate(manifest, manifestUri);
        var packageUri = new Uri(manifest.PackageUrl, UriKind.Absolute);
        using var response = await httpClient.GetAsync(packageUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        ValidateFinalUri(response.RequestMessage?.RequestUri, "El paquete");
        if (response.Content.Headers.ContentLength > MaxPackageBytes)
            throw new InvalidDataException("El paquete excede el tamaño máximo permitido.");

        Directory.CreateDirectory(destinationDirectory);
        var packagePath = Path.Combine(destinationDirectory, $"update-{Guid.NewGuid():N}.zip");
        try
        {
            await DownloadAndVerifyAsync(response, packagePath, manifest.Sha256, progress, cancellationToken);
            return packagePath;
        }
        catch
        {
            TryDeleteFile(packagePath);
            throw;
        }
    }

    private static async Task DownloadAndVerifyAsync(
        HttpResponseMessage response,
        string packagePath,
        string expectedHash,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = new FileStream(packagePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        long total = 0;
        try
        {
            int read;
            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                total += read;
                if (total > MaxPackageBytes)
                    throw new InvalidDataException("El paquete excede el tamaño máximo permitido.");
                hash.AppendData(buffer, 0, read);
                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                if (response.Content.Headers.ContentLength is > 0 and var length)
                    progress?.Report(Math.Min(1, (double)total / length));
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        var actualHash = Convert.ToHexString(hash.GetHashAndReset());
        var expectedBytes = Convert.FromHexString(expectedHash);
        var actualBytes = Convert.FromHexString(actualHash);
        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
            throw new InvalidDataException("La verificación SHA-256 del paquete falló.");
        progress?.Report(1);
    }

    private static async Task CopyLimitedAsync(Stream input, Stream output, int limit, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        var total = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > limit)
                throw new InvalidDataException("El manifiesto excede el tamaño máximo permitido.");
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
    }

    private static void ValidateFinalUri(Uri? uri, string description)
    {
        if (uri is null)
            throw new InvalidDataException($"No se pudo validar la URL final de {description.ToLowerInvariant()}.");
        ReleaseManifestValidator.ValidateHttpsUri(uri, description);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}