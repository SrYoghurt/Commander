namespace MtgEngine.Core.State;

/// <summary>
/// Criterio de filtrado que determina qué cartas de la biblioteca son opciones legales en un tutor.
/// </summary>
public enum LibrarySearchFilterKind
{
    AnyCard,
    BasicLand,
    BasicLandWithSubtypes,
    LandWithSubtypes,
    AnyLand,
    InstantOrSorcery,
    BlueInstant,
    ArtifactOrEnchantment,
    ArtifactMaxManaValue,
    CreatureMaxPower,
    CreatureMaxManaValue
}

/// <summary>
/// Destino de las cartas seleccionadas tras resolver una búsqueda en biblioteca.
/// </summary>
public enum LibrarySearchDestination
{
    Hand,
    BattlefieldTapped,
    BattlefieldUntapped,
    BattlefieldTappedThenUntapIfFourLands,
    TopOfLibrary,
    SplitBattlefieldTappedAndHand
}

/// <summary>
/// Solicitud pendiente de búsqueda interactiva en la biblioteca de un jugador (CQS / Host-autoritativo).
/// </summary>
public sealed record PendingLibrarySearch(
    int SearchId,
    int PlayerId,
    string SourceName,
    string PromptText,
    LibrarySearchFilterKind FilterKind,
    IReadOnlyList<string> AllowedSubtypes,
    int MaxNumericValue,
    int MinSelect,
    int MaxSelect,
    LibrarySearchDestination Destination,
    bool RequireDifferentNames,
    bool ShuffleAfter,
    int PostResolveLifeDelta,
    int PostResolveBonusBlackMana,
    IReadOnlyList<int> EligibleCardInstanceIds);
