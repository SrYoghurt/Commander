using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Views;

/// <summary>
/// Información pública de un jugador en la mesa (sin exponer su mano ni orden de biblioteca).
/// </summary>
public sealed record PlayerPublicView
{
    public required int PlayerId { get; init; }
    public required string Name { get; init; }
    public int Life { get; init; }
    public bool HasLost { get; init; }
    public int HandCount { get; init; }
    public int LibraryCount { get; init; }
    public int PoisonCounters { get; init; }
    public int LandsPlayedThisTurn { get; init; }
    public int MaxLandsPerTurn { get; init; }
    public bool AutoPassTurn { get; init; }
    public int MulligansTaken { get; init; }
    public bool HasKeptOpeningHand { get; init; }
    public IReadOnlyList<CardView> Graveyard { get; init; } = [];
    public IReadOnlyList<CardView> Exile { get; init; } = [];
    public IReadOnlyList<CardView> CommandZone { get; init; } = [];
    public IReadOnlyList<int> CommanderIds { get; init; } = [];
    public IReadOnlyDictionary<int, int> CommanderCastCount { get; init; } = new Dictionary<int, int>();
    public IReadOnlyDictionary<int, int> CommanderDamageReceived { get; init; } = new Dictionary<int, int>();
}

/// <summary>
/// Estado completo filtrado para un cliente específico (Host -> Cliente por ENet).
/// </summary>
public sealed record PlayerViewState
{
    public required int ViewerPlayerId { get; init; }
    public bool IsInMulliganPhase { get; init; }
    public int ViewerMulligansTaken { get; init; }
    public bool ViewerHasKeptOpeningHand { get; init; }
    public int ViewerRequiredBottomCount { get; init; }
    public int TurnNumber { get; init; }
    public int ActivePlayerId { get; init; }
    public int PriorityPlayerId { get; init; }
    public TurnPhase CurrentPhase { get; init; }
    public TurnStep CurrentStep { get; init; }
    public IReadOnlyList<CardView> ViewerHand { get; init; } = [];
    public required ManaPoolView ViewerManaPool { get; init; }
    public IReadOnlyList<PlayerPublicView> Players { get; init; } = [];
    public IReadOnlyList<CardView> Battlefield { get; init; } = [];
    public IReadOnlyList<StackItemView> Stack { get; init; } = [];
    public IReadOnlyDictionary<int, int> AttackerToDefender { get; init; } = new Dictionary<int, int>();
    public IReadOnlyDictionary<int, int> BlockerToAttacker { get; init; } = new Dictionary<int, int>();
    public bool AttackersDeclared { get; init; }
    public IReadOnlyList<PendingCommanderReplacement> PendingCommanderReplacements { get; init; } = [];
    public PendingLibrarySearchView? PendingLibrarySearch { get; init; }
    public string? WaitingForLibrarySearchPlayerName { get; init; }
    public PendingCardChoiceView? PendingCardChoice { get; init; }
    public string? WaitingForCardChoicePlayerName { get; init; }
    public PendingOptionChoiceView? PendingOptionChoice { get; init; }
    public string? WaitingForOptionChoicePlayerName { get; init; }
    public PendingTargetChoiceView? PendingTargetChoice { get; init; }
    public string? WaitingForTargetChoicePlayerName { get; init; }
    public CardView? ViewerTopLibraryCard { get; init; }
    public IReadOnlyList<CardView> ViewerPlayableExile { get; init; } = [];
    public int UndoCount { get; init; }
}

/// <summary>
/// Vista filtrada de una búsqueda interactiva en biblioteca, enviada solo al jugador que busca.
/// </summary>
public sealed record PendingLibrarySearchView(
    int SearchId,
    string SourceName,
    string PromptText,
    int MinSelect,
    int MaxSelect,
    bool SupportsShocklandLifePay,
    bool RequireDifferentNames,
    IReadOnlyList<CardView> Options,
    bool IsSplitBattlefieldAndHand = false);

/// <summary>
/// Vista filtrada de una elección de cartas en una zona pública (cementerio, mano, exilio o campo),
/// enviada solo al jugador que decide. ZoneLabel es el nombre localizado de la zona de origen.
/// </summary>
public sealed record PendingCardChoiceView(
    int ChoiceId,
    string SourceName,
    string PromptText,
    string ZoneLabel,
    int MinSelect,
    int MaxSelect,
    IReadOnlyList<CardView> Options);

public sealed record PendingOptionChoiceView(
    int ChoiceId,
    string SourceName,
    string PromptText,
    IReadOnlyList<string> Options);

/// <summary>
/// Vista filtrada de una elección de objetivo (jugador o criatura) enviada solo a quien decide.
/// </summary>
public sealed record PendingTargetChoiceView(
    int ChoiceId,
    string SourceName,
    string PromptText,
    TargetKind TargetKind,
    bool IsOptional,
    IReadOnlyList<int> EligiblePlayerIds,
    IReadOnlyList<int> EligibleCardIds);
