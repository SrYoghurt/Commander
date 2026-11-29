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
        string cardName,
        IReadOnlyList<int>? targetIds)
    {
        var kind = SpellEffectRegistry.GetTargetKind(cardName);
        if (kind == TargetKind.None)
        {
            return null;
        }

        if (targetIds is null || targetIds.Count != 1)
        {
            return $"El hechizo {cardName} requiere seleccionar exactamente 1 objetivo.";
        }

        return ValidateSingleTarget(state, casterPlayerId, kind, targetIds[0]);
    }

    public static bool IsTargetStillLegal(GameState state, int casterPlayerId, TargetKind kind, int targetId) =>
        ValidateSingleTarget(state, casterPlayerId, kind, targetId) is null;

    private static string? ValidateSingleTarget(GameState state, int casterPlayerId, TargetKind kind, int targetId)
    {
        return kind switch
        {
            TargetKind.SpellOnStack => ValidateStackTarget(state, targetId),
            TargetKind.Player => ValidatePlayerTarget(state, targetId),
            TargetKind.CreatureOrPlayer => ValidateCreatureOrPlayerTarget(state, casterPlayerId, targetId),
            _ => ValidateBattlefieldTarget(state, casterPlayerId, kind, targetId)
        };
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

        if (CardCharacteristicEvaluator.HasKeyword(card, "Shroud"))
        {
            return $"{card.Definition.Name} tiene Shroud y no puede ser objetivo.";
        }

        if (card.ControllerId != casterPlayerId && CardCharacteristicEvaluator.HasKeyword(card, "Hexproof"))
        {
            return $"{card.Definition.Name} tiene Hexproof y no puede ser objetivo de oponentes.";
        }

        return MatchesPermanentKind(card.Definition, kind)
            ? null
            : $"El objetivo {card.Definition.Name} no coincide con el tipo requerido ({kind}).";
    }

    private static bool MatchesPermanentKind(CardDefinition def, TargetKind kind) => kind switch
    {
        TargetKind.Creature => CardTypeHelper.IsCreature(def),
        TargetKind.Permanent => true,
        TargetKind.NonlandPermanent => !CardTypeHelper.IsLand(def),
        TargetKind.ArtifactOrEnchantment => CardTypeHelper.HasType(def, "Artifact") || CardTypeHelper.HasType(def, "Enchantment"),
        _ => false
    };
}
