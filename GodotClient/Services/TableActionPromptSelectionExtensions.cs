using MtgEngine.Core.Actions;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class TableActionPromptSelectionExtensions
{
    public static PlayerAction? SelectManaColor(this TableActionPromptState prompt, int viewerId, ManaColor color)
    {
        if (prompt.Abilities.Mana is not null)
        {
            prompt.SpellCast.Clear();
            return prompt.Abilities.SelectManaColor(viewerId, color);
        }

        var source = prompt.PendingManaSource ?? prompt.PendingPermanentMenu;
        if (source is null) return null;
        prompt.Clear();
        return new TapPermanentForManaAction(viewerId, source.InstanceId, color);
    }

    public static PlayerAction? SelectShocklandPayment(this TableActionPromptState prompt, int viewerId, bool payLife)
    {
        if (prompt.PendingShockland is null) return null;
        var cardId = prompt.PendingShockland.InstanceId;
        prompt.Clear();
        return new PlayLandAction(viewerId, cardId, payLife);
    }

    public static PlayerAction? SelectAbility(this TableActionPromptState prompt, int viewerId, int abilityIndex)
    {
        if (prompt.PendingHandMenu is CardView handCard)
        {
            var anchor = prompt.CardPromptAnchor ?? handCard;
            prompt.Clear();
            prompt.CardPromptAnchor = anchor;
            return prompt.Abilities.SelectHandAbility(viewerId, handCard, abilityIndex);
        }

        if (prompt.PendingPermanentMenu is not CardView permanentCard) return null;
        var permanentAnchor = prompt.CardPromptAnchor ?? permanentCard;
        prompt.Clear();
        prompt.CardPromptAnchor = permanentAnchor;
        return prompt.Abilities.SelectPermanentAbility(viewerId, permanentCard, abilityIndex);
    }
}