namespace MtgEngine.Core.State;

/// <summary>
/// De quién son las cartas elegibles, relativo al jugador que decide.
/// Own: cartas que posee (mano, cementerio, exilio) o controla (campo de batalla).
/// </summary>
public enum CardChoiceScope
{
    Own,
    AnyPlayer,
    Opponents
}

/// <summary>
/// Qué ocurre con cada carta elegida al resolver la decisión.
/// </summary>
public enum CardChoiceOperation
{
    ReturnToHand,
    ReturnToBattlefield,
    ReturnToBattlefieldTapped,
    Discard,
    PutIntoGraveyard,
    Exile,
    Sacrifice,
    Destroy,
    PutOnTopOfLibrary,
    PutOnBottomOfLibrary,
    SelectOnly,
    GrantExilePlayPermission,
    ReorderTopOfLibrary
}

/// <summary>
/// Filtro declarativo de cartas elegibles: cualquiera de los tipos indicados y valor de maná máximo opcional.
/// ExcludeCardIds saca cartas concretas (p. ej. la propia fuente, "otro permanente");
/// IncludeCardIds añade cartas que, estando en la zona y el alcance indicados, son elegibles aunque no cumplan los tipos.
/// </summary>
public sealed record CardChoiceFilter(
    IReadOnlyList<string>? Types = null,
    decimal? MaxManaValue = null,
    IReadOnlyList<int>? ExcludeCardIds = null,
    IReadOnlyList<int>? IncludeCardIds = null,
    IReadOnlyList<string>? ExcludeTypes = null,
    bool RequireTargetable = false,
    bool OnlyTapped = false,
    bool OnlyIncludedIds = false,
    bool OnlyUntapped = false);

/// <summary>
/// Resto de un efecto que debe ejecutarse justo después de resolver una elección de cartas.
/// Es solo datos (clave + enteros) para que los snapshots de Undo no capturen el GameState original;
/// el comportamiento vive en CardChoiceContinuations.
/// </summary>
public sealed record CardChoiceContinuation(
    string Key,
    int ControllerId,
    IReadOnlyList<int> Args);

/// <summary>
/// Decisión pendiente de elegir cartas de una zona (CQS / Host-autoritativo).
/// PlayerId es quien elige; las cartas elegibles se calculan al encolar la decisión.
/// Then, si existe, se ejecuta inmediatamente después de aplicar la operación elegida.
/// </summary>
public sealed record PendingCardChoice(
    int ChoiceId,
    int PlayerId,
    string SourceName,
    string PromptText,
    Zone SourceZone,
    CardChoiceScope Scope,
    CardChoiceFilter Filter,
    CardChoiceOperation Operation,
    int MinSelect,
    int MaxSelect,
    IReadOnlyList<int> EligibleCardInstanceIds,
    CardChoiceContinuation? Then = null,
    PlayFromExilePermission? GrantedExilePlayPermission = null);

public sealed record OptionChoiceContinuation(
    string Key,
    int ControllerId,
    IReadOnlyList<int> Args);

public sealed record PendingOptionChoice(
    int ChoiceId,
    int PlayerId,
    string SourceName,
    string PromptText,
    IReadOnlyList<string> Options,
    OptionChoiceContinuation Continuation);
