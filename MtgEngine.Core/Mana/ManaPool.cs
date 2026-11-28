namespace MtgEngine.Core.Mana;

/// <summary>
/// Reserva de maná flotante de un jugador durante una fase o paso.
/// </summary>
public sealed class ManaPool
{
    private static readonly ManaColor[] AllColors =
    [
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green,
        ManaColor.Colorless
    ];

    private readonly Dictionary<ManaColor, int> _amounts = AllColors.ToDictionary(c => c, _ => 0);

    public int White => _amounts[ManaColor.White];
    public int Blue => _amounts[ManaColor.Blue];
    public int Black => _amounts[ManaColor.Black];
    public int Red => _amounts[ManaColor.Red];
    public int Green => _amounts[ManaColor.Green];
    public int Colorless => _amounts[ManaColor.Colorless];
    public int Total => _amounts.Values.Sum();

    public int GetAmount(ManaColor color) => _amounts[color];

    public void Add(ManaColor color, int amount = 1)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "La cantidad de maná debe ser positiva.");
        }

        _amounts[color] += amount;
    }

    public bool TrySpend(ManaColor color, int amount = 1)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "La cantidad no puede ser negativa.");
        }

        if (_amounts[color] < amount)
        {
            return false;
        }

        _amounts[color] -= amount;
        return true;
    }

    public void Empty()
    {
        foreach (var color in AllColors)
        {
            _amounts[color] = 0;
        }
    }

    /// <summary>
    /// Crea una copia aislada de la reserva de maná.
    /// </summary>
    public ManaPool Clone()
    {
        var copy = new ManaPool();
        foreach (var color in AllColors)
        {
            copy._amounts[color] = _amounts[color];
        }

        return copy;
    }

    internal void CopyFrom(ManaPool source)
    {
        foreach (var color in AllColors)
        {
            _amounts[color] = source._amounts[color];
        }
    }
}
