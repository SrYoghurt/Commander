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

        foreach (var (attackerId, defenderId) in action.AttackerToDefenderMap)
        {
            var error = ValidateSingleAttacker(state, action.PlayerId, attackerId, defenderId);
            if (error is not null)
            {
                return error;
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
        if (!state.Cards.TryGetValue(attackerId, out var attacker)
            || attacker.CurrentZone != Zone.Battlefield
            || attacker.ControllerId != playerId)
        {
            return $"El atacante {attackerId} no está bajo tu control en el campo.";
        }

        if (!CardCharacteristicEvaluator.IsCreature(state, attacker) || attacker.IsTapped)
        {
            return $"La carta {attacker.Definition.Name} no puede atacar.";
        }

        if (attacker.HasSummoningSickness && !CardCharacteristicEvaluator.HasKeyword(state, attacker, "Haste"))
        {
            return $"{attacker.Definition.Name} tiene mareo de invocación.";
        }

        var defender = state.Players.FirstOrDefault(p => p.PlayerId == defenderId);
        if (defender is null || defender.HasLost || defender.PlayerId == playerId)
        {
            return $"Jugador defensor {defenderId} inválido.";
        }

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

        if (!CardCharacteristicEvaluator.IsCreature(state, blocker) || blocker.IsTapped)
        {
            return $"{blocker.Definition.Name} no puede bloquear.";
        }

        var attacker = state.GetCard(attackerId);
        if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Unblockable"))
            return $"{attacker.Definition.Name} es imbloqueable este turno.";
        return CanCreatureBlockAttacker(state, blocker, attacker)
            ? null
            : $"{blocker.Definition.Name} no puede bloquear a {attacker.Definition.Name} (Flying).";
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
                return c.ControllerId == defenderId && CardCharacteristicEvaluator.IsCreature(state, c) && !c.IsTapped
                    && CanCreatureBlockAttacker(state, c, attacker);
            });
            var minNeeded = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Menace") ? 2 : 1;
            if (legalCount >= minNeeded) return true;
        }

        return false;
    }

    private static bool CanCreatureBlockAttacker(GameState state, CardInstance blocker, CardInstance attacker)
    {
        if (CardCharacteristicEvaluator.HasKeyword(state, attacker, "Unblockable")) return false;
        var needsFlyingOrReach = CardCharacteristicEvaluator.HasKeyword(state, attacker, "Flying");
        return !needsFlyingOrReach
            || CardCharacteristicEvaluator.HasKeyword(state, blocker, "Flying")
            || CardCharacteristicEvaluator.HasKeyword(state, blocker, "Reach");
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
