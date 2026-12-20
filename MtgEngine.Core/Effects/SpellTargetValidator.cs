using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Validador puro (CQS) de objetivos legales para hechizos en lanzamiento y resolución.
/// </summary>
public static partial class SpellTargetValidator
{
    public static string? Validate(
        GameState state,
        int casterPlayerId,
        TargetKind kind,
        string sourceName,
        IReadOnlyList<int>? targetIds)
    {
        if (kind == TargetKind.None)
        {
            return null;
        }

        if (targetIds is null || targetIds.Count != 1)
        {
            return $"{sourceName} requiere seleccionar exactamente 1 objetivo.";
        }

        return ValidateSingleTarget(state, casterPlayerId, kind, targetIds[0]);
    }

    public static string? Validate(
        GameState state,
        int casterPlayerId,
        string cardName,
        IReadOnlyList<int>? targetIds,
        IReadOnlyList<int>? selectedModes = null,
        int xValue = 0,
        CastOptionKind castOption = CastOptionKind.Normal)
    {
        var def = SpellEffectRegistry.GetDefinition(cardName);
        if (castOption == CastOptionKind.Overload) return null;

        if (castOption == CastOptionKind.Gift && def?.GiftTargetSlots is { Count: > 0 } giftSlots)
            return ValidateTargetSlots(state, casterPlayerId, cardName, giftSlots, targetIds, xValue);

        if (def?.TargetSlots is { Count: > 0 } slots)
            return ValidateTargetSlots(state, casterPlayerId, cardName, slots, targetIds, xValue);

        if (def?.Modes is { Count: > 0 } modes)
            return ValidateModalTargets(state, casterPlayerId, cardName, def, modes, targetIds, selectedModes);

        var kind = castOption == CastOptionKind.Kicker && def?.KickedTargetKind is TargetKind kickedKind
            ? kickedKind
            : def?.TargetKind ?? TargetKind.None;
        var error = Validate(state, casterPlayerId, kind, cardName, targetIds);
        if (error is not null || def?.ExtraTargetCheck is null || targetIds is null || targetIds.Count == 0)
            return error;

        return def.ExtraTargetCheck(state, casterPlayerId, targetIds[0]);
    }

    private static string? ValidateModalTargets(
        GameState state, int casterId, string cardName, SpellEffectDefinition def,
        IReadOnlyList<SpellModeDefinition> modes, IReadOnlyList<int>? targetIds, IReadOnlyList<int>? selectedModes)
    {
        var modeCheck = SpellCastRules.ValidateSelectedModes(state, casterId, def, cardName, selectedModes);
        if (modeCheck is not null) return modeCheck;

        var targetModes = selectedModes!.Select(idx => modes[idx]).Where(m => m.TargetKind != TargetKind.None).ToArray();
        if (targetModes.Length == 0) return null;
        if (targetIds is null || targetIds.Count < targetModes.Length)
            return $"{cardName} requiere seleccionar {targetModes.Length} objetivo(s) para los modos elegidos.";

        for (var i = 0; i < targetModes.Length; i++)
        {
            var err = ValidateSingleTarget(state, casterId, targetModes[i].TargetKind, targetIds[i]);
            if (err is not null) return err;
            var extraErr = targetModes[i].ExtraTargetCheck?.Invoke(state, casterId, targetIds[i]);
            if (extraErr is not null) return extraErr;
        }
        return null;
    }

    private static string? ValidateTargetSlots(
        GameState state, int casterId, string cardName,
        IReadOnlyList<TargetSlotDefinition> slots, IReadOnlyList<int>? targetIds, int xValue)
    {
        var targets = targetIds ?? [];
        if (slots.Count == 1 && slots[0].UpToX)
        {
            if (targets.Count > xValue) return $"{cardName} permite hasta {xValue} objetivo(s).";
            if (targets.Distinct().Count() != targets.Count) return $"{cardName} no puede repetir el mismo objetivo.";
            foreach (var tid in targets)
            {
                var err = ValidateSingleTarget(state, casterId, slots[0].Kind, tid)
                    ?? slots[0].ExtraCheck?.Invoke(state, casterId, tid);
                if (err is not null) return err;
            }
            return null;
        }

        if (targets.Count != slots.Count)
            return $"{cardName} requiere exactamente {slots.Count} objetivos.";
        if (slots.Count > 1 && slots.All(s => s.Kind == slots[0].Kind) && targets.Distinct().Count() != targets.Count)
            return $"{cardName} requiere objetivos distintos.";
        for (var i = 0; i < slots.Count; i++)
        {
            var err = ValidateSingleTarget(state, casterId, slots[i].Kind, targets[i])
                ?? slots[i].ExtraCheck?.Invoke(state, casterId, targets[i]);
            if (err is not null) return err;
        }
        return null;
    }

