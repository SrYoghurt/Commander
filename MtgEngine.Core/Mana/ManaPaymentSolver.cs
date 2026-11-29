namespace MtgEngine.Core.Mana;

/// <summary>
/// Evalúa y ejecuta pagos de <see cref="ManaCost"/> contra un <see cref="ManaPool"/>,
/// incluyendo maná híbrido, {X} e impuesto de Comandante.
/// </summary>
public static class ManaPaymentSolver
{
    private static readonly ManaColor[] FixedSpendOrder =
    [
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green,
        ManaColor.Colorless
    ];

    private static readonly ManaColor[] GenericDrainOrder =
    [
        ManaColor.Colorless,
        ManaColor.White,
        ManaColor.Blue,
        ManaColor.Black,
        ManaColor.Red,
        ManaColor.Green
    ];

    /// <summary>
    /// Consulta pura (sin efectos secundarios) si el pool alcanza para pagar el coste.
    /// </summary>
    public static bool CanPay(
        ManaPool pool,
        ManaCost cost,
        int additionalGenericTax = 0,
        int xValue = 0,
        int genericReduction = 0)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(cost);
        return TryBuildRemainingPool(pool, cost, additionalGenericTax, xValue, genericReduction) is not null;
    }

    /// <summary>
    /// Intenta descontar de forma atómica el coste desde el pool.
    /// Si no alcanza, deja el pool intacto.
    /// </summary>
    public static bool TryPay(
        ManaPool pool,
        ManaCost cost,
        int additionalGenericTax = 0,
        int xValue = 0,
        int genericReduction = 0)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(cost);

        var remaining = TryBuildRemainingPool(pool, cost, additionalGenericTax, xValue, genericReduction);
        if (remaining is null)
        {
            return false;
        }

        pool.CopyFrom(remaining);
        return true;
    }

    private static ManaPool? TryBuildRemainingPool(
        ManaPool pool,
        ManaCost cost,
        int additionalGenericTax,
        int xValue,
        int genericReduction)
    {
        if (additionalGenericTax < 0 || xValue < 0 || genericReduction < 0)
        {
            return null;
        }

        var working = pool.Clone();
        if (!TrySpendFixedColors(working, cost))
        {
            return null;
        }

        if (!TrySpendHybrids(working, cost.HybridRequirements, 0))
        {
            return null;
        }

        var totalGeneric = Math.Max(0, cost.Generic + additionalGenericTax + (cost.XCount * xValue) - genericReduction);
        return TrySpendGeneric(working, totalGeneric) ? working : null;
    }

    private static bool TrySpendFixedColors(ManaPool working, ManaCost cost)
    {
        foreach (var color in FixedSpendOrder)
        {
            var required = cost.GetRequiredFixed(color);
            if (required > 0 && !working.TrySpend(color, required))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TrySpendHybrids(ManaPool working, IReadOnlyList<HybridManaRequirement> hybrids, int index)
    {
        if (index >= hybrids.Count)
        {
            return true;
        }

        foreach (var option in hybrids[index].Options)
        {
            if (!working.TrySpend(option, 1))
            {
                continue;
            }

            if (TrySpendHybrids(working, hybrids, index + 1))
            {
                return true;
            }

            working.Add(option, 1);
        }

        return false;
    }

    private static bool TrySpendGeneric(ManaPool working, int genericRequired)
    {
        if (working.Total < genericRequired)
        {
            return false;
        }

        var remaining = genericRequired;
        foreach (var color in GenericDrainOrder)
        {
            if (remaining == 0)
            {
                return true;
            }

            var spend = Math.Min(remaining, working.GetAmount(color));
            if (spend > 0)
            {
                working.TrySpend(color, spend);
                remaining -= spend;
            }
        }

        return remaining == 0;
    }
}
