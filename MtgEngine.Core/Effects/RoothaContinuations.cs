using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Continuaciones interactivas y Cascade/Discover compartidos de rootha_casino mage.txt.
/// </summary>
internal static class RoothaContinuations
{
    public static bool TryResolveOption(GameState state, OptionChoiceContinuation cont, int selectedIndex, List<GameEvent> events)
    {
        if (cont.Key == RoothaSpellRegistryB.AbstractPileOptionKey && cont.Args.Count >= 2)
        {
            var casterId = cont.Args[0];
            var split = cont.Args[1];
            var cards = cont.Args.Skip(2).ToArray();
            var gyPile = selectedIndex == 0 ? cards.Take(split).ToArray() : cards.Skip(split).ToArray();
            var keepPile = selectedIndex == 0 ? cards.Skip(split).ToArray() : cards.Take(split).ToArray();
            foreach (var id in gyPile) { state.MoveCardZone(id, Zone.Graveyard); events.Add(new ZoneChangedEvent(id, Zone.Exile, Zone.Graveyard)); }
            var castable = keepPile.Where(id => !CardTypeHelper.IsLand(state.GetCard(id).Definition)).ToArray();
            if (castable.Length == 0)
            {
                foreach (var id in keepPile) { state.MoveCardZone(id, Zone.Hand); events.Add(new ZoneChangedEvent(id, Zone.Exile, Zone.Hand)); }
                return true;
            }
            CardChoiceManager.Queue(state, casterId, "Abstract Performance",
                "Puedes elegir 1 carta de la pila restante para lanzarla gratis (el resto va a tu mano)",
                Zone.Exile, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: castable, OnlyIncludedIds: true),
                CardChoiceOperation.SelectOnly, 0, 1, events, new CardChoiceContinuation(RoothaSpellRegistryB.AbstractCastFreeKey, casterId, keepPile));
            return true;
        }
        if (cont.Key == RoothaSpellRegistryB.RecklessChoiceOptionKey && cont.Args.Count >= 3)
        {
            var dmg = selectedIndex == 0 ? cont.Args[1] : cont.Args[2];
            var treasures = selectedIndex == 0 ? cont.Args[2] : cont.Args[1];
            InteractionEffectHandlers.DamageAllCreatures(state, cont.Args[0], dmg, events);
            if (treasures > 0) ResourceEffectHandlers.CreateTokens(state, cont.ControllerId, treasures, "Treasure", 0, 0, events, "Artifact Token — Treasure");
            return true;
        }
        if (cont.Key == RoothaSpellRegistryB.DemonstrateOptionKey && cont.Args.Count >= 2)
        {
            if (selectedIndex != 0) return true;
            TargetChoiceManager.CastSpellCopyOnStack(state, cont.ControllerId, cont.Args[0], [], "Demonstrate", events);
            TargetChoiceManager.CastSpellCopyOnStack(state, cont.Args[1], cont.Args[0], [], "Demonstrate", events);
            return true;
        }
        return RoothaPermanentRulesA.TryResolveOption(state, cont, selectedIndex, events);
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        var (state, cont, chosen, events) = (ctx.State, ctx.Continuation, ctx.ChosenCardIds, ctx.Events);
        switch (cont.Key)
        {
            case RoothaSpellRegistryB.BlatantStealKey:
                if (chosen.Count > 0 && state.Cards.TryGetValue(chosen[0], out var stolen)) stolen.ControllerId = cont.ControllerId;
                return true;
            case RoothaSpellRegistryB.ExpressiveHandKey:
                var rem = cont.Args.Where(id => !chosen.Contains(id) && state.GetCard(id).CurrentZone == Zone.Library).ToArray();
                if (rem.Length == 0) return true;
                CardChoiceManager.Queue(state, cont.ControllerId, "Expressive Iteration",
                    "Elige 1 carta para exiliar y poder jugarla este turno (la otra va al fondo)", Zone.Library, CardChoiceScope.Own,
                    new CardChoiceFilter(IncludeCardIds: rem, OnlyIncludedIds: true), CardChoiceOperation.Exile, 1, 1, events,
                    new CardChoiceContinuation(RoothaSpellRegistryB.ExpressiveExileKey, cont.ControllerId, rem),
                    grantedExilePlayPermission: new PlayFromExilePermission(cont.ControllerId, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber));
                return true;
            case RoothaSpellRegistryB.ExpressiveExileKey:
                if (chosen.Count > 0 && state.Cards.TryGetValue(chosen[0], out var exCard) && exCard.CurrentZone == Zone.Exile)
                    exCard.ExilePlayPermission = new PlayFromExilePermission(cont.ControllerId, ExilePlayExpiry.EndOfCurrentTurn, state.TurnNumber);
                foreach (var id in cont.Args) if (!chosen.Contains(id) && state.GetCard(id).CurrentZone == Zone.Library) state.MoveCardToBottomOfLibrary(id);
                return true;
            case RoothaSpellRegistryB.FlowStateBottomKey:
                foreach (var id in cont.Args) if (!chosen.Contains(id) && state.GetCard(id).CurrentZone == Zone.Library) state.MoveCardToBottomOfLibrary(id);
                return true;
            case RoothaSpellRegistryB.AbstractCastFreeKey:
                if (chosen.Count > 0) FreeCastPromptRules.CastExiledCardFreeOnStack(state, cont.ControllerId, state.GetCard(chosen[0]), [], events);
                foreach (var id in cont.Args) if (!chosen.Contains(id) && state.GetCard(id).CurrentZone == Zone.Exile) { state.MoveCardZone(id, Zone.Hand); events.Add(new ZoneChangedEvent(id, Zone.Exile, Zone.Hand)); }
                return true;
            case RoothaSpellRegistryB.FloodPutPermanentKey:
                if (chosen.Count > 0 && state.Cards.TryGetValue(chosen[0], out var perm))
                {
                    state.MoveCardZone(perm.InstanceId, Zone.Battlefield);
                    perm.ControllerId = cont.ControllerId;
                    events.Add(new ZoneChangedEvent(perm.InstanceId, Zone.Hand, Zone.Battlefield));
                    events.Add(new PermanentEnteredBattlefieldEvent(perm.InstanceId, CardFaceHelper.GetName(perm), cont.ControllerId, false));
                }
                return true;
            default:
                return RoothaPermanentRulesA.TryRunCardChoiceContinuation(ctx);
        }
    }

    public static void ResolveCascadeOrDiscover(GameState state, int controllerId, int maxMv, string sourceName, bool allowHandDecline, bool strictLess, List<GameEvent> events, out int discoveredMv)
    {
        discoveredMv = maxMv;
        var lib = state.GetPlayer(controllerId).Library;
        var skipped = new List<int>();
        CardInstance? hit = null;
        while (lib.Count > 0)
        {
            var top = state.GetCard(lib[^1]);
            state.MoveCardZone(top.InstanceId, Zone.Exile);
            events.Add(new ZoneChangedEvent(top.InstanceId, Zone.Library, Zone.Exile));
            var mv = (int)top.Definition.ManaValue;
            if (!CardTypeHelper.IsLand(top.Definition) && (strictLess ? mv < maxMv : mv <= maxMv))
            {
                hit = top;
                discoveredMv = mv;
                break;
            }
            skipped.Add(top.InstanceId);
        }
        ResourceEffectHandlers.ShuffleList(skipped);
        foreach (var id in skipped) state.MoveCardToBottomOfLibrary(id);
        if (hit is not null)
            FreeCastPromptRules.QueueFreeCastPrompt(state, controllerId, hit, sourceName,
                allowHandDecline ? FreeCastDeclineDestination.Hand : FreeCastDeclineDestination.BottomOfLibrary, events);
    }
}