    public static bool IsTargetStillLegal(GameState state, int casterPlayerId, TargetKind kind, int targetId) =>
        ValidateSingleTarget(state, casterPlayerId, kind, targetId) is null;

    private static string? ValidateSingleTarget(GameState state, int casterPlayerId, TargetKind kind, int targetId)
    {
        return kind switch
        {
            TargetKind.SpellOnStack => ValidateStackTarget(state, targetId),
            TargetKind.StackItem => state.Stack.Any(item => item.StackItemId == targetId) ? null : "El elemento objetivo ya no está en la pila.",
            TargetKind.CardInExile => state.Cards.TryGetValue(targetId, out var ex) && ex.CurrentZone == Zone.Exile ? null : "La carta objetivo debe estar exiliada.",
            TargetKind.SpellOrPermanent => state.Stack.Any(s => s.IsSpell && s.SourceInstanceId == targetId) ? null : ValidateBattlefieldTarget(state, casterPlayerId, TargetKind.Permanent, targetId),
            TargetKind.Player => ValidatePlayerTarget(state, targetId),
            TargetKind.CreatureOrPlayer => ValidateCreatureOrPlayerTarget(state, casterPlayerId, targetId),
            TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard
                or TargetKind.NonlandPermanentInOwnGraveyard or TargetKind.InstantOrSorceryInOwnGraveyard
                => ValidateGraveyardTarget(state, casterPlayerId, kind, targetId),
            _ => ValidateBattlefieldTarget(state, casterPlayerId, kind, targetId)
        };
    }

