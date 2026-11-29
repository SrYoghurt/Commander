namespace MtgEngine.Core.Effects;

/// <summary>
/// Categorías de objetivo requeridas por hechizos y habilidades.
/// </summary>
public enum TargetKind
{
    None = 0,
    Creature = 1,
    Permanent = 2,
    NonlandPermanent = 3,
    ArtifactOrEnchantment = 4,
    SpellOnStack = 5,
    Player = 6,
    CreatureOrPlayer = 7
}
