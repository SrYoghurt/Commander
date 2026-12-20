using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Validador puro (CQS) para declaración de atacantes y bloqueadores.
/// </summary>
public sealed class CombatValidator
{
    public string? ValidateAttackers(GameState state, DeclareAttackersAction action)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        if (state.CurrentStep != TurnStep.DeclareAttackers || activePlayerId != action.PlayerId)
        {
            return "Solo el jugador activo puede declarar atacantes en DeclareAttackers.";
        }

        if (state.Combat.AttackersDeclared)
        {
            return "Los atacantes ya fueron declarados en este combate.";
        }

        if (state.CreaturesCantAttackThisTurn
            && (action.AttackerToDefenderMap.Count > 0 || action.AttackerToPlaneswalkerMap is { Count: > 0 }))
        {
            return "Las criaturas no pueden atacar este turno.";
        }

        foreach (var (attackerId, defenderId) in action.AttackerToDefenderMap)
        {
            var error = ValidateSingleAttacker(state, action.PlayerId, attackerId, defenderId);
            if (error is not null) return error;
        }

        if (action.AttackerToPlaneswalkerMap is not null)
        {
            foreach (var (attackerId, pwId) in action.AttackerToPlaneswalkerMap)
            {
                if (action.AttackerToDefenderMap.ContainsKey(attackerId))
                    return $"El atacante {attackerId} no puede atacar a un jugador y a un Planeswalker a la vez.";
                var error = ValidatePlaneswalkerAttacker(state, action.PlayerId, attackerId, pwId);
                if (error is not null) return error;
            }
        }

        var attackTax = StaticPermissionRules.GetAttackTaxCost(state, action.AttackerToDefenderMap);
        if (attackTax > 0)
        {
            var attacker = state.GetPlayer(action.PlayerId);
            if (!ManaPaymentSolver.CanPay(attacker.ManaPool, new ManaCost { Generic = attackTax }))
            {
                return $"Maná insuficiente para pagar el impuesto de ataque ({{{attackTax}}}).";
            }
        }

