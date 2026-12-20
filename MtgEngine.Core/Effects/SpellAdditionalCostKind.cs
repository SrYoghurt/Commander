namespace MtgEngine.Core.Effects;

/// <summary>
/// Coste adicional requerido al lanzar un hechizo (CR 601.2f-h).
/// </summary>
public enum SpellAdditionalCostKind
{
    None = 0,
    DiscardCard = 1,
    SacrificeArtifactOrDiscardCard = 2,
    SacrificeLand = 3,
    SacrificeCreature = 4,
    ExileRedCards = 5,
    SacrificeArtifactOrCreature = 6,
    ExileSixFromGraveyard = 7,
    Delve = 8
}
