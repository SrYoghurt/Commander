using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Barra dinámica para maná, shocklands, habilidades (mesa/mano), costes de descarte y selección de objetivos.
/// </summary>
public partial class ActionPromptBar : PanelContainer
{
    private readonly List<(Button Button, Action Handler)> _dynamicButtons = [];
    private Label _promptLabel = null!;
    private HFlowContainer _optionsRow = null!;
    private Button _cancelButton = null!;

    public event Action<ManaColor>? ManaColorSelected;
    public event Action<int>? TargetSelected;
    public event Action<bool>? ShocklandChoiceSelected;
    public event Action<int>? AbilitySelected;
    public event Action<int>? CostCardSelected;
    public event Action<bool>? PlayHandCardSelected;
    public event Action? Cancelled;

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("Margin/HBox/PromptLabel");
        _optionsRow = GetNode<HFlowContainer>("Margin/HBox/OptionsRow");
        _cancelButton = GetNode<Button>("Margin/HBox/CancelButton");
        _cancelButton.Pressed += OnCancelPressed;
    }

    public override void _ExitTree() { _cancelButton.Pressed -= OnCancelPressed; ClearOptionButtons(); }

    public void UpdateState(PlayerViewState state, TableActionPromptState ps)
    {
        ClearOptionButtons();
        Visible = ps.HasPendingPrompt;
        if (!ps.HasPendingPrompt) return;

        if (ps.PendingShockland is CardView sh) { RenderShocklandChoices(sh); return; }
        if (ps.PendingManaSource is CardView mc) { RenderManaChoices($"Elige maná para {mc.Name}:", mc.AvailableTapManaColors); return; }
        if (ps.PendingAbilityMana is { } am) { RenderManaChoices($"Elige color para {am.Card.Name}:", Enum.GetValues<ManaColor>().Where(c => c != ManaColor.Colorless)); return; }
        if (ps.PendingHandMenu is CardView hc) { RenderHandMenu(state, hc); return; }
        if (ps.PendingPermanentMenu is CardView pc) { RenderPermanentMenu(pc); return; }
        if (ps.PendingSpellCost is CardView sc) { RenderSpellCostChoices(state, sc); return; }
        if (ps.PendingAbilityDiscard is { } ad) { RenderAbilityDiscardChoices(state, ad); return; }
        if (ps.PendingSpellTarget is CardView sp) { RenderTargetChoices(state, sp.Name, sp.RequiredTargetKind); return; }
        if (ps.PendingAbilityTarget is { } at) RenderTargetChoices(state, at.Card.Name, at.Ability.RequiredTargetKind);
    }

    private void RenderShocklandChoices(CardView shockland)
    {
        _promptLabel.Text = $"{shockland.Name}: ¿pagar 2 vidas para entrar enderezada?";
        AddOptionButton("Pagar 2 vidas (Enderezada)", () => ShocklandChoiceSelected?.Invoke(true));
        AddOptionButton("Entrar girada (Gratis)", () => ShocklandChoiceSelected?.Invoke(false));
    }

    private void RenderHandMenu(PlayerViewState state, CardView card)
    {
        _promptLabel.Text = $"Opciones para {card.Name}:";
        var frontLabel = card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase) ? "Jugar tierra" : $"Lanzar: {card.Name}";
        AddOptionButton(frontLabel, () => PlayHandCardSelected?.Invoke(false));
        if (card.CanPlayBackFaceAsLand && card.BackFace is { } back)
            AddOptionButton($"Jugar tierra: {back.Name}", () => PlayHandCardSelected?.Invoke(true), !TablePromptHelpers.CanAttemptLandPlay(state));
        foreach (var ab in card.AvailableHandAbilities) { var i = ab.AbilityIndex; AddOptionButton(ab.Label, () => AbilitySelected?.Invoke(i), !ab.CanActivateNow); }
    }

    private void RenderPermanentMenu(CardView card)
    {
        _promptLabel.Text = $"Acciones de {card.Name}:";
        if (!card.IsTapped)
            foreach (var c in card.AvailableTapManaColors) { var cap = c; AddOptionButton($"{{T}} {TableTargetFilter.FormatManaLabel(cap)}", () => ManaColorSelected?.Invoke(cap)); }
        foreach (var ab in card.AvailableAbilities) { var i = ab.AbilityIndex; AddOptionButton(ab.Label, () => AbilitySelected?.Invoke(i), !ab.CanActivateNow); }
    }

    private void RenderSpellCostChoices(PlayerViewState state, CardView spell)
    {
        _promptLabel.Text = TableTargetFilter.BuildAdditionalCostPromptText(spell);
        foreach (var c in state.ViewerHand.Where(h => TableTargetFilter.IsValidAdditionalCostCard(h, spell, state.ViewerPlayerId)))
        { var id = c.InstanceId; AddOptionButton($"Descartar: {c.Name}", () => CostCardSelected?.Invoke(id)); }
        foreach (var b in state.Battlefield.Where(p => TableTargetFilter.IsValidAdditionalCostCard(p, spell, state.ViewerPlayerId)))
        { var id = b.InstanceId; AddOptionButton($"Sacrificar: {b.Name}", () => CostCardSelected?.Invoke(id)); }
    }

    private void RenderAbilityDiscardChoices(PlayerViewState state, PendingAbilityDiscardPrompt prompt)
    {
        _promptLabel.Text = TableTargetFilter.BuildAbilityCostPromptText(prompt);
        var isSac = !string.IsNullOrWhiteSpace(prompt.Ability.SacrificeControlledType);
        var pool = isSac ? state.Battlefield : state.ViewerHand.Where(h => !prompt.ChosenCardIds.Contains(h.InstanceId));
        var prefix = isSac ? "Sacrificar" : "Descartar";
        foreach (var c in pool.Where(x => TableTargetFilter.IsValidAbilityCostCard(x, prompt.Card, prompt.Ability, state.ViewerPlayerId)))
        { var id = c.InstanceId; AddOptionButton($"{prefix}: {c.Name}", () => CostCardSelected?.Invoke(id)); }
    }

    private void RenderManaChoices(string title, IEnumerable<ManaColor> colors)
    {
        _promptLabel.Text = title;
        foreach (var color in colors) { var c = color; AddOptionButton(TableTargetFilter.FormatManaLabel(c), () => ManaColorSelected?.Invoke(c)); }
    }

    private void RenderTargetChoices(PlayerViewState state, string sourceName, TargetKind kind)
    {
        _promptLabel.Text = TableTargetFilter.BuildTargetPromptText(sourceName, kind);
        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
            foreach (var p in state.Players.Where(p => !p.HasLost))
            { var id = p.PlayerId; AddOptionButton(id == state.ViewerPlayerId ? $"Yo ({p.Name})" : p.Name, () => TargetSelected?.Invoke(id)); }
        if (kind == TargetKind.SpellOnStack)
            foreach (var item in state.Stack)
            { var id = item.StackItemId; AddOptionButton($"{item.CardName} (J{item.ControllerId + 1})", () => TargetSelected?.Invoke(id)); }
        if (kind is TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard)
            RenderGraveyardTargets(state, kind);
    }

    private void RenderGraveyardTargets(PlayerViewState state, TargetKind kind)
    {
        var cards = kind == TargetKind.LandInOwnGraveyard
            ? state.Players.First(p => p.PlayerId == state.ViewerPlayerId).Graveyard
            : state.Players.SelectMany(p => p.Graveyard);
        foreach (var c in cards)
        {
            if (kind == TargetKind.LandInOwnGraveyard && !c.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase)) continue;
            if (kind == TargetKind.CreatureInGraveyard && !c.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase)) continue;
            var id = c.InstanceId;
            AddOptionButton($"{c.Name} (Cem.)", () => TargetSelected?.Invoke(id));
        }
    }

    private void AddOptionButton(string text, Action onPressed, bool disabled = false)
    {
        var button = new Button { Text = text, Disabled = disabled };
        button.Pressed += onPressed;
        _optionsRow.AddChild(button);
        _dynamicButtons.Add((button, onPressed));
    }

    private void ClearOptionButtons()
    {
        foreach (var (btn, handler) in _dynamicButtons) { if (IsInstanceValid(btn)) { btn.Pressed -= handler; btn.QueueFree(); } }
        _dynamicButtons.Clear();
    }

    private void OnCancelPressed() => Cancelled?.Invoke();
}
