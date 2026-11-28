namespace MtgEngine.Core.Cards;

/// <summary>
/// Entrada individual de una lista de mazo parseada desde texto plano.
/// </summary>
public sealed record DeckEntry(
    int Quantity,
    string CardName,
    bool IsCommander = false,
    string? SetCode = null,
    string? CollectorNumber = null);
