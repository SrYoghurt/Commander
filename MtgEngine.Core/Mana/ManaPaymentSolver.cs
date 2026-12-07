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
        int genericReduction = 0,
        int availableLife = 0)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(cost);
        return TryBuildRemainingPool(pool, cost, additionalGenericTax, xValue, genericReduction, availableLife, out _) is not null;
    }

    public static bool CanPay(
        ManaPool pool,
        ManaPool restrictedPool,
        ManaCost cost,
        int additionalGenericTax = 0,
        int xValue = 0,
        int genericReduction = 0,
        int availableLife = 0)
    {
        ArgumentNullException.ThrowIfNull(restrictedPool);
        return CanPay(CombinePools(pool, restrictedPool), cost, additionalGenericTax, xValue, genericReduction, availableLife);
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
        int genericReduction = 0) =>
        TryPay(pool, cost, additionalGenericTax, xValue, genericReduction, availableLife: 0, out _);

    public static bool TryPay(
        ManaPool pool,
        ManaCost cost,
        int additionalGenericTax,
        int xValue,
        int genericReduction,
        int availableLife,
        out int lifePaid)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(cost);

        var remaining = TryBuildRemainingPool(pool, cost, additionalGenericTax, xValue, genericReduction, availableLife, out lifePaid);
        if (remaining is null)
        {
            return false;
        }

        pool.CopyFrom(remaining);
        return true;
    }

    public static bool TryPay(
        ManaPool pool,
        ManaPool restrictedPool,
        ManaCost cost,
        int additionalGenericTax,
        int xValue,
        int genericReduction,
        int availableLife,
        out int lifePaid)
    {
        ArgumentNullException.ThrowIfNull(restrictedPool);
        var combined = CombinePools(pool, restrictedPool);
        if (!TryPay(combined, cost, additionalGenericTax, xValue, genericReduction, availableLife, out lifePaid))
            return false;

        foreach (var color in Enum.GetValues<ManaColor>())
        {
            var restrictedRemaining = Math.Min(restrictedPool.GetAmount(color), combined.GetAmount(color));
            var normalRemaining = combined.GetAmount(color) - restrictedRemaining;
            var restrictedSpent = restrictedPool.GetAmount(color) - restrictedRemaining;
            var normalSpent = pool.GetAmount(color) - normalRemaining;
            if (restrictedSpent > 0) restrictedPool.TrySpend(color, restrictedSpent);
            if (normalSpent > 0) pool.TrySpend(color, normalSpent);
        }

        return true;
    }

    public static ManaPool CombinePools(ManaPool first, ManaPool second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var combined = first.Clone();
        foreach (var color in Enum.GetValues<ManaColor>())
        {
            var amount = second.GetAmount(color);
            if (amount > 0) combined.Add(color, amount);
        }

        return combined;
    }

    private static ManaPool? TryBuildRemainingPool(
        ManaPool pool,
        ManaCost cost,
        int additionalGenericTax,
        int xValue,
        int genericReduction,
        int availableLife,
        out int lifePaid)
    {
        lifePaid = 0;
        if (additionalGenericTax < 0 || xValue < 0 || genericReduction < 0)
        {
            return null;
        }

        var working = pool.Clone();
        if (!TrySpendFixedColors(working, cost) || !TrySpendHybrids(working, cost.HybridRequirements, 0))
        {
            return null;
        }

        var totalGeneric = Math.Max(0, cost.Generic + additionalGenericTax + (cost.XCount * xValue) - genericReduction);
        return TrySpendPhyrexianAndGeneric(working, cost.PhyrexianRequirements, 0, totalGeneric, availableLife, 0, out lifePaid)
            ? working
            : null;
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

    private static bool TrySpendPhyrexianAndGeneric(
        ManaPool working,
        IReadOnlyList<ManaColor> phyrexian,
        int index,
        int genericRequired,
        int availableLife,
        int accumulatedLife,
        out int totalLifePaid)
    {
        totalLifePaid = accumulatedLife;
        if (index >= phyrexian.Count)
        {
            var copy = working.Clone();
            if (!TrySpendGeneric(copy, genericRequired)) return false;
            working.CopyFrom(copy);
            return true;
        }

        var color = phyrexian[index];
        if (working.TrySpend(color, 1))
        {
            if (TrySpendPhyrexianAndGeneric(working, phyrexian, index + 1, genericRequired, availableLife, accumulatedLife, out totalLifePaid))
                return true;
            working.Add(color, 1);
        }

        if (accumulatedLife + 2 <= availableLife
            && TrySpendPhyrexianAndGeneric(working, phyrexian, index + 1, genericRequired, availableLife, accumulatedLife + 2, out totalLifePaid))
        {
            return true;
        }

        return false;
    }
}