        return null;
    }

    public string? ValidateBlockers(GameState state, DeclareBlockersAction action)
    {
        if (state.CurrentStep != TurnStep.DeclareBlockers)
        {
            return "Solo se pueden declarar bloqueadores en DeclareBlockers.";
        }

        if (state.Players[state.ActivePlayerIndex].PlayerId == action.PlayerId)
        {
            return "El jugador atacante no puede declarar bloqueadores.";
        }

        foreach (var (blockerId, attackerId) in action.BlockerToAttackerMap)
        {
            var error = ValidateSingleBlocker(state, action.PlayerId, blockerId, attackerId);
            if (error is not null)
            {
                return error;
            }
        }

        return ValidateMenace(state, action.BlockerToAttackerMap);
    }

    private static string? ValidateSingleAttacker(GameState state, int playerId, int attackerId, int defenderId)
    {
        var creatureErr = ValidateAttackerCreature(state, playerId, attackerId);
        if (creatureErr is not null) return creatureErr;

        var defender = state.Players.FirstOrDefault(p => p.PlayerId == defenderId);
        return defender is null || defender.HasLost || defender.PlayerId == playerId
            ? $"Jugador defensor {defenderId} inválido."
            : null;
    }

    private static string? ValidatePlaneswalkerAttacker(GameState state, int playerId, int attackerId, int pwId)
    {
        var creatureErr = ValidateAttackerCreature(state, playerId, attackerId);
        if (creatureErr is not null) return creatureErr;

        if (!state.Cards.TryGetValue(pwId, out var pw) || pw.CurrentZone != Zone.Battlefield || !CardFaceHelper.IsPlaneswalker(pw))
            return $"El objetivo {pwId} no es un Planeswalker en el campo de batalla.";

        var defender = state.Players.FirstOrDefault(p => p.PlayerId == pw.ControllerId);
        return defender is null || defender.HasLost || defender.PlayerId == playerId
            ? $"No puedes atacar a un Planeswalker controlado por ti o por un jugador eliminado."
            : null;
    }

    private static string? ValidateAttackerCreature(GameState state, int playerId, int attackerId)
    {
        if (!state.Cards.TryGetValue(attackerId, out var attacker)
            || attacker.CurrentZone != Zone.Battlefield
            || attacker.ControllerId != playerId)
            return $"El atacante {attackerId} no está bajo tu control en el campo.";

        if (!CardCharacteristicEvaluator.IsCreature(state, attacker) || attacker.IsTapped
            || Effects.NekoWaifuPermanentRules.CannotAttackOrBlock(state, attacker))
            return $"La carta {attacker.Definition.Name} no puede atacar.";

        if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Defender"))
            return $"{attacker.Definition.Name} tiene Defender y no puede atacar.";

        if (attacker.HasSummoningSickness && !CardCharacteristicEvaluator.HasKeyword(state, attacker, "Haste"))
            return $"{attacker.Definition.Name} tiene mareo de invocación.";

        return null;
    }

    private static string? ValidateSingleBlocker(GameState state, int playerId, int blockerId, int attackerId)
    {
        if (!state.Combat.AttackerToDefender.TryGetValue(attackerId, out var defendingPlayerId)
            || defendingPlayerId != playerId)
        {
            return $"El atacante {attackerId} no está atacando al jugador {playerId}.";
        }

        if (!state.Cards.TryGetValue(blockerId, out var blocker)
            || blocker.CurrentZone != Zone.Battlefield
            || blocker.ControllerId != playerId)
        {
            return $"El bloqueador {blockerId} no está bajo tu control en el campo.";
        }

        if (blocker.CantBlockThisTurn || Effects.NekoWaifuPermanentRules.CannotAttackOrBlock(state, blocker)
            || !CardCharacteristicEvaluator.IsCreature(state, blocker) || blocker.IsTapped)
        {
            return $"{blocker.Definition.Name} no puede bloquear.";
        }

        var attacker = state.GetCard(attackerId);
        if (IsUnblockable(state, attacker))
            return $"{attacker.Definition.Name} es imbloqueable.";
        return CanCreatureBlockAttacker(state, blocker, attacker)
            ? null
            : $"{blocker.Definition.Name} no puede bloquear a {attacker.Definition.Name}.";
    }

    public static bool AnyDefenderHasLegalBlocker(GameState state)
    {
        foreach (var (attackerId, defenderId) in state.Combat.AttackerToDefender)
        {
            var attacker = state.GetCard(attackerId);
            if (attacker.CurrentZone != Zone.Battlefield) continue;

            var legalCount = state.Battlefield.Count(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId == defenderId && !c.CantBlockThisTurn && !Effects.NekoWaifuPermanentRules.CannotAttackOrBlock(state, c) && CardCharacteristicEvaluator.IsCreature(state, c) && !c.IsTapped
                    && CanCreatureBlockAttacker(state, c, attacker);
            });
            var minNeeded = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Menace") ? 2 : 1;
            if (legalCount >= minNeeded) return true;
        }

        return false;
    }

    private static bool CanCreatureBlockAttacker(GameState state, CardInstance blocker, CardInstance attacker)
    {
        if (IsUnblockable(state, attacker)) return false;
        if (HasActiveLandwalk(state, attacker, blocker.ControllerId)) return false;

        var attackerShadow = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Shadow");
        var blockerShadow = CardCharacteristicEvaluator.HasKeyword(state, blocker, "Shadow");
        if (attackerShadow != blockerShadow) return false;

        var needsFlyingOrReach = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Flying");
        return !needsFlyingOrReach
            || CardCharacteristicEvaluator.HasKeyword(state, blocker, "Flying")
            || CardCharacteristicEvaluator.HasKeyword(state, blocker, "Reach");
    }

    private static bool IsUnblockable(GameState state, CardInstance attacker) =>
        CardCharacteristicEvaluator.HasKeyword(state, attacker, "Unblockable")
        || attacker.Definition.OracleText.Contains("can't be blocked.", StringComparison.OrdinalIgnoreCase);

    private static bool HasActiveLandwalk(GameState state, CardInstance attacker, int defenderId)
    {
        foreach (var kw in CardCharacteristicEvaluator.GetEffectiveKeywords(state, attacker))
        {
            if (!kw.EndsWith("walk", StringComparison.OrdinalIgnoreCase) || kw.Length <= 4) continue;
            var subtype = kw[..^4];
            var hasLand = state.Battlefield.Any(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId == defenderId
                    && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, c)
                        .Any(st => st.Equals(subtype, StringComparison.OrdinalIgnoreCase));
            });
            if (hasLand) return true;
        }

        return false;
    }

    private static string? ValidateMenace(GameState state, IReadOnlyDictionary<int, int> blockerToAttacker)
    {
        foreach (var group in blockerToAttacker.GroupBy(kvp => kvp.Value))
        {
            var attacker = state.GetCard(group.Key);
            if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Menace") && group.Count() == 1)
            {
                return $"{attacker.Definition.Name} tiene Menace y requiere al menos 2 bloqueadores.";
            }
        }

        return null;
    }
}