    private static string? ValidateGraveyardTarget(GameState state, int casterPlayerId, TargetKind kind, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card) || card.CurrentZone != Zone.Graveyard)
            return "La carta objetivo debe estar en un cementerio.";
        if (kind == TargetKind.LandInOwnGraveyard)
            return card.OwnerId == casterPlayerId && CardTypeHelper.IsLand(card.Definition) ? null : "Debes elegir una carta de tierra en tu cementerio.";
        if (kind == TargetKind.CreatureInGraveyard)
            return CardTypeHelper.IsCreature(card.Definition) ? null : "Debes elegir una carta de criatura en un cementerio.";
        if (kind == TargetKind.NonlandPermanentInOwnGraveyard)
            return card.OwnerId == casterPlayerId && !CardTypeHelper.IsLand(card.Definition) && !CardTypeHelper.IsInstantOrSorcery(card.Definition)
                ? null : "Debes elegir una carta de permanente no tierra en tu cementerio.";
        if (kind == TargetKind.InstantOrSorceryInOwnGraveyard)
            return card.OwnerId == casterPlayerId && CardTypeHelper.IsInstantOrSorcery(card.Definition)
                ? null : "Debes elegir un instantáneo o conjuro en tu cementerio.";
        return null;
    }

    private static string? ValidateStackTarget(GameState state, int targetId) =>
        state.Stack.Any(item => item.StackItemId == targetId && item.IsSpell)
            ? null
            : "El hechizo objetivo ya no está en la pila o no es un hechizo.";

    private static string? ValidatePlayerTarget(GameState state, int targetId)
    {
        var player = state.Players.FirstOrDefault(p => p.PlayerId == targetId);
        if (player is null || player.HasLost) return "El jugador objetivo no es válido.";
        return player.HasProtectionFromEverythingUntilNextTurn
            ? "El jugador objetivo tiene protección contra todo hasta su próximo turno."
            : null;
    }

    private static string? ValidateCreatureOrPlayerTarget(GameState state, int casterPlayerId, int targetId)
    {
        if (state.Players.Any(p => p.PlayerId == targetId && !p.HasLost))
        {
            return ValidatePlayerTarget(state, targetId);
        }

        return ValidateBattlefieldTarget(state, casterPlayerId, TargetKind.CreatureOrPlaneswalker, targetId);
    }

    private static string? ValidateBattlefieldTarget(
        GameState state,
        int casterPlayerId,
        TargetKind kind,
        int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card) || card.CurrentZone != Zone.Battlefield)
        {
            return "El permanente objetivo debe estar en el campo de batalla.";
        }

        var activeName = CardFaceHelper.GetName(card);
        if (CardCharacteristicEvaluator.HasKeyword(state, card, "Shroud"))
        {
            return $"{activeName} tiene Shroud y no puede ser objetivo.";
        }

        if (card.ControllerId != casterPlayerId && CardCharacteristicEvaluator.HasKeyword(state, card, "Hexproof")
            && !(CardCharacteristicEvaluator.IsCreature(state, card) && StaticPermissionRules.ControlsNowhereToRun(state, casterPlayerId)))
            return $"{activeName} tiene Hexproof y no puede ser objetivo de oponentes.";

        if (kind is TargetKind.ControlledCreature or TargetKind.ControlledLand && card.ControllerId != casterPlayerId)
        {
            return $"Debes controlar a {activeName} en el campo de batalla.";
        }

        return MatchesPermanentKind(state, card, kind, casterPlayerId)
            ? null
            : $"El objetivo {activeName} no coincide con el tipo requerido ({kind}).";
    }

    private static bool MatchesPermanentKind(GameState state, CardInstance card, TargetKind kind, int casterPlayerId) => kind switch
    {
        TargetKind.Creature or TargetKind.ControlledCreature => CardCharacteristicEvaluator.IsCreature(state, card),
        TargetKind.Permanent => true,
        TargetKind.OwnedPermanent => card.OwnerId == casterPlayerId,
        TargetKind.NonlandPermanent => !CardFaceHelper.IsLand(card),
        TargetKind.Artifact => HasEffectiveType(state, card, "Artifact"),
        TargetKind.ArtifactOrEnchantment => HasEffectiveType(state, card, "Artifact") || HasEffectiveType(state, card, "Enchantment"),
        TargetKind.NoncreatureArtifactOrEnchantment => !CardCharacteristicEvaluator.IsCreature(state, card)
            && (HasEffectiveType(state, card, "Artifact") || HasEffectiveType(state, card, "Enchantment")),
        TargetKind.ControlledToken => card.IsToken && card.ControllerId == casterPlayerId,
        TargetKind.CreatureOrEnchantment => CardCharacteristicEvaluator.IsCreature(state, card) || HasEffectiveType(state, card, "Enchantment"),
        TargetKind.Planeswalker => CardFaceHelper.IsPlaneswalker(card),
        TargetKind.CreatureOrPlaneswalker => CardCharacteristicEvaluator.IsCreature(state, card) || CardFaceHelper.IsPlaneswalker(card),
        TargetKind.Land or TargetKind.ControlledLand => CardFaceHelper.IsLand(card),
        TargetKind.NonbasicLand => CardFaceHelper.IsLand(card)
            && !CardFaceHelper.GetSupertypes(card).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)),
        TargetKind.OpponentNonbasicLand => card.ControllerId != casterPlayerId
            && CardFaceHelper.IsLand(card)
            && !CardFaceHelper.GetSupertypes(card).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)),
        TargetKind.ColoredPermanent => CardTypeHelper.IsColored(card.Definition),
        TargetKind.OpponentCreatureWithManaValueThreeOrMore => card.ControllerId != casterPlayerId
            && CardCharacteristicEvaluator.IsCreature(state, card)
            && card.Definition.ManaValue >= 3,
        TargetKind.NoncreaturePermanent => !CardCharacteristicEvaluator.IsCreature(state, card),
        TargetKind.ControlledCreatureOrPlaneswalker => card.ControllerId == casterPlayerId
            && (CardCharacteristicEvaluator.IsCreature(state, card) || CardFaceHelper.IsPlaneswalker(card)),
        TargetKind.LegendaryCreature => CardCharacteristicEvaluator.IsCreature(state, card) && CardTypeHelper.IsLegendary(card.Definition),
        TargetKind.AttackingOrBlockingCreature => CardCharacteristicEvaluator.IsCreature(state, card)
            && (state.Combat.AttackerToDefender.ContainsKey(card.InstanceId) || state.Combat.BlockerToAttacker.ContainsKey(card.InstanceId)),
        _ => false
    };

    private static bool HasEffectiveType(GameState state, CardInstance card, string type) =>
        LayerEvaluator.Evaluate(state, card).Types.Any(cardType => cardType.Equals(type, StringComparison.OrdinalIgnoreCase));
}
