using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

public static partial class StaticPermissionRules
{
    private static readonly HashSet<string> ActiveTurnOpponentLockPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Grand Abolisher"
    };

    private static readonly HashSet<string> ActiveTurnOpponentSpellOnlyLockPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Voice of Victory"
    };

    private static readonly HashSet<string> AllArtifactAbilityBlockers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Collector Ouphe"
    };

    // P-21: bloqueadores asimétricos de habilidades activadas de artefactos rivales.
    private static readonly HashSet<string> OpponentArtifactAbilityBlockers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Karn, the Great Creator"
    };

    public static bool IsRestrictedToOwnTurnCasting(GameState state, int casterId)
    {
        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        if (activePlayerId == casterId) return false;
        return state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            var name = CardFaceHelper.GetName(perm);
            return OwnTurnOnlyCasters.Contains(name)
                || (perm.ControllerId == activePlayerId
                    && (ActiveTurnOpponentLockPermits.Contains(name) || ActiveTurnOpponentSpellOnlyLockPermits.Contains(name)));
        });
    }

    public static string? GetActivatedAbilityBlockReason(GameState state, int playerId, CardInstance permanent)
    {
        if (permanent.ActivatedAbilitiesBlockedThisTurn || NekoWaifuPermanentRules.HasLostAllAbilities(state, permanent))
            return $"Las habilidades activadas de {CardFaceHelper.GetName(permanent)} no pueden activarse.";

        var isArtifact = CardCharacteristicEvaluator.HasType(state, permanent, "Artifact");
        if (isArtifact)
        {
            foreach (var id in state.Battlefield)
            {
                var perm = state.GetCard(id);
                var name = CardFaceHelper.GetName(perm);
                if (AllArtifactAbilityBlockers.Contains(name))
                    return $"Las habilidades activadas de artefactos no pueden activarse mientras {name} esté en mesa.";
                if (perm.ControllerId != playerId && OpponentArtifactAbilityBlockers.Contains(name))
                    return $"Las habilidades activadas de tus artefactos no pueden activarse mientras un oponente controle {name}.";
            }
        }

        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        if (activePlayerId != playerId
            && ControlsAny(state, activePlayerId, ActiveTurnOpponentLockPermits)
            && (isArtifact || CardCharacteristicEvaluator.IsCreature(state, permanent)
                || CardCharacteristicEvaluator.HasType(state, permanent, "Enchantment")))
        {
            return "No puedes activar habilidades de artefactos, criaturas o encantamientos durante el turno del controlador de Grand Abolisher.";
        }

        return null;
    }

    public static string? ValidateStaticCastRestriction(GameState state, int casterId, CardDefinition card) =>
        StaticCastRestrictions.TryGetValue(card.Name, out var check) ? check(state, casterId) : null;

    public static int GetAttackTaxCost(GameState state, IReadOnlyDictionary<int, int> attackerToDefender)
    {
        var total = 0;
        foreach (var defenderId in attackerToDefender.Values)
        {
            foreach (var permanentId in state.Battlefield)
            {
                var permanent = state.GetCard(permanentId);
                if (permanent.ControllerId == defenderId
                    && AttackTaxPerCreature.TryGetValue(CardFaceHelper.GetName(permanent), out var tax))
                    total += tax;
            }
        }

        return total;
    }

    public static int GetOpponentsLifeLostThisTurn(GameState state, int playerId) =>
        state.Players.Where(player => player.PlayerId != playerId).Sum(player => player.LifeLostThisTurn);

    public static bool HasCoven(GameState state, int playerId)
    {
        var powers = new HashSet<int>();
        foreach (var id in state.Battlefield)
        {
            var permanent = state.GetCard(id);
            if (permanent.ControllerId != playerId || !CardCharacteristicEvaluator.IsCreature(state, permanent)) continue;
            powers.Add(CardCharacteristicEvaluator.GetEffectivePower(state, permanent));
            if (powers.Count >= 3) return true;
        }

        return false;
    }

    public static bool HasDelirium(GameState state, int playerId)
    {
        var types = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in state.GetPlayer(playerId).Graveyard)
        {
            foreach (var type in state.GetCard(id).Definition.Types) types.Add(type);
            if (types.Count >= 4) return true;
        }

        return false;
    }

    public static int CountDevotion(GameState state, int controllerId, ManaColor color)
    {
        var total = 0;
        foreach (var id in state.Battlefield)
        {
            var permanent = state.GetCard(id);
            if (permanent.ControllerId != controllerId || string.IsNullOrWhiteSpace(permanent.Definition.ManaCost)) continue;
            var cost = ManaCostParser.Parse(permanent.Definition.ManaCost);
            total += cost.GetRequiredFixed(color)
                + cost.HybridRequirements.Count(requirement => requirement.Options.Contains(color))
                + cost.PhyrexianRequirements.Count(requirement => requirement == color);
        }
        return total;
    }

    private static bool IsTopOfLibrary(PlayerState player, int cardInstanceId) =>
        player.Library.Count > 0 && player.Library[^1] == cardInstanceId;

    private static bool IsNonlandPermanent(CardDefinition card) =>
        !CardTypeHelper.IsLand(card) && !CardTypeHelper.IsInstantOrSorcery(card);

    private static CardInstance? GetAvailableExplorationBroodship(GameState state, int controllerId) =>
        state.Battlefield.Select(state.GetCard).FirstOrDefault(permanent =>
            permanent.ControllerId == controllerId
            && CardFaceHelper.GetName(permanent).Equals("Exploration Broodship", StringComparison.OrdinalIgnoreCase)
            && !permanent.HasActivatedOncePerTurnAbility);

    private static bool ControlsLand(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == controllerId && CardFaceHelper.IsLand(permanent);
        });

    private static readonly HashSet<string> PermanentRedManaRetentionPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Electro, Assaulting Battery"
    };

    public static bool ControlsNowhereToRun(GameState state, int playerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == playerId
                && CardFaceHelper.GetName(perm).Equals("Nowhere to Run", StringComparison.OrdinalIgnoreCase);
        });

    public static bool KeepsUnspentRedMana(GameState state, PlayerState player, bool isCleanup) =>
        (!isCleanup && player.KeepsRedManaUntilEndOfTurn)
        || ControlsAny(state, player.PlayerId, PermanentRedManaRetentionPermits);

    private static bool ControlsAny(GameState state, int controllerId, HashSet<string> names) =>
        state.Battlefield.Any(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == controllerId && names.Contains(CardFaceHelper.GetName(permanent));
        });
}