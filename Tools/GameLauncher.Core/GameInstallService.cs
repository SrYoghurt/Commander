namespace GameLauncher.Core;

public sealed class GameInstallService
{
    public async Task InstallAsync(
        string packagePath,
        string installDirectory,
        ReleaseManifest manifest,
        string executableRelativePath,
        Uri manifestUri,
        CancellationToken cancellationToken = default)
    {
        ReleaseManifestValidator.Validate(manifest, manifestUri);
        var executablePath = ReleaseManifestValidator.NormalizeRelativePath(executableRelativePath);
        var target = Path.GetFullPath(installDirectory);
        var parent = Path.GetDirectoryName(target)
            ?? throw new InvalidOperationException("La carpeta de instalación no tiene un directorio padre.");
        Directory.CreateDirectory(parent);

        var name = Path.GetFileName(target);
        var staging = Path.Combine(parent, $".{name}.staging-{Guid.NewGuid():N}");
        var backup = Path.Combine(parent, $".{name}.backup-{Guid.NewGuid():N}");
        var backupCreated = false;
        try
        {
            await SafeZipExtractor.ExtractAsync(packagePath, staging, manifest.ArchiveRoot, cancellationToken);
            var expectedExecutable = Path.Combine(staging, executablePath);
            if (!File.Exists(expectedExecutable))
                throw new InvalidDataException($"El ZIP no contiene el ejecutable esperado: {executableRelativePath}.");

            await File.WriteAllTextAsync(Path.Combine(staging, ".launcher-version"), manifest.Version, cancellationToken);
            if (Directory.Exists(target))
            {
                Directory.Move(target, backup);
                backupCreated = true;
            }

            try
            {
                Directory.Move(staging, target);
            }
            catch
            {
                if (backupCreated && !Directory.Exists(target))
                    Directory.Move(backup, target);
                throw;
            }

            if (backupCreated)
                TryDeleteDirectory(backup);
        }
        finally
        {
            TryDeleteDirectory(staging);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}