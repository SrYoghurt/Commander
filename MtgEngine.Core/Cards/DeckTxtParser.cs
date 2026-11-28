using System.Text.RegularExpressions;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Parsea archivos de mazos exportados en texto plano (MTGO, Moxfield, Archidekt).
/// </summary>
public sealed partial class DeckTxtParser
{
    private enum DeckSection
    {
        Mainboard,
        Commander,
        Sideboard,
        Maybeboard
    }

    [GeneratedRegex(@"^(?<qty>\d+)\s*[xX]?\s+(?<rest>.+)$", RegexOptions.Compiled)]
    private static partial Regex QuantityPrefixRegex();

    [GeneratedRegex(@"^(?<name>.+?)\s+\((?<set>[A-Za-z0-9]{2,6})\)(?:\s+(?<num>[A-Za-z0-9\-★†]+))?$", RegexOptions.Compiled)]
    private static partial Regex SetSuffixRegex();

    [GeneratedRegex(@"\s+\*[A-Za-z]{1,5}\*\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingTagRegex();

    /// <summary>
    /// Parsea el contenido completo de un archivo de mazo .txt.
    /// </summary>
    public DeckList Parse(string content, string sourceName = "deck")
    {
        ArgumentNullException.ThrowIfNull(content);

        var commanders = new List<DeckEntry>();
        var mainboard = new List<DeckEntry>();
        var sideboard = new List<DeckEntry>();
        var warnings = new List<string>();
        var currentSection = DeckSection.Mainboard;

        var lines = content.Split(["\r\n", "\n", "\r"], StringSplitOptions.None);
        for (var i = 0; i < lines.Length; i++)
        {
            ProcessLine(lines[i], i + 1, ref currentSection, commanders, mainboard, sideboard, warnings);
        }

        return new DeckList(sourceName, commanders, mainboard, sideboard, warnings);
    }

    private static void ProcessLine(
        string rawLine,
        int lineNumber,
        ref DeckSection currentSection,
        List<DeckEntry> commanders,
        List<DeckEntry> mainboard,
        List<DeckEntry> sideboard,
        List<string> warnings)
    {
        var line = rawLine.Trim();
        if (string.IsNullOrWhiteSpace(line))
        {
            if (currentSection == DeckSection.Commander && commanders.Count > 0)
            {
                currentSection = DeckSection.Mainboard;
            }

            return;
        }

        if (TryParseSectionHeader(line, out var nextSection))
        {
            currentSection = nextSection;
            return;
        }

        if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith('#'))
        {
            return;
        }

        if (currentSection == DeckSection.Maybeboard)
        {
            return;
        }

        if (!TryParseEntry(line, currentSection, out var entry))
        {
            warnings.Add($"Línea {lineNumber} ignorada (formato no reconocido): {line}");
            return;
        }

        AddEntryToSection(entry!, currentSection, commanders, mainboard, sideboard);
    }

    private static void AddEntryToSection(
        DeckEntry entry,
        DeckSection currentSection,
        List<DeckEntry> commanders,
        List<DeckEntry> mainboard,
        List<DeckEntry> sideboard)
    {
        if (entry.IsCommander || currentSection == DeckSection.Commander)
        {
            commanders.Add(entry);
            return;
        }

        if (currentSection == DeckSection.Sideboard)
        {
            sideboard.Add(entry);
            return;
        }

        mainboard.Add(entry);
    }

    private static bool TryParseSectionHeader(string line, out DeckSection section)
    {
        var normalized = line.TrimStart('/').Trim().TrimEnd(':').ToUpperInvariant();
        switch (normalized)
        {
            case "COMMANDER":
            case "COMMANDERS":
                section = DeckSection.Commander;
                return true;
            case "SIDEBOARD":
                section = DeckSection.Sideboard;
                return true;
            case "MAYBEBOARD":
                section = DeckSection.Maybeboard;
                return true;
            case "DECK":
            case "MAINBOARD":
            case "MAIN":
                section = DeckSection.Mainboard;
                return true;
            default:
                section = DeckSection.Mainboard;
                return false;
        }
    }

    private static bool TryParseEntry(string line, DeckSection currentSection, out DeckEntry? entry)
    {
        entry = null;
        var match = QuantityPrefixRegex().Match(line);
        if (!match.Success || !int.TryParse(match.Groups["qty"].Value, out var quantity) || quantity <= 0)
        {
            return false;
        }

        var (cleanedRest, hasCommanderTag) = StripTrailingTags(match.Groups["rest"].Value.Trim());
        var (cardName, setCode, collectorNumber) = ExtractSetMetadata(cleanedRest);
        if (string.IsNullOrWhiteSpace(cardName))
        {
            return false;
        }

        var isCommander = hasCommanderTag || currentSection == DeckSection.Commander;
        entry = new DeckEntry(quantity, cardName, isCommander, setCode, collectorNumber);
        return true;
    }

    private static (string CleanedText, bool HasCommanderTag) StripTrailingTags(string text)
    {
        var current = text;
        var hasCommanderTag = false;

        while (true)
        {
            var tagMatch = TrailingTagRegex().Match(current);
            if (!tagMatch.Success)
            {
                break;
            }

            if (tagMatch.Value.Contains("*CMDR*", StringComparison.OrdinalIgnoreCase))
            {
                hasCommanderTag = true;
            }

            current = current[..tagMatch.Index].TrimEnd();
        }

        return (current, hasCommanderTag);
    }

    private static (string CardName, string? SetCode, string? CollectorNumber) ExtractSetMetadata(string text)
    {
        var setMatch = SetSuffixRegex().Match(text);
        if (!setMatch.Success)
        {
            return (text.Trim(), null, null);
        }

        var name = setMatch.Groups["name"].Value.Trim();
        var setCode = setMatch.Groups["set"].Value.Trim().ToUpperInvariant();
        var collector = setMatch.Groups["num"].Success && !string.IsNullOrWhiteSpace(setMatch.Groups["num"].Value)
            ? setMatch.Groups["num"].Value.Trim()
            : null;

        return (name, setCode, collector);
    }
}
