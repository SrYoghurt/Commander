using System.Text.Json;

namespace MtgEngine.Core.Lobby;

/// <summary>
/// Serializa y deserializa mensajes de Lobby en JSON compacto para sincronización de red.
/// </summary>
public static class LobbyJsonSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string SerializePlayers(IReadOnlyList<LobbyPlayerInfo> players)
    {
        return JsonSerializer.Serialize(players, JsonOptions);
    }

    public static IReadOnlyList<LobbyPlayerInfo> DeserializePlayers(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<LobbyPlayerInfo[]>(json, JsonOptions) ?? [];
    }

    public static string SerializeSelection(LobbyDeckSelection selection)
    {
        return JsonSerializer.Serialize(selection, JsonOptions);
    }

    public static LobbyDeckSelection? DeserializeSelection(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        return JsonSerializer.Deserialize<LobbyDeckSelection>(json, JsonOptions);
    }
}
