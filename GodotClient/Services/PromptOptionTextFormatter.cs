using System;

namespace GodotClient.Services;

public static class PromptOptionTextFormatter
{
    private const int MaxLineLength = 42;

    public static string FormatForButton(string? text)
    {
        var normalized = string.Join(" ", (text ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (normalized.Length <= MaxLineLength) return normalized;

        if (normalized.Length > MaxLineLength * 2)
        {
            var firstLine = normalized[..(MaxLineLength - 1)].TrimEnd();
            var lastLine = normalized[^(MaxLineLength - 1)..].TrimStart();
            return $"{firstLine}…\n…{lastLine}";
        }

        var minSplit = normalized.Length - MaxLineLength;
        var maxSplit = MaxLineLength;
        var splitIndex = FindWordBoundary(normalized, minSplit, maxSplit);
        if (splitIndex < 0) splitIndex = maxSplit;
        return $"{normalized[..splitIndex].TrimEnd()}\n{normalized[splitIndex..].TrimStart()}";
    }

    private static int FindWordBoundary(string text, int minSplit, int maxSplit)
    {
        var midpoint = text.Length / 2;
        for (var distance = 0; distance <= maxSplit - minSplit; distance++)
        {
            var before = midpoint - distance;
            if (before >= minSplit && char.IsWhiteSpace(text[before])) return before;

            var after = midpoint + distance;
            if (after <= maxSplit && char.IsWhiteSpace(text[after])) return after;
        }

        return -1;
    }
}