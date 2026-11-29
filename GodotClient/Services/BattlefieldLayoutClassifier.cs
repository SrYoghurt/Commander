using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Agrupa los permanentes del jugador local en cuatro zonas ordenadas por tipo y estado de combate.
/// </summary>
public sealed record BattlefieldLanes(
    IReadOnlyList<CardView> Attackers,
    IReadOnlyList<CardView> Creatures,
    IReadOnlyList<CardView> Lands,
    IReadOnlyList<CardView> Support);

public static class BattlefieldLayoutClassifier
{
    public static BattlefieldLanes Classify(PlayerViewState state, IReadOnlySet<int>? selectedIds)
    {
        var owned = state.Battlefield
            .Where(c => c.ControllerId == state.ViewerPlayerId)
            .ToArray();

        var isDeclaringAttackers = state.CurrentStep == TurnStep.DeclareAttackers
            && state.ActivePlayerId == state.ViewerPlayerId
            && !state.AttackersDeclared;

        var attackers = new List<CardView>();
        var creatures = new List<CardView>();
        var lands = new List<CardView>();
        var support = new List<CardView>();

        foreach (var card in owned)
        {
            var isAttacking = state.AttackerToDefender.ContainsKey(card.InstanceId)
                || (isDeclaringAttackers && selectedIds?.Contains(card.InstanceId) == true && HasType(card, "Creature"));

            if (isAttacking)
            {
                attackers.Add(card);
            }
            else if (HasType(card, "Creature") || HasType(card, "Planeswalker") || HasType(card, "Battle"))
            {
                creatures.Add(card);
            }
            else if (HasType(card, "Land"))
            {
                lands.Add(card);
            }
            else
            {
                support.Add(card);
            }
        }

        return new BattlefieldLanes(
            OrderByTypeAndName(attackers),
            OrderCreaturesAndPlaneswalkers(creatures),
            OrderByTypeAndName(lands),
            OrderSupport(support));
    }

    private static IReadOnlyList<CardView> OrderByTypeAndName(IEnumerable<CardView> cards) =>
        cards.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.InstanceId)
            .ToArray();

    private static IReadOnlyList<CardView> OrderCreaturesAndPlaneswalkers(IEnumerable<CardView> cards) =>
        cards.OrderBy(c => HasType(c, "Creature") ? 0 : 1)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.InstanceId)
            .ToArray();

    private static IReadOnlyList<CardView> OrderSupport(IEnumerable<CardView> cards) =>
        cards.OrderBy(c => HasType(c, "Enchantment") ? 0 : 1)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.InstanceId)
            .ToArray();

    private static bool HasType(CardView card, string typeName) =>
        card.TypeLine.Contains(typeName, StringComparison.OrdinalIgnoreCase);
}
