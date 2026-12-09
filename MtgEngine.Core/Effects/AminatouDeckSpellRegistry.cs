using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class AminatouDeckSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        // P-21: aplica en orden las tres etapas de reanimación masiva y conserva el controlador por jugador.
        map["Living Death"] = new(TargetKind.None, string.Empty, ResolveLivingDeath);
        // P-21: delimita tipos de objetivo y concede el token al controlador del hechizo contrarrestado.
        map["Swan Song"] = new(TargetKind.SpellOnStack, "Elige un hechizo de encantamiento, instantáneo o conjuro en la pila",
            ResolveSwanSong, ExtraTargetCheck: ValidateSwanSongTarget);
    }

    private static void ResolveLivingDeath(GameState state, StackItem _, List<GameEvent> events)
    {
        var exiledByPlayer = state.Players.Where(player => !player.HasLost).ToDictionary(
            player => player.PlayerId,
            player => player.Graveyard.Where(id => CardTypeHelper.IsCreature(state.GetCard(id).Definition)).ToArray());

        foreach (var (playerId, creatureIds) in exiledByPlayer)
        {
            foreach (var id in creatureIds)
            {
                state.MoveCardZone(id, Zone.Exile);
                events.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Exile));
            }
        }

        var battlefieldCreatures = state.Battlefield
            .Where(id => CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)))
            .ToArray();
        PermanentLifecycleHelper.SacrificePermanents(state, battlefieldCreatures, events);

        foreach (var (playerId, creatureIds) in exiledByPlayer)
        {
            foreach (var id in creatureIds)
            {
                var creature = state.GetCard(id);
                if (creature.CurrentZone != Zone.Exile) continue;

                state.MoveCardZone(id, Zone.Battlefield);
                creature.ControllerId = playerId;
                creature.HasSummoningSickness = !CardCharacteristicEvaluator.HasKeyword(state, creature, "Haste");
                PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(creature, state: state);
                events.Add(new ZoneChangedEvent(id, Zone.Exile, Zone.Battlefield));
                events.Add(new PermanentEnteredBattlefieldEvent(id, CardFaceHelper.GetName(creature), playerId, false));
            }
        }
    }

    private static string? ValidateSwanSongTarget(GameState state, int _, int targetId)
    {
        var target = state.Stack.FirstOrDefault(item => item.StackItemId == targetId);
        if (target is null || !target.IsSpell) return "El objetivo debe ser un hechizo en la pila.";
        var definition = state.GetCard(target.SourceInstanceId).Definition;
        return CardTypeHelper.IsInstantOrSorcery(definition) || CardTypeHelper.HasType(definition, "Enchantment")
            ? null
            : "Swan Song solo puede hacer objetivo a hechizos de encantamiento, instantáneos o conjuros.";
    }

    private static void ResolveSwanSong(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(stackItem => stackItem.StackItemId == item.TargetIds[0]);
        if (target is null) return;

        var targetControllerId = target.ControllerId;
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        ResourceEffectHandlers.CreateToken(state, targetControllerId, "Bird", 2, 2, events,
            "Creature Token — Bird", keywords: ["Flying"], colors: ["U"]);
    }

}