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
    InstantOrSorceryMaxManaValue,
    BlueInstant,
    Sorcery,
    Artifact,
    Enchantment,
    ArtifactOrEnchantment,
    ArtifactMaxManaValue,
    ArtifactExactManaValue,
    Creature,
    CreatureMaxPower,
    CreatureMaxToughness,
    CreatureMaxManaValue,
    GreenCreatureMaxManaValue,
    Planeswalker,
    ColorlessNonland,
    CardWithSubtype,
    LandsInTopN,
    HistoricInTopN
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
    SplitBattlefieldTappedAndHand,
    RealmsUnchartedSplit,
    Graveyard,
    Exile
}

/// <summary>
/// Solicitud pendiente de búsqueda interactiva en biblioteca (CQS / Host-autoritativo).
/// PlayerId es quien elige en el prompt; LibraryOwnerId es el dueño de la biblioteca (difieren con Opposition Agent).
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
    IReadOnlyList<int> EligibleCardInstanceIds,
    int LibraryOwnerId = -1,
    bool RevealSelected = false,
    PlayFromExilePermission? GrantedExilePlayPermission = null,
    int? ControlTransferPermanentId = null,
    int? ControlTransferChooserPlayerId = null)
{
    public int EffectiveLibraryOwnerId => LibraryOwnerId >= 0 ? LibraryOwnerId : PlayerId;
}
