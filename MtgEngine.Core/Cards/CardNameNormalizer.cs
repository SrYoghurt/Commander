using System.Globalization;
using System.Text;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Normaliza nombres de cartas para búsquedas tolerantes a tildes, puntuación,
/// separadores split (// / ///), prefijos Arena (A-) y caras frontales de cartas dobles.
/// </summary>
public static class CardNameNormalizer
{
    /// <summary>
    /// Convierte un nombre a clave canónica: minúsculas, sin diacríticos, "///" -> "//",
    /// conservando únicamente letras, dígitos, '/' y '-'.
    /// </summary>
    public static string Fold(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return string.Empty;
        }

        var normalized = rawName.Replace("///", "//", StringComparison.Ordinal).Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(ch);
            if (char.IsLetterOrDigit(lower) || lower is '/' or '-')
            {
                builder.Append(lower);
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Extrae el nombre de la cara frontal si el nombre incluye separador "//" o "///".
    /// </summary>
    public static string? ExtractFrontFace(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return null;
        }

        var separatorIndex = rawName.IndexOf("//", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return null;
        }

        var front = rawName[..separatorIndex].Trim();
        return string.IsNullOrWhiteSpace(front) ? null : front;
    }

    /// <summary>
    /// Retorna las claves canónicas candidatas para buscar una carta (completo, sin prefijo "A-", y cara frontal).
    /// </summary>
    public static IReadOnlyList<string> GetFoldedCandidates(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return [];
        }

        var trimmed = rawName.Trim();
        var candidates = new List<string>(3);
        AddUnique(candidates, Fold(trimmed));

        if (trimmed.StartsWith("A-", StringComparison.OrdinalIgnoreCase) && trimmed.Length > 2)
        {
            AddUnique(candidates, Fold(trimmed[2..]));
        }

        var front = ExtractFrontFace(trimmed);
        if (front is not null)
        {
            AddUnique(candidates, Fold(front));
        }

        return candidates;
    }

    /// <summary>
    /// Construye la ruta relativa canónica de imagen de token dentro de Data/cache/.
    /// </summary>
    public static string GetTokenImagePath(string tokenName)
    {
        var slug = tokenName.Trim().ToLowerInvariant().Replace(' ', '_');
        return $"images/tokens/{slug}.jpg";
    }

    private static void AddUnique(List<string> target, string folded)
    {
        if (!string.IsNullOrEmpty(folded) && !target.Contains(folded, StringComparer.Ordinal))
        {
            target.Add(folded);
        }
    }
}
