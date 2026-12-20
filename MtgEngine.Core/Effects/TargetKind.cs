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
    CreatureOrPlayer = 7,
    ControlledCreature = 8,
    ControlledLand = 9,
    Land = 10,
    NonbasicLand = 11,
    LandInOwnGraveyard = 12,
    CreatureInGraveyard = 13,
    CardInGraveyard = 14,
    CreatureOrEnchantment = 15,
    Artifact = 16,
    Planeswalker = 17,
    CreatureOrPlaneswalker = 18,
    NoncreatureArtifactOrEnchantment = 19,
    ControlledToken = 20,
    OpponentNonbasicLand = 21,
    OwnedPermanent = 22,
    ColoredPermanent = 23,
    OpponentCreatureWithManaValueThreeOrMore = 24,
    NoncreaturePermanent = 25,
    ControlledCreatureOrPlaneswalker = 26,
    StackItem = 27,
    LegendaryCreature = 28,
    NonlandPermanentInOwnGraveyard = 29,
    AttackingOrBlockingCreature = 30,
    CardInExile = 31,
    SpellOrPermanent = 32,
    InstantOrSorceryInOwnGraveyard = 33
}
