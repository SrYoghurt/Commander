using MtgEngine.Core.Mana;

namespace MtgEngine.Core.State;

/// <summary>
/// Estado completo de un jugador dentro de una partida de Commander.
/// </summary>
public sealed class PlayerState
{
    public const int StartingLife = 40;
    public const int CommanderDamageLossThreshold = 21;
    public const int PoisonLossThreshold = 10;
    public const int CommanderTaxPerCast = 2;
    public const int DefaultMaxHandSize = 7;

    public PlayerState(int playerId, string name)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "El identificador de jugador debe ser no negativo.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        PlayerId = playerId;
        Name = name.Trim();
        Life = StartingLife;
        ManaPool = new ManaPool();
    }

    private PlayerState(PlayerState source)
    {
        PlayerId = source.PlayerId;
        Name = source.Name;
        Life = source.Life;
        HasLost = source.HasLost;
        Library = [.. source.Library];
        Hand = [.. source.Hand];
        Graveyard = [.. source.Graveyard];
        Exile = [.. source.Exile];
        CommandZone = [.. source.CommandZone];
        CommanderIds = [.. source.CommanderIds];
        CommanderCastCount = new Dictionary<int, int>(source.CommanderCastCount);
        CommanderDamageReceived = new Dictionary<int, int>(source.CommanderDamageReceived);
        PoisonCounters = source.PoisonCounters;
        ManaPool = source.ManaPool.Clone();
        CreatureSpellManaPool = source.CreatureSpellManaPool.Clone();
        ArtifactSpellManaPool = source.ArtifactSpellManaPool.Clone();
        LegendarySpellManaPool = source.LegendarySpellManaPool.Clone();
        PlaneswalkerSpellManaPool = source.PlaneswalkerSpellManaPool.Clone();
        PendingManaDrainColorless = source.PendingManaDrainColorless;
        UsedAsForetoldThisTurn = source.UsedAsForetoldThisTurn;
        UsedOneWithMultiverseThisTurn = source.UsedOneWithMultiverseThisTurn;
        OathOfTeferiReturnCardIds = [.. source.OathOfTeferiReturnCardIds];
        NezahalReturnTappedCardIds = [.. source.NezahalReturnTappedCardIds];
        CantLoseThisTurn = source.CantLoseThisTurn;
        CantCastSpellsThisTurn = source.CantCastSpellsThisTurn;
        TurnsTaken = source.TurnsTaken;
        PendingPactOfNegationTriggers = source.PendingPactOfNegationTriggers;
        HellishRebukeActiveThisTurn = source.HellishRebukeActiveThisTurn;
        PendingNextUpkeepDraws = source.PendingNextUpkeepDraws;
        ReboundExiledCardIds = [.. source.ReboundExiledCardIds];
        EnergyCounters = source.EnergyCounters;
        RainOfFilthActiveThisTurn = source.RainOfFilthActiveThisTurn;
        NissaLandfallCountThisTurn = source.NissaLandfallCountThisTurn;
        LoseAtNextExtraTurnEndStep = source.LoseAtNextExtraTurnEndStep;
        LoseAtThisTurnEndStep = source.LoseAtThisTurnEndStep;
        LandsPlayedThisTurn = source.LandsPlayedThisTurn;
        MaxLandsPerTurn = source.MaxLandsPerTurn;
        BonusLandsThisTurn = source.BonusLandsThisTurn;
        LostLifeThisTurn = source.LostLifeThisTurn;
        LifeLostThisTurn = source.LifeLostThisTurn;
        AbundancePreference = source.AbundancePreference;
        PermanentLeftBattlefieldThisTurn = source.PermanentLeftBattlefieldThisTurn;
        SpellsCastThisTurn = source.SpellsCastThisTurn;
        NoncreatureSpellsCastThisTurn = source.NoncreatureSpellsCastThisTurn;
        NoncreatureSpellTypesCastThisTurn = [.. source.NoncreatureSpellTypesCastThisTurn];
        EmetSelchTriggeredThisTurn = source.EmetSelchTriggeredThisTurn;
        HasTreasureManaThisTurn = source.HasTreasureManaThisTurn;
        UsedRainOfRichesCascadeThisTurn = source.UsedRainOfRichesCascadeThisTurn;
        AlaniaCopiedInstantThisTurn = source.AlaniaCopiedInstantThisTurn;
        AlaniaCopiedSorceryThisTurn = source.AlaniaCopiedSorceryThisTurn;
        AlaniaCopiedOtterThisTurn = source.AlaniaCopiedOtterThisTurn;
        SurgeToVictoryExiledCardId = source.SurgeToVictoryExiledCardId;
        InstantSorceryCastThisTurn = source.InstantSorceryCastThisTurn;
        MaxInstantSorceryManaValueThisTurn = source.MaxInstantSorceryManaValueThisTurn;
        CastBlueOrBlackSpellThisTurn = source.CastBlueOrBlackSpellThisTurn;
        SpellsCannotBeCounteredThisTurn = source.SpellsCannotBeCounteredThisTurn;
        HasPermanentNoMaxHandSize = source.HasPermanentNoMaxHandSize;
        AttemptedDrawFromEmptyLibrary = source.AttemptedDrawFromEmptyLibrary;
        CantGainLifeThisTurn = source.CantGainLifeThisTurn;
        LifeTotalCantChangeUntilNextTurn = source.LifeTotalCantChangeUntilNextTurn;
        HasProtectionFromEverythingUntilNextTurn = source.HasProtectionFromEverythingUntilNextTurn;
        PendingNextSpellCopiesThisTurn = source.PendingNextSpellCopiesThisTurn;
        CanCastSpellsAsThoughTheyHadFlashThisTurn = source.CanCastSpellsAsThoughTheyHadFlashThisTurn;
        KeepsRedManaUntilEndOfTurn = source.KeepsRedManaUntilEndOfTurn;
        MoltenTideCountThisTurn = source.MoltenTideCountThisTurn;
        ParadigmExiledCardIds = [.. source.ParadigmExiledCardIds];
        CardsDrawnThisTurn = source.CardsDrawnThisTurn;
        CardsDrawnThisTurnIds = [.. source.CardsDrawnThisTurnIds];
        ManaSpentOnSpellsThisTurn = source.ManaSpentOnSpellsThisTurn;
        PathOfAncestryManaActive = source.PathOfAncestryManaActive;
        NontokenCreaturesEnteredThisTurn = source.NontokenCreaturesEnteredThisTurn;
        NecropotenceExiledCardIds = [.. source.NecropotenceExiledCardIds];
        AutoPassTurn = source.AutoPassTurn;
        MulligansTaken = source.MulligansTaken;
        HasKeptOpeningHand = source.HasKeptOpeningHand;
    }

    public int PlayerId { get; }
    public string Name { get; }
    public int Life { get; set; }
    public bool HasLost { get; set; }
    public List<int> Library { get; } = [];
    public List<int> Hand { get; } = [];
    public List<int> Graveyard { get; } = [];
    public List<int> Exile { get; } = [];
    public List<int> CommandZone { get; } = [];
    public List<int> CommanderIds { get; } = [];
    public Dictionary<int, int> CommanderCastCount { get; } = [];
    public Dictionary<int, int> CommanderDamageReceived { get; } = [];
    public int PoisonCounters { get; set; }
    public ManaPool ManaPool { get; }
    public ManaPool CreatureSpellManaPool { get; } = new();
    public ManaPool ArtifactSpellManaPool { get; } = new();
    public ManaPool LegendarySpellManaPool { get; } = new();
    public ManaPool PlaneswalkerSpellManaPool { get; } = new();
    public int PendingManaDrainColorless { get; set; }
    public bool UsedAsForetoldThisTurn { get; set; }
    public bool UsedOneWithMultiverseThisTurn { get; set; }
    public List<int> OathOfTeferiReturnCardIds { get; } = [];
    public List<int> NezahalReturnTappedCardIds { get; } = [];
    public bool CantLoseThisTurn { get; set; }
    public bool CantCastSpellsThisTurn { get; set; }
    public int TurnsTaken { get; set; }
    public int PendingPactOfNegationTriggers { get; set; }
    public bool HellishRebukeActiveThisTurn { get; set; }
    public int PendingNextUpkeepDraws { get; set; }
    public List<int> ReboundExiledCardIds { get; } = [];
    public int EnergyCounters { get; set; }
    public bool RainOfFilthActiveThisTurn { get; set; }
    public int NissaLandfallCountThisTurn { get; set; }
    public bool LoseAtNextExtraTurnEndStep { get; set; }
    public bool LoseAtThisTurnEndStep { get; set; }
    public int LandsPlayedThisTurn { get; set; }
    public int MaxLandsPerTurn { get; set; } = 1;
    public int BonusLandsThisTurn { get; set; }
    public bool LostLifeThisTurn { get; set; }
    public int LifeLostThisTurn { get; set; }
    public AbundanceDrawMode AbundancePreference { get; set; }
    public bool PermanentLeftBattlefieldThisTurn { get; set; }
    public int SpellsCastThisTurn { get; set; }
    public int NoncreatureSpellsCastThisTurn { get; set; }
    public List<string> NoncreatureSpellTypesCastThisTurn { get; } = [];
    public bool EmetSelchTriggeredThisTurn { get; set; }
    public bool HasTreasureManaThisTurn { get; set; }
    public bool UsedRainOfRichesCascadeThisTurn { get; set; }
    public bool AlaniaCopiedInstantThisTurn { get; set; }
    public bool AlaniaCopiedSorceryThisTurn { get; set; }
    public bool AlaniaCopiedOtterThisTurn { get; set; }
    public int? SurgeToVictoryExiledCardId { get; set; }
    public int InstantSorceryCastThisTurn { get; set; }
    public int MaxInstantSorceryManaValueThisTurn { get; set; }
    public bool CastBlueOrBlackSpellThisTurn { get; set; }
    public bool SpellsCannotBeCounteredThisTurn { get; set; }
    public bool HasPermanentNoMaxHandSize { get; set; }
    public bool AttemptedDrawFromEmptyLibrary { get; set; }
    public bool CantGainLifeThisTurn { get; set; }
    public bool LifeTotalCantChangeUntilNextTurn { get; set; }
    public bool HasProtectionFromEverythingUntilNextTurn { get; set; }
    public int PendingNextSpellCopiesThisTurn { get; set; }
    public bool CanCastSpellsAsThoughTheyHadFlashThisTurn { get; set; }
    public bool KeepsRedManaUntilEndOfTurn { get; set; }
    public int MoltenTideCountThisTurn { get; set; }
    public List<int> ParadigmExiledCardIds { get; } = [];
    public int CardsDrawnThisTurn { get; set; }
    public List<int> CardsDrawnThisTurnIds { get; } = [];
    public int ManaSpentOnSpellsThisTurn { get; set; }
    public bool PathOfAncestryManaActive { get; set; }
    public int NontokenCreaturesEnteredThisTurn { get; set; }
    public List<int> NecropotenceExiledCardIds { get; } = [];
    public bool AutoPassTurn { get; set; }
    public int MulligansTaken { get; set; }
    public bool HasKeptOpeningHand { get; set; }

    /// <summary>
    /// Calcula el impuesto genérico acumulado (+2 por lanzamiento previo desde Command Zone).
    /// </summary>
    public int GetCommanderTax(int commanderInstanceId) =>
        CommanderCastCount.GetValueOrDefault(commanderInstanceId, 0) * CommanderTaxPerCast;

    public void IncrementCommanderCastCount(int commanderInstanceId)
    {
        CommanderCastCount[commanderInstanceId] = CommanderCastCount.GetValueOrDefault(commanderInstanceId, 0) + 1;
    }

    public void RecordCommanderDamage(int commanderInstanceId, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        CommanderDamageReceived[commanderInstanceId] =
            CommanderDamageReceived.GetValueOrDefault(commanderInstanceId, 0) + amount;
    }

    public bool HasLethalCommanderDamage() =>
        CommanderDamageReceived.Values.Any(damage => damage >= CommanderDamageLossThreshold);

    /// <summary>
    /// Obtiene la colección de zona perteneciente a este jugador, o null para zonas compartidas.
    /// </summary>
    public List<int>? GetOwnedZoneList(Zone zone) => zone switch
    {
        Zone.Library => Library,
        Zone.Hand => Hand,
        Zone.Graveyard => Graveyard,
        Zone.Exile => Exile,
        Zone.Command => CommandZone,
        _ => null
    };

    /// <summary>
    /// Crea una copia aislada de este jugador para snapshots de Undo.
    /// </summary>
    public PlayerState Clone() => new(this);
}

/// <summary>
/// Preferencia de reemplazo de robo activa para cartas como Abundance.
/// </summary>
public enum AbundanceDrawMode
{
    Normal = 0,
    Land = 1,
    Nonland = 2
}
