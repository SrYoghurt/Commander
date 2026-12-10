using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Efectos continuos propios en Capas 6 y 7c para criaturas del mazo Prosper (P-24).
/// </summary>
internal static class ProsperStaticRules
{
    public static void ApplySelfKeywords(GameState state, CardInstance card, List<string> keywords)
    {
        if (card.CurrentZone != Zone.Battlefield) return;
        if (CardFaceHelper.GetName(card).Equals("Dragon's Rage Channeler", StringComparison.OrdinalIgnoreCase)
            && StaticPermissionRules.HasDelirium(state, card.ControllerId)
            && !keywords.Any(k => k.Equals("Flying", StringComparison.OrdinalIgnoreCase)))
        {
            keywords.Add("Flying");
        }
    }

    public static (int PowerDelta, int ToughnessDelta) GetSelfStatBonus(GameState state, CardInstance card)
    {
        if (card.CurrentZone != Zone.Battlefield) return (0, 0);
        var name = CardFaceHelper.GetName(card);
        if (name.Equals("Dragon's Rage Channeler", StringComparison.OrdinalIgnoreCase))
            return StaticPermissionRules.HasDelirium(state, card.ControllerId) ? (2, 2) : (0, 0);

        if (name.Equals("Storm-Kiln Artist", StringComparison.OrdinalIgnoreCase))
        {
            var artifacts = state.Battlefield.Count(id =>
            {
                var perm = state.GetCard(id);
                return perm.ControllerId == card.ControllerId
                    && (CardFaceHelper.HasType(perm, "Artifact")
                        || perm.UntilEndOfTurnAddedTypes.Contains("Artifact", StringComparer.OrdinalIgnoreCase));
            });
            return (artifacts, 0);
        }

        return (0, 0);
    }
}
