using System.Text.RegularExpressions;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Parsea costes de habilidades activadas AB$ de Forge (maná, tap, sacrificio, vida, lealtad, descarte).
/// </summary>
internal static partial class ForgeCostParser
{
    [GeneratedRegex(@"^PayLife<(\d+)>$", RegexOptions.IgnoreCase)]
    private static partial Regex PayLifeRegex();

    [GeneratedRegex(@"^(Add|Sub)Counter<(\d+)/LOYALTY>$", RegexOptions.IgnoreCase)]
    private static partial Regex LoyaltyCostRegex();

    [GeneratedRegex(@"^Discard<(\d+)/([^>]+)>$", RegexOptions.IgnoreCase)]
    private static partial Regex DiscardCostRegex();

    [GeneratedRegex(@"^Sac<1/([A-Za-z.]+)[^>]*>$", RegexOptions.IgnoreCase)]
    private static partial Regex SacCostRegex();

    [GeneratedRegex(@"^([0-9]+|[WUBRGC]|(?:[WUBRG]/[WUBRGP2]))$", RegexOptions.IgnoreCase)]
    private static partial Regex ManaCostTokenRegex();

    public readonly record struct ParsedCost(
        string ManaCost,
        bool RequiresTap,
        bool SacrificeSelf,
        bool ExileSelf,
        int LifeCost,
        int LoyaltyDelta,
        bool SorcerySpeedOnly,
        bool OncePerTurn,
        int DiscardCount,
        bool DiscardLandOnly,
        string? SacrificeType,
        bool SacrificeNotSelf);

    public static bool TryParse(Dictionary<string, string> p, out ParsedCost cost)
    {
        var rawCost = p.GetValueOrDefault("Cost", "");
        var manaParts = new List<string>();
        bool tap = false, sacSelf = false, exileSelf = false, discardLand = false, sacNotSelf = false;
        int lifeCost = 0, loyaltyDelta = 0, discardCount = 0;
        string? sacType = null;

        foreach (var token in rawCost.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (token.Equals("T", StringComparison.OrdinalIgnoreCase)) { tap = true; continue; }
            if (token.Equals("Sac<1/CARDNAME>", StringComparison.OrdinalIgnoreCase)) { sacSelf = true; continue; }
            if (token.Equals("Exile<1/CARDNAME>", StringComparison.OrdinalIgnoreCase)) { exileSelf = true; continue; }
            if (PayLifeRegex().Match(token) is { Success: true } lifeMatch) { lifeCost += int.Parse(lifeMatch.Groups[1].Value); continue; }
            if (LoyaltyCostRegex().Match(token) is { Success: true } loyMatch)
            {
                var delta = int.Parse(loyMatch.Groups[2].Value);
                loyaltyDelta += loyMatch.Groups[1].Value.Equals("Add", StringComparison.OrdinalIgnoreCase) ? delta : -delta;
                continue;
            }
            if (DiscardCostRegex().Match(token) is { Success: true } discMatch)
            {
                discardCount += int.Parse(discMatch.Groups[1].Value);
                discardLand = discMatch.Groups[2].Value.Contains("Land", StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (SacCostRegex().Match(token) is { Success: true } sacMatch)
            {
                var rawType = sacMatch.Groups[1].Value;
                sacNotSelf = rawType.Contains("Other", StringComparison.OrdinalIgnoreCase);
                sacType = rawType.Split('.')[0];
                continue;
            }
            if (ManaCostTokenRegex().IsMatch(token)) { manaParts.Add($"{{{token.ToUpperInvariant()}}}"); continue; }

            cost = default;
            return false;
        }

        var sorcery = p.GetValueOrDefault("SorcerySpeed", "").Equals("True", StringComparison.OrdinalIgnoreCase)
            || p.GetValueOrDefault("Planeswalker", "").Equals("True", StringComparison.OrdinalIgnoreCase)
            || loyaltyDelta != 0;
        var oncePerTurn = p.GetValueOrDefault("ActivationLimit", "") == "1";
        cost = new(string.Concat(manaParts), tap, sacSelf, exileSelf, lifeCost, loyaltyDelta, sorcery, oncePerTurn, discardCount, discardLand, sacType, sacNotSelf);
        return true;
    }
}
