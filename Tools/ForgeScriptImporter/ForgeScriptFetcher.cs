using System.Globalization;
using System.Text;
using MtgEngine.Core.Cards;

namespace ForgeScriptImporter;

/// <summary>
/// Obtiene archivos .txt de Card-Forge/forge desde un clon local, caché en disco o GitHub raw.
/// </summary>
public sealed class ForgeScriptFetcher : IDisposable
{
    private const string GitHubRawBase = "https://raw.githubusercontent.com/Card-Forge/forge/master/forge-gui/res/cardsfolder/";

    private readonly string? _localForgeCardsFolder;
    private readonly string _cacheDirectory;
    private readonly HttpClient _http;

    public ForgeScriptFetcher(string? localForgeCardsFolder, string cacheDirectory)
    {
        _localForgeCardsFolder = string.IsNullOrWhiteSpace(localForgeCardsFolder) ? null : localForgeCardsFolder;
        _cacheDirectory = cacheDirectory;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Commander4P-ForgeScriptImporter/1.0");
    }

    public async Task<string?> FetchAsync(string cardName, CancellationToken ct = default)
    {
        foreach (var relativePath in GetCandidateRelativePaths(cardName))
        {
            if (TryReadLocal(relativePath, out var localText)) return localText;
            if (TryReadCache(relativePath, out var cachedText)) return cachedText;
            var downloaded = await TryDownloadAndCacheAsync(relativePath, ct);
            if (downloaded is not null) return downloaded;
        }

        return null;
    }

    public static IReadOnlyList<string> GetCandidateRelativePaths(string cardName)
    {
        var results = new List<string>(2);
        var fullSlug = ToForgeSlug(cardName);
        if (!string.IsNullOrEmpty(fullSlug)) results.Add($"{fullSlug[0]}/{fullSlug}.txt");

        var front = CardNameNormalizer.ExtractFrontFace(cardName);
        if (front is not null)
        {
            var frontSlug = ToForgeSlug(front);
            if (!string.IsNullOrEmpty(frontSlug))
            {
                var frontPath = $"{frontSlug[0]}/{frontSlug}.txt";
                if (!results.Contains(frontPath, StringComparer.Ordinal)) results.Add(frontPath);
            }
        }

        return results;
    }

    public static string ToForgeSlug(string rawName)
    {
        var normalized = rawName.Replace(" // ", " ", StringComparison.Ordinal).Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        var prevUnderscore = false;

        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            var lower = char.ToLowerInvariant(ch);
            if (char.IsLetterOrDigit(lower))
            {
                sb.Append(lower);
                prevUnderscore = false;
            }
            else if (lower is ' ' or '-' or '/' && sb.Length > 0 && !prevUnderscore)
            {
                sb.Append('_');
                prevUnderscore = true;
            }
        }

        return sb.ToString().Trim('_');
    }

    private bool TryReadLocal(string relativePath, out string? content)
    {
        content = null;
        if (_localForgeCardsFolder is null) return false;
        var path = Path.Combine(_localForgeCardsFolder, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) return false;
        content = File.ReadAllText(path);
        return true;
    }

    private bool TryReadCache(string relativePath, out string? content)
    {
        content = null;
        var path = Path.Combine(_cacheDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) return false;
        content = File.ReadAllText(path);
        return true;
    }

    private async Task<string?> TryDownloadAndCacheAsync(string relativePath, CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync($"{GitHubRawBase}{relativePath}", ct);
            if (!resp.IsSuccessStatusCode) return null;
            var text = await resp.Content.ReadAsStringAsync(ct);
            var cachePath = Path.Combine(_cacheDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            var dir = Path.GetDirectoryName(cachePath);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
            await File.WriteAllTextAsync(cachePath, text, ct);
            return text;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    public void Dispose() => _http.Dispose();
}
