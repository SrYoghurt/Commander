using System.Collections.Generic;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Capa visual ligera sobre la mesa que dibuja arcos animados entre fuentes de efectos continuos
/// y permanentes afectados al hacer hover sobre una carta del campo de batalla.
/// </summary>
public partial class ContinuousEffectOverlay : Control
{
    private sealed record ArcEntry(Vector2 Start, Vector2 End, Color Color);

    private readonly List<ArcEntry> _arcs = [];
    private readonly List<CardTileView> _highlightedTiles = [];
    private float _elapsed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 60;
        SetProcess(false);
    }

    public override void _ExitTree() => Clear();

    public override void _Process(double delta)
    {
        if (_arcs.Count == 0) { SetProcess(false); return; }
        _elapsed += (float)delta;
        QueueRedraw();
    }

    public void UpdateHover(Node searchRoot, PlayerViewState? state, CardView? hoveredCard)
    {
        Clear();
        if (state is null || hoveredCard is null) return;

        var links = ContinuousEffectLinkResolver.Resolve(state, hoveredCard);
        if (!links.HasLinks) return;

        var tilesById = new Dictionary<int, CardTileView>();
        CollectBattlefieldTiles(searchRoot, tilesById);
        if (!tilesById.TryGetValue(links.HoveredCardId, out var hoveredTile)) return;

        var hoveredCenter = ToLocalCenter(hoveredTile);
        var outgoingColor = new Color(0.76f, 0.46f, 1.0f, 0.90f);
        var incomingColor = new Color(0.32f, 0.86f, 1.0f, 0.90f);

        foreach (var targetId in links.OutgoingTargetIds)
        {
            if (!tilesById.TryGetValue(targetId, out var targetTile)) continue;
            _arcs.Add(new(hoveredCenter, ToLocalCenter(targetTile), outgoingColor));
            HighlightTile(targetTile, isSource: false);
        }

        foreach (var sourceId in links.IncomingSourceIds)
        {
            if (!tilesById.TryGetValue(sourceId, out var sourceTile)) continue;
            _arcs.Add(new(ToLocalCenter(sourceTile), hoveredCenter, incomingColor));
            HighlightTile(sourceTile, isSource: true);
        }

        if (_arcs.Count == 0) return;
        HighlightTile(hoveredTile, isSource: links.OutgoingTargetIds.Count > 0);
        SetProcess(true);
        QueueRedraw();
    }

    public void Clear()
    {
        foreach (var tile in _highlightedTiles)
            if (IsInstanceValid(tile)) tile.SetContinuousLinkHighlight(false, false);

        _highlightedTiles.Clear();
        if (_arcs.Count == 0) return;
        _arcs.Clear();
        SetProcess(false);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var pulse = 0.72f + 0.28f * Mathf.Sin(_elapsed * 4.2f);
        foreach (var arc in _arcs) DrawEnergyArc(arc.Start, arc.End, arc.Color, pulse);
    }

    private void DrawEnergyArc(Vector2 start, Vector2 end, Color color, float pulse)
    {
        var direction = end - start;
        var normal = direction.LengthSquared() > 1f ? new Vector2(-direction.Y, direction.X).Normalized() : Vector2.Up;
        var lift = Mathf.Clamp(direction.Length() * 0.18f, 22f, 90f);
        var control = (start + end) * 0.5f + normal * (normal.Y <= 0f ? lift : -lift);

        const int segments = 20;
        var points = new Vector2[segments + 1];
        for (var i = 0; i <= segments; i++) points[i] = EvaluateQuadratic(start, control, end, i / (float)segments);

        DrawPolyline(points, color with { A = 0.24f * pulse }, 7.0f, antialiased: true);
        DrawPolyline(points, color with { A = 0.88f * pulse }, 2.4f, antialiased: true);

        var beadPos = EvaluateQuadratic(start, control, end, (_elapsed * 0.75f) % 1.0f);
        DrawCircle(beadPos, 4.2f, Colors.White with { A = 0.95f });
        DrawCircle(beadPos, 7.5f, color with { A = 0.35f });
        DrawArc(end, 10f + 2.5f * pulse, 0f, Mathf.Tau, 24, color with { A = 0.75f }, 2.0f, antialiased: true);
    }

    private void HighlightTile(CardTileView tile, bool isSource)
    {
        if (_highlightedTiles.Contains(tile)) return;
        tile.SetContinuousLinkHighlight(true, isSource);
        _highlightedTiles.Add(tile);
    }

    private Vector2 ToLocalCenter(CardTileView tile) =>
        GetGlobalTransformWithCanvas().AffineInverse() * tile.GetGlobalRect().GetCenter();

    private static Vector2 EvaluateQuadratic(Vector2 p0, Vector2 p1, Vector2 p2, float t)
    {
        var u = 1f - t;
        return u * u * p0 + 2f * u * t * p1 + t * t * p2;
    }

    private static void CollectBattlefieldTiles(Node node, Dictionary<int, CardTileView> map)
    {
        if (node is CardTileView tile && tile.IsVisibleInTree() && tile.BoundInstanceId is int id) map.TryAdd(id, tile);
        foreach (var child in node.GetChildren()) CollectBattlefieldTiles(child, map);
    }
}
