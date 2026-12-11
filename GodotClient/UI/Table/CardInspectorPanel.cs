using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Panel lateral izquierdo con zoom de carta al pasar el mouse y resumen de Commander Damage/Tax.
/// </summary>
public partial class CardInspectorPanel : PanelContainer
{
    private TextureRect _zoomTexture = null!;
    private ScrollContainer _detailsScroll = null!;
    private RichTextLabel _detailsLabel = null!;
    private Label _commanderInfoLabel = null!;

    public override void _Ready()
    {
        _zoomTexture = GetNode<TextureRect>("Margin/VBox/ZoomTexture");
        _detailsScroll = GetNode<ScrollContainer>("Margin/VBox/DetailsScroll");
        _detailsLabel = GetNode<RichTextLabel>("Margin/VBox/DetailsScroll/CardDetailsLabel");
        _commanderInfoLabel = GetNode<Label>("Margin/VBox/CommanderScroll/CommanderInfoLabel");
    }

    public void ShowCard(CardView card, DeckCatalogService catalog, PlayerViewState? state = null)
    {
        _zoomTexture.Texture = catalog.LoadCardTexture(card.ImagePath);
        var stats = card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase) ? $"\nF/R: {card.EffectivePower}/{card.EffectiveToughness} (Daño: {card.DamageMarked})" : string.Empty;
        var tapHint = card.CanAffordWithAutoTap
            ? card.AutoTapPreviewIds.Count == 0
                ? "\nManá: Pagable con reserva actual"
                : $"\nManá: Pagable (auto-tap sugerido: {card.AutoTapPreviewIds.Count} fuente(s))"
            : string.Empty;
        var continuousInfo = ContinuousEffectLinkResolver.BuildInspectorSummary(state, card);
        var backInfo = card.BackFace is { } b && !card.IsTransformed
            ? $"\n\n--- Cara posterior ---\n{b.Name} {b.ManaCost}\n{b.TypeLine}\n{b.OracleText}"
            : string.Empty;
        var plain = $"{card.Name} {card.ManaCost}\n{card.TypeLine}{stats}{tapHint}{continuousInfo}\n\n{card.OracleText}{backInfo}";
        var hasSvgs = ResourceLoader.Exists(ManaSymbolIconCatalog.GetManaResourcePath(MtgEngine.Core.Mana.ManaColor.White));
        var hasFont = ResourceLoader.Exists(ManaSymbolFormatter.ManaFontResourcePath);
        _detailsLabel.Text = ManaSymbolFormatter.ToRichBbCode(plain, hasSvgs, hasFont, iconSize: 15);
        _detailsScroll.ScrollVertical = 0;
    }

    public void ShowStackItem(StackItemView item, DeckCatalogService catalog)
    {
        _zoomTexture.Texture = catalog.LoadCardTexture(item.ImagePath);
        var kind = item.IsSpell ? "Hechizo" : (item.IsTriggeredAbility ? "Habilidad disparada" : "Habilidad activada");
        var stackDetail = string.IsNullOrWhiteSpace(item.AbilityText) ? string.Empty : $"\nEn la pila: {item.AbilityText}";
        var targets = string.IsNullOrWhiteSpace(item.TargetSummary) ? string.Empty : $"\nObjetivos: {item.TargetSummary}";
        var plain = $"{item.CardName} {item.ManaCost}\n[{kind}] {item.TypeLine}{stackDetail}{targets}\n\n{item.OracleText}".Trim();
        var hasSvgs = ResourceLoader.Exists(ManaSymbolIconCatalog.GetManaResourcePath(MtgEngine.Core.Mana.ManaColor.White));
        var hasFont = ResourceLoader.Exists(ManaSymbolFormatter.ManaFontResourcePath);
        _detailsLabel.Text = ManaSymbolFormatter.ToRichBbCode(plain, hasSvgs, hasFont, iconSize: 15);
        _detailsScroll.ScrollVertical = 0;
    }

    public void UpdateCommanderSummary(PlayerViewState state)
    {
        var viewer = state.Players.FirstOrDefault(p => p.PlayerId == state.ViewerPlayerId);
        if (viewer is null)
        {
            return;
        }

        var taxes = viewer.CommandZone
            .Select(c => $"{c.Name}: Tax +{viewer.CommanderCastCount.GetValueOrDefault(c.InstanceId, 0) * 2}");
        var cmdDamage = viewer.CommanderDamageReceived
            .Select(kvp => $"Cmdr#{kvp.Key}: {kvp.Value}/21");
        _commanderInfoLabel.Text = $"Tu Command Zone:\n{string.Join("\n", taxes)}\n\nDaño Cmdr recibido:\n{(cmdDamage.Any() ? string.Join(", ", cmdDamage) : "0")}";
    }
}
