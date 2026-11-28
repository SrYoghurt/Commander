using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

/// <summary>
/// Representa una instancia viva de carta o token dentro de una partida.
/// </summary>
public sealed class CardInstance
{
    public CardInstance(int instanceId, CardDefinition definition, int ownerId, Zone initialZone, bool isCommander = false, bool isToken = false)
    {
        ArgumentNullException.ThrowIfNull(definition);
        InstanceId = instanceId;
        Definition = definition;
        OwnerId = ownerId;
        ControllerId = ownerId;
        CurrentZone = initialZone;
        IsCommander = isCommander;
        IsToken = isToken;
    }

    private CardInstance(CardInstance source)
    {
        InstanceId = source.InstanceId;
        Definition = source.Definition;
        OwnerId = source.OwnerId;
        ControllerId = source.ControllerId;
        CurrentZone = source.CurrentZone;
        IsCommander = source.IsCommander;
        IsToken = source.IsToken;
        IsTapped = source.IsTapped;
        HasSummoningSickness = source.HasSummoningSickness;
        DamageMarked = source.DamageMarked;
        HasDeathtouchDamage = source.HasDeathtouchDamage;
        CommanderReplacementResolvedInCurrentZone = source.CommanderReplacementResolvedInCurrentZone;
        AttachedToId = source.AttachedToId;
        Counters = new Dictionary<CounterType, int>(source.Counters);
        Attachments = [.. source.Attachments];
    }

    public int InstanceId { get; }
    public CardDefinition Definition { get; }
    public int OwnerId { get; }
    public int ControllerId { get; set; }
    public Zone CurrentZone { get; set; }
    public bool IsCommander { get; }
    public bool IsToken { get; }
    public bool IsTapped { get; set; }
    public bool HasSummoningSickness { get; set; }
    public int DamageMarked { get; set; }
    public bool HasDeathtouchDamage { get; set; }
    public bool CommanderReplacementResolvedInCurrentZone { get; set; }
    public int? AttachedToId { get; set; }
    public Dictionary<CounterType, int> Counters { get; } = [];
    public List<int> Attachments { get; } = [];

    /// <summary>
    /// Crea una copia aislada de esta carta para snapshots e historial de Undo.
    /// </summary>
    public CardInstance Clone() => new(this);
}
