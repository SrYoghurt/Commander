using System;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Traduce un clic sobre una carta en mano, campo o Command Zone a su <see cref="PlayerAction"/> correspondiente.
/// </summary>
public static class TableCardActionResolver
{
    public static PlayerAction? ResolveCardClick(PlayerViewState state, CardView card)
    {
        var viewerId = state.ViewerPlayerId;
        if (card.CurrentZone == Zone.Hand && card.OwnerId == viewerId)
        {
            return card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase)
                ? new PlayLandAction(viewerId, card.InstanceId)
                : new CastSpellAction(viewerId, card.InstanceId, AutoTap: GameSettingsService.Current.AutoTapEnabled);
        }

        if (card.CurrentZone == Zone.Command && card.OwnerId == viewerId && card.IsCommander)
        {
            return new CastSpellAction(viewerId, card.InstanceId, AutoTap: GameSettingsService.Current.AutoTapEnabled);
        }

        if (card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerId
            && !card.IsTapped && card.AvailableTapManaColors.Count > 0)
        {
            return new TapPermanentForManaAction(viewerId, card.InstanceId, card.AvailableTapManaColors[0]);
        }

        return null;
    }

    public static ManaColor GuessPrimaryManaColor(CardView card)
    {
        if (card.TypeLine.Contains("Plains", StringComparison.OrdinalIgnoreCase) || card.OracleText.Contains("{W}", StringComparison.OrdinalIgnoreCase)) return ManaColor.White;
        if (card.TypeLine.Contains("Island", StringComparison.OrdinalIgnoreCase) || card.OracleText.Contains("{U}", StringComparison.OrdinalIgnoreCase)) return ManaColor.Blue;
        if (card.TypeLine.Contains("Swamp", StringComparison.OrdinalIgnoreCase) || card.OracleText.Contains("{B}", StringComparison.OrdinalIgnoreCase)) return ManaColor.Black;
        if (card.TypeLine.Contains("Mountain", StringComparison.OrdinalIgnoreCase) || card.OracleText.Contains("{R}", StringComparison.OrdinalIgnoreCase)) return ManaColor.Red;
        if (card.TypeLine.Contains("Forest", StringComparison.OrdinalIgnoreCase) || card.OracleText.Contains("{G}", StringComparison.OrdinalIgnoreCase)) return ManaColor.Green;
        if (card.OracleText.Contains("any color", StringComparison.OrdinalIgnoreCase)) return ManaColor.Green;
        return ManaColor.Colorless;
    }

    public static int PickDefaultDefenderId(PlayerViewState state) =>
        state.Players.FirstOrDefault(p => p.PlayerId != state.ViewerPlayerId && !p.HasLost)?.PlayerId ?? 0;

    public static string FormatOpponentInspection(PlayerPublicView opponent)
    {
        var gy = opponent.Graveyard.Count == 0 ? "Vacío" : string.Join(", ", opponent.Graveyard.Select(c => c.Name));
        var ex = opponent.Exile.Count == 0 ? "Vacío" : string.Join(", ", opponent.Exile.Select(c => c.Name));
        return $"{opponent.Name} ({opponent.Life} HP)\nMano: {opponent.HandCount} | Biblioteca: {opponent.LibraryCount}\n\nCementerio:\n{gy}\n\nExilio:\n{ex}";
    }
}
