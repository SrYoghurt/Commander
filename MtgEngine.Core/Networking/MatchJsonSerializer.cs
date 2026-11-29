using System.Text.Json;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.Views;

namespace MtgEngine.Core.Networking;

/// <summary>
/// Serializa y deserializa comandos, eventos y vistas filtradas en JSON para RPC ENet.
/// </summary>
public static class MatchJsonSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string SerializeAction(PlayerAction action) =>
        JsonSerializer.Serialize(action, JsonOptions);

    public static PlayerAction? DeserializeAction(string json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<PlayerAction>(json, JsonOptions);

    public static string SerializeViewState(PlayerViewState viewState) =>
        JsonSerializer.Serialize(viewState, JsonOptions);

    public static PlayerViewState? DeserializeViewState(string json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<PlayerViewState>(json, JsonOptions);

    public static string SerializeEvents(IReadOnlyList<GameEvent> events) =>
        JsonSerializer.Serialize(events, JsonOptions);

    public static IReadOnlyList<GameEvent> DeserializeEvents(string json) =>
        string.IsNullOrWhiteSpace(json) ? [] : (JsonSerializer.Deserialize<GameEvent[]>(json, JsonOptions) ?? []);
}
