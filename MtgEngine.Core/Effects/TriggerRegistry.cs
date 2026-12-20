using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de disparadores automáticos (Nivel 4) por nombre de carta.
/// </summary>
public static class TriggerRegistry
{
    private static readonly Dictionary<string, IReadOnlyList<TriggerDefinition>> Registry = BuildRegistry();
    private static readonly Dictionary<string, IReadOnlyList<TriggerDefinition>> NormalizedRegistry = RegistryNameIndex.Build(Registry);

    public static bool HasManualTriggers(string cardName) =>
        RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, cardName, out _);

    public static IReadOnlyList<TriggerDefinition> GetTriggers(CardDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var registered = RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, definition.Name, out var list)
            ? list
            : CompiledScriptRegistry.GetTriggers(definition.Name);
        var auraTriggers = GraveyardAuraTriggerRules.GetTriggers(definition);
        return auraTriggers.Count == 0 ? registered : [.. registered, .. auraTriggers];
    }

    public static TriggerDefinition? FindByKey(string triggerKey)
    {
        if (KeywordTriggerRegistry.FindByKey(triggerKey) is { } kwTrigger)
        {
            return kwTrigger;
        }

        if (triggerKey == CombatDamageTriggerRegistry.BelloAnimatedCombatDraw.TriggerKey)
        {
            return CombatDamageTriggerRegistry.BelloAnimatedCombatDraw;
        }

        foreach (var list in Registry.Values)
        {
            var match = list.FirstOrDefault(t => t.TriggerKey == triggerKey);
            if (match is not null)
            {
                return match;
            }
        }

        if (GraveyardAuraTriggerRules.FindByKey(triggerKey) is { } auraTrigger) return auraTrigger;
        return CompiledScriptRegistry.FindTriggerByKey(triggerKey);
    }

    private static Dictionary<string, IReadOnlyList<TriggerDefinition>> BuildRegistry()
    {
        var map = new Dictionary<string, IReadOnlyList<TriggerDefinition>>(StringComparer.OrdinalIgnoreCase);
        RegisterCommanders(map);
        NewDeckCommanderRules.RegisterTriggers(map);
        RegisterSpellTriggers(map);
        CombatDamageTriggerRegistry.Register(map);
        DfcTriggerRegistry.Register(map);
        LibrarySearchTriggerRegistry.Register(map);
        LandfallAndUpkeepTriggerRegistry.Register(map);
        DeckSpecificTriggerRegistry.Register(map);
        WarstormSurgeRules.RegisterTriggers(map);
        StationRules.RegisterTriggers(map);
        GiftRules.RegisterTriggers(map);
        StackManipulationSpellRegistry.RegisterTriggers(map);
        SplitAndSpecialMechanicsRules.RegisterTriggers(map);
        MultiDeckStapleTriggerRegistry.Register(map);
        BelloCreatureTriggerRegistry.Register(map);
        BelloVehicleTriggerRegistry.Register(map);
        BelloEnchantmentTriggerRegistry.Register(map);
        YgraCompletionPermanentRules.RegisterTriggers(map);
        MultiverseCompletionPermanentRules.RegisterTriggers(map);
        MultiverseLandRules.RegisterTriggers(map);
        AminatouTriggerRules.RegisterTriggers(map);
        WindgraceCompletionRules.RegisterTriggers(map);
        KujaCompletionPermanentRules.RegisterTriggers(map);
        PolillaCompletionRules.RegisterTriggers(map);
        KorvoldCompletionPermanentRules.RegisterTriggers(map);
        NekoWaifuPermanentRules.RegisterTriggers(map);
        ChunLiCompletionPermanentRules.RegisterTriggers(map);
        RoothaPermanentRulesA.RegisterTriggers(map);
        return map;
    }

    private static void RegisterCommanders(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Korvold, Fae-Cursed King"] =
        [
            new TriggerDefinition("korvold_etb", TriggerKind.EntersBattlefield, "ETB: Sacrificar otro permanente",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                TriggerHandlers.ResolveKorvoldSacrificeOther),
            new TriggerDefinition("korvold_attack", TriggerKind.Attacks, "Ataque: Sacrificar otro permanente",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                TriggerHandlers.ResolveKorvoldSacrificeOther),
            new TriggerDefinition("korvold_sac", TriggerKind.Sacrificed, "Sacrificio: +1/+1 y robar carta",
                (_, self, ev) => ev is PermanentSacrificedEvent ps && ps.ControllerId == self.ControllerId,
                TriggerHandlers.ResolveKorvoldOnSacrifice)
        ];

        map["Kuja, Genome Sorcerer // Trance Kuja, Fate Defied"] =
        [
            new TriggerDefinition("kuja_endstep", TriggerKind.EndStep, "End Step: Crear Wizard 0/1",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && !self.IsTransformed
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                TriggerHandlers.ResolveKujaEndStep)
        ];

        map["Wizard"] =
        [
            new TriggerDefinition("wizard_ping", TriggerKind.SpellCast, "Hechizo no-criatura: 1 daño a cada oponente",
                (s, self, ev) => ev is SpellPutOnStackEvent sp
                    && sp.ControllerId == self.ControllerId
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                TriggerHandlers.ResolveKujaWizardPing)
        ];

        map["Valgavoth, Harrower of Souls"] =
        [
            new TriggerDefinition("valgavoth_lifeloss", TriggerKind.OpponentLostLife, "Oponente perdió vida: +1/+1 y robar",
                (s, self, ev) => ev is LifeChangedEvent lc
                    && lc.NewLife < lc.OldLife
                    && lc.PlayerId != self.ControllerId
                    && s.Players[s.ActivePlayerIndex].PlayerId == lc.PlayerId
                    && !s.GetPlayer(lc.PlayerId).LostLifeThisTurn,
                TriggerHandlers.ResolveValgavothDraw)
        ];

        map["Zethi, Arcane Blademaster"] =
        [
            new TriggerDefinition("zethi_etb", TriggerKind.EntersBattlefield, "ETB: Exiliar instantáneos con Kick",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                TriggerHandlers.ResolveZethiEtb),
            new TriggerDefinition("zethi_attack", TriggerKind.Attacks, "Ataque: Copiar instantáneos exiliados",
                (_, self, ev) => ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
                TriggerHandlers.ResolveZethiAttack)
        ];
    }

    private static void RegisterSpellTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Guttersnipe"] =
        [
            new TriggerDefinition("guttersnipe_cast", TriggerKind.SpellCast, "2 daño a cada oponente",
                IsOwnInstantOrSorcery,
                (s, i, e) => TriggerHandlers.DamageEachOpponent(s, i.SourceInstanceId, i.ControllerId, 2, e))
        ];

        map["Archmage Emeritus"] =
        [
            new TriggerDefinition("archmage_cast", TriggerKind.SpellCast, "Magecraft: Robar 1 carta",
                IsOwnInstantOrSorcery,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Talrand, Sky Summoner"] =
        [
            new TriggerDefinition("talrand_cast", TriggerKind.SpellCast, "Crear Drake 2/2 Flying",
                IsOwnInstantOrSorcery,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Drake", 2, 2, e,
                    keywords: ["Flying"], colors: ["U"]))
        ];

        map["Leonin Lightscribe"] =
        [
            new TriggerDefinition("lightscribe_cast", TriggerKind.SpellCast, "Magecraft: +1/+1 a tus criaturas",
                IsOwnInstantOrSorcery,
                (s, i, _) =>
                {
                    foreach (var id in s.Battlefield)
                    {
                        var c = s.GetCard(id);
                        if (c.ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, c))
                        {
                            c.UntilEndOfTurnPowerBonus++;
                            c.UntilEndOfTurnToughnessBonus++;
                        }
                    }
                })
        ];

        map["Deekah, Fractal Theorist"] =
        [
            new TriggerDefinition("deekah_cast", TriggerKind.SpellCast, "Magecraft: Crear Fractal X/X",
                IsOwnInstantOrSorcery,
                (s, i, e) =>
                {
                    var mv = Math.Max(0, i.TriggerValue);
                    var token = s.CreateCardInstance(new CardDefinition
                    {
                        OracleId = "token:fractal",
                        ScryfallId = string.Empty,
                        Name = "Fractal",
                        TypeLine = "Creature Token — Fractal",
                        Types = ["Creature"],
                        Subtypes = ["Fractal"],
                        Colors = ["U"],
                        BasePower = "0",
                        BaseToughness = "0",
                        ImagePath = "images/tokens/fractal.jpg"
                    }, i.ControllerId, Zone.Battlefield, isToken: true);
                    token.HasSummoningSickness = true;
                    if (mv > 0) token.Counters[CounterType.PlusOnePlusOne] = mv;
                    e.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
                })
        ];

        map["Mayhem Devil"] =
        [
            new TriggerDefinition("mayhem_devil_sac", TriggerKind.Sacrificed, "Sacrificio: 1 daño a cualquier objetivo",
                (_, _, ev) => ev is PermanentSacrificedEvent,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Mayhem Devil",
                    "Elige cualquier objetivo (jugador o criatura) para 1 de daño",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, 1, isOptional: false, e))
        ];
    }

    private static bool IsOwnInstantOrSorcery(GameState state, CardInstance self, GameEvent ev) =>
        ev is SpellPutOnStackEvent sp
        && sp.ControllerId == self.ControllerId
        && CardTypeHelper.IsInstantOrSorcery(state.GetCard(sp.CardInstanceId).Definition);
}
