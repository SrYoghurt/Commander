using System.IO.Compression;

namespace GameLauncher.Core;

internal static class SafeZipExtractor
{
    private const int MaxEntries = 50_000;
    private const long MaxExpandedBytes = 2_500_000_000;

    public static async Task ExtractAsync(string archivePath, string destination, string? archiveRoot, CancellationToken cancellationToken)
    {
        var root = Path.GetFullPath(destination);
        Directory.CreateDirectory(root);
        var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var sourcePrefix = string.IsNullOrWhiteSpace(archiveRoot)
            ? string.Empty
            : ReleaseManifestValidator.NormalizeRelativePath(archiveRoot, allowTrailingSeparator: true).Replace(Path.DirectorySeparatorChar, '/') + "/";
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long expandedBytes = 0;

        using var archive = ZipFile.OpenRead(archivePath);
        if (archive.Entries.Count > MaxEntries)
            throw new InvalidDataException("El ZIP contiene demasiadas entradas.");

        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rawName = entry.FullName.Replace('\\', '/');
            var isDirectory = rawName.EndsWith('/');
            var entryName = rawName.TrimEnd('/');
            var normalizedName = ReleaseManifestValidator.NormalizeRelativePath(entryName);
            var slashName = normalizedName.Replace(Path.DirectorySeparatorChar, '/');
            if (!seenPaths.Add(slashName))
                throw new InvalidDataException("El ZIP contiene rutas duplicadas.");

            if (sourcePrefix.Length > 0)
            {
                var rootName = sourcePrefix.TrimEnd('/');
                if (isDirectory && string.Equals(slashName, rootName, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!slashName.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("El ZIP contiene archivos fuera de archiveRoot.");
                slashName = slashName[sourcePrefix.Length..];
                if (slashName.Length == 0)
                    continue;
            }

            var relativePath = ReleaseManifestValidator.NormalizeRelativePath(slashName);
            var outputPath = Path.GetFullPath(Path.Combine(root, relativePath));
            if (!outputPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("El ZIP intenta escribir fuera de la carpeta de instalación.");

            if (isDirectory)
            {
                Directory.CreateDirectory(outputPath);
                continue;
            }

            RejectLinkOrReparsePoint(entry);
            if (entry.Length < 0 || entry.Length > MaxExpandedBytes - expandedBytes)
                throw new InvalidDataException("El ZIP excede el tamaño descomprimido máximo permitido.");
            expandedBytes += entry.Length;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            await ExtractFileAsync(entry, outputPath, cancellationToken);
        }
    }

    private static void RejectLinkOrReparsePoint(ZipArchiveEntry entry)
    {
        var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
        var attributes = (FileAttributes)(entry.ExternalAttributes & 0xFFFF);
        if (unixType == 0xA000 || attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("El ZIP contiene un enlace o punto de reanálisis no permitido.");
    }

    private static async Task ExtractFileAsync(ZipArchiveEntry entry, string outputPath, CancellationToken cancellationToken)
    {
        await using var input = entry.Open();
        await using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        var buffer = new byte[81920];
        long copied = 0;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            copied += read;
            if (copied > entry.Length || copied > MaxExpandedBytes)
                throw new InvalidDataException("El ZIP contiene datos inconsistentes con su tamaño declarado.");
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        if (copied != entry.Length)
            throw new InvalidDataException("El ZIP está truncado o contiene datos inconsistentes.");
    }
}