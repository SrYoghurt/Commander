using System.Text.RegularExpressions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Traduce verbos de zonas, contadores, buffs y copias de Forge a <see cref="ScriptStep"/>.
/// </summary>
internal static partial class ForgeZoneAndBuffMapper
{
    [GeneratedRegex(@"toughnessGE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ToughnessGeRegex();

    public static ScriptStep MapPump(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var defined = p.GetValueOrDefault("Defined", "");
        if (defined.Contains("Valid", StringComparison.OrdinalIgnoreCase)
            && p.GetValueOrDefault("NumAtt", "").Equals("Double", StringComparison.OrdinalIgnoreCase))
        {
            return new()
            {
                Verb = ScriptVerb.PumpAll,
                PermanentFilter = ForgeParameterParser.ParsePermanentFilter(defined),
                DynamicAmount = ScriptDynamicAmount.DoubleCurrentStats
            };
        }

        var kind = p.TryGetValue("ValidTgts", out var raw) ? ForgeParameterParser.ParseTargetKind(raw) : TargetKind.None;
        var numAtt = p.GetValueOrDefault("NumAtt", "0");
        var numDef = p.GetValueOrDefault("NumDef", "0");
        var (pow, dynPow, sub) = ForgeParameterParser.ResolveSignedAmount(numAtt, svars);
        var (tgh, dynTgh, _) = ForgeParameterParser.ResolveSignedAmount(numDef, svars);
        var dynamicAmount = ResolveTargetDoubleAmount(numAtt, numDef, svars)
            ?? (dynPow != ScriptDynamicAmount.Fixed ? dynPow : dynTgh);
        return new()
        {
            Verb = ScriptVerb.PumpTarget,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            TargetSelf = defined.Equals("Self", StringComparison.OrdinalIgnoreCase),
            PowerDelta = pow,
            ToughnessDelta = tgh,
            DynamicAmount = dynamicAmount,
            DynamicSubtype = sub,
            Keywords = ParseKeywords(p)
        };
    }

    private static ScriptDynamicAmount? ResolveTargetDoubleAmount(string numAtt, string numDef, Dictionary<string, string> svars)
    {
        var doublesPower = numAtt.Equals("Double", StringComparison.OrdinalIgnoreCase)
            || (numAtt.TrimStart('+') is var key && svars.TryGetValue(key, out var expr) && expr.Contains("Targeted$CardPower", StringComparison.OrdinalIgnoreCase));
        if (!doublesPower) return null;
        return numDef.Equals("Double", StringComparison.OrdinalIgnoreCase)
            ? ScriptDynamicAmount.DoubleCurrentStats
            : ScriptDynamicAmount.DoubleCurrentPower;
    }

    public static ScriptStep MapPumpAll(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var validCards = p.GetValueOrDefault("ValidCards", "Creature.YouCtrl");
        var minToughness = ToughnessGeRegex().Match(validCards) is { Success: true } tm ? int.Parse(tm.Groups[1].Value) : 0;
        var (pow, dynPow, sub) = ForgeParameterParser.ResolveSignedAmount(p.GetValueOrDefault("NumAtt", "0"), svars);
        var (tgh, dynTgh, _) = ForgeParameterParser.ResolveSignedAmount(p.GetValueOrDefault("NumDef", "0"), svars);
        return new()
        {
            Verb = ScriptVerb.PumpAll,
            PermanentFilter = ForgeParameterParser.ParsePermanentFilter(validCards),
            MinToughnessFilter = minToughness,
            PowerDelta = pow,
            ToughnessDelta = tgh,
            DynamicAmount = dynPow != ScriptDynamicAmount.Fixed ? dynPow : dynTgh,
            DynamicSubtype = sub,
            Keywords = ParseKeywords(p)
        };
    }

    public static ScriptStep? MapPutCounter(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var counterType = ParseCounterType(p.GetValueOrDefault("CounterType", "P1P1"));
        if (counterType is null) return null;

        var defined = p.GetValueOrDefault("Defined", "");
        var isSelf = defined.Equals("Self", StringComparison.OrdinalIgnoreCase)
            || (!p.ContainsKey("ValidTgts") && string.IsNullOrEmpty(defined));
        var kind = isSelf ? TargetKind.None : ForgeParameterParser.ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Creature"));
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("CounterNum", "1"), svars, 1);
        return new()
        {
            Verb = counterType == CounterType.PlusOnePlusOne ? ScriptVerb.PutPlusOneCounter : ScriptVerb.PutCounter,
            CounterType = counterType.Value,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            TargetSelf = isSelf,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub
        };
    }

    public static ScriptStep MapToken(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var spec = ForgeTokenScriptParser.ParseFromSlug(p.GetValueOrDefault("TokenScript", ""));
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("TokenAmount", "1"), svars, 1);
        return new()
        {
            Verb = ScriptVerb.CreateToken,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub,
            TokenName = spec.Name,
            TokenTypeLine = spec.TypeLine,
            PowerDelta = spec.Power,
            ToughnessDelta = spec.Toughness,
            Keywords = spec.Keywords
        };
    }

    public static ScriptStep? MapCopyPermanent(Dictionary<string, string> p)
    {
        var defined = p.GetValueOrDefault("Defined", "");
        var isSelf = defined.Contains("TriggeredCard", StringComparison.OrdinalIgnoreCase)
            || defined.Equals("Self", StringComparison.OrdinalIgnoreCase);
        var kind = isSelf ? TargetKind.None : ForgeParameterParser.ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Creature.YouCtrl"));
        if (!isSelf && kind == TargetKind.None) return null;

        return new()
        {
            Verb = ScriptVerb.CopyPermanent,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            TargetSelf = isSelf,
            Amount = ForgeParameterParser.ParseInt(p, "NumCopies", 1),
            Keywords = ParseKeywords(p, "AddKeywords", "PumpKeywords")
        };
    }

