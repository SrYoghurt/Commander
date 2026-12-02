using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Traduce un bloque de parámetros SP$/AB$/DB$ de Forge a un <see cref="ScriptStep"/> ejecutable.
/// </summary>
internal static class ForgeStepMapper
{
    public static ScriptStep? MapStep(
        string verb,
        Dictionary<string, string> p,
        Dictionary<string, string> svars,
        HashSet<string> visitedSvars,
        List<string> unsupported)
    {
        if (verb.Equals("Cleanup", StringComparison.OrdinalIgnoreCase)) return null;

        var step = MapSingleVerb(verb, p, svars);
        if (step is null)
        {
            unsupported.Add(verb);
            return null;
        }

        if (!p.TryGetValue("SubAbility", out var subKey) || !svars.TryGetValue(subKey, out var subLine))
            return step;

        if (!visitedSvars.Add(subKey)) return step;
        var subStep = ForgeScriptParser.ParseDbLine(subLine, svars, visitedSvars, unsupported);
        return subStep is null ? step : step with { SubSteps = [subStep] };
    }

    private static ScriptStep? MapSingleVerb(string verb, Dictionary<string, string> p, Dictionary<string, string> svars) => verb switch
    {
        "DealDamage" => MapDealDamage(p, svars),
        "DamageAll" => MapDamageAll(p, svars),
        "Destroy" => ForgeParameterParser.MapTargeted(ScriptVerb.DestroyTarget, p, TargetKind.Creature),
        "DestroyAll" => MapDestroyAll(p),
        "Draw" => MapDraw(p, svars),
        "GainLife" => MapLifeStep(ScriptVerb.GainLife, p, svars),
        "LoseLife" => MapLifeStep(ScriptVerb.LoseLife, p, svars),
        "Mill" => MapMill(p),
        "Counter" => new() { Verb = ScriptVerb.CounterSpell, TargetKind = TargetKind.SpellOnStack, TargetPrompt = "Elige hechizo en la pila" },
        "Mana" => MapMana(p, svars),
        "ManaReflected" => new() { Verb = ScriptVerb.AddMana, ManaColor = ManaColor.Green, Amount = 1 },
        "Pump" => ForgeZoneAndBuffMapper.MapPump(p, svars),
        "PumpAll" => ForgeZoneAndBuffMapper.MapPumpAll(p, svars),
        "PutCounter" => ForgeZoneAndBuffMapper.MapPutCounter(p, svars),
        "Token" => ForgeZoneAndBuffMapper.MapToken(p, svars),
        "CopyPermanent" => ForgeZoneAndBuffMapper.MapCopyPermanent(p),
        "CopySpellAbility" => MapCopySpell(p, svars),
        "ChangeZone" => ForgeZoneAndBuffMapper.MapChangeZone(p),
        "ChangeZoneAll" => ForgeZoneAndBuffMapper.MapChangeZoneAll(p),
        "Untap" => MapTapOrUntap(ScriptVerb.UntapPermanent, p),
        "Tap" => MapTapOrUntap(ScriptVerb.TapPermanent, p),
        "UntapAll" => MapUntapAll(p),
        "Discard" => new() { Verb = ScriptVerb.DiscardCards, Amount = ForgeParameterParser.ParseInt(p, "NumCards", 1), TargetTriggeredPlayer = ForgeParameterParser.IsTriggeredPlayer(p) },
        "Fight" => ForgeParameterParser.MapTargeted(ScriptVerb.FightTarget, p, TargetKind.Creature),
        "Dig" => new() { Verb = ScriptVerb.DigTopToHand, Amount = ForgeParameterParser.ParseInt(p, "DigNum", 3), SearchMaxSelect = ForgeParameterParser.ParseInt(p, "ChangeNum", 1) },
        "DigUntil" => ForgeLibrarySearchMapper.MapDigUntil(p),
        "Sacrifice" => MapSacrifice(p),
        "GainControl" => MapGainControl(p),
        "Scry" => new() { Verb = ScriptVerb.Scry, Amount = ForgeParameterParser.ParseInt(p, "ScryNum", 1) },
        "Surveil" => new() { Verb = ScriptVerb.Surveil, Amount = ForgeParameterParser.ParseInt(p, "Amount", 1) },
        "Regenerate" => ForgeParameterParser.MapTargeted(ScriptVerb.RegenerateTarget, p, TargetKind.Creature),
        "AddTurn" => new() { Verb = ScriptVerb.AddExtraTurn, Amount = ForgeParameterParser.ParseInt(p, "NumTurns", 1) },
        "Animate" when p.GetValueOrDefault("Defined", "").Equals("Self", StringComparison.OrdinalIgnoreCase) =>
            new() { Verb = ScriptVerb.AnimateSelf, TargetSelf = true },
        _ => null
    };

