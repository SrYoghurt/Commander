using System.Text.RegularExpressions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Parsea cantidades dinámicas (SVar:X:Count$), objetivos y filtros de permanentes desde parámetros de Forge.
/// </summary>
internal static partial class ForgeParameterParser
{
    [GeneratedRegex(@"^Count\$Valid\s+([A-Za-z]+)\.YouCtrl$", RegexOptions.IgnoreCase)]
    private static partial Regex CountValidYouCtrlRegex();

    [GeneratedRegex(@"^Count\$CardCounters\.([A-Za-z0-9_]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex CountCardCountersRegex();

    public static (int Amount, ScriptDynamicAmount Dynamic, string Subtype) ResolveSignedAmount(
        string raw, Dictionary<string, string> svars) =>
        ResolveAmount(raw.Trim().TrimStart('+'), svars, 0);

    public static (int Amount, ScriptDynamicAmount Dynamic, string Subtype) ResolveAmount(
        string raw, Dictionary<string, string> svars, int fallback)
    {
        var trimmed = raw.Trim();
        if (int.TryParse(trimmed, out var fixedVal)) return (fixedVal, ScriptDynamicAmount.Fixed, string.Empty);
        if (!svars.TryGetValue(trimmed, out var expr)) return (fallback, ScriptDynamicAmount.Fixed, string.Empty);
        return ParseDynamicExpr(expr.Trim(), fallback);
    }

    public static ScriptPermanentFilter ParsePermanentFilter(string raw)
    {
        if (raw.Contains("Creature.nonElemental", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.NonElementalCreature;
        if (raw.Contains("Creature.YouCtrl", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.ControlledCreature;
        if (raw.Contains("Creature", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.Creature;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase) && raw.Contains("Enchantment", StringComparison.OrdinalIgnoreCase))
            return ScriptPermanentFilter.ArtifactOrEnchantment;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.Artifact;
        if (raw.Contains("Enchantment", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.Enchantment;
        if (raw.Contains("Permanent.YouCtrl", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.ControlledPermanent;
        if (raw.Contains("Permanent.nonLand", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.NonlandPermanent;
        if (raw.Contains("Land.YouCtrl", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.ControlledLand;
        if (raw.Contains("Land", StringComparison.OrdinalIgnoreCase)) return ScriptPermanentFilter.Land;
        return ScriptPermanentFilter.Any;
    }

    public static ScriptStep MapTargeted(ScriptVerb verb, Dictionary<string, string> p, TargetKind fallback, int amount = 1)
    {
        var kind = p.TryGetValue("ValidTgts", out var raw) ? ParseTargetKind(raw) : fallback;
        return new() { Verb = verb, TargetKind = kind, TargetPrompt = BuildTargetPrompt(kind), Amount = amount };
    }

    public static TargetKind ParseOptionalTarget(Dictionary<string, string> p) =>
        p.TryGetValue("ValidTgts", out var raw) ? ParseTargetKind(raw) : TargetKind.None;

    public static TargetKind ParseTargetKind(string raw)
    {
        if (raw.Equals("Any", StringComparison.OrdinalIgnoreCase) || raw.Contains("Creature,Player", StringComparison.OrdinalIgnoreCase))
            return TargetKind.CreatureOrPlayer;
        if (raw.Contains("Spell", StringComparison.OrdinalIgnoreCase)) return TargetKind.SpellOnStack;
        if (raw.Contains("Creature.YouCtrl", StringComparison.OrdinalIgnoreCase)) return TargetKind.ControlledCreature;
        if (raw.Contains("Creature", StringComparison.OrdinalIgnoreCase)) return TargetKind.Creature;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase) && raw.Contains("Enchantment", StringComparison.OrdinalIgnoreCase))
            return TargetKind.ArtifactOrEnchantment;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase)) return TargetKind.Artifact;
        if (raw.Contains("Land.nonBasic", StringComparison.OrdinalIgnoreCase)) return TargetKind.NonbasicLand;
        if (raw.Contains("Land", StringComparison.OrdinalIgnoreCase)) return TargetKind.Land;
        if (raw.Contains("Permanent.nonLand", StringComparison.OrdinalIgnoreCase) || raw.Contains("nonLand", StringComparison.OrdinalIgnoreCase))
            return TargetKind.NonlandPermanent;
        if (raw.Contains("Permanent", StringComparison.OrdinalIgnoreCase)) return TargetKind.Permanent;
        if (raw.Contains("Player", StringComparison.OrdinalIgnoreCase) || raw.Contains("Opponent", StringComparison.OrdinalIgnoreCase))
            return TargetKind.Player;
        return TargetKind.None;
    }

    public static string BuildTargetPrompt(TargetKind kind) => kind switch
    {
        TargetKind.CreatureOrPlayer => "Elige criatura o jugador objetivo",
        TargetKind.Creature => "Elige criatura objetivo",
        TargetKind.ControlledCreature => "Elige criatura controlada",
        TargetKind.Player => "Elige jugador objetivo",
        TargetKind.Artifact => "Elige artefacto objetivo",
        TargetKind.ArtifactOrEnchantment => "Elige artefacto o encantamiento",
        TargetKind.Permanent => "Elige permanente objetivo",
        TargetKind.NonlandPermanent => "Elige permanente no tierra",
        TargetKind.Land => "Elige tierra objetivo",
        TargetKind.NonbasicLand => "Elige tierra no básica",
        TargetKind.SpellOnStack => "Elige hechizo en la pila",
        TargetKind.CardInGraveyard => "Elige carta en cementerio",
        TargetKind.CreatureInGraveyard => "Elige criatura en cementerio",
        _ => string.Empty
    };

    public static int ParseInt(Dictionary<string, string> p, string key, int fallback) =>
        p.TryGetValue(key, out var raw) && int.TryParse(raw.Trim(), out var v) ? v : fallback;

    public static bool IsTriggeredPlayer(Dictionary<string, string> p)
    {
        var defined = p.GetValueOrDefault("Defined", "");
        return defined.Contains("TriggeredPlayer", StringComparison.OrdinalIgnoreCase)
            || defined.Contains("TriggeredCardController", StringComparison.OrdinalIgnoreCase)
            || defined.Contains("TriggeredActivator", StringComparison.OrdinalIgnoreCase);
    }

    public static ManaColor ExtractFirstComboColor(string raw)
    {
        foreach (var token in raw.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.Equals("W", StringComparison.OrdinalIgnoreCase)) return ManaColor.White;
            if (token.Equals("U", StringComparison.OrdinalIgnoreCase)) return ManaColor.Blue;
            if (token.Equals("B", StringComparison.OrdinalIgnoreCase)) return ManaColor.Black;
            if (token.Equals("R", StringComparison.OrdinalIgnoreCase)) return ManaColor.Red;
            if (token.Equals("G", StringComparison.OrdinalIgnoreCase)) return ManaColor.Green;
        }
        return ManaColor.Colorless;
    }

    private static (int Amount, ScriptDynamicAmount Dynamic, string Subtype) ParseDynamicExpr(string expr, int fallback)
    {
        if (expr.Equals("Count$Valid Creature.YouCtrl", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.ControlledCreatures, "");
        if (expr.Equals("Count$Valid Land.YouCtrl", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.ControlledLands, "");
        if (CountValidYouCtrlRegex().Match(expr) is { Success: true } subMatch) return (0, ScriptDynamicAmount.ControlledSubtype, subMatch.Groups[1].Value);
        if (expr.Equals("Count$CardPower", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.SourcePower, "");
        if (CountCardCountersRegex().Match(expr) is { Success: true } cntMatch) return (0, ScriptDynamicAmount.SourceCounters, cntMatch.Groups[1].Value);
        if (expr.Equals("TriggeredCard$CardPower", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.TriggeredCardPower, "");
        if (expr.Contains("CardManaCost", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.TriggeredSpellManaValue, "");
        if (expr.Equals("TriggerCount$Amount", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.TriggeredAmount, "");
        if (expr.Equals("Count$xPaid", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.XPaid, "");
        if (expr.Contains("TotalCommanderCast", StringComparison.OrdinalIgnoreCase)) return (0, ScriptDynamicAmount.TotalCommanderCastCount, "");
        return (fallback, ScriptDynamicAmount.Fixed, "");
    }
}