    public static ScriptStep? MapChangeZone(Dictionary<string, string> p)
    {
        var origin = p.GetValueOrDefault("Origin", "");
        var dest = p.GetValueOrDefault("Destination", "");

        if (origin.Equals("Library", StringComparison.OrdinalIgnoreCase)) return ForgeLibrarySearchMapper.MapLibrarySearch(p, dest);
        if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase)) return MapFromBattlefield(p, dest);
        if (origin.Equals("Graveyard", StringComparison.OrdinalIgnoreCase)) return MapFromGraveyard(p, dest);
        if (origin.Equals("Stack", StringComparison.OrdinalIgnoreCase) && dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.BounceSpellOnStack, TargetKind = TargetKind.SpellOnStack, TargetPrompt = "Elige hechizo en la pila" };
        if (origin.Equals("Hand", StringComparison.OrdinalIgnoreCase) && dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase)
            && p.GetValueOrDefault("ChangeType", "").Contains("Land", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.PutLandFromHand, EntersTapped = p.GetValueOrDefault("Tapped", "").Equals("True", StringComparison.OrdinalIgnoreCase) };
        return null;
    }

    public static ScriptStep? MapChangeZoneAll(Dictionary<string, string> p)
    {
        var origin = p.GetValueOrDefault("Origin", "");
        var dest = p.GetValueOrDefault("Destination", "");
        var changeType = p.GetValueOrDefault("ChangeType", "Card");

        if (origin.Equals("Graveyard", StringComparison.OrdinalIgnoreCase) && dest.Equals("Exile", StringComparison.OrdinalIgnoreCase))
        {
            var kind = ForgeParameterParser.ParseOptionalTarget(p);
            return new() { Verb = ScriptVerb.ExilePlayerGraveyard, TargetKind = kind, TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind) };
        }
        if (origin.Equals("Graveyard", StringComparison.OrdinalIgnoreCase) && dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase)
            && changeType.Contains("Land", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.ReturnAllLandsFromGraveyard, EntersTapped = p.GetValueOrDefault("Tapped", "").Equals("True", StringComparison.OrdinalIgnoreCase) };
        if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.BounceAllMatching, PermanentFilter = ForgeParameterParser.ParsePermanentFilter(changeType) };
        if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && dest.Equals("Exile", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.ExileAllMatching, PermanentFilter = ForgeParameterParser.ParsePermanentFilter(changeType) };
        return null;
    }

    private static ScriptStep? MapFromBattlefield(Dictionary<string, string> p, string dest)
    {
        if (dest.Equals("Exile", StringComparison.OrdinalIgnoreCase)) return ForgeParameterParser.MapTargeted(ScriptVerb.ExileTarget, p, TargetKind.Creature);
        if (dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return p.ContainsKey("ValidTgts")
                ? ForgeParameterParser.MapTargeted(ScriptVerb.BounceTarget, p, TargetKind.NonlandPermanent)
                : new ScriptStep { Verb = ScriptVerb.BounceTarget, TargetKind = TargetKind.None, TargetSelf = true };
        if (dest.Equals("Library", StringComparison.OrdinalIgnoreCase)) return ForgeParameterParser.MapTargeted(ScriptVerb.TuckTarget, p, TargetKind.NonlandPermanent);
        return null;
    }

    private static ScriptStep? MapFromGraveyard(Dictionary<string, string> p, string dest)
    {
        if (dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.ReanimateTarget, TargetKind = TargetKind.CreatureInGraveyard, TargetPrompt = "Elige criatura en cementerio" };
        if (dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.RegrowthTarget, TargetKind = TargetKind.CardInGraveyard, TargetPrompt = "Elige carta en cementerio" };
        if (!dest.Equals("Exile", StringComparison.OrdinalIgnoreCase)) return null;

        var kind = p.GetValueOrDefault("ValidTgts", "Card").Equals("Creature", StringComparison.OrdinalIgnoreCase)
            ? TargetKind.CreatureInGraveyard
            : TargetKind.CardInGraveyard;
        return new() { Verb = ScriptVerb.ExileFromGraveyard, TargetKind = kind, TargetPrompt = "Elige carta en cementerio" };
    }

    private static CounterType? ParseCounterType(string raw) => raw.Trim().ToUpperInvariant() switch
    {
        "P1P1" => CounterType.PlusOnePlusOne, "M1M1" => CounterType.MinusOneMinusOne, "CHARGE" => CounterType.Charge,
        "OIL" => CounterType.Oil, "SHIELD" => CounterType.Shield, "STUN" => CounterType.Stun, "LOYALTY" => CounterType.Loyalty,
        "LORE" => CounterType.Lore, "FINALITY" => CounterType.Finality, "ICE" => CounterType.Ice, "FIRE" => CounterType.Fire, "KICK" => CounterType.Kick,
        _ => null
    };

    private static string[] ParseKeywords(Dictionary<string, string> p, params string[] keys)
    {
        var keyList = keys.Length > 0 ? keys : ["KW"];
        var found = new List<string>();
        foreach (var key in keyList)
        {
            if (!p.TryGetValue(key, out var raw)) continue;
            foreach (var token in raw.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                if (!token.StartsWith("HIDDEN", StringComparison.OrdinalIgnoreCase)) found.Add(token);
        }
        return found.ToArray();
    }
}
