using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Recolecta de forma pura (CQS) los IDs de permanentes en mesa cuyos efectos continuos
/// están afectando actualmente a una carta concreta.
/// </summary>
public static class ContinuousEffectLinkCollector
{
    public static IReadOnlyList<int> CollectAffectingSources(
        GameState state,
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        bool isLand,
        bool belloAnimated)
    {
        if (card.CurrentZone != Zone.Battlefield) return [];

        var sources = new List<int>();
        AddAttachmentSources(state, card, sources);
        AddLandTypeSources(context, card, isLand, sources);
        AddAnimationAndFoodSources(context, card, isCreature, belloAnimated, sources);
        AddStaticBuffSources(state, context, card, isCreature, sources);
        return sources;
    }

    private static void AddAttachmentSources(GameState state, CardInstance card, List<int> sources)
    {
        foreach (var attachmentId in card.Attachments)
        {
            if (state.Cards.TryGetValue(attachmentId, out var att) && att.CurrentZone == Zone.Battlefield)
                AddUnique(sources, attachmentId);
        }
    }

    private static void AddLandTypeSources(BattlefieldLayerContext context, CardInstance card, bool isLand, List<int> sources)
    {
        if (!isLand) return;
        foreach (var id in context.SwampGrantorIds) AddUniqueIfNotSelf(sources, id, card.InstanceId);
        foreach (var id in context.ForestGrantorIds) AddUniqueIfNotSelf(sources, id, card.InstanceId);
        foreach (var (sourceId, controllerId) in context.BasicLandGrantors)
        {
            if (controllerId == card.ControllerId) AddUniqueIfNotSelf(sources, sourceId, card.InstanceId);
        }
    }

    private static void AddAnimationAndFoodSources(
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        bool belloAnimated,
        List<int> sources)
    {
        if (belloAnimated)
        {
            foreach (var (sourceId, controllerId) in context.ActiveBelloSources)
            {
                if (controllerId == card.ControllerId) AddUniqueIfNotSelf(sources, sourceId, card.InstanceId);
            }
        }

        if (!isCreature) return;
        foreach (var ygraId in context.FoodGrantingYgraIds)
        {
            AddUniqueIfNotSelf(sources, ygraId, card.InstanceId);
        }
    }

    private static void AddStaticBuffSources(
        GameState state,
        BattlefieldLayerContext context,
        CardInstance card,
        bool isCreature,
        List<int> sources)
    {
        if (!isCreature) return;
        var isAttacking = state.Combat.AttackerToDefender.ContainsKey(card.InstanceId);
        foreach (var buff in context.StaticBuffs)
        {
            if (buff.ControllerId != card.ControllerId || (buff.AttackingOnly && !isAttacking)) continue;
            AddUniqueIfNotSelf(sources, buff.SourceInstanceId, card.InstanceId);
        }
    }

    private static void AddUniqueIfNotSelf(List<int> list, int sourceId, int cardId)
    {
        if (sourceId != cardId) AddUnique(list, sourceId);
    }

    private static void AddUnique(List<int> list, int sourceId)
    {
        if (sourceId >= 0 && !list.Contains(sourceId)) list.Add(sourceId);
    }
}
