using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Validaciones adicionales de lanzamiento y selección de objetivos conforme al Oracle text y Comprehensive Rules.
/// </summary>
public static class SpellCastRules
{
    public static string? RequireControlledLands(GameState state, int casterId, int count) =>
        state.Battlefield.Count(id => state.GetCard(id).ControllerId == casterId && CardFaceHelper.IsLand(state.GetCard(id))) >= count
            ? null
            : $"Debes controlar al menos {count} tierra(s) para sacrificar como coste adicional.";

    public static string? RequireControlledCreature(GameState state, int casterId) =>
        state.Battlefield.Any(id => state.GetCard(id).ControllerId == casterId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)))
            ? null
            : "Debes controlar una criatura para sacrificar como coste adicional.";

    public static string? RequireOtherCardInHand(GameState state, int casterId, int spellInstanceId) =>
        state.GetPlayer(casterId).Hand.Any(id => id != spellInstanceId)
            ? null
            : "Debes tener otra carta en mano para descartar como coste adicional.";

    public static string? ValidateAdditionalCostCard(
        GameState state,
        int casterId,
        int spellInstanceId,
        SpellAdditionalCostKind kind,
        int? costCardId)
    {
        if (kind is SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.ExileSixFromGraveyard or SpellAdditionalCostKind.Delve)
            return costCardId is null ? null : "El coste se paga con la lista de cartas que se exilian.";
        if (kind == SpellAdditionalCostKind.None)
            return costCardId is null ? null : "Este hechizo no requiere carta de coste adicional.";

        if (costCardId is not int id || !state.Cards.TryGetValue(id, out var costCard))
            return "Debes elegir la carta para pagar el coste adicional.";

        return kind switch
        {
            SpellAdditionalCostKind.DiscardCard => IsHandDiscardCandidate(costCard, casterId, spellInstanceId)
                ? null : "Debes elegir otra carta de tu mano para descartar.",
            SpellAdditionalCostKind.SacrificeArtifactOrDiscardCard => IsHandDiscardCandidate(costCard, casterId, spellInstanceId)
                || IsControlledPermanentType(state, costCard, casterId, "Artifact")
                ? null : "Debes elegir otra carta de tu mano para descartar o un artefacto que controles para sacrificar.",
            SpellAdditionalCostKind.SacrificeLand => IsControlledPermanentType(state, costCard, casterId, "Land")
                ? null : "Debes elegir una tierra que controles para sacrificar.",
            SpellAdditionalCostKind.SacrificeCreature => IsControlledPermanentType(state, costCard, casterId, "Creature")
                ? null : "Debes elegir una criatura que controles para sacrificar.",
            SpellAdditionalCostKind.SacrificeArtifactOrCreature => IsControlledPermanentType(state, costCard, casterId, "Artifact")
                || IsControlledPermanentType(state, costCard, casterId, "Creature")
                ? null : "Debes elegir un artefacto o criatura que controles para sacrificar.",
            _ => null
        };
    }

    public static string? ValidateAdditionalCostCards(
        GameState state, int casterId, int spellInstanceId, SpellAdditionalCostKind kind, IReadOnlyList<int>? costCardIds)
    {
        if (kind == SpellAdditionalCostKind.Delve)
        {
            var delveIds = costCardIds ?? [];
            if (delveIds.Distinct().Count() != delveIds.Count) return "No puedes exiliar dos veces la misma carta con Delve.";
            var gy = state.GetPlayer(casterId).Graveyard;
            return delveIds.All(id => gy.Contains(id)) ? null : "Todas las cartas de Delve deben estar en tu cementerio.";
        }
        if (kind == SpellAdditionalCostKind.ExileSixFromGraveyard)
        {
            var gyIds = costCardIds ?? [];
            if (gyIds.Count != 6 || gyIds.Distinct().Count() != 6)
                return "Debes elegir exactamente 6 cartas distintas de tu cementerio para exiliar.";
            var gy = state.GetPlayer(casterId).Graveyard;
            return gyIds.All(id => gy.Contains(id))
                ? null : "Todas las cartas exiliadas como coste adicional deben estar en tu cementerio.";
        }
        if (kind != SpellAdditionalCostKind.ExileRedCards) return null;
        var ids = costCardIds ?? [];
        if (ids.Distinct().Count() != ids.Count)
            return "No puedes exiliar dos veces la misma carta como coste adicional.";

        var hand = state.GetPlayer(casterId).Hand;
        foreach (var id in ids)
        {
            if (id == spellInstanceId || !hand.Contains(id) || !state.Cards.TryGetValue(id, out var card)
                || !CardTypeHelper.HasColor(card.Definition, "R"))
                return "Solo puedes exiliar otras cartas rojas de tu mano como coste adicional.";
        }

        return null;
    }

    private static bool IsHandDiscardCandidate(CardInstance costCard, int casterId, int spellInstanceId) =>
        costCard.OwnerId == casterId && costCard.CurrentZone == Zone.Hand && costCard.InstanceId != spellInstanceId;

    private static bool IsControlledPermanentType(GameState state, CardInstance costCard, int casterId, string typeName) =>
        costCard.ControllerId == casterId && costCard.CurrentZone == Zone.Battlefield
        && (typeName.Equals("Creature", StringComparison.OrdinalIgnoreCase)
            ? CardCharacteristicEvaluator.IsCreature(state, costCard)
            : CardFaceHelper.HasType(costCard, typeName));

    public static string? RequireMaxManaValue(GameState state, int targetId, decimal maxMv) =>
        state.GetCard(targetId).Definition.ManaValue <= maxMv
            ? null
            : $"El objetivo debe tener valor de maná {maxMv} o menor.";

    public static string? RequireOpponentControl(GameState state, int casterId, int targetId) =>
        state.GetCard(targetId).ControllerId != casterId
            ? null
            : "El objetivo debe estar bajo el control de un oponente.";

    public static string? RequireArtifactCreatureOrPlaneswalker(GameState state, int targetId)
    {
        var card = state.GetCard(targetId);
        return CardFaceHelper.HasType(card, "Artifact")
            || CardCharacteristicEvaluator.IsCreature(state, card)
            || CardFaceHelper.HasType(card, "Planeswalker")
            ? null
            : "El objetivo debe ser un artefacto, criatura o planeswalker.";
    }

    public static string? RequireNoncreatureSpellOnStack(GameState state, int targetStackId)
    {
        var item = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId);
        if (item is null || !item.IsSpell) return "El objetivo debe ser un hechizo en la pila.";
        return CardTypeHelper.IsCreature(state.GetCard(item.SourceInstanceId).Definition)
            ? "Solo puedes hacer objetivo a un hechizo que no sea de criatura."
            : null;
    }

    public static string? RequireBlueSpellOnStack(GameState state, int targetStackId)
    {
        var item = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId);
        if (item is null || !item.IsSpell) return "El objetivo debe ser un hechizo en la pila.";
        return InteractionEffectHandlers.IsBlueCard(state.GetCard(item.SourceInstanceId).Definition)
            ? null
            : "El objetivo debe ser un hechizo azul.";
    }

    public static string? RequireBluePermanent(GameState state, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card) || card.CurrentZone != Zone.Battlefield)
            return "El objetivo debe estar en el campo de batalla.";
        return InteractionEffectHandlers.IsBlueCard(card.Definition) ? null : "El objetivo debe ser un permanente azul.";
    }

    public static string? RequireOpponentPlayer(GameState _, int casterId, int targetPlayerId) =>
        targetPlayerId != casterId ? null : "El objetivo debe ser un oponente.";

    public static string? ValidateSelectedModes(
        GameState state, int casterId, SpellEffectDefinition? spellDef, string cardName, IReadOnlyList<int>? selectedModes)
    {
        if (spellDef?.Modes is not { Count: > 0 } modes)
            return selectedModes is { Count: > 0 } ? $"{cardName} no es un hechizo modal." : null;
        if (selectedModes is null || selectedModes.Count == 0)
            return $"{cardName} requiere elegir al menos un modo válido.";
        var allowMultiple = spellDef.AllowMultipleModes
            || (spellDef.AllowMultipleModesIfControlsCommander && ControlsCommander(state, casterId))
            || (spellDef.AllowTwoModesIfControlsWizard && selectedModes.Count <= 2
                && state.Battlefield.Any(id => state.GetCard(id).ControllerId == casterId
                    && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, state.GetCard(id)).Any(st => st.Equals("Wizard", StringComparison.OrdinalIgnoreCase))));
        if (!allowMultiple && selectedModes.Count != 1)
            return $"{cardName} requiere elegir exactamente 1 modo.";
        if (selectedModes.Distinct().Count() != selectedModes.Count || selectedModes.Any(m => m < 0 || m >= modes.Count))
            return $"{cardName} tiene modos duplicados o fuera de rango.";
        return null;
    }

    private static bool ControlsCommander(GameState state, int playerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == playerId && perm.IsCommander;
        });

    public static string? RequireAttackingCreature(GameState state, int targetId) =>
        state.Combat.AttackerToDefender.ContainsKey(targetId)
            ? null
            : "El objetivo debe ser una criatura atacante.";

    public static string? RequireOwnGraveyardCreatureMaxMv(GameState state, int casterId, int targetId, decimal maxMv)
    {
        var card = state.GetCard(targetId);
        if (card.OwnerId != casterId) return "La criatura debe estar en tu propio cementerio.";
        return card.Definition.ManaValue <= maxMv
            ? null
            : $"La criatura en tu cementerio debe tener valor de maná {maxMv} o menor.";
    }
}
