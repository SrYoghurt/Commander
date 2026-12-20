using System;
using System.Collections.Generic;
using Godot;
using GodotClient.Services;

namespace GodotClient.UI.Common;

/// <summary>
/// Menú modal de opciones compartible entre Lobby y Mesa (video, audio y preferencias de juego).
/// </summary>
public partial class GameOptionsDialog : Control
{
    private OptionButton _modeOption = null!;
    private OptionButton _resolutionOption = null!;
    private OptionButton _scaleOption = null!;
    private CheckBox _vsyncCheck = null!;
    private HSlider _volumeSlider = null!;
    private Label _volumeValueLabel = null!;
    private CheckBox _muteCheck = null!;
    private CheckBox _autoTapCheck = null!;
    private CheckBox _tooltipCheck = null!;
    private Button _defaultsButton = null!;
    private Button _cancelButton = null!;
    private Button _applyButton = null!;
    private Button _saveButton = null!;
    private IReadOnlyList<ScreenResolution> _availableResolutions = GameSettings.Presets;

    public override void _Ready()
    {
        const string body = "Center/Panel/Margin/VBox";
        _modeOption = GetNode<OptionButton>($"{body}/ModeRow/ModeOption");
        _resolutionOption = GetNode<OptionButton>($"{body}/ResolutionRow/ResolutionOption");
        _scaleOption = GetNode<OptionButton>($"{body}/ScaleRow/ScaleOption");
        _vsyncCheck = GetNode<CheckBox>($"{body}/VSyncCheck");
        _volumeSlider = GetNode<HSlider>($"{body}/VolumeRow/VolumeSlider");
        _volumeValueLabel = GetNode<Label>($"{body}/VolumeRow/VolumeValueLabel");
        _muteCheck = GetNode<CheckBox>($"{body}/MuteCheck");
        _autoTapCheck = GetNode<CheckBox>($"{body}/AutoTapCheck");
        _tooltipCheck = GetNode<CheckBox>($"{body}/TooltipCheck");
        _defaultsButton = GetNode<Button>($"{body}/ButtonsRow/DefaultsButton");
        _cancelButton = GetNode<Button>($"{body}/ButtonsRow/CancelButton");
        _applyButton = GetNode<Button>($"{body}/ButtonsRow/ApplyButton");
        _saveButton = GetNode<Button>($"{body}/ButtonsRow/SaveButton");

        PopulateStaticOptions();
        BindEvents(true);
    }

