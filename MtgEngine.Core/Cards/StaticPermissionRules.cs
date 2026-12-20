using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Evalúa permisos, restricciones e impuestos estáticos activos en mesa (CQS puro)
/// mediante registros declarativos: Dosan, Rakdos, Propaganda, Crucible of Worlds, Augur of Autumn.
/// </summary>
public static partial class StaticPermissionRules
{
    private static readonly HashSet<string> OwnTurnOnlyCasters = new(StringComparer.OrdinalIgnoreCase)
    {
        "Dosan the Falling Leaf"
    };

    private static readonly HashSet<string> GraveyardLandPlayPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Crucible of Worlds",
        "Ancient Greenwarden",
        "Icetill Explorer",
        "Six",
        "Szarel, Genesis Shepherd"
    };

    private static readonly HashSet<string> GraveyardEscapePermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Underworld Breach"
    };

    private static readonly HashSet<string> GraveyardRetracePermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Six"
    };

    private static readonly HashSet<string> TopLibraryLandPlayPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Augur of Autumn",
        "Oracle of Mul Daya",
        "Bolas's Citadel",
        "One with the Multiverse"
    };

    private static readonly HashSet<string> TopLibraryPeekPermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Augur of Autumn",
        "Oracle of Mul Daya",
        "Bolas's Citadel",
        "One with the Multiverse"
    };

    private static readonly HashSet<string> TopLibrarySpellLifePermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Bolas's Citadel"
    };

    private static readonly HashSet<string> CovenTopLibraryCreaturePermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Augur of Autumn"
    };

    private static readonly HashSet<string> NoMaxHandSizePermits = new(StringComparer.OrdinalIgnoreCase)
    {
        "Reliquary Tower",
        "Thought Vessel",
        "Decanter of Endless Water",
        "Nezahal, Primal Tide"
    };

    private static readonly Dictionary<string, int> AttackTaxPerCreature = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Propaganda"] = 2
    };

    private static readonly Dictionary<string, Func<GameState, int, string?>> StaticCastRestrictions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Rakdos, Lord of Riots"] = (state, casterId) =>
            GetOpponentsLifeLostThisTurn(state, casterId) > 0
                ? null
                : "No puedes lanzar a Rakdos, Lord of Riots salvo que un oponente haya perdido vida este turno."
    };

    public static bool CanPlayFromExile(CardInstance card, int playerId) =>
        card.CurrentZone == Zone.Exile
        && card.ExilePlayPermission is { } ep
        && ep.AllowedPlayerId == playerId;

    public static IReadOnlyList<string> GetGraveyardLandPlaySources(GameState state, PlayerState player, CardInstance card)
    {
        if (card.OwnerId != player.PlayerId || card.CurrentZone != Zone.Graveyard || !CardFaceHelper.IsLand(card)) return [];

        var activePlayerId = state.Players[state.ActivePlayerIndex].PlayerId;
        return state.Battlefield
            .Select(state.GetCard)
            .Where(permanent =>
            {
                var name = CardFaceHelper.GetName(permanent);
                return permanent.ControllerId == player.PlayerId
                    && GraveyardLandPlayPermits.Contains(name)
                    && (!name.Equals("Six", StringComparison.OrdinalIgnoreCase) || activePlayerId == player.PlayerId);
            })
            .Select(CardFaceHelper.GetName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<GraveyardCastPermissionView> GetGraveyardCastPermissions(
        GameState state, PlayerState player, CardInstance card)
    {
        if (card.OwnerId != player.PlayerId || card.CurrentZone != Zone.Graveyard || CardFaceHelper.IsLand(card)) return [];

        var permissions = new List<GraveyardCastPermissionView>();
        if (card.GrantedFlashbackUntilEndOfTurn || SpellCastOptionResolver.TryGetFlashbackCost(card.Definition, out _))
            permissions.Add(new("Flashback", CastOptionKind.Flashback));
        if (SpellCastOptionResolver.TryGetHarmonizeCost(card.Definition, out _))
            permissions.Add(new("Harmonize", CastOptionKind.Harmonize));
        if (ControlsAny(state, player.PlayerId, GraveyardEscapePermits))
            permissions.Add(new("Underworld Breach", CastOptionKind.Escape));
        if (IsNonlandPermanent(card.Definition) && ControlsAny(state, player.PlayerId, GraveyardRetracePermits))
            permissions.Add(new("Six", CastOptionKind.Retrace));
        if (IsNonlandPermanent(card.Definition)
            && state.Players[state.ActivePlayerIndex].PlayerId == player.PlayerId
            && ControlsLand(state, player.PlayerId)
            && GetAvailableExplorationBroodship(state, player.PlayerId) is { } broodship)
            permissions.Add(new(CardFaceHelper.GetName(broodship), CastOptionKind.ExplorationBroodship, SpellAdditionalCostKind.SacrificeLand));
        return permissions;
    }

    public static bool CanCastWithExplorationBroodshipFromGraveyard(GameState state, PlayerState player, CardInstance card) =>
        GetGraveyardCastPermissions(state, player, card).Any(permission => permission.CastOption == CastOptionKind.ExplorationBroodship);

    public static void MarkExplorationBroodshipCastUsed(GameState state, int controllerId)
    {
        var broodship = GetAvailableExplorationBroodship(state, controllerId)
            ?? throw new InvalidOperationException("No hay una Exploration Broodship disponible para este lanzamiento.");
        broodship.HasActivatedOncePerTurnAbility = true;
    }

    public static bool CanCastWithFlashbackFromGraveyard(PlayerState player, CardInstance card) =>
        card.OwnerId == player.PlayerId
        && card.CurrentZone == Zone.Graveyard
        && (card.GrantedFlashbackUntilEndOfTurn || SpellCastOptionResolver.TryGetFlashbackCost(card.Definition, out _));

    public static bool CanCastTopLibraryPayingLife(GameState state, PlayerState player, CardInstance card) =>
        card.OwnerId == player.PlayerId
        && card.CurrentZone == Zone.Library
        && !CardTypeHelper.IsLand(card.Definition)
        && IsTopOfLibrary(player, card.InstanceId)
        && ControlsAny(state, player.PlayerId, TopLibrarySpellLifePermits);

    public static bool CanCastWithEscapeFromGraveyard(GameState state, PlayerState player, CardInstance card) =>
        GetGraveyardCastPermissions(state, player, card).Any(p => p.CastOption == CastOptionKind.Escape);

    public static bool CanCastWithRetraceFromGraveyard(GameState state, PlayerState player, CardInstance card) =>
        GetGraveyardCastPermissions(state, player, card).Any(p => p.CastOption == CastOptionKind.Retrace);

    public static bool CanPlayLandFromZone(GameState state, PlayerState player, CardInstance card)
    {
        if (CanPlayFromExile(card, player.PlayerId)) return true;
        if (card.OwnerId != player.PlayerId) return false;
        if (card.CurrentZone == Zone.Hand) return true;
        if (card.CurrentZone == Zone.Graveyard) return GetGraveyardLandPlaySources(state, player, card).Count > 0;
        if (card.CurrentZone == Zone.Library)
        {
            return IsTopOfLibrary(player, card.InstanceId) && ControlsAny(state, player.PlayerId, TopLibraryLandPlayPermits);
        }

        return false;
    }

    public static bool CanCastSpellFromZone(GameState state, PlayerState player, CardInstance card)
    {
        if (CanPlayFromExile(card, player.PlayerId)) return true;
        if (card.OwnerId != player.PlayerId) return false;
        if (card.CurrentZone == Zone.Hand) return true;
        if (card.CurrentZone == Zone.Command && card.IsCommander) return true;
        if (card.CurrentZone == Zone.Graveyard && GetGraveyardCastPermissions(state, player, card).Count > 0) return true;
        if (card.CurrentZone == Zone.Library)
        {
            if (CanCastTopLibraryPayingLife(state, player, card)) return true;
            if (IsTopOfLibrary(player, card.InstanceId) && ControlsAny(state, player.PlayerId, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "One with the Multiverse" }))
                return true;
            return IsTopOfLibrary(player, card.InstanceId)
                && CardTypeHelper.IsCreature(card.Definition)
                && ControlsAny(state, player.PlayerId, CovenTopLibraryCreaturePermits)
                && HasCoven(state, player.PlayerId);
        }

        return false;
    }

    public static bool CanLookAtTopOfLibrary(GameState state, int playerId) =>
        ControlsAny(state, playerId, TopLibraryPeekPermits);

    public static bool HasNoMaximumHandSize(GameState state, int playerId) =>
        state.GetPlayer(playerId).HasPermanentNoMaxHandSize
        || Effects.EmblemRules.HasEmblem(state, playerId, EmblemKind.WrennNoMaxHandSize)
        || state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == playerId
                && (NoMaxHandSizePermits.Contains(CardFaceHelper.GetName(c))
                    || CardFaceHelper.GetOracleText(c).Contains("You have no maximum hand size", StringComparison.OrdinalIgnoreCase));
        });

    public static bool CanPlayerGainLife(GameState state, int playerId)
    {
        if (state.GetPlayer(playerId).CantGainLifeThisTurn) return false;
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            var name = CardFaceHelper.GetName(c);
            var oracle = c.Definition.OracleText;
            if (name.Equals("Sulfuric Vortex", StringComparison.OrdinalIgnoreCase)
                || oracle.Contains("gains no life instead", StringComparison.OrdinalIgnoreCase)
                || oracle.Contains("Players can't gain life", StringComparison.OrdinalIgnoreCase))
                return false;

            if (c.ControllerId != playerId
                && (name.Equals("The Lord of Pain", StringComparison.OrdinalIgnoreCase)
                    || (oracle.Contains("Your opponents can't gain life.", StringComparison.OrdinalIgnoreCase)
                        && !oracle.Contains("this turn", StringComparison.OrdinalIgnoreCase))))
                return false;
        }

        return true;
    }

}
