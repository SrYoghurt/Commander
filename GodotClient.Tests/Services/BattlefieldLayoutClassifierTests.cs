using GodotClient.Services;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class BattlefieldLayoutClassifierTests
{
    [Fact]
    public void Classify_ShouldGroupAurasAndEquipmentUnderTheirTargets()
    {
        var creature = Card(1, "Local Creature", "Creature — Human", 0);
        var aura = Card(2, "Opponent Aura", "Enchantment — Aura", 1) with { AttachedToId = creature.InstanceId };
        var equipment = Card(3, "Local Equipment", "Artifact — Equipment", 0) with { AttachedToId = creature.InstanceId };
        var looseEnchantment = Card(4, "Loose Enchantment", "Enchantment", 0);
        var orphanAura = Card(5, "Orphan Aura", "Enchantment — Aura", 0) with { AttachedToId = 999 };
        var opponentCreature = Card(6, "Opponent Creature", "Creature — Human", 1);
        var opponentAura = Card(7, "Local Aura", "Enchantment — Aura", 0) with { AttachedToId = opponentCreature.InstanceId };
        var state = StateWith(creature, aura, equipment, looseEnchantment, orphanAura, opponentCreature, opponentAura);

        var lanes = BattlefieldLayoutClassifier.Classify(state);

        var localCreatureGroup = Assert.Single(lanes.Creatures);
        Assert.Equal(creature.InstanceId, localCreatureGroup.Card.InstanceId);
        Assert.Equal(
            new[] { equipment.InstanceId, aura.InstanceId },
            localCreatureGroup.Attachments.Select(group => group.Card.InstanceId).ToArray());
        Assert.Equal(
            new[] { looseEnchantment.InstanceId, orphanAura.InstanceId },
            lanes.Support.Select(group => group.Card.InstanceId).Order().ToArray());

        var opponentGroups = BattlefieldLayoutClassifier.ClassifyForController(state, 1);
        var opponentGroup = Assert.Single(opponentGroups);
        Assert.Equal(opponentCreature.InstanceId, opponentGroup.Card.InstanceId);
        Assert.Equal(opponentAura.InstanceId, Assert.Single(opponentGroup.Attachments).Card.InstanceId);
    }

    private static CardView Card(int instanceId, string name, string typeLine, int controllerId) => new()
    {
        InstanceId = instanceId,
        Name = name,
        TypeLine = typeLine,
        OwnerId = controllerId,
        ControllerId = controllerId,
        CurrentZone = Zone.Battlefield
    };

    private static PlayerViewState StateWith(params CardView[] battlefield) => new()
    {
        ViewerPlayerId = 0,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Battlefield = battlefield
    };
}