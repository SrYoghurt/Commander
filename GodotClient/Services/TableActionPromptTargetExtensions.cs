using MtgEngine.Core.Actions;

namespace GodotClient.Services;

public static class TableActionPromptTargetExtensions
{
    public static PlayerAction? SelectCostCard(this TableActionPromptState prompt, int viewerId, int costCardId) =>
        prompt.SpellCast.NeedsCostCard
            ? prompt.SpellCast.SelectCostCard(viewerId, costCardId)
            : prompt.Abilities.SelectCostCard(viewerId, costCardId);

    public static PlayerAction? SelectExplicitTarget(this TableActionPromptState prompt, int viewerId, int targetId) =>
        prompt.SpellCast.NeedsTarget
            ? prompt.SpellCast.SelectTarget(viewerId, targetId)
            : prompt.Abilities.SelectTarget(viewerId, targetId);
}