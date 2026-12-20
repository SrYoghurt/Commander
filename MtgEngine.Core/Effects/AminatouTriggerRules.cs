using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Registro declarativo de disparadores y Surveil lands de cierre para Aminatou_control_B3.txt.
/// </summary>
internal static class AminatouTriggerRules
{
    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Abhorrent Oculus"] =
        [
            new TriggerDefinition("oculus_manifest_dread", TriggerKind.Upkeep, "Upkeep rival: Manifest dread",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep }
                    && s.Players[s.ActivePlayerIndex].PlayerId != self.ControllerId,
                AminatouChoiceHandlers.ResolveManifestDreadTrigger)
        ];

        map["Airbender Ascension"] =
        [
            new TriggerDefinition("airbender_etb", TriggerKind.EntersBattlefield, "ETB: Airbend hasta 1 criatura",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Airbender Ascension",
                    "Elige hasta 1 criatura objetivo para hacer Airbend (exiliar con coste {2})",
                    TargetKind.Creature, TargetChoiceEffectKind.AirbenderExile, 0, isOptional: true, e)),
            new TriggerDefinition("airbender_quest", TriggerKind.EntersBattlefield, "Criatura propia entra: +1 contador Quest",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId
                    && CardCharacteristicEvaluator.IsCreature(s, s.GetCard(pe.PermanentId)),
                (s, i, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.Quest, 1, e);
                }),
            new TriggerDefinition("airbender_endstep", TriggerKind.EndStep, "End Step (4+ Quest): parpadear criatura propia",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && self.Counters.GetValueOrDefault(CounterType.Quest) >= 4,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Airbender Ascension",
                    "Elige hasta 1 criatura que controles para exiliar y devolver al campo",
                    TargetKind.ControlledCreature, TargetChoiceEffectKind.AirbenderFlicker, 0, isOptional: true, e))
        ];

        map["Angel of the Ruins"] =
        [
            new TriggerDefinition("angel_ruins_etb", TriggerKind.EntersBattlefield, "ETB: exiliar hasta 2 artefactos/encantamientos",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.Queue(
                    s, i.ControllerId, "Angel of the Ruins",
                    "Elige hasta 2 artefactos y/o encantamientos para exiliar",
                    Zone.Battlefield, CardChoiceScope.AnyPlayer,
                    new CardChoiceFilter(Types: ["Artifact", "Enchantment"]),
                    CardChoiceOperation.Exile, 0, 2, e))
        ];

        map["Archaeomancer"] =
        [
            new TriggerDefinition("archaeomancer_etb", TriggerKind.EntersBattlefield, "ETB: recuperar instantáneo o conjuro del cementerio",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Archaeomancer",
                    "Elige un instantáneo o conjuro de tu cementerio para devolver a tu mano",
                    TargetKind.InstantOrSorceryInOwnGraveyard, TargetChoiceEffectKind.ArchaeomancerReturn, 0, isOptional: false, e))
        ];

        map["Jin-Gitaxias, Core Augur"] =
        [
            new TriggerDefinition("jin_gitaxias_endstep", TriggerKind.EndStep, "End Step: robar 7 cartas",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 7, 0, e))
        ];

        map["Malcolm, Alluring Scoundrel"] =
        [
            new TriggerDefinition("malcolm_combat", TriggerKind.CombatDamageToPlayer, "Daño de combate: +1 Chorus, robar y descartar",
                (_, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd && dd.SourceId == self.InstanceId,
                AminatouChoiceHandlers.ResolveMalcolmCombatTrigger)
        ];

        map["Nezahal, Primal Tide"] =
        [
            new TriggerDefinition("nezahal_noncreature", TriggerKind.SpellCast, "Hechizo no criatura rival: robar 1",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId != self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(s, sp)
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Nowhere to Run"] =
        [
            new TriggerDefinition("nowhere_to_run_etb", TriggerKind.EntersBattlefield, "ETB: criatura rival -3/-3",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Nowhere to Run",
                    "Elige una criatura objetivo que controle un oponente (-3/-3)",
                    TargetKind.Creature, TargetChoiceEffectKind.NowhereToRunDebuff, 3, isOptional: false, e,
                    cardFilter: id => s.GetCard(id).ControllerId != i.ControllerId))
        ];

        map["Overlord of the Floodpits"] =
        [
            new TriggerDefinition("overlord_floodpits_etb", TriggerKind.EntersBattlefield, "ETB: robar 2 y descartar 1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                AminatouChoiceHandlers.ResolveOverlordFloodpitsDraw),
            new TriggerDefinition("overlord_floodpits_attack", TriggerKind.Attacks, "Ataque: robar 2 y descartar 1",
                (s, self, ev) => ev is AttackersDeclaredEvent ad
                    && (ad.AttackerToDefenderMap.ContainsKey(self.InstanceId)
                        || s.Combat.AttackerToPlaneswalker.ContainsKey(self.InstanceId)),
                AminatouChoiceHandlers.ResolveOverlordFloodpitsDraw)
        ];

        map["Psychic Frog"] =
        [
            new TriggerDefinition("psychic_frog_combat", TriggerKind.DamageDealt, "Daño de combate a jugador o PW: robar 1",
                (s, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd
                    && dd.SourceId == self.InstanceId
                    && (s.Players.Any(p => p.PlayerId == dd.TargetId)
                        || (s.Cards.TryGetValue(dd.TargetId, out var pw) && CardFaceHelper.IsPlaneswalker(pw))),
                (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e))
        ];

        map["Raffine, Scheming Seer"] =
        [
            new TriggerDefinition("raffine_attack", TriggerKind.Attacks, "Al atacar: atacante objetivo Connive X",
                (s, self, ev) => ev is AttackersDeclaredEvent ad
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && (ad.AttackerToDefenderMap.Count + s.Combat.AttackerToPlaneswalker.Count) > 0,
                AminatouChoiceHandlers.ResolveRaffineAttackTrigger)
        ];

        map["Sister Hospitaller"] =
        [
            new TriggerDefinition("sister_hospitaller_etb", TriggerKind.EntersBattlefield, "ETB: reanimar criatura propia y ganar vida",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Sister Hospitaller",
                    "Elige una carta de criatura de tu cementerio para devolver al campo",
                    TargetKind.CreatureInGraveyard, TargetChoiceEffectKind.SisterHospitallerReanimate, 0, isOptional: false, e,
                    cardFilter: id => s.GetCard(id).OwnerId == i.ControllerId))
        ];

        map["Summon: Bahamut"] =
        [
            new TriggerDefinition("bahamut_chapter_etb", TriggerKind.EntersBattlefield, "Saga I: destruir hasta 1 permanente no tierra",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => AminatouChoiceHandlers.AdvanceBahamutChapter(s, i, isEtb: true, e)),
            new TriggerDefinition("bahamut_chapter_main1", TriggerKind.PrecombatMain, "Saga Main 1: avanzar capítulo",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Main1 }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => AminatouChoiceHandlers.AdvanceBahamutChapter(s, i, isEtb: false, e))
        ];

        map["Venser, Shaper Savant"] =
        [
            new TriggerDefinition("venser_etb", TriggerKind.EntersBattlefield, "ETB: devolver hechizo o permanente a la mano",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Venser, Shaper Savant",
                    "Elige hechizo en la pila o permanente objetivo para devolver a la mano",
                    TargetKind.SpellOrPermanent, TargetChoiceEffectKind.VenserBounce, 0, isOptional: false, e))
        ];

        map["Voice of Victory"] =
        [
            new TriggerDefinition("voice_victory_mobilize", TriggerKind.Attacks, "Mobilize 2: crear 2 Warriors atacantes",
                (s, self, ev) => ev is AttackersDeclaredEvent ad
                    && (ad.AttackerToDefenderMap.ContainsKey(self.InstanceId)
                        || s.Combat.AttackerToPlaneswalker.ContainsKey(self.InstanceId)),
                AminatouChoiceHandlers.ResolveMobilizeTwo)
        ];

        RegisterSurveilLand(map, "Meticulous Archive", "surveil_meticulous_archive");
        RegisterSurveilLand(map, "Shadowy Backstreet", "surveil_shadowy_backstreet");
        RegisterSurveilLand(map, "Undercity Sewers", "surveil_undercity_sewers");
    }

    private static void RegisterSurveilLand(Dictionary<string, IReadOnlyList<TriggerDefinition>> map, string name, string key) =>
        map[name] =
        [
            new TriggerDefinition(key, TriggerKind.EntersBattlefield, "ETB: Surveil 1",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => CardChoiceManager.QueueSurveil(s, i.ControllerId, name, 1, e))
        ];
}
