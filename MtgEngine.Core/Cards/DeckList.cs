namespace MtgEngine.Core.Cards;

/// <summary>
/// Representa un mazo Commander parseado desde un archivo .txt.
/// </summary>
public sealed record DeckList(
    string SourceName,
    IReadOnlyList<DeckEntry> Commanders,
    IReadOnlyList<DeckEntry> Mainboard,
    IReadOnlyList<DeckEntry> Sideboard,
    IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// Devuelve los nombres únicos de cartas presentes en comandantes, mazo principal y sideboard.
    /// </summary>
    public IReadOnlyList<string> GetUniqueCardNames()
    {
        return Commanders
            .Concat(Mainboard)
            .Concat(Sideboard)
            .Select(entry => entry.CardName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
