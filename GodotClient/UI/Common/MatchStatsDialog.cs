using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using GodotClient.Services;

namespace GodotClient.UI.Common;

/// <summary>
/// Diálogo modal que muestra el resumen y el historial local de partidas jugadas (P-13).
/// </summary>
public partial class MatchStatsDialog : Control
{
    private Label _summaryLabel = null!;
    private Label _commandersLabel = null!;
    private VBoxContainer _historyList = null!;
    private Button _clearButton = null!;
    private Button _closeButton = null!;
    private bool _awaitingClearConfirmation;

    public override void _Ready()
    {
        const string body = "Center/Panel/Margin/VBox";
        _summaryLabel = GetNode<Label>($"{body}/SummaryLabel");
        _commandersLabel = GetNode<Label>($"{body}/CommandersLabel");
        _historyList = GetNode<VBoxContainer>($"{body}/HistoryScroll/HistoryList");
        _clearButton = GetNode<Button>($"{body}/ButtonsRow/ClearButton");
        _closeButton = GetNode<Button>($"{body}/ButtonsRow/CloseButton");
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
        ResetClearButton();
        Refresh();
        Visible = true;
    }

    private void Refresh()
    {
        var records = MatchStatisticsService.LoadFromPath(MatchStatisticsService.GetDefaultPath());
        var summary = MatchStatisticsService.Summarize(records);
        RenderSummary(summary);
        RenderHistory(records);
        _clearButton.Disabled = records.Count == 0;
    }

    private void RenderSummary(MatchStatsSummary summary)
    {
        if (summary.TotalMatches == 0)
        {
            _summaryLabel.Text = "Aún no hay partidas terminadas registradas.";
            _commandersLabel.Text = string.Empty;
            _commandersLabel.Visible = false;
            return;
        }

        var avgText = MatchStatisticsService.FormatDuration(summary.AverageDurationSeconds);
        _summaryLabel.Text =
            $"Partidas: {summary.TotalMatches}  •  Victorias locales: {summary.LocalWins} ({summary.LocalWinRatePercent:0.#}%)  •  Empates: {summary.Draws}  •  Duración media: {avgText}";

        if (summary.TopWinningCommanders.Count == 0)
        {
            _commandersLabel.Text = string.Empty;
            _commandersLabel.Visible = false;
            return;
        }

        var topText = string.Join("  |  ", summary.TopWinningCommanders.Select(c => $"{c.CommanderName} ({c.Wins})"));
        _commandersLabel.Text = $"Comandantes más ganadores: {topText}";
        _commandersLabel.Visible = true;
    }

    private void RenderHistory(IReadOnlyList<MatchRecord> records)
    {
        foreach (var child in _historyList.GetChildren())
            child.QueueFree();

        if (records.Count == 0)
        {
            _historyList.AddChild(CreateRowLabel("Termina una partida (2P–4P) para registrar ganador, comandante y duración."));
            return;
        }

        foreach (var record in records.Take(40))
            _historyList.AddChild(CreateRowLabel(MatchStatisticsService.FormatMatchLine(record)));
    }

    private static Label CreateRowLabel(string text) => new()
    {
        Text = text,
        AutowrapMode = TextServer.AutowrapMode.WordSmart
    };


    private void BindEvents(bool subscribe)
    {
        if (subscribe)
        {
            _clearButton.Pressed += OnClearPressed;
            _closeButton.Pressed += OnClosePressed;
            return;
        }
        _clearButton.Pressed -= OnClearPressed;
        _closeButton.Pressed -= OnClosePressed;
    }

    private void OnClearPressed()
    {
        if (!_awaitingClearConfirmation)
        {
            _awaitingClearConfirmation = true;
            _clearButton.Text = "¿Confirmar borrado?";
            return;
        }

        MatchStatisticsService.ClearPath(MatchStatisticsService.GetDefaultPath());
        ResetClearButton();
        Refresh();
    }

    private void ResetClearButton()
    {
        _awaitingClearConfirmation = false;
        _clearButton.Text = "Limpiar historial";
    }

    private void OnClosePressed() => Visible = false;
}
