using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using MtgEngine.Core.Events;

namespace GodotClient.Services;

/// <summary>
/// Reproduce efectos de sonido breves (CC0 / caché local) a partir de <see cref="GameEvent"/>,
/// aplicando limitación de ráfagas para evitar superposición de audio cuando llegan múltiples eventos.
/// </summary>
public partial class GameAudioCuePlayer : Node
{
    private const ulong MinCueCooldownMs = 90;

    private readonly Dictionary<string, AudioStream?> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ulong> _lastPlayedMs = new(StringComparer.OrdinalIgnoreCase);
    private AudioStreamPlayer _player = null!;
    private string _audioCacheDir = string.Empty;

    public bool Muted { get; set; }

    public override void _Ready()
    {
        _player = new AudioStreamPlayer { Name = "SfxPlayer", VolumeDb = -6f };
        AddChild(_player);
        _audioCacheDir = Path.Combine(new LocalDataPaths().CacheDirectory, "audio");
    }

    public void PlayForEvents(IReadOnlyList<GameEvent> events)
    {
        if (Muted || events.Count == 0) return;

        var cue = PickHighestPriorityCue(events);
        if (cue is null) return;

        var now = Time.GetTicksMsec();
        if (_lastPlayedMs.TryGetValue(cue, out var prev) && now - prev < MinCueCooldownMs) return;

        var stream = LoadCueStream(cue);
        if (stream is null) return;

        _lastPlayedMs[cue] = now;
        _player.Stream = stream;
        _player.Play();
    }

    private static string? PickHighestPriorityCue(IReadOnlyList<GameEvent> events)
    {
        foreach (var ev in events)
        {
            if (ev is PlayerLostEvent) return "player_lost";
            if (ev is DamageDealtEvent { Amount: > 0 }) return "damage_hit";
            if (ev is SpellPutOnStackEvent) return "spell_cast";
        }

        foreach (var ev in events)
        {
            if (ev is PermanentEnteredBattlefieldEvent) return "card_place";
            if (ev is PermanentTappedEvent) return "card_tap";
            if (ev is CardDrawnEvent) return "card_draw";
            if (ev is TurnStartedEvent) return "turn_start";
        }

        return null;
    }

    private AudioStream? LoadCueStream(string cueName)
    {
        if (_cache.TryGetValue(cueName, out var existing)) return existing;

        AudioStream? stream = TryLoadResource($"res://Assets/Audio/{cueName}.ogg")
            ?? TryLoadResource($"res://Assets/Audio/{cueName}.wav")
            ?? TryLoadDiskWav(Path.Combine(_audioCacheDir, $"{cueName}.wav"));

        _cache[cueName] = stream;
        return stream;
    }

    private static AudioStream? TryLoadResource(string resPath) =>
        ResourceLoader.Exists(resPath) ? GD.Load<AudioStream>(resPath) : null;

    private static AudioStream? TryLoadDiskWav(string filePath) =>
        File.Exists(filePath) ? AudioStreamWav.LoadFromFile(filePath) : null;
}
