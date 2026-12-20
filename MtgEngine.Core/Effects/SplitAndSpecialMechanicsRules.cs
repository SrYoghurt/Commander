using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Soporte declarativo para Prepared (// Soul Tether), Adventure (Bramble Familiar // Fetch Quest),
/// Room (Spiked Corridor // Torture Pit), Morbid (Séance Board), Heartwood y Primal Wellspring.
/// </summary>
public static class SplitAndSpecialMechanicsRules
{
    public static bool EntersPrepared(CardDefinition def) =>
        def.OracleText.Contains("enters prepared", StringComparison.OrdinalIgnoreCase);

    public static bool IsAdventureCard(CardDefinition def) =>
        def.BackFace is { } bf && bf.TypeLine.Contains("Adventure", StringComparison.OrdinalIgnoreCase);

    public static bool IsRoomCard(CardDefinition def) =>
        def.Subtypes.Any(st => st.Equals("Room", StringComparison.OrdinalIgnoreCase))
        || (def.BackFace is { } bf && bf.TypeLine.Contains("Room", StringComparison.OrdinalIgnoreCase));

    public static bool TryGetPreparedAbility(CardDefinition def, int abilityIndex, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        if (def.BackFace is null) return false;
        if (def.BackFace.Name.Equals("Braingeyser", StringComparison.OrdinalIgnoreCase))
        {
            ability = new ActivatedAbilityDefinition(
                abilityIndex, "Braingeyser ({X}{U}{U}): Despreparar; jugador objetivo roba X cartas",
                ManaCost: "{U}{U}", SorcerySpeedOnly: true, TargetKind: TargetKind.Player,
                ExtraValidator: (_, perm) => perm.IsPrepared ? null : $"{CardFaceHelper.GetName(perm)} no está preparado.",
                Resolve: (s, i, _, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var perm) || !perm.IsPrepared) return;
                    perm.IsPrepared = false;
                    if (i.TargetIds.Count > 0 && i.XValue > 0) ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], i.XValue, 0, e);
                });
            return true;
        }

        if (def.BackFace.Name.Equals("Molten Tide", StringComparison.OrdinalIgnoreCase))
        {
            var moltenCost = string.IsNullOrWhiteSpace(def.BackFace.ManaCost) ? "{R}" : def.BackFace.ManaCost;
            ability = new ActivatedAbilityDefinition(
                abilityIndex,
                $"Molten Tide ({moltenCost}): Despreparar; tus Mountains producen +{{R}} este turno",
                ManaCost: moltenCost,
                ExtraValidator: (_, perm) => perm.IsPrepared ? null : $"{CardFaceHelper.GetName(perm)} no está preparado.",
                Resolve: (s, i, _, _) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var perm) || !perm.IsPrepared) return;
                    perm.IsPrepared = false;
                    s.GetPlayer(i.ControllerId).MoltenTideCountThisTurn++;
                });
            return true;
        }

        if (!def.BackFace.Name.Equals("Soul Tether", StringComparison.OrdinalIgnoreCase))
            return false;

        var cost = string.IsNullOrWhiteSpace(def.BackFace.ManaCost) ? "{2}{R/G}" : def.BackFace.ManaCost;
        ability = new ActivatedAbilityDefinition(
            abilityIndex,
            $"Soul Tether ({cost}): Despreparar y crear token Heartwood",
            ManaCost: cost,
            SorcerySpeedOnly: true,
            ExtraValidator: (_, perm) => perm.IsPrepared ? null : $"{CardFaceHelper.GetName(perm)} no está preparado.",
            Resolve: (s, i, _, e) =>
            {
                if (!s.Cards.TryGetValue(i.SourceInstanceId, out var perm) || !perm.IsPrepared) return;
                perm.IsPrepared = false;
                var token = s.CreateCardInstance(new CardDefinition
                {
                    OracleId = "token:heartwood", ScryfallId = string.Empty, Name = "Heartwood",
                    TypeLine = "Artifact Token — Heartwood", Types = ["Artifact"], Subtypes = ["Heartwood"],
                    ColorIdentity = ["R", "G"], OracleText = "{T}: Add {R} or {G}."
                }, i.ControllerId, Zone.Battlefield, isToken: true);
                e.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, i.ControllerId, false));
            });
        return true;
    }

    public static void OnRoomEnteredBattlefield(GameState state, CardInstance card, CastOptionKind castOption, List<GameEvent> events)
    {
        if (!IsRoomCard(card.Definition)) return;
        if (castOption == CastOptionKind.RoomBackHalf) { card.RightDoorUnlocked = true; return; }
        card.LeftDoorUnlocked = true;
        if (card.Definition.Name.StartsWith("Spiked Corridor", StringComparison.OrdinalIgnoreCase))
            CreateSpikedCorridorDevils(state, card.ControllerId, events);
    }

    public static void ResolveAdventureSpell(GameState state, StackItem item, CardInstance card, List<GameEvent> events)
    {
        state.MoveCardZone(card.InstanceId, Zone.Exile);
        card.ExilePlayPermission = new PlayFromExilePermission(item.ControllerId, ExilePlayExpiry.Indefinite, state.TurnNumber);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Stack, Zone.Exile));

        if (card.Definition.Name.StartsWith("Lindblum, Industrial Regency", StringComparison.OrdinalIgnoreCase))
        {
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Wizard", 0, 1, events,
                "Creature Token — Wizard", colors: ["B"]);
            return;
        }

        if (!card.Definition.Name.StartsWith("Bramble Familiar", StringComparison.OrdinalIgnoreCase)) return;
        var player = state.GetPlayer(item.ControllerId);
        var beforeGy = player.Graveyard.ToHashSet();
        PermanentLifecycleHelper.MillCards(state, item.ControllerId, 7, events);

        var eligible = player.Graveyard
            .Where(id => !beforeGy.Contains(id) && IsFetchQuestCandidate(state.GetCard(id).Definition))
            .ToArray();
        if (eligible.Length == 0) return;

        CardChoiceManager.Queue(
            state, item.ControllerId, "Fetch Quest",
            "Elige hasta 1 criatura, encantamiento o tierra entre las cartas milheadas para ponerla en el campo",
            Zone.Graveyard, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: eligible, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToBattlefield, 0, 1, events);
    }

    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Heartwood"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Añadir {R} o {G}", RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, c, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, c == ManaColor.Red ? ManaColor.Red : ManaColor.Green, 1, e))
        ];

        map["Primal Wellspring"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Añadir 1 maná de cualquier color (copia próximo instantáneo o conjuro)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                Resolve: (s, i, c, e) =>
                {
                    ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Red, 1, e);
                    s.GetPlayer(i.ControllerId).PendingNextSpellCopiesThisTurn++;
                })
        ];

        map["Séance Board"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Añadir X maná de un color (X = contadores Soul)",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true,
                ExtraValidator: (_, perm) => perm.Counters.GetValueOrDefault(CounterType.Soul, 0) > 0 ? null : "Séance Board no tiene contadores Soul.",
                Resolve: (s, i, c, e) =>
                {
                    var souls = s.GetCard(i.SourceInstanceId).Counters.GetValueOrDefault(CounterType.Soul, 0);
                    if (souls > 0) ResourceEffectHandlers.AddMana(s, i.ControllerId, c ?? ManaColor.Black, souls, e);
                })
        ];

        var brambleBounce = new ActivatedAbilityDefinition(0, "{1}{G}, {T}, Descartar 1 carta: Devolver a mano",
            ManaCost: "{1}{G}", RequiresTap: true, DiscardFromHandCount: 1,
            Resolve: (s, i, _, e) =>
            {
                if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                s.MoveCardZone(c.InstanceId, Zone.Hand);
                e.Add(new ZoneChangedEvent(c.InstanceId, Zone.Battlefield, Zone.Hand));
            });
        map["Bramble Familiar // Fetch Quest"] = [brambleBounce];
        map["Bramble Familiar"] = [brambleBounce];

        map["Spiked Corridor // Torture Pit"] =
        [
            new ActivatedAbilityDefinition(0, "Desbloquear Spiked Corridor ({3}{R}): Crear 3 Devils 1/1",
                ManaCost: "{3}{R}", SorcerySpeedOnly: true,
                ExtraValidator: (_, p) => p.LeftDoorUnlocked ? "Spiked Corridor ya está desbloqueada." : null,
                Resolve: (s, i, _, e) =>
                {
                    var room = s.GetCard(i.SourceInstanceId);
                    room.LeftDoorUnlocked = true;
                    CreateSpikedCorridorDevils(s, i.ControllerId, e);
                }),
            new ActivatedAbilityDefinition(1, "Desbloquear Torture Pit ({3}{R}): +2 daño no-combate a oponentes",
                ManaCost: "{3}{R}", SorcerySpeedOnly: true,
                ExtraValidator: (_, p) => p.RightDoorUnlocked ? "Torture Pit ya está desbloqueada." : null,
                Resolve: (s, i, _, _) => s.GetCard(i.SourceInstanceId).RightDoorUnlocked = true)
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Woodwork Prodigy // Soul Tether"] =
        [
            new TriggerDefinition("woodwork_prodigy_upkeep", TriggerKind.Upkeep, "Upkeep: volverse preparado si no lo está",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Upkeep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId && !self.IsPrepared,
                (s, i, _) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) c.IsPrepared = true; })
        ];

        map["Séance Board"] =
        [
            new TriggerDefinition("seance_board_morbid", TriggerKind.EndStep, "Morbid — End Step: +1 contador Soul si murió una criatura",
                (s, _, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep } && s.CreaturesDiedThisTurnCount > 0,
                (s, i, e) => { if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield) PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.Soul, 1, e); })
        ];

        map["Devil"] =
        [
            new TriggerDefinition("devil_dies_ping", TriggerKind.Dies, "Muere: 1 daño a cualquier objetivo",
                (_, self, ev) => ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && zc.CardInstanceId == self.InstanceId,
                (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Devil", "Elige cualquier objetivo para 1 de daño",
                    TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, 1, isOptional: false, e))
        ];
    }

    private static bool IsFetchQuestCandidate(CardDefinition def) =>
        CardTypeHelper.IsCreature(def) || CardTypeHelper.HasType(def, "Enchantment") || CardTypeHelper.IsLand(def);

    private static void CreateSpikedCorridorDevils(GameState state, int controllerId, List<GameEvent> events)
    {
        for (var i = 0; i < 3; i++)
            ResourceEffectHandlers.CreateToken(state, controllerId, "Devil", 1, 1, events,
                "Creature Token — Devil", colors: ["R"]);
    }
}
