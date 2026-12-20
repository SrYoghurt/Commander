using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using static MtgEngine.Core.Engine.ActionValidationError;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validador puro (CQS) de legalidad de acciones. Nunca muta <see cref="GameState"/> ni emite eventos.
/// Orquesta las ventanas de decisión y la prioridad, y delega la legalidad específica en sub-validadores.
/// </summary>
public sealed class ActionValidator
{
    private readonly CombatValidator _combatValidator = new();
    private readonly RefereeActionHandler _refereeHandler = new();

    public void SetCatalog(Cards.CardCatalog? catalog) => _refereeHandler.Catalog = catalog;

    public ActionValidationError? Validate(GameState state, PlayerAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);

        if (_refereeHandler.IsRefereeAction(action))
        {
            return From(ActionErrorCode.InvalidRefereeAction, _refereeHandler.Validate(state, action));
        }

        var player = state.Players.FirstOrDefault(p => p.PlayerId == action.PlayerId);
        if (player is null || player.HasLost)
        {
            return new(ActionErrorCode.PlayerNotActive, $"El jugador {action.PlayerId} no está activo en la partida.");
        }

        if (action is ToggleAutoPassTurnAction or ConcedeAction) return null;
        if (TryValidateDecisionWindow(state, player, action, out var decisionError)) return decisionError;

        if (state.Players[state.PriorityPlayerIndex].PlayerId != action.PlayerId)
        {
            return new(ActionErrorCode.NotPriorityHolder, $"El jugador {action.PlayerId} no tiene la prioridad actual.");
        }

        return ValidatePriorityAction(state, player, action);
    }

    public static bool IsSorceryWindow(GameState state, int playerId)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var isMainPhase = state.CurrentPhase is TurnPhase.PrecombatMain or TurnPhase.PostcombatMain;
        return activePlayerId == playerId && isMainPhase && state.Stack.Count == 0;
    }

    /// <summary>
    /// Mulligan, reemplazo de Command Zone, búsquedas y elecciones de cartas pendientes se deciden fuera de la prioridad normal.
    /// Devuelve true si la acción quedó decidida aquí (con o sin error).
    /// </summary>
    private static bool TryValidateDecisionWindow(
        GameState state, PlayerState player, PlayerAction action, out ActionValidationError? error)
    {
        error = action switch
        {
            TakeMulliganAction => From(ActionErrorCode.InvalidMulliganAction, MulliganManager.ValidateTakeMulligan(state, player)),
            KeepOpeningHandAction keep => From(ActionErrorCode.InvalidMulliganAction, MulliganManager.ValidateKeepOpeningHand(state, player, keep)),
            _ when state.IsInMulliganPhase => new(ActionErrorCode.MulliganInProgress, "La fase de Mulligan sigue activa. Conserva tu mano inicial primero."),
            ChooseCommanderZoneReplacementAction choice => ValidateCommanderChoice(state, choice),
            _ when state.PendingCommanderReplacements.Count > 0 => new(ActionErrorCode.PendingCommanderDecision, "Hay una decisión pendiente de Command Zone por resolver."),
            ResolveLibrarySearchAction search => From(ActionErrorCode.InvalidLibrarySearch, LibrarySearchManager.Validate(state, search)),
            _ when state.PendingLibrarySearches.Count > 0 => new(ActionErrorCode.PendingLibrarySearch, "Hay una búsqueda en biblioteca pendiente por resolver."),
            ResolveCardChoiceAction cardChoice => From(ActionErrorCode.InvalidCardChoice, CardChoiceManager.Validate(state, cardChoice)),
            _ when state.PendingCardChoices.Count > 0 => new(ActionErrorCode.PendingCardChoice, "Hay una elección de cartas pendiente por resolver."),
            ResolveOptionChoiceAction optionChoice => From(ActionErrorCode.InvalidOptionChoice, OptionChoiceManager.Validate(state, optionChoice)),
            _ when state.PendingOptionChoices.Count > 0 => new(ActionErrorCode.PendingOptionChoice, "Hay una elección de opciones pendiente por resolver."),
            ResolveTargetChoiceAction targetChoice => From(ActionErrorCode.InvalidTargetChoice, TargetChoiceManager.Validate(state, targetChoice)),
            _ when state.PendingTargetChoices.Count > 0 => new(ActionErrorCode.PendingTargetChoice, "Hay una elección de objetivo pendiente por resolver."),
            _ => null
        };

        return error is not null
            || action is TakeMulliganAction or KeepOpeningHandAction or ChooseCommanderZoneReplacementAction
                or ResolveLibrarySearchAction or ResolveCardChoiceAction or ResolveOptionChoiceAction or ResolveTargetChoiceAction;
    }

    private ActionValidationError? ValidatePriorityAction(GameState state, PlayerState player, PlayerAction action) => action switch
    {
        PassPriorityAction or UndoManaAction => null,
        EndTurnAction => ValidateEndTurn(state, player),
        PlayLandAction playLand => LandAndManaActionValidator.ValidatePlayLand(state, player, playLand),
        TapPermanentForManaAction tapMana => LandAndManaActionValidator.ValidateTapForMana(state, player, tapMana),
        CastSpellAction castSpell => SpellCastValidator.Validate(state, player, castSpell),
        ActivateAbilityAction activate => From(ActionErrorCode.InvalidAbilityActivation, AbilityValidator.Validate(state, player, activate)),
        ActivateHandAbilityAction hand => From(ActionErrorCode.InvalidAbilityActivation, AbilityValidator.ValidateHandAbility(state, player, hand)),
        DeclareAttackersAction attackers => From(ActionErrorCode.InvalidAttackDeclaration, _combatValidator.ValidateAttackers(state, attackers)),
        DeclareBlockersAction blockers => From(ActionErrorCode.InvalidBlockDeclaration, _combatValidator.ValidateBlockers(state, blockers)),
        _ => new(ActionErrorCode.UnsupportedAction, $"Tipo de acción no soportado: {action.GetType().Name}.")
    };

    private static ActionValidationError? ValidateEndTurn(GameState state, PlayerState player)
    {
        if (state.Players[state.ActivePlayerIndex].PlayerId != player.PlayerId)
        {
            return new(ActionErrorCode.NotActivePlayer, "Solo puedes terminar el turno durante tu propio turno.");
        }

        return state.Stack.Count == 0
            ? null
            : new(ActionErrorCode.StackNotEmpty, "No puedes terminar el turno mientras haya elementos en la pila.");
    }

    private static ActionValidationError? ValidateCommanderChoice(GameState state, ChooseCommanderZoneReplacementAction action)
    {
        var exists = state.PendingCommanderReplacements.Any(
            p => p.PlayerId == action.PlayerId && p.CardInstanceId == action.CardInstanceId);
        return exists
            ? null
            : new(ActionErrorCode.InvalidCommanderChoice, "No existe una decisión de Command Zone pendiente para esa carta.");
    }
}
