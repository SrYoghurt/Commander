using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de hechizos modales (Choose one) para el motor y la UI.
/// </summary>
internal static class ModalSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Rakdos Charm"] = Modal(
            new("Exiliar cementerio de un jugador", TargetKind.Player, "Elige jugador objetivo", ExilePlayerGraveyard),
            new("Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo", (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new("Cada criatura hace 1 daño a su controlador", TargetKind.None, string.Empty, EachCreatureDamagesController));

        map["Pyroblast"] = Modal(
            new("Contrarrestar hechizo si es azul", TargetKind.SpellOnStack, "Elige hechizo en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e, onlyIfBlue: true)),
            new("Destruir permanente si es azul", TargetKind.Permanent, "Elige permanente objetivo", (s, i, e) => DestroyBluePermanent(s, i, e)));

        map["Red Elemental Blast"] = Modal(
            new("Contrarrestar hechizo azul", TargetKind.SpellOnStack, "Elige hechizo azul en la pila", (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e, onlyIfBlue: true), (s, _, t) => SpellCastRules.RequireBlueSpellOnStack(s, t)),
            new("Destruir permanente azul", TargetKind.Permanent, "Elige permanente azul objetivo", (s, i, e) => DestroyBluePermanent(s, i, e), (s, _, t) => SpellCastRules.RequireBluePermanent(s, t)));

        map["Final Showdown"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, AllowMultipleModes: true, Modes:
        [
            new("+ {1}: Todas las criaturas pierden habilidades EOT", TargetKind.None, string.Empty,
                (s, _, _) => { foreach (var id in s.Battlefield) { var c = s.GetCard(id); if (CardCharacteristicEvaluator.IsCreature(s, c)) c.UntilEndOfTurnKeywords.Clear(); } },
                AdditionalManaCost: "{1}"),
            new("+ {1}: Criatura que controlas gana Indestructible EOT", TargetKind.None, string.Empty,
                (s, i, e) => Engine.CardChoiceManager.Queue(s, i.ControllerId, "Final Showdown", "Elige una criatura que controles para darle Indestructible",
                    Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]), CardChoiceOperation.SelectOnly, 1, 1, e,
                    Engine.CardChoiceContinuations.GrantIndestructibleEotFor(i.ControllerId)),
                AdditionalManaCost: "{1}"),
            new("+ {3}{W}{W}: Destruir todas las criaturas", TargetKind.None, string.Empty,
                (s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s, c => CardCharacteristicEvaluator.IsCreature(s, c), e),
                AdditionalManaCost: "{3}{W}{W}")
        ]);

        // P-21: exilio modal de tipos de permanentes y cementerios usado en Multiverse Reforged.
        map["Farewell"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, AllowMultipleModes: true, Modes:
        [
            new("Exilia todos los artefactos", TargetKind.None, string.Empty,
                (s, _, e) => ExilePermanentsOfType(s, "Artifact", e)),
            new("Exilia todas las criaturas", TargetKind.None, string.Empty,
                (s, _, e) => ExilePermanentsOfType(s, "Creature", e)),
            new("Exilia todos los encantamientos", TargetKind.None, string.Empty,
                (s, _, e) => ExilePermanentsOfType(s, "Enchantment", e)),
            new("Exilia todos los cementerios", TargetKind.None, string.Empty, ExileAllGraveyards)
        ]);
    }

    private static SpellEffectDefinition Modal(params SpellModeDefinition[] modes) =>
        new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes: modes);

    private static void ExilePlayerGraveyard(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Players.FirstOrDefault(p => p.PlayerId == item.TargetIds[0] && !p.HasLost);
        if (target is null) return;

        foreach (var cardId in target.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }

    private static void EachCreatureDamagesController(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var creature = state.GetCard(permanentId);
            if (!CardCharacteristicEvaluator.IsCreature(state, creature)) continue;

            var controller = state.GetPlayer(creature.ControllerId);
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, creature, controller.PlayerId, 1, isCombatDamage: false, targetIsPlayer: true);
            if (dmg <= 0) continue;
            ResourceEffectHandlers.AdjustLife(controller, -dmg, events);
            events.Add(new DamageDealtEvent(creature.InstanceId, controller.PlayerId, dmg, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }

    private static void DestroyBluePermanent(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)) return;
        if (!InteractionEffectHandlers.IsBlueCard(target.Definition)) return;
        InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
    }

    private static void ExilePermanentsOfType(GameState state, string type, List<GameEvent> events)
    {
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var permanent = state.GetCard(permanentId);
            if (!LayerEvaluator.Evaluate(state, permanent).Types.Contains(type, StringComparer.OrdinalIgnoreCase)) continue;
            state.MoveCardZone(permanentId, Zone.Exile);
            events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Exile));
        }
    }

    private static void ExileAllGraveyards(GameState state, StackItem _, List<GameEvent> events)
    {
        foreach (var cardId in state.Players.SelectMany(player => player.Graveyard).ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
        }
    }
}
