using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Efectos reutilizables añadidos al auditar los mazos nuevos (P-21).
/// </summary>
internal static class NewDeckSpellRegistry
{
    private static readonly string[] PermanentTypes = ["Artifact", "Battle", "Creature", "Enchantment", "Land", "Planeswalker"];

    public static Dictionary<string, SpellEffectDefinition> Register(Dictionary<string, SpellEffectDefinition> map)
    {
        AminatouDeckSpellRegistry.Register(map);
        BelloDeckSpellRegistry.Register(map);

        // P-21: reanimación que exige una criatura no legendaria y añade el contador de Persist.
        map["Persist"] = new(TargetKind.CreatureInGraveyard, "Elige una criatura no legendaria de tu cementerio",
            ResolvePersist, ExtraTargetCheck: ValidatePersistTarget);

        // P-21: sacrificar una criatura como coste y devolver dos objetivos propios girados.
        map["Victimize"] = new(TargetKind.None, string.Empty, ResolveVictimize,
            ExtraCastCheck: (s, p, _) => SpellCastRules.RequireControlledCreature(s, p),
            AdditionalCost: SpellAdditionalCostKind.SacrificeCreature,
            TargetSlots:
            [
                new(TargetKind.CreatureInGraveyard, "Elige la primera criatura de tu cementerio", ValidateOwnGraveyardCreature),
                new(TargetKind.CreatureInGraveyard, "Elige la segunda criatura de tu cementerio", ValidateOwnGraveyardCreature)
            ]);

        // P-21: resuelve Threshold usando el tamaño del cementerio propio al resolver.
        map["Stitch Together"] = new(TargetKind.CreatureInGraveyard, "Elige una criatura de tu cementerio",
            ResolveStitchTogether, ExtraTargetCheck: ValidateOwnGraveyardCreature);

        // P-21: recupera cualquier permanente propio de coste máximo 3.
        map["Sevinne's Reclamation"] = new(TargetKind.CardInGraveyard, "Elige una carta de permanente de MV 3 o menos de tu cementerio",
            ResolveSevinnesReclamation, ExtraTargetCheck: ValidateSevinnesReclamationTarget);

        // P-21: la reducción se calcula desde OracleText; aquí se registra la resolución de la limpieza.
        map["Vanquish the Horde"] = new(TargetKind.None, string.Empty,
            (state, _, events) => InteractionEffectHandlers.DestroyAllMatching(
                state, card => CardCharacteristicEvaluator.IsCreature(state, card), events));

        // P-21: exilia permanentes de coste alto y añade respuestas contra artefactos, encantamientos y planeswalkers.
        map["Despark"] = new(TargetKind.Permanent, "Elige permanente objetivo de MV 4 o más",
            ResolveDespark, ExtraTargetCheck: ValidateDesparkTarget);
        map["Fracture"] = new(TargetKind.Permanent, "Elige artefacto, encantamiento o planeswalker objetivo",
            ResolveFracture, ExtraTargetCheck: ValidateFractureTarget);
        // P-21: destruye criatura o planeswalker y permite a su controlador buscar una básica.
        map["Erode"] = new(TargetKind.CreatureOrPlaneswalker, "Elige criatura o planeswalker objetivo", ResolveErode);
        ProsperDeckSpellRegistry.Register(map);
        AlternativeCostSpellRegistry.Register(map);
        MultiDeckStapleSpellRegistry.Register(map);
        YgraCompletionSpellRegistry.Register(map);
        MultiverseCompletionSpellRegistry.Register(map);
        AminatouSpellRegistry.Register(map);
        WindgraceCompletionRules.RegisterSpells(map);
        KujaCompletionSpellRegistry.RegisterSpells(map);
        KorvoldCompletionSpellRegistry.RegisterSpells(map);
        NekoWaifuSpellRegistry.Register(map);
        ChunLiCompletionSpellRegistry.Register(map);
        RoothaSpellRegistryA.Register(map);
        return map;
    }

    private static string? ValidatePersistTarget(GameState state, int casterId, int targetId)
    {
        var cardError = ValidateOwnGraveyardCreature(state, casterId, targetId);
        if (cardError is not null) return cardError;
        return CardTypeHelper.IsLegendary(state.GetCard(targetId).Definition)
            ? "Persist no puede hacer objetivo a una criatura legendaria."
            : null;
    }

