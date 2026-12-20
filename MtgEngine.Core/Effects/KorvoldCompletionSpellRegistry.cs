using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos y continuaciones de elección de cierre para Korvold.txt
/// (Ad Nauseam, Rain of Filth, Warrior's Oath, Nissa Resurgent Animist, Ruthless Technomancer, Rydia).
/// </summary>
internal static class KorvoldCompletionSpellRegistry
{
    public const string AdNauseamContinueKey = "korvold_ad_nauseam";
    public const string NissaManaChoiceKey = "korvold_nissa_mana";
    public const string TechnomancerEtbSacKey = "korvold_technomancer_etb";
    public const string RydiaDiscardDrawKey = "korvold_rydia_discard";

    private static readonly ManaColor[] FiveColors = [ManaColor.White, ManaColor.Blue, ManaColor.Black, ManaColor.Red, ManaColor.Green];

    public static void RegisterSpells(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Ad Nauseam"] = new(TargetKind.None, string.Empty,
            (s, i, e) => ResolveAdNauseamStep(s, i.ControllerId, e));

        map["Rain of Filth"] = new(TargetKind.None, string.Empty,
            (s, i, _) => s.GetPlayer(i.ControllerId).RainOfFilthActiveThisTurn = true);

        map["Warrior's Oath"] = new(TargetKind.None, string.Empty, (s, i, _) =>
        {
            s.ExtraTurnPlayerIds.Add(i.ControllerId);
            s.GetPlayer(i.ControllerId).LoseAtNextExtraTurnEndStep = true;
        });
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation cont, int selectedOptionIndex, List<GameEvent> events)
    {
        if (cont.Key == AdNauseamContinueKey)
        {
            if (selectedOptionIndex == 0) ResolveAdNauseamStep(state, cont.ControllerId, events);
            return true;
        }

        if (cont.Key == NissaManaChoiceKey)
        {
            var color = FiveColors[Math.Clamp(selectedOptionIndex, 0, FiveColors.Length - 1)];
            ResourceEffectHandlers.AddMana(state, cont.ControllerId, color, 1, events);
            return true;
        }

        return false;
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        if (ctx.Continuation.Key == TechnomancerEtbSacKey)
        {
            if (ctx.ChosenCardIds.Count > 0)
            {
                var sacCard = ctx.State.GetCard(ctx.ChosenCardIds[0]);
                var power = Math.Max(0, CharacteristicStatEvaluator.ResolveBaseStat(ctx.State, sacCard, CardFaceHelper.GetBasePower(sacCard)));
                if (power > 0)
                    ResourceEffectHandlers.CreateTokens(ctx.State, ctx.ControllerId, power, "Treasure", 0, 0, ctx.Events, "Artifact Token — Treasure");
            }
            return true;
        }

        if (ctx.Continuation.Key == RydiaDiscardDrawKey)
        {
            if (ctx.ChosenCardIds.Count > 0)
                ResourceEffectHandlers.DrawCards(ctx.State, ctx.ControllerId, 1, 0, ctx.Events);
            return true;
        }

        return false;
    }

    public static void ResolveNissaLandfall(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        player.NissaLandfallCountThisTurn++;
        OptionChoiceManager.Queue(
            state, item.ControllerId, "Nissa, Resurgent Animist", "Elige color de maná",
            ["{W}", "{U}", "{B}", "{R}", "{G}"],
            new OptionChoiceContinuation(NissaManaChoiceKey, item.ControllerId, []), events);

        if (player.NissaLandfallCountThisTurn != 2) return;
        var revealed = new List<int>();
        int? matchId = null;
        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            player.Library.RemoveAt(player.Library.Count - 1);
            var def = state.GetCard(topId).Definition;
            if (def.Subtypes.Any(st => st.Equals("Elf", StringComparison.OrdinalIgnoreCase) || st.Equals("Elemental", StringComparison.OrdinalIgnoreCase)))
            { matchId = topId; break; }
            revealed.Add(topId);
        }
        ResourceEffectHandlers.ShuffleList(revealed);
        foreach (var id in revealed) player.Library.Insert(0, id);
        if (matchId is int found)
        {
            player.Library.Add(found);
            state.MoveCardZone(found, Zone.Hand);
            events.Add(new ZoneChangedEvent(found, Zone.Library, Zone.Hand));
        }
    }

    private static void ResolveAdNauseamStep(GameState state, int controllerId, List<GameEvent> events)
    {
        var player = state.GetPlayer(controllerId);
        if (player.Library.Count == 0) return;
        var topId = player.Library[^1];
        var card = state.GetCard(topId);
        events.Add(new CardsRevealedEvent(controllerId, [topId], [card.Definition.Name]));
        state.MoveCardZone(topId, Zone.Hand);
        events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Hand));
        var mv = (int)card.Definition.ManaValue;
        if (mv > 0) ResourceEffectHandlers.AdjustLife(player, -mv, events);
        if (player.Library.Count == 0) return;
        OptionChoiceManager.Queue(
            state, controllerId, "Ad Nauseam",
            $"Revelaste {card.Definition.Name} (MV {mv}). ¿Revelar otra carta?",
            ["Revelar otra carta", "Detenerse"],
            new OptionChoiceContinuation(AdNauseamContinueKey, controllerId, []), events);
    }
}
