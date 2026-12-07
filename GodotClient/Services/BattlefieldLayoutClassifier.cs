using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Agrupa los permanentes del jugador local por tipo; los atacantes permanecen en la zona de criaturas.
/// </summary>
public sealed record BattlefieldCardGroup(CardView Card, IReadOnlyList<BattlefieldCardGroup> Attachments);

public sealed record BattlefieldLanes(
    IReadOnlyList<BattlefieldCardGroup> Creatures,
    IReadOnlyList<BattlefieldCardGroup> Lands,
    IReadOnlyList<BattlefieldCardGroup> Support);

public static class BattlefieldLayoutClassifier
{
    public static BattlefieldLanes Classify(PlayerViewState state)
    {
        var owned = ClassifyForController(state, state.ViewerPlayerId);

        var creatures = new List<BattlefieldCardGroup>();
        var lands = new List<BattlefieldCardGroup>();
        var support = new List<BattlefieldCardGroup>();

        foreach (var group in owned)
        {
            var card = group.Card;
            if (HasType(card, "Creature") || HasType(card, "Planeswalker") || HasType(card, "Battle"))
            {
                creatures.Add(group);
            }
            else if (HasType(card, "Land"))
            {
                lands.Add(group);
            }
            else
            {
                support.Add(group);
            }
        }

        return new BattlefieldLanes(
            OrderCreaturesAndPlaneswalkers(creatures),
            OrderByTypeAndName(lands),
            OrderSupport(support));
    }

    public static IReadOnlyList<BattlefieldCardGroup> ClassifyForController(PlayerViewState state, int controllerId)
    {
        var cardsById = state.Battlefield.ToDictionary(card => card.InstanceId);
        var childrenByTarget = state.Battlefield
            .Where(card => card.AttachedToId is int targetId
                && targetId != card.InstanceId
                && cardsById.ContainsKey(targetId))
            .GroupBy(card => card.AttachedToId!.Value)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(card => card.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => card.InstanceId)
                .ToArray());

        var roots = state.Battlefield
            .Where(card => card.ControllerId == controllerId
                && (card.AttachedToId is not int targetId || !cardsById.ContainsKey(targetId) || targetId == card.InstanceId))
            .ToArray();
        var renderedIds = new HashSet<int>();
        var groups = new List<BattlefieldCardGroup>();

        foreach (var card in roots)
            groups.Add(BuildGroup(card, childrenByTarget, renderedIds, new HashSet<int>()));

        return groups.OrderBy(group => HasType(group.Card, "Creature") || HasType(group.Card, "Planeswalker") || HasType(group.Card, "Battle")
                ? 0
                : HasType(group.Card, "Land") ? 2 : 1)
            .ThenBy(group => group.Card.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Card.InstanceId)
            .ToArray();
    }

    private static BattlefieldCardGroup BuildGroup(
        CardView card,
        IReadOnlyDictionary<int, CardView[]> childrenByTarget,
        ISet<int> renderedIds,
        ISet<int> path)
    {
        renderedIds.Add(card.InstanceId);
        path.Add(card.InstanceId);
        var attachments = childrenByTarget.TryGetValue(card.InstanceId, out var children)
            ? children.Where(child => !path.Contains(child.InstanceId) && !renderedIds.Contains(child.InstanceId))
                .Select(child => BuildGroup(child, childrenByTarget, renderedIds, path))
                .ToArray()
            : [];
        path.Remove(card.InstanceId);
        return new BattlefieldCardGroup(card, attachments);
    }

    private static IReadOnlyList<BattlefieldCardGroup> OrderByTypeAndName(IEnumerable<BattlefieldCardGroup> groups) =>
        groups.OrderBy(group => group.Card.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Card.InstanceId)
            .ToArray();

    private static IReadOnlyList<BattlefieldCardGroup> OrderCreaturesAndPlaneswalkers(IEnumerable<BattlefieldCardGroup> groups) =>
        groups.OrderBy(group => HasType(group.Card, "Creature") ? 0 : 1)
            .ThenBy(group => group.Card.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Card.InstanceId)
            .ToArray();

    private static IReadOnlyList<BattlefieldCardGroup> OrderSupport(IEnumerable<BattlefieldCardGroup> groups) =>
        groups.OrderBy(group => HasType(group.Card, "Enchantment") ? 0 : 1)
            .ThenBy(group => group.Card.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Card.InstanceId)
            .ToArray();

    private static bool HasType(CardView card, string typeName) =>
        card.TypeLine.Contains(typeName, StringComparison.OrdinalIgnoreCase);
}
