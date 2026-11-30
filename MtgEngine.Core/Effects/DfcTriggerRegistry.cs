using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de triggers para cartas de doble cara que se transforman (Nivel 4).
/// </summary>
internal static class DfcTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        var nissaTriggers = new TriggerDefinition[]
        {
            new("nissa_etb", TriggerKind.EntersBattlefield, "ETB: Buscar Forest básica a mano",
                (_, self, ev) => !self.IsTransformed && ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.RampLands(s, i.ControllerId, 0, 1, false, ["Forest"], e, "Nissa, Vastwood Seer", basicOnly: true)),
            new("nissa_landfall", TriggerKind.Landfall, "Landfall (7+ tierras): Transformar a Nissa, Sage Animist",
                (s, self, ev) => !self.IsTransformed
                    && ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId == self.ControllerId
                    && CardFaceHelper.IsLand(s.GetCard(pe.PermanentId)),
                ResolveNissaTransform)
        };
        map["Nissa, Vastwood Seer // Nissa, Sage Animist"] = nissaTriggers;
        map["Nissa, Vastwood Seer"] = nissaTriggers;

        var amuletTriggers = new TriggerDefinition[]
        {
            new("primal_amulet_charge", TriggerKind.SpellCast, "Hechizo instant/conjuro: +1 contador Charge (4 -> Transformar)",
                (s, self, ev) => !self.IsTransformed
                    && ev is SpellPutOnStackEvent sp
                    && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                ResolvePrimalAmuletCharge)
        };
        map["Primal Amulet // Primal Wellspring"] = amuletTriggers;
        map["Primal Amulet"] = amuletTriggers;
    }

    private static void ResolveNissaTransform(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var nissa)
            || nissa.CurrentZone != Zone.Battlefield
            || nissa.IsTransformed)
        {
            return;
        }

        var landCount = state.Battlefield.Count(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == item.ControllerId && CardFaceHelper.IsLand(c);
        });
        if (landCount >= 7)
        {
            PermanentLifecycleHelper.ExileAndReturnTransformed(state, nissa, events);
        }
    }

    private static void ResolvePrimalAmuletCharge(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var amulet)
            || amulet.CurrentZone != Zone.Battlefield
            || amulet.IsTransformed)
        {
            return;
        }

        var next = amulet.Counters.GetValueOrDefault(CounterType.Charge, 0) + 1;
        if (next < 4 || amulet.Definition.BackFace is null)
        {
            amulet.Counters[CounterType.Charge] = next;
            return;
        }

        amulet.Counters.Remove(CounterType.Charge);
        amulet.IsTransformed = true;
        events.Add(new PermanentTransformedEvent(amulet.InstanceId, CardFaceHelper.GetName(amulet)));
    }
}
