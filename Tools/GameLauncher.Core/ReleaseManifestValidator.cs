using System.Text.RegularExpressions;

namespace GameLauncher.Core;

public static partial class ReleaseManifestValidator
{
    private static readonly Regex VersionPattern = new("^\\d+\\.\\d+\\.\\d+$", RegexOptions.CultureInvariant);
    private static readonly Regex HashPattern = new("^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant);
    private static readonly Regex ReservedNamePattern = new("^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\\..*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static Version Validate(ReleaseManifest manifest, Uri manifestUri)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ValidateHttpsUri(manifestUri, "El manifiesto");

        if (!VersionPattern.IsMatch(manifest.Version) || !Version.TryParse(manifest.Version, out var version))
            throw new InvalidDataException("La versión debe tener el formato numérico x.y.z.");

        if (!Uri.TryCreate(manifest.PackageUrl, UriKind.Absolute, out var packageUri))
            throw new InvalidDataException("La URL del paquete no es válida.");
        ValidateHttpsUri(packageUri, "El paquete");

        if (!HashPattern.IsMatch(manifest.Sha256))
            throw new InvalidDataException("El SHA-256 debe contener exactamente 64 caracteres hexadecimales.");

        if (manifest.ArchiveRoot is not null)
            NormalizeRelativePath(manifest.ArchiveRoot, allowTrailingSeparator: true);
        if (manifest.ReleaseNotes?.Length > 4000)
            throw new InvalidDataException("Las notas de versión exceden el límite permitido.");

        return version;
    }

    public static void ValidateHttpsUri(Uri uri, string description)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidDataException($"{description} debe usar una URL HTTPS válida.");
    }

    public static string NormalizeRelativePath(string path, bool allowTrailingSeparator = false)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidDataException("La ruta del paquete está vacía.");

        var normalized = path.Replace('\\', '/');
        if (normalized.StartsWith('/') || Path.IsPathRooted(path) || normalized.Contains('\0'))
            throw new InvalidDataException("El paquete contiene una ruta absoluta o inválida.");

        if (allowTrailingSeparator)
            normalized = normalized.TrimEnd('/');
        var segments = normalized.Split('/');
        if (segments.Length == 0 || segments.Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new InvalidDataException("El paquete contiene una ruta relativa inválida.");

        foreach (var segment in segments)
        {
            if (segment.EndsWith(' ') || segment.EndsWith('.') || segment.IndexOfAny(['<', '>', ':', '"', '|', '?', '*']) >= 0 || ReservedNamePattern.IsMatch(segment))
                throw new InvalidDataException("El paquete contiene un nombre de archivo no permitido en Windows.");
        }

        return string.Join(Path.DirectorySeparatorChar, segments);
    }
}