using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Modelo unificado para el diálogo modal de búsqueda en biblioteca y elección de cartas por zona.
/// </summary>
internal sealed record CardChoiceDialogModel(
    bool IsCardChoice,
    int Id,
    string Heading,
    string SourceName,
    string PromptText,
    int MinSelect,
    int MaxSelect,
    bool SupportsShocklandLifePay,
    bool RequireDifferentNames,
    IReadOnlyList<CardView> Options,
    bool IsSplitBattlefieldAndHand)
{
    public (bool IsCardChoice, int Id) Key => (IsCardChoice, Id);

    public static CardChoiceDialogModel? FromViewState(PlayerViewState state)
    {
        if (state.PendingLibrarySearch is { } search)
        {
            return new CardChoiceDialogModel(
                false, search.SearchId, "Buscar en Biblioteca", search.SourceName, search.PromptText,
                search.MinSelect, search.MaxSelect, search.SupportsShocklandLifePay, search.RequireDifferentNames,
                search.Options, search.IsSplitBattlefieldAndHand);
        }

        if (state.PendingCardChoice is { } choice)
        {
            return new CardChoiceDialogModel(
                true, choice.ChoiceId, $"Elegir cartas — {choice.ZoneLabel}", choice.SourceName, choice.PromptText,
                choice.MinSelect, choice.MaxSelect, false, false, choice.Options, false);
        }

        return null;
    }

    public PlayerAction BuildResolveAction(int viewerPlayerId, IReadOnlyList<int> selectedIds, bool payLifeForShocklands) =>
        IsCardChoice
            ? new ResolveCardChoiceAction(viewerPlayerId, Id, selectedIds)
            : new ResolveLibrarySearchAction(viewerPlayerId, Id, selectedIds, payLifeForShocklands);

    public bool HasSelectedSameName(IReadOnlyList<int> selectedIds, string name) =>
        selectedIds.Any(id =>
            Options.FirstOrDefault(c => c.InstanceId == id)?.Name.Equals(name, StringComparison.OrdinalIgnoreCase) == true);

    public bool HasSelectedShockland(IReadOnlyList<int> selectedIds) =>
        SupportsShocklandLifePay && selectedIds.Any(id =>
            Options.FirstOrDefault(c => c.InstanceId == id)?.HasOptionalPayLifeOnEnter == true);

    public string FormatSelectedLabel(int cardId, int index)
    {
        var name = Options.FirstOrDefault(c => c.InstanceId == cardId)?.Name ?? string.Empty;
        if (string.IsNullOrEmpty(name) || !IsSplitBattlefieldAndHand) return name;
        return index == 0 ? $"{name} [Campo girada]" : $"{name} [Mano]";
    }
}