    private static ScriptStep MapMill(Dictionary<string, string> p)
    {
        var kind = ForgeParameterParser.ParseOptionalTarget(p);
        return new() { Verb = ScriptVerb.MillCards, Amount = ForgeParameterParser.ParseInt(p, "NumCards", 1), TargetKind = kind, TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind) };
    }

    private static ScriptStep MapDealDamage(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var eachOpp = p.GetValueOrDefault("Defined", "").Contains("Opponent", StringComparison.OrdinalIgnoreCase);
        var trigPlayer = ForgeParameterParser.IsTriggeredPlayer(p);
        var kind = eachOpp || trigPlayer ? TargetKind.None : ForgeParameterParser.ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Any"));
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("NumDmg", "1"), svars, 1);
        return new()
        {
            Verb = ScriptVerb.DealDamage,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            AffectsEachOpponent = eachOpp,
            TargetTriggeredPlayer = trigPlayer
        };
    }

    private static ScriptStep MapDamageAll(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var filter = ForgeParameterParser.ParsePermanentFilter(p.GetValueOrDefault("ValidCards", "Creature"));
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("NumDmg", "1"), svars, 1);
        var verb = filter == ScriptPermanentFilter.Creature ? ScriptVerb.DamageAllCreatures : ScriptVerb.DamageAllMatching;
        return new() { Verb = verb, PermanentFilter = filter, Amount = amt, DynamicAmount = dyn, DynamicSubtype = sub };
    }

    private static ScriptStep? MapDestroyAll(Dictionary<string, string> p)
    {
        var filter = ForgeParameterParser.ParsePermanentFilter(p.GetValueOrDefault("ValidCards", ""));
        if (filter == ScriptPermanentFilter.Any) return null;
        return filter == ScriptPermanentFilter.Creature
            ? new() { Verb = ScriptVerb.DestroyAllCreatures, PermanentFilter = filter }
            : new() { Verb = ScriptVerb.DestroyAllMatching, PermanentFilter = filter };
    }

    private static ScriptStep MapDraw(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("NumCards", "1"), svars, 1);
        var kind = ForgeParameterParser.ParseOptionalTarget(p);
        return new()
        {
            Verb = ScriptVerb.DrawCards,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            TargetTriggeredPlayer = ForgeParameterParser.IsTriggeredPlayer(p)
        };
    }

    private static ScriptStep MapLifeStep(ScriptVerb verb, Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("LifeAmount", "1"), svars, 1);
        return new()
        {
            Verb = verb,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub,
            AffectsEachOpponent = p.GetValueOrDefault("Defined", "").Contains("Opponent", StringComparison.OrdinalIgnoreCase),
            TargetTriggeredPlayer = ForgeParameterParser.IsTriggeredPlayer(p)
        };
    }

    private static ScriptStep? MapMana(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var raw = p.GetValueOrDefault("Produced", "C").Trim();
        var color = raw switch
        {
            "W" => ManaColor.White, "U" => ManaColor.Blue, "B" => ManaColor.Black,
            "R" => ManaColor.Red, "G" => ManaColor.Green, "C" => ManaColor.Colorless,
            "Any" or "Chosen" => ManaColor.Green,
            _ when raw.StartsWith("Combo", StringComparison.OrdinalIgnoreCase) => ForgeParameterParser.ExtractFirstComboColor(raw),
            _ => (ManaColor?)null
        };
        if (color is null) return null;
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("Amount", "1"), svars, 1);
        return new() { Verb = ScriptVerb.AddMana, ManaColor = color.Value, Amount = amt, DynamicAmount = dyn, DynamicSubtype = sub };
    }

    private static ScriptStep MapCopySpell(Dictionary<string, string> p, Dictionary<string, string> svars)
    {
        var isTriggered = p.GetValueOrDefault("Defined", "").Contains("TriggeredSpell", StringComparison.OrdinalIgnoreCase);
        var kind = isTriggered ? TargetKind.None : TargetKind.SpellOnStack;
        var (amt, dyn, sub) = ForgeParameterParser.ResolveAmount(p.GetValueOrDefault("Amount", "1"), svars, 1);
        return new()
        {
            Verb = ScriptVerb.CopySpell,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            TargetTriggeredObject = isTriggered,
            Amount = amt,
            DynamicAmount = dyn,
            DynamicSubtype = sub
        };
    }

    private static ScriptStep MapTapOrUntap(ScriptVerb verb, Dictionary<string, string> p)
    {
        var defined = p.GetValueOrDefault("Defined", "");
        var isTriggered = defined.Contains("TriggeredCard", StringComparison.OrdinalIgnoreCase);
        var isSelf = defined.Equals("Self", StringComparison.OrdinalIgnoreCase);
        var kind = isTriggered || isSelf ? TargetKind.None : ForgeParameterParser.ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Permanent"));
        return new() { Verb = verb, TargetKind = kind, TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind), TargetTriggeredObject = isTriggered, TargetSelf = isSelf };
    }

    private static ScriptStep? MapUntapAll(Dictionary<string, string> p)
    {
        var valid = p.GetValueOrDefault("ValidCards", "");
        if (valid.Contains("Land", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.UntapLands, PermanentFilter = ScriptPermanentFilter.ControlledLand, Amount = 10 };
        return valid.Contains("Creature", StringComparison.OrdinalIgnoreCase)
            ? new() { Verb = ScriptVerb.UntapAll, PermanentFilter = ForgeParameterParser.ParsePermanentFilter(valid) }
            : null;
    }

    private static ScriptStep? MapSacrifice(Dictionary<string, string> p) =>
        p.GetValueOrDefault("SacValid", "").Equals("Self", StringComparison.OrdinalIgnoreCase)
            ? new() { Verb = ScriptVerb.SacrificeSelf, TargetSelf = true }
            : null;

    private static ScriptStep MapGainControl(Dictionary<string, string> p)
    {
        var kind = ForgeParameterParser.ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Permanent"));
        var kws = p.TryGetValue("AddKWs", out var raw) ? raw.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : [];
        return new()
        {
            Verb = ScriptVerb.GainControlTarget,
            TargetKind = kind,
            TargetPrompt = ForgeParameterParser.BuildTargetPrompt(kind),
            UntapOnGainControl = p.GetValueOrDefault("Untap", "").Equals("True", StringComparison.OrdinalIgnoreCase),
            LoseControlAtEndOfTurn = p.GetValueOrDefault("LoseControl", "").Equals("EOT", StringComparison.OrdinalIgnoreCase),
            Keywords = kws
        };
    }
}
