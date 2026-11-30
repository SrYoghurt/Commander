using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validador puro (CQS) de legalidad de acciones. Nunca muta <see cref="GameState"/> ni emite eventos.
/// </summary>
public sealed class ActionValidator
{
    private readonly CombatValidator _combatValidator = new();
    private readonly RefereeActionHandler _refereeHandler = new();

    public string? Validate(GameState state, PlayerAction action)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(action);

        if (_refereeHandler.IsRefereeAction(action))
        {
            return _refereeHandler.Validate(state, action);
        }

        var player = FindPlayerOrNull(state, action.PlayerId);
        if (player is null || player.HasLost)
        {
            return $"El jugador {action.PlayerId} no está activo en la partida.";
        }

        if (action is ToggleAutoPassTurnAction or ConcedeAction)
        {
            return null;
        }

        if (action is TakeMulliganAction)
        {
            return MulliganManager.ValidateTakeMulligan(state, player);
        }

        if (action is KeepOpeningHandAction keepOpeningHand)
        {
            return MulliganManager.ValidateKeepOpeningHand(state, player, keepOpeningHand);
        }

        if (state.IsInMulliganPhase)
        {
            return "La fase de Mulligan sigue activa. Conserva tu mano inicial primero.";
        }

        if (action is ChooseCommanderZoneReplacementAction choice) return ValidateCommanderChoice(state, choice);
        if (state.PendingCommanderReplacements.Count > 0) return "Hay una decisión pendiente de Command Zone por resolver.";
        if (action is ResolveLibrarySearchAction libSearch) return LibrarySearchManager.Validate(state, libSearch);
        if (state.PendingLibrarySearches.Count > 0) return "Hay una búsqueda en biblioteca pendiente por resolver.";

        if (state.Players[state.PriorityPlayerIndex].PlayerId != action.PlayerId)
        {
            return $"El jugador {action.PlayerId} no tiene la prioridad actual.";
        }

