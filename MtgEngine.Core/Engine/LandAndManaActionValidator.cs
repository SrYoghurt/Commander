using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validación pura (CQS) de jugar tierras y girar permanentes por maná.
/// </summary>
internal static class LandAndManaActionValidator
{
    public static ActionValidationError? ValidatePlayLand(GameState state, PlayerState player, PlayLandAction action)
    {
        if (!ActionValidator.IsSorceryWindow(state, player.PlayerId))
        {
            return new(ActionErrorCode.NotSorceryTiming, "Solo puedes jugar tierras durante tu Main Phase 1 o Main Phase 2 con la pila vacía.");
        }

        if (player.LandsPlayedThisTurn >= LandEntryRules.GetEffectiveMaxLandsPerTurn(state, player))
        {
            return new(ActionErrorCode.LandLimitReached, "Ya alcanzaste el límite de tierras jugadas este turno.");
        }

        if (!state.Cards.TryGetValue(action.CardInstanceId, out var card)
            || !StaticPermissionRules.CanPlayLandFromZone(state, player, card))
        {
            return new(ActionErrorCode.CardNotAvailable, "La tierra no está en una zona desde la que puedas jugarla.");
        }

        return ValidateLandFace(card, action)
            ?? ValidateShocklandPayment(player, card, action)
            ?? ValidateLandCopyTarget(state, card, action);
    }

    public static ActionValidationError? ValidateTapForMana(GameState state, PlayerState player, TapPermanentForManaAction action)
    {
        if (!state.Cards.TryGetValue(action.PermanentId, out var card)
            || card.CurrentZone != Zone.Battlefield || card.ControllerId != player.PlayerId)
        {
            return new(ActionErrorCode.PermanentNotControlled, "Debes controlar el permanente en el campo de batalla.");
        }

        if (card.IsTapped)
        {
            return new(ActionErrorCode.PermanentAlreadyTapped, "El permanente ya está girado.");
        }

        if (StaticPermissionRules.GetActivatedAbilityBlockReason(state, player.PlayerId, card) is { } blockReason)
        {
            return new(ActionErrorCode.InvalidAbilityActivation, blockReason);
        }

        if (CardFaceHelper.IsCreature(card) && card.HasSummoningSickness && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste"))
        {
            return new(ActionErrorCode.SummoningSickness, "La criatura tiene mareo de invocación.");
        }

        var lifeCost = ManaProductionRules.GetTapLifeCost(card.Definition, action.ManaChoice);
        if (lifeCost > 0 && player.Life < lifeCost)
        {
            return new(ActionErrorCode.InsufficientLife, "Vida insuficiente para activar la habilidad de maná.");
        }

        return ManaProductionRules.GetTapManaAmount(state, card, action.ManaChoice) > 0
            ? null
            : new(ActionErrorCode.CannotProduceMana, $"El permanente no puede generar maná {action.ManaChoice}.");
    }

    private static ActionValidationError? ValidateLandFace(CardInstance card, PlayLandAction action)
    {
        var isFrontLand = CardTypeHelper.IsLand(card.Definition);
        var isBackLand = action.PlayBackFace && CardFaceHelper.CanPlayBackFaceAsLand(card.Definition);
        if (!isFrontLand && !isBackLand)
        {
            return new(ActionErrorCode.InvalidLandPlay, action.PlayBackFace
                ? "La cara posterior de esta carta no es una tierra."
                : "La carta seleccionada no es una tierra.");
        }

        return action.PlayBackFace && isFrontLand && !isBackLand
            ? new(ActionErrorCode.InvalidLandPlay, "Esta tierra ya se juega por su cara frontal.")
            : null;
    }

    private static ActionValidationError? ValidateShocklandPayment(PlayerState player, CardInstance card, PlayLandAction action)
    {
        if (!action.PayLifeToEnterUntapped) return null;

        if (!LandEntryRules.IsShockland(card.Definition))
        {
            return new(ActionErrorCode.InvalidLandPlay, "Solo las Shocklands permiten pagar 2 vidas para entrar enderezadas.");
        }

        return player.Life < LandEntryRules.ShocklandLifeCost
            ? new(ActionErrorCode.InsufficientLife, "Vida insuficiente para pagar 2 vidas al entrar la tierra.")
            : null;
    }

    private static ActionValidationError? ValidateLandCopyTarget(GameState state, CardInstance card, PlayLandAction action)
    {
        if (action.CopyTargetPermanentId is not int copyId) return null;
        if (!card.BaseDefinition.Name.Equals("Vesuva", StringComparison.OrdinalIgnoreCase))
        {
            return new(ActionErrorCode.InvalidLandPlay, "Solo Vesuva puede entrar como copia de otra tierra.");
        }

        if (!state.Cards.TryGetValue(copyId, out var target)
            || target.CurrentZone != Zone.Battlefield
            || !CardFaceHelper.IsLand(target))
        {
            return new(ActionErrorCode.InvalidTarget, "Vesuva solo puede copiar una tierra en el campo de batalla.");
        }

        return null;
    }
}
