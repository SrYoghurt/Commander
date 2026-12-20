using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Calcula en modo consulta pura qué permanentes enderezados girar para pagar un hechizo,
/// respetando reducciones de coste, Commander Tax y tierras de maná condicional/reflejado.
/// </summary>
public static class AutoTapSolver
{
    private static readonly ManaColor[] FixedColors =
    [
        ManaColor.White, ManaColor.Blue, ManaColor.Black,
        ManaColor.Red, ManaColor.Green, ManaColor.Colorless
    ];

    private sealed record ManaSourceCandidate(CardInstance Card, IReadOnlyList<ManaColor> Colors, int PriorityScore);

    private sealed class SolverContext(GameState state, ManaPool pool, List<ManaSourceCandidate> candidates)
    {
        public GameState State { get; } = state;
        public ManaPool Pool { get; } = pool;
        public List<ManaSourceCandidate> Candidates { get; } = candidates;
        public HashSet<int> Used { get; } = [];
        public List<AutoTapStep> Taps { get; } = [];
        public int TotalLifeCost { get; set; }
    }

    public static AutoTapPlan SolveForSpell(
        GameState state, PlayerState caster, CardInstance card, Zone sourceZone, int xValue = 0,
        CastOptionKind castOption = CastOptionKind.Normal)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(card);

        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var cost = castOption == CastOptionKind.Normal && card.IsTransformed && card.Definition.BackFace is { } back
            ? ManaCostParser.Parse(back.ManaCost)
            : SpellCastOptionResolver.ResolveEffectiveCost(card, spellDef, castOption, 0, null);
        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, caster, card, sourceZone, castOption);
        var startingPool = caster.ManaPool;
        if (CardTypeHelper.IsCreature(card.Definition))
            startingPool = ManaPaymentSolver.CombinePools(startingPool, caster.CreatureSpellManaPool);
        if (CardTypeHelper.HasType(card.Definition, "Artifact"))
            startingPool = ManaPaymentSolver.CombinePools(startingPool, caster.ArtifactSpellManaPool);
        return SolveWithPool(state, caster, cost, additionalTax, xValue, genericReduction, startingPool);
    }

    public static AutoTapPlan Solve(
        GameState state, PlayerState caster, ManaCost cost,
        int additionalGenericTax = 0, int xValue = 0, int genericReduction = 0)
        => SolveWithPool(state, caster, cost, additionalGenericTax, xValue, genericReduction, caster.ManaPool);

    internal static AutoTapPlan SolveWithPool(
        GameState state,
        PlayerState caster,
        ManaCost cost,
        int additionalGenericTax,
        int xValue,
        int genericReduction,
        ManaPool startingPool,
        int? availableLife = null,
        IReadOnlySet<int>? excludedPermanentIds = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(cost);

        var maxLife = Math.Max(0, availableLife ?? caster.Life);
        var workingPool = startingPool.Clone();
        if (ManaPaymentSolver.CanPay(workingPool, cost, additionalGenericTax, xValue, genericReduction, maxLife))
        {
            return new AutoTapPlan(true, [], 0);
        }

        var ctx = new SolverContext(state, workingPool, CollectCandidates(state, caster, excludedPermanentIds));
        if (!SatisfyFixedColors(ctx, cost) || !SatisfyHybridColors(ctx, cost))
        {
            return AutoTapPlan.CannotAfford;
        }

        return SatisfyRemainingCost(ctx, maxLife, cost, additionalGenericTax, xValue, genericReduction);
    }

    private static List<ManaSourceCandidate> CollectCandidates(
        GameState state, PlayerState caster, IReadOnlySet<int>? excludedPermanentIds = null)
    {
        var list = new List<ManaSourceCandidate>();
        foreach (var permanentId in state.Battlefield)
        {
            if (excludedPermanentIds is not null && excludedPermanentIds.Contains(permanentId)) continue;
            var perm = state.GetCard(permanentId);
            if (!CanTapForManaNow(state, caster, perm)) continue;
            var colors = ManaProductionRules.GetAvailableTapColors(state, perm);
            if (colors.Count == 0) continue;
            list.Add(new ManaSourceCandidate(perm, colors, ComputeSourcePriority(state, perm, colors)));
        }

        list.Sort((a, b) => a.PriorityScore != b.PriorityScore
            ? a.PriorityScore.CompareTo(b.PriorityScore)
            : a.Card.InstanceId.CompareTo(b.Card.InstanceId));
        return list;
    }

    private static bool CanTapForManaNow(GameState state, PlayerState caster, CardInstance perm)
    {
        if (perm.ControllerId != caster.PlayerId || perm.IsTapped) return false;
        if (!CardCharacteristicEvaluator.IsCreature(state, perm)) return true;
        return !perm.HasSummoningSickness || CardCharacteristicEvaluator.HasKeyword(state, perm, "Haste");
    }

    private static int ComputeSourcePriority(GameState state, CardInstance perm, IReadOnlyList<ManaColor> colors) =>
        (CardCharacteristicEvaluator.IsCreature(state, perm) ? 100 : 0)
        + (colors.Min(c => GetColorLifeCost(perm, c)) * 50)
        + (colors.Count * 10);

    private static bool SatisfyFixedColors(SolverContext ctx, ManaCost cost)
    {
        foreach (var color in FixedColors)
        {
            var required = cost.GetRequiredFixed(color);
            while (ctx.Pool.GetAmount(color) < required)
            {
                var source = PickSourceForColor(ctx, color);
                if (source is null) return false;
                ApplyTap(ctx, source.Card, color);
            }
        }

        return true;
    }

    private static bool SatisfyHybridColors(SolverContext ctx, ManaCost cost)
    {
        var colorOnlyCost = new ManaCost
        {
            White = cost.White, Blue = cost.Blue, Black = cost.Black,
            Red = cost.Red, Green = cost.Green, Colorless = cost.Colorless,
            HybridRequirements = cost.HybridRequirements
        };

        foreach (var hybrid in cost.HybridRequirements)
        {
            if (ManaPaymentSolver.CanPay(ctx.Pool, colorOnlyCost)) return true;
            var picked = PickBestHybridSource(ctx, hybrid.Options);
            if (picked is null) return false;
            ApplyTap(ctx, picked.Value.Source.Card, picked.Value.Color);
        }

        return ManaPaymentSolver.CanPay(ctx.Pool, colorOnlyCost);
    }

    private static AutoTapPlan SatisfyRemainingCost(
        SolverContext ctx, int availableLife, ManaCost cost,
        int additionalTax, int xValue, int genericReduction)
    {
        foreach (var source in ctx.Candidates)
        {
            var lifeLeft = Math.Max(0, availableLife - ctx.TotalLifeCost);
            if (ManaPaymentSolver.CanPay(ctx.Pool, cost, additionalTax, xValue, genericReduction, lifeLeft))
                return new AutoTapPlan(true, ctx.Taps, ctx.TotalLifeCost);

            if (ctx.Used.Contains(source.Card.InstanceId)) continue;
            ApplyTap(ctx, source.Card, ChooseBestGenericColor(source));
        }

        var finalLife = Math.Max(0, availableLife - ctx.TotalLifeCost);
        return ManaPaymentSolver.CanPay(ctx.Pool, cost, additionalTax, xValue, genericReduction, finalLife)
            ? new AutoTapPlan(true, ctx.Taps, ctx.TotalLifeCost)
            : AutoTapPlan.CannotAfford;
    }

    private static ManaSourceCandidate? PickSourceForColor(SolverContext ctx, ManaColor color) =>
        ctx.Candidates
            .Where(c => !ctx.Used.Contains(c.Card.InstanceId) && c.Colors.Contains(color))
            .OrderBy(c => GetColorLifeCost(c.Card, color))
            .ThenBy(c => c.PriorityScore)
            .FirstOrDefault();

    private static (ManaSourceCandidate Source, ManaColor Color)? PickBestHybridSource(
        SolverContext ctx, IReadOnlyList<ManaColor> options)
    {
        ManaSourceCandidate? bestSource = null;
        var bestColor = ManaColor.Colorless;
        var bestRank = int.MaxValue;

        foreach (var color in options)
        {
            var candidate = PickSourceForColor(ctx, color);
            if (candidate is null) continue;
            var rank = (GetColorLifeCost(candidate.Card, color) * 100) + candidate.PriorityScore;
            if (rank >= bestRank) continue;
            bestRank = rank;
            bestSource = candidate;
            bestColor = color;
        }

        return bestSource is null ? null : (bestSource, bestColor);
    }

    private static ManaColor ChooseBestGenericColor(ManaSourceCandidate source) =>
        source.Colors
            .OrderBy(c => GetColorLifeCost(source.Card, c))
            .ThenBy(c => c == ManaColor.Colorless ? 0 : 1)
            .First();

    private static void ApplyTap(SolverContext ctx, CardInstance perm, ManaColor color)
    {
        ctx.Used.Add(perm.InstanceId);
        ctx.Taps.Add(new AutoTapStep(perm.InstanceId, color));
        ctx.TotalLifeCost += GetColorLifeCost(perm, color);

        foreach (var (bundleColor, amount) in ManaProductionRules.GetTapManaBundle(ctx.State, perm, color))
        {
            ctx.Pool.Add(bundleColor, amount);
        }
    }

    private static int GetColorLifeCost(CardInstance perm, ManaColor color) =>
        ManaProductionRules.GetTapLifeCost(perm.Definition, color)
        + ManaProductionRules.GetTapSelfDamage(perm.Definition, color);
}
