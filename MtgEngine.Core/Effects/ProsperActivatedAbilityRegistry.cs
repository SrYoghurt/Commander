using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Habilidades activadas de cartas del mazo Prosper (P-24): tierras utilitarias, artefactos y criaturas.
/// </summary>
internal static class ProsperActivatedAbilityRegistry
{
    public static int GetTreasureManaAmount(GameState state, int controllerId) =>
        state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId == controllerId
                && CardFaceHelper.GetName(perm).Equals("Goldspan Dragon", StringComparison.OrdinalIgnoreCase);
        }) ? 2 : 1;

    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        // P-24: tierras utilitarias de Prosper (Command Beacon y Emergence Zone).
        map["Command Beacon"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar: Poner tu comandante de la Command Zone a tu mano",
                RequiresTap: true, SacrificeSelf: true,
                ExtraValidator: (s, c) => s.GetPlayer(c.ControllerId).CommandZone.Any(id => s.GetCard(id).IsCommander)
                    ? null : "No tienes un comandante en la Command Zone.",
                Resolve: ResolveCommandBeacon)
        ];

        map["Emergence Zone"] =
        [
            new ActivatedAbilityDefinition(0, "{1}, {T}, Sacrificar: Lanzar hechizos como si tuvieran Flash este turno",
                ManaCost: "{1}", RequiresTap: true, SacrificeSelf: true,
                Resolve: (s, i, _, _) => s.GetPlayer(i.ControllerId).CanCastSpellsAsThoughTheyHadFlashThisTurn = true)
        ];

        // P-24: artefactos de Prosper (Springleaf Drum, Liquimetal Torque, Sensei's Divining Top, Bolas's Citadel).
        map["Springleaf Drum"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Girar criatura enderezada que controles: +1 maná de cualquier color",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true, TapControlledCreatureCost: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Red, 1, e))
        ];

        map["Liquimetal Torque"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Permanente no-tierra objetivo se vuelve artefacto hasta fin de turno",
                RequiresTap: true, TargetKind: TargetKind.NonlandPermanent,
                Resolve: ResolveLiquimetalTorque)
        ];

        map["Sensei's Divining Top"] =
        [
            new ActivatedAbilityDefinition(0, "{1}: Mirar las 3 cartas superiores y reordenarlas",
                ManaCost: "{1}", Resolve: ResolveSenseisTopReorder),
            new ActivatedAbilityDefinition(1, "{T}: Robar 1 carta y poner este artefacto en el tope de la biblioteca",
                RequiresTap: true, Resolve: ResolveSenseisTopDraw)
        ];

        map["Bolas's Citadel"] =
        [
            new ActivatedAbilityDefinition(0, "{T}, Sacrificar 10 permanentes no-tierra: Cada oponente pierde 10 vidas",
                RequiresTap: true, SacrificeControlledType: "Nonland", SacrificeControlledCount: 10,
                Resolve: (s, i, _, e) =>
                {
                    foreach (var opp in s.Players.Where(p => p.PlayerId != i.ControllerId && !p.HasLost))
                        ResourceEffectHandlers.AdjustLife(opp, -10, e);
                })
        ];

        // P-24: criaturas y cara trasera MDFC de Prosper.
        map["Treasonous Ogre"] =
        [
            new ActivatedAbilityDefinition(0, "Pagar 3 vidas: +1 {R}",
                LifeCost: 3, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e))
        ];

        map["Grinning Ignus"] =
        [
            new ActivatedAbilityDefinition(0, "{R}, Devolver a tu mano: +{C}{C}{R} (solo conjuro)",
                ManaCost: "{R}", ReturnSelfToHand: true, SorcerySpeedOnly: true, IsManaAbility: true,
                Resolve: (s, i, _, e) =>
                {
                    ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 2, e);
                    ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 1, e);
                })
        ];

        map["Professional Face-Breaker"] =
        [
            new ActivatedAbilityDefinition(0, "Sacrificar un Treasure: Exiliar la carta superior de tu biblioteca (jugable este turno)",
                SacrificeControlledType: "Treasure",
                Resolve: (s, i, _, e) => PermanentLifecycleHelper.ExileTopPlayable(
                    s, i.ControllerId, 1, ExilePlayExpiry.EndOfCurrentTurn, e))
        ];

        map["Harnfel, Horn of Bounty"] =
        [
            new ActivatedAbilityDefinition(0, "Descartar una carta: Exiliar las 2 cartas superiores (jugables este turno)",
                DiscardFromHandCount: 1,
                Resolve: (s, i, _, e) => PermanentLifecycleHelper.ExileTopPlayable(
                    s, i.ControllerId, 2, ExilePlayExpiry.EndOfCurrentTurn, e))
        ];
    }

    private static void ResolveCommandBeacon(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var commanderId = player.CommandZone.FirstOrDefault(id => state.GetCard(id).IsCommander);
        if (commanderId == 0) return;
        state.MoveCardZone(commanderId, Zone.Hand);
        events.Add(new ZoneChangedEvent(commanderId, Zone.Command, Zone.Hand));
    }

    private static void ResolveLiquimetalTorque(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        if (!target.UntilEndOfTurnAddedTypes.Contains("Artifact", StringComparer.OrdinalIgnoreCase))
            target.UntilEndOfTurnAddedTypes.Add("Artifact");
    }

    private static void ResolveSenseisTopReorder(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        var take = Math.Min(3, lib.Count);
        if (take <= 1) return;
        var topIds = Enumerable.Range(1, take).Select(offset => lib[^offset]).ToArray();
        CardChoiceManager.Queue(
            state, item.ControllerId, "Sensei's Divining Top",
            "Ordena las cartas superiores de tu biblioteca (la primera elegida queda en el tope)",
            Zone.Library, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true),
            CardChoiceOperation.ReorderTopOfLibrary, take, take, events);
    }

    private static void ResolveSenseisTopDraw(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var top) || top.CurrentZone != Zone.Battlefield) return;
        state.MoveCardZone(top.InstanceId, Zone.Library);
        events.Add(new ZoneChangedEvent(top.InstanceId, Zone.Battlefield, Zone.Library));
    }
}
