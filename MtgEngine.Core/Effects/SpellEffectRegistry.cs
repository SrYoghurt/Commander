using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de efectos Nivel 1–3 por nombre de carta sin cadenas de switch.
/// </summary>
public static class SpellEffectRegistry
{
    private static readonly Dictionary<string, SpellEffectDefinition> Registry = BuildRegistry();

    public static TargetKind GetTargetKind(string cardName) =>
        Registry.TryGetValue(cardName, out var def) ? def.TargetKind : TargetKind.None;

    public static string GetTargetPrompt(string cardName) =>
        Registry.TryGetValue(cardName, out var def) ? def.TargetPrompt : string.Empty;

    public static bool TryResolve(GameState state, StackItem item, string cardName, List<GameEvent> events)
    {
        if (!Registry.TryGetValue(cardName, out var def))
        {
            return false;
        }

        if (def.TargetKind != TargetKind.None &&
            (item.TargetIds.Count == 0 || !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, def.TargetKind, item.TargetIds[0])))
        {
            return true;
        }

        def.Resolve(state, item, events);
        return true;
    }

    private static Dictionary<string, SpellEffectDefinition> BuildRegistry()
    {
        var map = new Dictionary<string, SpellEffectDefinition>(StringComparer.OrdinalIgnoreCase);

        // Ramp y rituales (Nivel 1)
        map["Rampant Growth"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, true, null, e));
        map["Farseek"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, true, ["Plains", "Island", "Swamp", "Mountain"], e));
        map["Nature's Lore"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, false, ["Forest"], e));
        map["Three Visits"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 0, false, ["Forest"], e));
        map["Skyshroud Claim"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 2, 0, false, ["Forest"], e));
        map["Cultivate"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 1, true, null, e));
        map["Kodama's Reach"] = NoTarget((s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 1, 1, true, null, e));
        map["Dark Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Black, 3, e));
        map["Pyretic Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 3, e));
        map["Desperate Ritual"] = NoTarget((s, i, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 3, e));

        // Robo de cartas (Nivel 3)
        map["Opt"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e));
        map["Consider"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e));
        map["Night's Whisper"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 2, 2, e));
        map["Sign in Blood"] = Target(TargetKind.Player, "Elige jugador objetivo", (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 2, 2, e));
        map["Brainstorm"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 3, 0, e));
        map["Harmonize"] = NoTarget((s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 3, 0, e));

        // Interacción puntual, daño y counterspells (Nivel 3)
        map["Lightning Bolt"] = Target(TargetKind.CreatureOrPlayer, "Elige criatura o jugador objetivo", (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 3, e));
        map["Swords to Plowshares"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, true, false, e));
        map["Path to Exile"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, false, true, e));
        map["Beast Within"] = Target(TargetKind.Permanent, "Elige permanente objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, true, false, 0, e));
        map["Assassin's Trophy"] = Target(TargetKind.Permanent, "Elige permanente objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, true, 0, e));
        map["Abrupt Decay"] = Target(TargetKind.NonlandPermanent, "Elige permanente no tierra", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Terminate"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Infernal Grasp"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 2, e));
        map["Feed the Swarm"] = Target(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 2, e));
        map["Bedevil"] = Target(TargetKind.NonlandPermanent, "Elige artefacto/criatura/planeswalker", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Withering Torment"] = Target(TargetKind.NonlandPermanent, "Elige criatura o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 2, e));
        map["Disenchant"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Nature's Claim"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Wear Down"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Tear Asunder"] = Target(TargetKind.ArtifactOrEnchantment, "Elige artefacto o encantamiento", (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, false, false, e));
        map["Chaos Warp"] = Target(TargetKind.Permanent, "Elige permanente objetivo", InteractionEffectHandlers.ChaosWarpTarget);
        map["Counterspell"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));
        map["Dovin's Veto"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));
        map["An Offer You Can't Refuse"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 2, e));
        map["Pyroblast"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));
        map["Red Elemental Blast"] = Target(TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e));

        // Limpiezas de mesa (Nivel 3)
        map["Blasphemous Act"] = NoTarget((s, i, e) => InteractionEffectHandlers.DamageAllCreatures(s, i.SourceInstanceId, 13, e));
        map["Anger of the Gods"] = NoTarget((s, i, e) => InteractionEffectHandlers.DamageAllCreatures(s, i.SourceInstanceId, 3, e));
        map["Supreme Verdict"] = NoTarget((s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s, CardTypeHelper.IsCreature, e));
        map["Culling Ritual"] = NoTarget((s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s, d => !CardTypeHelper.IsLand(d) && d.ManaValue <= 2, e));

        return map;
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);

    private static SpellEffectDefinition Target(
        TargetKind kind,
        string prompt,
        Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(kind, prompt, resolve);
}