        return action switch
        {
            PassPriorityAction => null,
            EndTurnAction => ValidateEndTurn(state, player),
            UndoManaAction => null,
            PlayLandAction playLand => ValidatePlayLand(state, player, playLand),
            TapPermanentForManaAction tapMana => ValidateTapForMana(player, state, tapMana),
            CastSpellAction castSpell => ValidateCastSpell(state, player, castSpell),
            ActivateAbilityAction activate => AbilityValidator.Validate(state, player, activate),
            ActivateHandAbilityAction handActivate => AbilityValidator.ValidateHandAbility(state, player, handActivate),
            DeclareAttackersAction attackers => _combatValidator.ValidateAttackers(state, attackers),
            DeclareBlockersAction blockers => _combatValidator.ValidateBlockers(state, blockers),
            _ => $"Tipo de acción no soportado: {action.GetType().Name}."
        };
    }

    private static string? ValidateEndTurn(GameState state, PlayerState player)
    {
        if (state.Players[state.ActivePlayerIndex].PlayerId != player.PlayerId)
        {
            return "Solo puedes terminar el turno durante tu propio turno.";
        }

        return state.Stack.Count == 0
            ? null
            : "No puedes terminar el turno mientras haya elementos en la pila.";
    }

    private static string? ValidateCommanderChoice(GameState state, ChooseCommanderZoneReplacementAction action)
    {
        var exists = state.PendingCommanderReplacements.Any(
            p => p.PlayerId == action.PlayerId && p.CardInstanceId == action.CardInstanceId);
        return exists ? null : "No existe una decisión de Command Zone pendiente para esa carta.";
    }

    private static string? ValidatePlayLand(GameState state, PlayerState player, PlayLandAction action)
    {
        if (!IsSorceryWindow(state, player.PlayerId))
        {
            return "Solo puedes jugar tierras durante tu Main Phase 1 o Main Phase 2 con la pila vacía.";
        }

        if (player.LandsPlayedThisTurn >= LandEntryRules.GetEffectiveMaxLandsPerTurn(state, player))
        {
            return "Ya alcanzaste el límite de tierras jugadas este turno.";
        }

        var card = FindCardOrNull(state, action.CardInstanceId);
        if (card is null || card.OwnerId != player.PlayerId || card.CurrentZone != Zone.Hand)
        {
            return "La tierra debe estar en tu mano.";
        }

        var isFrontLand = CardTypeHelper.IsLand(card.Definition);
        var isBackLand = action.PlayBackFace && CardFaceHelper.CanPlayBackFaceAsLand(card.Definition);
        if (!isFrontLand && !isBackLand)
        {
            return action.PlayBackFace
                ? "La cara posterior de esta carta no es una tierra."
                : "La carta seleccionada no es una tierra.";
        }

        if (action.PlayBackFace && isFrontLand)
        {
            return "Esta tierra ya se juega por su cara frontal.";
        }

        if (action.PayLifeToEnterUntapped)
        {
            if (!LandEntryRules.IsShockland(card.Definition))
            {
                return "Solo las Shocklands permiten pagar 2 vidas para entrar enderezadas.";
            }

            if (player.Life < LandEntryRules.ShocklandLifeCost)
            {
                return "Vida insuficiente para pagar 2 vidas al entrar la tierra.";
            }
        }

        return null;
    }

    private static string? ValidateTapForMana(PlayerState player, GameState state, TapPermanentForManaAction action)
    {
        var card = FindCardOrNull(state, action.PermanentId);
        if (card is null || card.CurrentZone != Zone.Battlefield || card.ControllerId != player.PlayerId)
        {
            return "Debes controlar el permanente en el campo de batalla.";
        }

        if (card.IsTapped)
        {
            return "El permanente ya está girado.";
        }

        if (CardFaceHelper.IsCreature(card) && card.HasSummoningSickness && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste"))
        {
            return "La criatura tiene mareo de invocación.";
        }

        var lifeCost = ManaProductionRules.GetTapLifeCost(card.Definition, action.ManaChoice);
        if (lifeCost > 0 && player.Life < lifeCost) return "Vida insuficiente para activar la habilidad de maná.";

        return ManaProductionRules.GetTapManaAmount(state, card, action.ManaChoice) > 0
            ? null
            : $"El permanente no puede generar maná {action.ManaChoice}.";
    }

    private static string? ValidateCastSpell(GameState state, PlayerState player, CastSpellAction action)
    {
        var card = FindCardOrNull(state, action.CardInstanceId);
        if (card is null || card.OwnerId != player.PlayerId)
        {
            return "La carta no pertenece al jugador.";
        }

        if (CardTypeHelper.IsLand(card.Definition))
        {
            return "Las tierras no se lanzan como hechizos.";
        }

        var fromValidZone = card.CurrentZone == Zone.Hand || (card.CurrentZone == Zone.Command && card.IsCommander);
        if (!fromValidZone)
        {
            return "La carta debe estar en tu mano o Command Zone.";
        }

        if (!CardTypeHelper.CanCastAtInstantSpeed(card.Definition) && !IsSorceryWindow(state, player.PlayerId))
        {
            return "Este hechizo solo puede lanzarse a velocidad de conjuro.";
        }

        var manaError = ValidateSpellMana(state, player, card, action.XValue);
        if (manaError is not null)
        {
            return manaError;
        }

        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var modeError = SpellCastRules.ValidateSelectedModes(spellDef, card.Definition.Name, action.SelectedModes);
        if (modeError is not null) return modeError;

        var extraCastError = spellDef?.ExtraCastCheck?.Invoke(state, player.PlayerId, card.InstanceId);
        if (extraCastError is not null) return extraCastError;

        var costCardError = SpellCastRules.ValidateAdditionalCostCard(
            state, player.PlayerId, card.InstanceId, spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None, action.AdditionalCostCardId);
        return costCardError ?? SpellTargetValidator.Validate(state, player.PlayerId, card.Definition.Name, action.TargetIds, action.SelectedModes);
    }

    private static string? ValidateSpellMana(GameState state, PlayerState player, CardInstance card, int xValue)
    {
        var cost = ManaCostParser.Parse(card.Definition.ManaCost);
        if (xValue < 0 || (cost.XCount == 0 && xValue > 0))
        {
            return "Valor de {X} inválido para este hechizo.";
        }

        var (additionalTax, genericReduction) = SpellCostCalculator.GetModifiers(state, player, card, card.CurrentZone);
        return ManaPaymentSolver.CanPay(player.ManaPool, cost, additionalTax, xValue, genericReduction, player.Life)
            ? null
            : "Maná insuficiente para lanzar el hechizo.";
    }

    public static bool IsSorceryWindow(GameState state, int playerId)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        var isMainPhase = state.CurrentPhase is TurnPhase.PrecombatMain or TurnPhase.PostcombatMain;
        return activePlayerId == playerId && isMainPhase && state.Stack.Count == 0;
    }

    private static PlayerState? FindPlayerOrNull(GameState state, int playerId) =>
        state.Players.FirstOrDefault(p => p.PlayerId == playerId);

    private static CardInstance? FindCardOrNull(GameState state, int instanceId) =>
        state.Cards.TryGetValue(instanceId, out var card) ? card : null;
}
