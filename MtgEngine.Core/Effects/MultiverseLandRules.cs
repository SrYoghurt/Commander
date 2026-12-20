using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Tierras especiales de Multiverse_Reforged.txt (Great Hall of the Citadel,
/// Interplanar Beacon, Plaza of Heroes, Reflecting Pool y Spire of Industry).
/// </summary>
internal static class MultiverseLandRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Great Hall of the Citadel"] =
        [
            new ActivatedAbilityDefinition(
                0, "{1}, {T}: Añadir dos manás de cualquier combinación de colores (solo hechizos legendarios)",
                ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                ManaChoiceCount: (_, _) => 2,
                ResolveManaChoices: (s, i, colors, e) =>
                {
                    foreach (var group in colors.GroupBy(c => c))
                        MultiverseCompletionPermanentRules.AddLegendaryMana(s, i.ControllerId, group.Key, group.Count(), e);
                })
        ];

        map["Interplanar Beacon"] =
        [
            new ActivatedAbilityDefinition(
                0, "{1}, {T}: Añadir dos manás de colores distintos (solo hechizos planeswalker)",
                ManaCost: "{1}", RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                ManaChoiceCount: (_, _) => 2,
                ResolveManaChoices: (s, i, colors, e) =>
                {
                    foreach (var color in colors.Distinct())
                        MultiverseCompletionPermanentRules.AddPlaneswalkerMana(s, i.ControllerId, color, 1, e);
                })
        ];

        map["Plaza of Heroes"] =
        [
            new ActivatedAbilityDefinition(
                0, "{T}: Añadir un maná de cualquier color (solo hechizos legendarios)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) =>
                {
                    if (choice is { } c && c != ManaColor.Colorless)
                        MultiverseCompletionPermanentRules.AddLegendaryMana(s, i.ControllerId, c, 1, e);
                }),
            new ActivatedAbilityDefinition(
                1, "{3}, {T}, Exiliar Plaza of Heroes: Criatura legendaria gana Hexproof e Indestructible EOT",
                ManaCost: "{3}", RequiresTap: true, ExileSelf: true, TargetKind: TargetKind.LegendaryCreature,
                Resolve: (s, i, _, _) =>
                {
                    if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var target)
                        || target.CurrentZone != Zone.Battlefield) return;
                    target.UntilEndOfTurnKeywords.Add("Hexproof");
                    target.UntilEndOfTurnKeywords.Add("Indestructible");
                })
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Interplanar Beacon"] =
        [
            new TriggerDefinition(
                "interplanar_beacon_pw_cast", TriggerKind.SpellCast, "Lanzas hechizo planeswalker: ganas 1 vida",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && CardTypeHelper.HasType(s.GetCard(sp.CardInstanceId).Definition, "Planeswalker"),
                (s, i, e) => ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), 1, e))
        ];
    }

    public static bool CanUseAsForetold(GameState state, PlayerState player, CardInstance card) =>
        !player.UsedAsForetoldThisTurn
        && state.Battlefield.Select(state.GetCard).Any(c =>
            c.ControllerId == player.PlayerId
            && CardFaceHelper.GetName(c).Equals("As Foretold", StringComparison.OrdinalIgnoreCase)
            && c.Counters.GetValueOrDefault(CounterType.Time) >= (int)card.Definition.ManaValue);

    public static bool CanUseOneWithMultiverse(GameState state, PlayerState player, CardInstance card)
    {
        if (card.CurrentZone == Zone.Hand && MultiverseCompletionPermanentRules.ControlsCard(state, player.PlayerId, "Omniscience"))
            return true;
        if (player.UsedOneWithMultiverseThisTurn || state.Players[state.ActivePlayerIndex].PlayerId != player.PlayerId)
            return false;
        if (card.CurrentZone == Zone.Hand && CardTypeHelper.IsInstantOrSorcery(card.Definition)
            && MultiverseCompletionPermanentRules.ControlsCard(state, player.PlayerId, "Zaffai and the Tempests"))
            return true;
        return (card.CurrentZone == Zone.Hand || (card.CurrentZone == Zone.Library && player.Library.Count > 0 && player.Library[^1] == card.InstanceId))
            && MultiverseCompletionPermanentRules.ControlsCard(state, player.PlayerId, "One with the Multiverse");
    }

    public static void EmpowerJace(GameState state, int controllerId, int loyalty, List<GameEvent> events)
    {
        var jace = state.Battlefield.Select(state.GetCard)
            .FirstOrDefault(c => c.ControllerId == controllerId && c.IsToken && c.Definition.Name.Equals("Jace", StringComparison.OrdinalIgnoreCase));
        if (jace is null)
        {
            var def = new CardDefinition
            {
                OracleId = "tok-jace-pw", ScryfallId = "tok-jace-pw", Name = "Jace",
                TypeLine = "Planeswalker Token — Jace", Types = ["Planeswalker"], Subtypes = ["Jace"], Colors = ["U"], ColorIdentity = ["U"]
            };
            jace = state.CreateCardInstance(def, controllerId, Zone.Battlefield, isToken: true);
            events.Add(new PermanentEnteredBattlefieldEvent(jace.InstanceId, "Jace", controllerId, false));
        }
        PermanentLifecycleHelper.AddCounters(jace, controllerId, CounterType.Loyalty, loyalty, events);
    }

    public static void AddLoyaltyToAllControlledPlaneswalkers(GameState state, int controllerId, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield.ToArray())
        {
            var perm = state.GetCard(id);
            if (perm.ControllerId == controllerId && CardFaceHelper.IsPlaneswalker(perm))
                PermanentLifecycleHelper.AddCounters(perm, controllerId, CounterType.Loyalty, 1, events);
        }
    }

    public static void ProliferateAllControlled(GameState state, int controllerId, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield.ToArray())
        {
            var perm = state.GetCard(id);
            if (perm.ControllerId != controllerId || perm.Counters.Count == 0) continue;
            foreach (var type in perm.Counters.Keys.Where(k => perm.Counters[k] > 0).ToArray())
                PermanentLifecycleHelper.AddCounters(perm, controllerId, type, 1, events);
        }
    }
}
