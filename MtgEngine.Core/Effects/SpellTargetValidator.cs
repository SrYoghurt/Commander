using MtgEngine.Core.Cards;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Validador puro (CQS) de objetivos legales para hechizos en lanzamiento y resolución.
/// </summary>
public static class SpellTargetValidator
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
        IReadOnlyList<int>? selectedModes = null)
    {
        var def = SpellEffectRegistry.GetDefinition(cardName);
        if (def?.Modes is { Count: > 0 } modes)
        {
            if (selectedModes is null || selectedModes.Count != 1 || selectedModes[0] < 0 || selectedModes[0] >= modes.Count)
            {
                return $"{cardName} requiere elegir un modo válido.";
            }

            var mode = modes[selectedModes[0]];
            var modeErr = Validate(state, casterPlayerId, mode.TargetKind, cardName, targetIds);
            return modeErr is null && mode.ExtraTargetCheck is not null && targetIds is { Count: > 0 }
                ? mode.ExtraTargetCheck(state, casterPlayerId, targetIds[0])
                : modeErr;
        }

        var kind = def?.TargetKind ?? TargetKind.None;
        var error = Validate(state, casterPlayerId, kind, cardName, targetIds);
        if (error is not null || def?.ExtraTargetCheck is null || targetIds is null || targetIds.Count == 0)
        {
            return error;
        }

        return def.ExtraTargetCheck(state, casterPlayerId, targetIds[0]);
    }

    public static bool IsTargetStillLegal(GameState state, int casterPlayerId, TargetKind kind, int targetId) =>
        ValidateSingleTarget(state, casterPlayerId, kind, targetId) is null;

    /// <summary>
    /// Cuenta cuántos objetivos legales existen actualmente para el tipo indicado (consulta pura CQS).
    /// Útil para acotar valores de {X} en hechizos con "X target ..." sin bloquear al jugador.
    /// </summary>
    public static int CountLegalTargets(GameState state, int casterPlayerId, TargetKind kind)
    {
        if (kind == TargetKind.None) return 0;
        if (kind == TargetKind.SpellOnStack) return state.Stack.Count;
        if (kind == TargetKind.Player) return state.Players.Count(p => !p.HasLost);

        var count = kind == TargetKind.CreatureOrPlayer ? state.Players.Count(p => !p.HasLost) : 0;
        var candidates = kind is TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard
            ? state.Players.SelectMany(p => p.Graveyard)
            : state.Battlefield;
        return count + candidates.Count(id => ValidateSingleTarget(state, casterPlayerId, kind, id) is null);
    }

    private static string? ValidateSingleTarget(GameState state, int casterPlayerId, TargetKind kind, int targetId)
    {
        return kind switch
        {
            TargetKind.SpellOnStack => ValidateStackTarget(state, targetId),
            TargetKind.Player => ValidatePlayerTarget(state, targetId),
            TargetKind.CreatureOrPlayer => ValidateCreatureOrPlayerTarget(state, casterPlayerId, targetId),
            TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard
                => ValidateGraveyardTarget(state, casterPlayerId, kind, targetId),
            _ => ValidateBattlefieldTarget(state, casterPlayerId, kind, targetId)
        };
    }

    private static string? ValidateGraveyardTarget(GameState state, int casterPlayerId, TargetKind kind, int targetId)
    {
        if (!state.Cards.TryGetValue(targetId, out var card) || card.CurrentZone != Zone.Graveyard)
        {
            return "La carta objetivo debe estar en un cementerio.";
        }

        if (kind == TargetKind.LandInOwnGraveyard)
        {
            return card.OwnerId == casterPlayerId && CardTypeHelper.IsLand(card.Definition)
                ? null
                : "Debes elegir una carta de tierra en tu cementerio.";
        }

        if (kind == TargetKind.CreatureInGraveyard)
        {
            return CardTypeHelper.IsCreature(card.Definition)
                ? null
                : "Debes elegir una carta de criatura en un cementerio.";
        }

        return null;
    }

    private static string? ValidateStackTarget(GameState state, int targetId) =>
        state.Stack.Any(item => item.StackItemId == targetId)
            ? null
            : "El hechizo objetivo ya no está en la pila.";

    private static string? ValidatePlayerTarget(GameState state, int targetId)
    {
        var player = state.Players.FirstOrDefault(p => p.PlayerId == targetId);
        return player is not null && !player.HasLost
            ? null
            : "El jugador objetivo no es válido.";
    }

    private static string? ValidateCreatureOrPlayerTarget(GameState state, int casterPlayerId, int targetId)
    {
        if (state.Players.Any(p => p.PlayerId == targetId && !p.HasLost))
        {
            return null;
        }

        return ValidateBattlefieldTarget(state, casterPlayerId, TargetKind.Creature, targetId);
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

        if (card.ControllerId != casterPlayerId && CardCharacteristicEvaluator.HasKeyword(state, card, "Hexproof"))
        {
            return $"{activeName} tiene Hexproof y no puede ser objetivo de oponentes.";
        }

        if (kind is TargetKind.ControlledCreature or TargetKind.ControlledLand && card.ControllerId != casterPlayerId)
        {
            return $"Debes controlar a {activeName} en el campo de batalla.";
        }

        return MatchesPermanentKind(state, card, kind)
            ? null
            : $"El objetivo {activeName} no coincide con el tipo requerido ({kind}).";
    }

    private static bool MatchesPermanentKind(GameState state, CardInstance card, TargetKind kind) => kind switch
    {
        TargetKind.Creature or TargetKind.ControlledCreature => CardCharacteristicEvaluator.IsCreature(state, card),
        TargetKind.Permanent => true,
        TargetKind.NonlandPermanent => !CardFaceHelper.IsLand(card),
        TargetKind.Artifact => CardFaceHelper.HasType(card, "Artifact"),
        TargetKind.ArtifactOrEnchantment => CardFaceHelper.HasType(card, "Artifact") || CardFaceHelper.HasType(card, "Enchantment"),
        TargetKind.CreatureOrEnchantment => CardCharacteristicEvaluator.IsCreature(state, card) || CardFaceHelper.HasType(card, "Enchantment"),
        TargetKind.Land or TargetKind.ControlledLand => CardFaceHelper.IsLand(card),
        TargetKind.NonbasicLand => CardFaceHelper.IsLand(card)
            && !CardFaceHelper.GetSupertypes(card).Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase)),
        _ => false
    };
}