    private static string? ValidateOwnGraveyardCreature(GameState state, int casterId, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card)
            || card.CurrentZone != Zone.Graveyard
            || card.OwnerId != casterId
            || !CardTypeHelper.IsCreature(card.Definition))
        {
            return "El objetivo debe ser una carta de criatura de tu cementerio.";
        }

        return null;
    }

    private static string? ValidateSevinnesReclamationTarget(GameState state, int casterId, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card)
            || card.CurrentZone != Zone.Graveyard
            || card.OwnerId != casterId
            || card.Definition.ManaValue > 3
            || !PermanentTypes.Any(type => CardTypeHelper.HasType(card.Definition, type)))
        {
            return "El objetivo debe ser una carta de permanente propia de MV 3 o menos en tu cementerio.";
        }

        return null;
    }

    private static string? ValidateDesparkTarget(GameState state, int _, int targetId) =>
        state.Cards.TryGetValue(targetId, out var card)
        && card.CurrentZone == Zone.Battlefield
        && card.Definition.ManaValue >= 4
            ? null
            : "El objetivo debe ser un permanente de MV 4 o más en el campo de batalla.";

    private static string? ValidateFractureTarget(GameState state, int _, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card) || card.CurrentZone != Zone.Battlefield)
            return "El objetivo debe ser un permanente en el campo de batalla.";
        return CardTypeHelper.HasType(card.Definition, "Artifact")
            || CardTypeHelper.HasType(card.Definition, "Enchantment")
            || CardTypeHelper.HasType(card.Definition, "Planeswalker")
                ? null
                : "El objetivo debe ser un artefacto, encantamiento o planeswalker.";
    }

    private static void ResolvePersist(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!TryGetLegalTarget(state, item, ValidatePersistTarget, out var creature)) return;
        if (!PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, creature.InstanceId, item.ControllerId, false, events)) return;
        PermanentLifecycleHelper.AddCounters(creature, item.ControllerId, CounterType.MinusOneMinusOne, 1, events);
    }

    private static void ResolveVictimize(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var targetId in item.TargetIds)
        {
            if (!state.Cards.TryGetValue(targetId, out var creature)
                || ValidateOwnGraveyardCreature(state, item.ControllerId, targetId) is not null)
                continue;

            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(
                state, creature.InstanceId, item.ControllerId, entersTapped: true, events);
        }
    }

    private static void ResolveStitchTogether(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!TryGetLegalTarget(state, item, ValidateOwnGraveyardCreature, out var creature)) return;
        if (state.GetPlayer(item.ControllerId).Graveyard.Count(id => id != item.SourceInstanceId) >= 7)
        {
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, creature.InstanceId, item.ControllerId, false, events);
            return;
        }

        state.MoveCardZone(creature.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(creature.InstanceId, Zone.Graveyard, Zone.Hand));
    }

    private static void ResolveSevinnesReclamation(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!TryGetLegalTarget(state, item, ValidateSevinnesReclamationTarget, out var permanent)) return;
        PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, permanent.InstanceId, item.ControllerId, false, events);
    }

    private static void ResolveDespark(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!TryGetLegalTarget(state, item, ValidateDesparkTarget, out _)) return;
        InteractionEffectHandlers.ExileTarget(state, item, false, false, events);
    }

    private static void ResolveFracture(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!TryGetLegalTarget(state, item, ValidateFractureTarget, out _)) return;
        InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
    }

    private static void ResolveErode(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)) return;
        var targetControllerId = target.ControllerId;
        InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
        LibrarySearchManager.QueueSearch(
            state, targetControllerId, state.GetCard(item.SourceInstanceId).Definition.Name,
            "Puedes buscar una tierra básica para que entre girada",
            LibrarySearchFilterKind.BasicLand, LibrarySearchDestination.BattlefieldTapped, 1, events);
    }

    private static bool TryGetLegalTarget(
        GameState state,
        StackItem item,
        Func<GameState, int, int, string?> validate,
        out CardInstance target)
    {
        target = null!;
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var card)
            || validate(state, item.ControllerId, card.InstanceId) is not null)
        {
            return false;
        }

        target = card;
        return true;
    }
}