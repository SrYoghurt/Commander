using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Reglas declarativas para Convoke (CR 702.51) y Connive (CR 701.47, ej. Lethal Scheme).
/// </summary>
public static class ConvokeRules
{
    private static readonly (string Symbol, ManaColor Color)[] ColorTable =
    [
        ("W", ManaColor.White),
        ("U", ManaColor.Blue),
        ("B", ManaColor.Black),
        ("R", ManaColor.Red),
        ("G", ManaColor.Green)
    ];

    public static bool HasConvoke(CardDefinition definition) =>
        definition.Keywords.Any(k => k.Equals("Convoke", StringComparison.OrdinalIgnoreCase))
        || definition.OracleText.Contains("Convoke", StringComparison.OrdinalIgnoreCase);

    public static bool HasConvoke(GameState state, int playerId, CardInstance card) =>
        HasConvoke(card.Definition)
        || (card.CurrentZone == Zone.Exile
            && !CardTypeHelper.IsCreature(card.Definition)
            && state.Battlefield.Any(id =>
            {
                var perm = state.GetCard(id);
                return perm.ControllerId == playerId
                    && CardFaceHelper.GetName(perm).Equals("Party Thrasher", StringComparison.OrdinalIgnoreCase);
            }));

    public static string? ValidateSelection(
        GameState state, int playerId, CardInstance card, IReadOnlyList<int>? creatureIds)
    {
        if (creatureIds is null || creatureIds.Count == 0) return null;
        if (!HasConvoke(state, playerId, card)) return $"{card.Definition.Name} no tiene Convoke.";
        return ValidateCreatureIds(state, playerId, creatureIds);
    }

    public static string? ValidateSelection(
        GameState state, int playerId, CardDefinition spellDef, IReadOnlyList<int>? creatureIds)
    {
        if (creatureIds is null || creatureIds.Count == 0) return null;
        if (!HasConvoke(spellDef)) return $"{spellDef.Name} no tiene Convoke.";
        return ValidateCreatureIds(state, playerId, creatureIds);
    }

    private static string? ValidateCreatureIds(GameState state, int playerId, IReadOnlyList<int> creatureIds)
    {
        if (creatureIds.Distinct().Count() != creatureIds.Count) return "No puedes girar la misma criatura más de una vez para Convoke.";

        foreach (var id in creatureIds)
        {
            if (!state.Cards.TryGetValue(id, out var card) || card.CurrentZone != Zone.Battlefield || card.ControllerId != playerId)
                return "Solo puedes girar criaturas que controles en el campo de batalla para Convoke.";
            if (!CardCharacteristicEvaluator.IsCreature(state, card))
                return $"{card.Definition.Name} no es una criatura válida para Convoke.";
            if (card.IsTapped)
                return $"{card.Definition.Name} ya está girada y no puede ayudar con Convoke.";
        }

        return null;
    }

    public static (ManaCost AdjustedCost, int AdjustedGenericReduction) ApplyToCost(
        GameState state, ManaCost baseCost, int genericReduction, IReadOnlyList<int>? creatureIds)
    {
        if (creatureIds is null || creatureIds.Count == 0) return (baseCost, genericReduction);

        int w = baseCost.White, u = baseCost.Blue, b = baseCost.Black, r = baseCost.Red, g = baseCost.Green;
        var extraGeneric = 0;

        var ordered = creatureIds
            .Select(id => GetCreatureColors(state.GetCard(id).Definition))
            .OrderBy(colors => colors.Count);

        foreach (var colors in ordered)
        {
            if (TryPayColoredPip(colors, ref w, ref u, ref b, ref r, ref g)) continue;
            extraGeneric++;
        }

        var adjusted = baseCost with { White = w, Blue = u, Black = b, Red = r, Green = g };
        return (adjusted, genericReduction + extraGeneric);
    }

    public static void TapConvokedCreatures(GameState state, IReadOnlyList<int>? creatureIds, List<GameEvent> events)
    {
        if (creatureIds is null) return;
        foreach (var id in creatureIds)
        {
            var creature = state.GetCard(id);
            creature.IsTapped = true;
            events.Add(new PermanentTappedEvent(id, true));
        }
    }

    public static void ResolveConnive(
        GameState state, int controllerId, int creatureId, string sourceName, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, controllerId, 1, 0, events);
        if (state.GetPlayer(controllerId).Hand.Count == 0) return;

        CardChoiceManager.Queue(
            state, controllerId, sourceName, "Connive: elige 1 carta de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, 1, 1, events,
            CardChoiceContinuations.ConniveCounterFor(controllerId, creatureId));
    }

    public static void ApplyConniveDiscardResult(
        GameState state, int controllerId, int creatureId, IReadOnlyList<int> discardedIds, List<GameEvent> events)
    {
        if (discardedIds.Count == 0 || CardTypeHelper.IsLand(state.GetCard(discardedIds[0]).Definition)) return;
        if (!state.Cards.TryGetValue(creatureId, out var creature) || creature.CurrentZone != Zone.Battlefield) return;
        PermanentLifecycleHelper.AddCounters(creature, controllerId, CounterType.PlusOnePlusOne, 1, events);
    }

    private static List<ManaColor> GetCreatureColors(CardDefinition def) =>
        ColorTable.Where(c => CardTypeHelper.HasColor(def, c.Symbol)).Select(c => c.Color).ToList();

    private static bool TryPayColoredPip(
        List<ManaColor> colors, ref int w, ref int u, ref int b, ref int r, ref int g)
    {
        foreach (var color in colors)
        {
            if (color == ManaColor.White && w > 0) { w--; return true; }
            if (color == ManaColor.Blue && u > 0) { u--; return true; }
            if (color == ManaColor.Black && b > 0) { b--; return true; }
            if (color == ManaColor.Red && r > 0) { r--; return true; }
            if (color == ManaColor.Green && g > 0) { g--; return true; }
        }

        return false;
    }
}
