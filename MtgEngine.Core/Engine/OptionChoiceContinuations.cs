using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal static class OptionChoiceContinuations
{
    public const string TirelessProvisionerToken = "tireless_provisioner_token";
    public const string Fabricate = "fabricate";
    public const string GraveyardAuraUpkeepUntap = "graveyard_aura_upkeep_untap";
    public const string AminatouControlShift = "aminatou_control_shift";
    public const string ParadigmCastCopy = "paradigm_cast_copy";
    public const string MayDrawCards = "may_draw_cards";

    public static void Run(
        GameState state, OptionChoiceContinuation continuation, IReadOnlyList<string> options, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key == CullingRitualManaChoiceRules.ContinuationKey)
        {
            CullingRitualManaChoiceRules.ResolveChoice(state, continuation, selectedOptionIndex, events);
            return;
        }

        if (BelloOptionChoiceRules.TryResolve(state, continuation, options, selectedOptionIndex, events)) return;
        if (FreeCastPromptRules.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (YgraCompletionOptionRules.TryResolve(state, continuation, selectedOptionIndex, events)) return;
        if (AminatouSpellRegistry.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (AminatouChoiceHandlers.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (WindgraceCompletionRules.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (KujaCompletionSpellRegistry.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (PolillaCompletionRules.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (KorvoldCompletionSpellRegistry.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (NekoWaifuSpellRegistry.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;
        if (RoothaContinuations.TryResolveOption(state, continuation, selectedOptionIndex, events)) return;

        if (selectedOptionIndex is < 0 or > 1) return;
        if (continuation.Key == TirelessProvisionerToken)
        {
            var name = selectedOptionIndex == 0 ? "Food" : "Treasure";
            ResourceEffectHandlers.CreateToken(state, continuation.ControllerId, name, 0, 0, events, $"Artifact Token — {name}");
            return;
        }

        if (continuation.Key == GraveyardAuraUpkeepUntap)
        {
            ResolveGraveyardAuraUpkeepUntap(state, continuation, selectedOptionIndex, events);
            return;
        }

        if (continuation.Key == AminatouControlShift)
        {
            AminatouPlaneswalkerRules.ApplyDirectionalControlShift(state, continuation, selectedOptionIndex, events);
            return;
        }

        if (continuation.Key == ParadigmCastCopy)
        {
            if (selectedOptionIndex == 0 && continuation.Args.Count >= 1)
                TargetChoiceManager.CastSpellCopyOnStack(state, continuation.ControllerId, continuation.Args[0], [], "Paradigm", events);
            return;
        }

        if (continuation.Key == MayDrawCards)
        {
            if (selectedOptionIndex == 0 && continuation.Args.Count >= 1 && continuation.Args[0] > 0)
                ResourceEffectHandlers.DrawCards(state, continuation.ControllerId, continuation.Args[0], 0, events);
            return;
        }

        if (continuation.Key != Fabricate || continuation.Args.Count < 2) return;
        var sourceId = continuation.Args[0];
        var amount = continuation.Args[1];
        if (selectedOptionIndex == 0 && state.Cards.TryGetValue(sourceId, out var source)
            && source.CurrentZone == Zone.Battlefield)
        {
            PermanentLifecycleHelper.AddCounters(source, continuation.ControllerId, CounterType.PlusOnePlusOne, amount, events);
            return;
        }

        ResourceEffectHandlers.CreateTokens(state, continuation.ControllerId, amount, "Servo", 1, 1, events,
            "Artifact Creature Token — Servo", colorIdentity: []);
    }

    private static void ResolveGraveyardAuraUpkeepUntap(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (selectedOptionIndex != 0 || continuation.Args.Count < 2) return;
        var auraId = continuation.Args[0];
        var creatureId = continuation.Args[1];
        if (!state.Cards.TryGetValue(auraId, out var aura)
            || aura.CurrentZone != Zone.Battlefield
            || aura.AttachedToId != creatureId
            || !state.Cards.TryGetValue(creatureId, out var creature)
            || creature.CurrentZone != Zone.Battlefield
            || !ManaPaymentSolver.TryPay(state.GetPlayer(continuation.ControllerId).ManaPool, ManaCostParser.Parse("{1}{B}")))
            return;

        if (!creature.IsTapped) return;
        creature.IsTapped = false;
        events.Add(new PermanentTappedEvent(creature.InstanceId, false));
    }
}