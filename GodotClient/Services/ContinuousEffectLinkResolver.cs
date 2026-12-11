using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Resuelve vínculos visuales entre fuentes de efectos continuos/estáticos y los permanentes afectados en mesa.
/// </summary>
public sealed record ContinuousEffectLinkSet(
    int HoveredCardId,
    IReadOnlyList<int> OutgoingTargetIds,
    IReadOnlyList<int> IncomingSourceIds)
{
    public bool HasLinks => OutgoingTargetIds.Count > 0 || IncomingSourceIds.Count > 0;
}

public static class ContinuousEffectLinkResolver
{
    public static ContinuousEffectLinkSet Resolve(PlayerViewState state, CardView hoveredCard)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hoveredCard);

        if (hoveredCard.CurrentZone != Zone.Battlefield)
            return new(hoveredCard.InstanceId, [], []);

        var battlefieldById = state.Battlefield.ToDictionary(c => c.InstanceId);
        var outgoing = new List<int>();
        if (hoveredCard.AttachedToId is int attachedTarget
            && attachedTarget != hoveredCard.InstanceId
            && battlefieldById.ContainsKey(attachedTarget))
        {
            outgoing.Add(attachedTarget);
        }

        foreach (var card in state.Battlefield)
        {
            if (card.InstanceId == hoveredCard.InstanceId) continue;
            if (card.AffectedByContinuousEffectIds.Contains(hoveredCard.InstanceId) && !outgoing.Contains(card.InstanceId))
                outgoing.Add(card.InstanceId);
        }

        var incoming = hoveredCard.AffectedByContinuousEffectIds
            .Where(id => id != hoveredCard.InstanceId && battlefieldById.ContainsKey(id))
            .Distinct()
            .ToArray();

        return new(hoveredCard.InstanceId, outgoing, incoming);
    }

    public static string BuildInspectorSummary(PlayerViewState? state, CardView card)
    {
        if (state is null || card.CurrentZone != Zone.Battlefield) return string.Empty;

        var links = Resolve(state, card);
        if (!links.HasLinks) return string.Empty;

        var byId = state.Battlefield.ToDictionary(c => c.InstanceId, c => c.Name);
        var parts = new List<string>();
        if (links.IncomingSourceIds.Count > 0)
        {
            var names = links.IncomingSourceIds
                .Select(id => byId.TryGetValue(id, out var name) ? name : $"#{id}");
            parts.Add($"Afectado por: {string.Join(", ", names)}");
        }

        if (links.OutgoingTargetIds.Count > 0)
        {
            var names = links.OutgoingTargetIds
                .Take(4)
                .Select(id => byId.TryGetValue(id, out var name) ? name : $"#{id}")
                .ToList();
            var suffix = links.OutgoingTargetIds.Count > 4 ? $" (+{links.OutgoingTargetIds.Count - 4})" : string.Empty;
            parts.Add($"Efecto continuo sobre: {string.Join(", ", names)}{suffix}");
        }

        return parts.Count == 0 ? string.Empty : $"\n{string.Join("\n", parts)}";
    }
}
