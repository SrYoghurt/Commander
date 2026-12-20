namespace MtgEngine.Core.Mana;

public static partial class ManaPaymentSolver
{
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