    public override void _ExitTree() => BindEvents(false);

    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
        Visible = false;
        GetViewport().SetInputAsHandled();
    }

    public void Open()
    {
        PopulateResolutions();
        LoadValues(GameSettingsService.Current);
        Visible = true;
    }

    private void PopulateStaticOptions()
    {
        _modeOption.Clear();
        _modeOption.AddItem("Ventana", (int)DisplayWindowMode.Windowed);
        _modeOption.AddItem("Maximizada", (int)DisplayWindowMode.Maximized);
        _modeOption.AddItem("Sin bordes", (int)DisplayWindowMode.BorderlessFullscreen);
        _modeOption.AddItem("Pantalla completa", (int)DisplayWindowMode.ExclusiveFullscreen);

        _scaleOption.Clear();
        foreach (var scale in GameSettings.UiScalePresets)
            _scaleOption.AddItem($"{Math.Round(scale * 100):0}%");
    }

    private void PopulateResolutions()
    {
        var window = GetWindow();
        var usable = window is null || DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase)
            ? new Rect2I(0, 0, 2560, 1440)
            : DisplayServer.ScreenGetUsableRect(window.CurrentScreen);

        _availableResolutions = GameSettings.FilterResolutionsForScreen(usable.Size.X, usable.Size.Y);
        _resolutionOption.Clear();
        for (var i = 0; i < _availableResolutions.Count; i++)
            _resolutionOption.AddItem(_availableResolutions[i].Label, i);
    }

    private void LoadValues(GameSettings settings)
    {
        _modeOption.Select((int)settings.WindowMode);
        SelectClosestResolution(settings.Width, settings.Height);
        SelectClosestScale(settings.UiScale);
        _vsyncCheck.ButtonPressed = settings.VSyncEnabled;
        _volumeSlider.Value = Math.Round(settings.MasterVolume * 100);
        _volumeValueLabel.Text = $"{(int)_volumeSlider.Value}%";
        _muteCheck.ButtonPressed = settings.Muted;
        _autoTapCheck.ButtonPressed = settings.AutoTapEnabled;
        _tooltipCheck.ButtonPressed = settings.ShowCardTooltips;
        UpdateResolutionEnabled();
    }

    private void SelectClosestResolution(int width, int height)
    {
        var bestIdx = 0;
        var bestDist = int.MaxValue;
        for (var i = 0; i < _availableResolutions.Count; i++)
        {
            var r = _availableResolutions[i];
            var dist = Math.Abs(r.Width - width) + Math.Abs(r.Height - height);
            if (dist < bestDist) { bestDist = dist; bestIdx = i; }
        }
        _resolutionOption.Select(bestIdx);
    }

    private void SelectClosestScale(float scale)
    {
        var bestIdx = 0;
        var bestDist = float.MaxValue;
        for (var i = 0; i < GameSettings.UiScalePresets.Count; i++)
        {
            var dist = Math.Abs(GameSettings.UiScalePresets[i] - scale);
            if (dist < bestDist) { bestDist = dist; bestIdx = i; }
        }
        _scaleOption.Select(bestIdx);
    }

    private GameSettings ReadValues()
    {
        var resIdx = Math.Clamp(_resolutionOption.Selected, 0, _availableResolutions.Count - 1);
        var scaleIdx = Math.Clamp(_scaleOption.Selected, 0, GameSettings.UiScalePresets.Count - 1);
        return new GameSettings
        {
            WindowMode = (DisplayWindowMode)_modeOption.GetSelectedId(),
            Width = _availableResolutions[resIdx].Width,
            Height = _availableResolutions[resIdx].Height,
            UiScale = GameSettings.UiScalePresets[scaleIdx],
            VSyncEnabled = _vsyncCheck.ButtonPressed,
            MasterVolume = (float)(_volumeSlider.Value / 100.0),
            Muted = _muteCheck.ButtonPressed,
            AutoTapEnabled = _autoTapCheck.ButtonPressed,
            ShowCardTooltips = _tooltipCheck.ButtonPressed
        };
    }

    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _modeOption.ItemSelected += OnModeSelected; _volumeSlider.ValueChanged += OnVolumeChanged;
            _defaultsButton.Pressed += OnDefaultsPressed; _cancelButton.Pressed += OnCancelPressed;
            _applyButton.Pressed += OnApplyPressed; _saveButton.Pressed += OnSavePressed;
            return;
        }
        _modeOption.ItemSelected -= OnModeSelected; _volumeSlider.ValueChanged -= OnVolumeChanged;
        _defaultsButton.Pressed -= OnDefaultsPressed; _cancelButton.Pressed -= OnCancelPressed;
        _applyButton.Pressed -= OnApplyPressed; _saveButton.Pressed -= OnSavePressed;
    }

    private void UpdateResolutionEnabled() =>
        _resolutionOption.Disabled = (DisplayWindowMode)_modeOption.GetSelectedId() != DisplayWindowMode.Windowed;
    private void OnModeSelected(long _) => UpdateResolutionEnabled();
    private void OnVolumeChanged(double value) => _volumeValueLabel.Text = $"{(int)Math.Round(value)}%";
    private void OnDefaultsPressed() => LoadValues(GameSettings.Default);
    private void OnCancelPressed() => Visible = false;
    private void OnApplyPressed() => GameSettingsService.Apply(GetWindow(), ReadValues(), persist: true);
    private void OnSavePressed() { GameSettingsService.Apply(GetWindow(), ReadValues(), persist: true); Visible = false; }
}
