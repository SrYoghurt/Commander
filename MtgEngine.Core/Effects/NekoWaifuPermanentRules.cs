using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Permanentes, Auras y habilidades de soporte para neko waifu.txt
/// (Alisaie/Alphinaud, Curiosity/Ophidian Eye, Helm of the Ghastlord, Observed Stasis,
/// Lyse Hext, Relic of Legends, White Auracite).
/// </summary>
internal static class NekoWaifuPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Relic of Legends"] =
        [
            new ActivatedAbilityDefinition(0, "Girar criatura legendaria propia: Añadir 1 maná de cualquier color",
                TapControlledTypeCost: "LegendaryCreature", IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Blue, 1, e))
        ];

        NekoWaifuSagaAndWizardRules.RegisterActivatedAbilities(map);
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Alisaie Leveilleur"] = [PartnerEtbTrigger("alisaie_partner_etb", "Alisaie Leveilleur", "Alphinaud Leveilleur")];

        map["Alphinaud Leveilleur"] =
        [
            PartnerEtbTrigger("alphinaud_partner_etb", "Alphinaud Leveilleur", "Alisaie Leveilleur"),
            new TriggerDefinition("alphinaud_second_spell", TriggerKind.SpellCast, "2.º hechizo del turno: robar 1 carta",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).SpellsCastThisTurn == 2,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Curiosity"] = [CuriosityTrigger("curiosity_dmg", "Curiosity")];
        map["Ophidian Eye"] = [CuriosityTrigger("ophidian_eye_dmg", "Ophidian Eye")];

        map["Helm of the Ghastlord"] =
        [
            new TriggerDefinition("helm_ghastlord_dmg", TriggerKind.DamageDealt, "Daño a oponente: robar (azul) / descartar (negro)",
                (s, self, ev) => ev is DamageDealtEvent dd && dd.Amount > 0 && self.AttachedToId == dd.SourceId
                    && s.Players.Any(p => p.PlayerId == dd.TargetId && p.PlayerId != self.ControllerId),
                ResolveHelmOfTheGhastlordTrigger)
        ];

        map["Observed Stasis"] =
        [
            new TriggerDefinition("observed_stasis_etb", TriggerKind.EntersBattlefield, "ETB: sacar de combate y robar por criaturas giradas",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveObservedStasisEtb)
        ];

        map["White Auracite"] =
        [
            new TriggerDefinition("white_auracite_etb", TriggerKind.EntersBattlefield, "ETB: exiliar permanente no tierra rival",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.Queue(s, i.ControllerId, "White Auracite",
                    "Elige un permanente no tierra que controle un oponente para exiliarlo",
                    Zone.Battlefield, CardChoiceScope.Opponents,
                    new CardChoiceFilter(ExcludeTypes: ["Land"], RequireTargetable: true),
                    CardChoiceOperation.Exile, 1, 1, e,
                    new CardChoiceContinuation(NekoWaifuSpellRegistry.WhiteAuraciteExileKey, i.ControllerId, [i.SourceInstanceId]))),
            new TriggerDefinition("white_auracite_ltb", TriggerKind.LeavesBattlefield, "LTB: devolver permanente exiliado al campo",
                (_, self, ev) => ev is ZoneChangedEvent zc && zc.CardInstanceId == self.InstanceId && zc.FromZone == Zone.Battlefield,
                ResolveWhiteAuraciteLtb)
        ];

        NekoWaifuSagaAndWizardRules.RegisterTriggers(map);
    }

    public static bool HasLostAllAbilities(GameState state, CardInstance card) =>
        card.CurrentZone == Zone.Battlefield && card.Attachments.Any(id =>
            state.Cards.TryGetValue(id, out var att) && att.CurrentZone == Zone.Battlefield
            && CardFaceHelper.GetName(att).Equals("Observed Stasis", StringComparison.OrdinalIgnoreCase));

    public static bool CannotAttackOrBlock(GameState state, CardInstance card) => HasLostAllAbilities(state, card);

    public static void ApplySelfKeywords(GameState state, CardInstance card, List<string> keywords)
    {
        if (HasLostAllAbilities(state, card)) { keywords.Clear(); return; }
        if (CardFaceHelper.GetName(card).Equals("Lyse Hext", StringComparison.OrdinalIgnoreCase)
            && state.GetPlayer(card.ControllerId).NoncreatureSpellsCastThisTurn >= 2
            && !keywords.Any(k => k.Equals("Double strike", StringComparison.OrdinalIgnoreCase)))
            keywords.Add("Double strike");
    }

    public static (int Power, int Toughness) GetAttachmentBonus(CardInstance host, CardInstance attachment)
    {
        if (!CardFaceHelper.GetName(attachment).Equals("Helm of the Ghastlord", StringComparison.OrdinalIgnoreCase))
            return (0, 0);
        var bonus = (CardTypeHelper.HasColor(host.Definition, "U") ? 1 : 0)
            + (CardTypeHelper.HasColor(host.Definition, "B") ? 1 : 0);
        return (bonus, bonus);
    }

    private static TriggerDefinition PartnerEtbTrigger(string key, string selfName, string partnerName) =>
        new(key, TriggerKind.EntersBattlefield, $"Partner with {partnerName}: buscar a la mano",
            (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
            (s, i, e) =>
            {
                var matches = s.GetPlayer(i.ControllerId).Library
                    .Where(id => s.GetCard(id).Definition.Name.Equals(partnerName, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length == 0) { ResourceEffectHandlers.ShuffleList(s.GetPlayer(i.ControllerId).Library); return; }
                CardChoiceManager.Queue(s, i.ControllerId, selfName, $"Puedes poner {partnerName} de tu biblioteca en tu mano",
                    Zone.Library, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: matches, OnlyIncludedIds: true),
                    CardChoiceOperation.ReturnToHand, 0, 1, e,
                    new CardChoiceContinuation(NekoWaifuSpellRegistry.PartnerShuffleKey, i.ControllerId, []));
            });

    private static TriggerDefinition CuriosityTrigger(string key, string name) =>
        new(key, TriggerKind.DamageDealt, "Daño a oponente: puedes robar 1 carta",
            (s, self, ev) => ev is DamageDealtEvent dd && dd.Amount > 0 && self.AttachedToId == dd.SourceId
                && s.Players.Any(p => p.PlayerId == dd.TargetId && p.PlayerId != self.ControllerId),
            (s, i, e) => OptionChoiceManager.Queue(s, i.ControllerId, name, "¿Robar 1 carta?",
                ["Robar 1 carta", "No robar"],
                new OptionChoiceContinuation(NekoWaifuSpellRegistry.CuriosityDrawKey, i.ControllerId, []), e));

    private static void ResolveHelmOfTheGhastlordTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var helm) || helm.AttachedToId is not int hostId
            || !state.Cards.TryGetValue(hostId, out var host)) return;
        if (CardTypeHelper.HasColor(host.Definition, "U"))
            ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
        if (CardTypeHelper.HasColor(host.Definition, "B") && item.TriggeredPlayerId is int oppId
            && state.GetPlayer(oppId).Hand.Count > 0)
            CardChoiceManager.Queue(state, oppId, "Helm of the Ghastlord", "Descarta 1 carta",
                Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, events);
    }

    private static void ResolveObservedStasisEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var aura) || aura.AttachedToId is not int hostId
            || !state.Cards.TryGetValue(hostId, out var host)) return;
        state.Combat.AttackerToDefender.Remove(hostId);
        state.Combat.AttackerToPlaneswalker.Remove(hostId);
        state.Combat.BlockerToAttacker.Remove(hostId);
        var tappedCount = state.Battlefield.Count(id =>
            state.GetCard(id).ControllerId == host.ControllerId && state.GetCard(id).IsTapped
            && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)));
        if (tappedCount > 0) ResourceEffectHandlers.DrawCards(state, item.ControllerId, tappedCount, 0, events);
    }

    private static void ResolveWhiteAuraciteLtb(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var card in state.Cards.Values.Where(c => c.CurrentZone == Zone.Exile && c.AttachedToId == item.SourceInstanceId).ToArray())
        {
            card.AttachedToId = null;
            state.MoveCardZone(card.InstanceId, Zone.Battlefield);
            card.ControllerId = card.OwnerId;
            card.IsTapped = false;
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Battlefield));
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, false));
        }
    }
}
