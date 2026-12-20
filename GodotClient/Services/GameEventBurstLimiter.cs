using System;
using System.Collections.Generic;
using MtgEngine.Core.Events;

namespace GodotClient.Services;

/// <summary>
/// Limita ráfagas masivas de eventos repetitivos (ej. board wipes, mill masivo o untap grupal)
/// conservando los primeros eventos detallados y resumiendo el excedente para evitar saturación visual/log.
/// </summary>
public static class GameEventBurstLimiter
{
    public const int MaxDetailedMassEvents = 6;

    public static IReadOnlyList<string> BuildLogLines(
        IReadOnlyList<GameEvent> events,
        Func<GameEvent, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(formatter);

        var lines = new List<string>(Math.Min(events.Count, 32));
        var shownByKind = new Dictionary<string, int>(StringComparer.Ordinal);
        var suppressedByKind = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var ev in events)
        {
            var bucket = GetMassBucketKey(ev);
            if (bucket is null)
            {
                lines.Add(formatter(ev));
                continue;
            }

            var shown = shownByKind.GetValueOrDefault(bucket);
            if (shown < MaxDetailedMassEvents)
            {
                shownByKind[bucket] = shown + 1;
                lines.Add(formatter(ev));
                continue;
            }

            suppressedByKind[bucket] = suppressedByKind.GetValueOrDefault(bucket) + 1;
        }

        foreach (var (bucket, extraCount) in suppressedByKind)
        {
            lines.Add($"... y {extraCount} evento(s) más de {bucket}.");
        }

        return lines;
    }

    private static string? GetMassBucketKey(GameEvent ev) => ev switch
    {
        ZoneChangedEvent zc => $"cambio de zona ({zc.FromZone} -> {zc.ToZone})",
        PermanentTappedEvent pt => pt.IsTapped ? "giro de permanentes" : "enderezado de permanentes",
        PermanentControlChangedEvent => "cambio de control de permanentes",
        CardDrawnEvent => "robo de cartas",
        _ => null
    };

    public static string FormatEvent(GameEvent ev) => ev switch
    {
        TurnStartedEvent t => $"Turno {t.TurnNumber} (Jugador {t.ActivePlayerId + 1})",
        PhaseChangedEvent p => $"Paso: {p.Phase} / {p.Step}",
        PriorityChangedEvent pr => $"Prioridad -> Jugador {pr.PlayerId + 1}",
        CardDrawnEvent d => $"Jugador {d.PlayerId + 1} robó una carta",
        SpellPutOnStackEvent s => $"En pila: carta #{s.CardInstanceId} (J{s.ControllerId + 1})",
        PermanentEnteredBattlefieldEvent pe => $"Entró al campo: {pe.CardName} (J{pe.ControllerId + 1})",
        PermanentControlChangedEvent cc => $"Control de permanente #{cc.PermanentId}: J{cc.OldControllerId + 1} -> J{cc.NewControllerId + 1}",
        DamageDealtEvent dm => $"Daño: {dm.Amount} -> #{dm.TargetId}{(dm.IsCommanderDamage ? " [CMDR]" : "")}",
        LifeChangedEvent lc => $"Vida J{lc.PlayerId + 1}: {lc.OldLife} -> {lc.NewLife}",
        PlayerLostEvent pl => $"J{pl.PlayerId + 1} perdió ({pl.Reason})",
        RefereeOverrideAppliedEvent ro => $"[Árbitro] {ro.Description}",
        MulliganPhaseStartedEvent => "Fase de Mulligan iniciada (1.º gratis)",
        MulliganTakenEvent mt => $"Jugador {mt.PlayerId + 1} hizo Mulligan #{mt.MulliganCount}{(mt.IsFreeMulligan ? " (Gratis)" : "")}",
        OpeningHandKeptEvent ok => $"Jugador {ok.PlayerId + 1} conservó mano{(ok.BottomedCardsCount > 0 ? $" ({ok.BottomedCardsCount} al fondo)" : "")}",
        AbilityActivatedEvent aa => $"Habilidad en pila: {aa.AbilityLabel} (J{aa.ControllerId + 1})",
        TriggerPutOnStackEvent tr => $"Disparo en pila: {tr.TriggerLabel} (J{tr.ControllerId + 1})",
        PermanentSacrificedEvent ps => $"Sacrificado: {ps.CardName} (J{ps.ControllerId + 1})",
        EquipmentAttachedEvent ea => $"Equipo #{ea.EquipmentId} anexado a #{ea.TargetCreatureId}",
        PermanentTransformedEvent pt => $"Transformado: {pt.NewName}",
        ManaUndoneEvent mu => $"J{mu.PlayerId + 1} deshizo agregar maná",
        LibrarySearchRequestedEvent ls => $"J{ls.PlayerId + 1} busca en biblioteca ({ls.SourceName})",
        LibrarySearchResolvedEvent lr => lr.SelectedCount == 0
            ? $"J{lr.PlayerId + 1} finalizó búsqueda sin seleccionar cartas y barajó"
            : $"J{lr.PlayerId + 1} eligió {lr.SelectedCount} carta(s) y barajó",
        CardsRevealedEvent cr => $"J{cr.PlayerId + 1} reveló: {string.Join(", ", cr.CardNames)}",
        SpellFizzledEvent sf => $"Anulado por objetivo ilegal: {sf.CardName}",
        _ => ev.GetType().Name
    };
}
