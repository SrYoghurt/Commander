using System.Text.Json;
using MtgEngine.Core.Cards;

namespace ScryfallImporter;

/// <summary>
/// Convierte un objeto JSON de Scryfall Oracle Cards en una CardDefinition del motor.
/// </summary>
public static class ScryfallCardMapper
{
    /// <summary>
    /// Mapea un elemento JSON de Scryfall a CardDefinition y extrae la URL de imagen preferida.
    /// </summary>
    public static MatchedScryfallCard Map(JsonElement element)
    {
        var scryfallId = GetString(element, "id");
        var oracleId = GetString(element, "oracle_id", scryfallId);
        var name = GetString(element, "name");
        var layout = GetString(element, "layout", "normal");
        var frontFace = TryGetFace(element, 0);
        var backFaceElement = TryGetFace(element, 1);

        var typeLine = GetStringWithFaceFallback(element, frontFace, "type_line");
        var (supertypes, types, subtypes) = ScryfallTypeLineParser.Parse(typeLine);
        var backFace = MapBackFace(backFaceElement, scryfallId, out var backImageUrl);

        var definition = new CardDefinition
        {
            OracleId = oracleId,
            ScryfallId = scryfallId,
            Name = name,
            ManaCost = GetStringWithFaceFallback(element, frontFace, "mana_cost"),
            ManaValue = GetDecimal(element, "cmc"),
            TypeLine = typeLine,
            Types = types,
            Supertypes = supertypes,
            Subtypes = subtypes,
            BasePower = GetOptionalStringWithFaceFallback(element, frontFace, "power"),
            BaseToughness = GetOptionalStringWithFaceFallback(element, frontFace, "toughness"),
            BaseLoyalty = GetOptionalStringWithFaceFallback(element, frontFace, "loyalty"),
            Colors = GetColors(element, frontFace),
            ColorIdentity = GetStringArray(element, "color_identity"),
            OracleText = GetCombinedOracleText(element),
            Keywords = GetStringArray(element, "keywords"),
            ImagePath = string.IsNullOrWhiteSpace(scryfallId) ? string.Empty : $"images/{scryfallId}.jpg",
            Layout = layout,
            CommanderLegality = ExtractCommanderLegality(element),
            BackFace = backFace
        };

        return new MatchedScryfallCard(
            definition,
            ExtractImageUrl(element, frontFace),
            backImageUrl,
            ExtractTokenParts(element));
    }

    private static CardFaceDefinition? MapBackFace(JsonElement? backFaceElement, string scryfallId, out string? backImageUrl)
    {
        backImageUrl = null;
        if (!backFaceElement.HasValue) return null;
        var f = backFaceElement.Value;
        backImageUrl = TryReadNormalImage(f);
        var backTypeLine = GetString(f, "type_line");
        var (supertypes, types, subtypes) = ScryfallTypeLineParser.Parse(backTypeLine);
        var backImagePath = !string.IsNullOrWhiteSpace(backImageUrl) && !string.IsNullOrWhiteSpace(scryfallId)
            ? $"images/{scryfallId}_back.jpg"
            : string.Empty;

        return new CardFaceDefinition
        {
            Name = GetString(f, "name"),
            ManaCost = GetString(f, "mana_cost"),
            TypeLine = backTypeLine,
            Types = types,
            Supertypes = supertypes,
            Subtypes = subtypes,
            BasePower = GetOptionalString(f, "power"),
            BaseToughness = GetOptionalString(f, "toughness"),
            BaseLoyalty = GetOptionalString(f, "loyalty"),
            OracleText = GetString(f, "oracle_text"),
            Keywords = GetStringArray(f, "keywords"),
            ImagePath = backImagePath
        };
    }

    private static JsonElement? TryGetFace(JsonElement element, int index)
    {
        if (!element.TryGetProperty("card_faces", out var faces) ||
            faces.ValueKind != JsonValueKind.Array ||
            faces.GetArrayLength() <= index)
        {
            return null;
        }

        return faces[index];
    }

    private static string GetCombinedOracleText(JsonElement element)
    {
        if (element.TryGetProperty("oracle_text", out var directText) && directText.ValueKind == JsonValueKind.String)
        {
            return directText.GetString() ?? string.Empty;
        }

        if (!element.TryGetProperty("card_faces", out var faces) || faces.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        foreach (var face in faces.EnumerateArray())
        {
            var text = GetString(face, "oracle_text");
            if (!string.IsNullOrWhiteSpace(text))
            {
                parts.Add(text);
            }
        }

        return string.Join("\n//\n", parts);
    }

    private static IReadOnlyList<string>? GetColors(JsonElement element, JsonElement? frontFace)
    {
        if (element.TryGetProperty("colors", out var colors) && colors.ValueKind == JsonValueKind.Array)
            return GetStringArray(element, "colors");
        return frontFace is { } face && face.TryGetProperty("colors", out var faceColors)
            && faceColors.ValueKind == JsonValueKind.Array
                ? GetStringArray(face, "colors")
                : null;
    }

    private static string? ExtractImageUrl(JsonElement element, JsonElement? frontFace)
    {
        var direct = TryReadNormalImage(element);
        if (!string.IsNullOrWhiteSpace(direct))
        {
            return direct;
        }

        return frontFace.HasValue ? TryReadNormalImage(frontFace.Value) : null;
    }

    private static string? TryReadNormalImage(JsonElement container)
    {
        if (!container.TryGetProperty("image_uris", out var uris) || uris.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var normal = GetString(uris, "normal");
        return !string.IsNullOrWhiteSpace(normal) ? normal : GetOptionalString(uris, "large");
    }

    private static string GetStringWithFaceFallback(JsonElement root, JsonElement? face, string propertyName)
    {
        return GetOptionalStringWithFaceFallback(root, face, propertyName) ?? string.Empty;
    }

    private static string? GetOptionalStringWithFaceFallback(JsonElement root, JsonElement? face, string propertyName)
    {
        var direct = GetOptionalString(root, propertyName);
        if (!string.IsNullOrWhiteSpace(direct))
        {
            return direct;
        }

        return face.HasValue ? GetOptionalString(face.Value, propertyName) : null;
    }

    private static string GetString(JsonElement element, string propertyName, string fallback = "")
    {
        return GetOptionalString(element, propertyName) ?? fallback;
    }

    private static string? GetOptionalString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return prop.GetString();
    }

    private static decimal GetDecimal(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Number)
        {
            return 0m;
        }

        return prop.TryGetDecimal(out var value) ? value : 0m;
    }

    private static string ExtractCommanderLegality(JsonElement element)
    {
        if (!element.TryGetProperty("legalities", out var leg) || leg.ValueKind != JsonValueKind.Object) return "legal";
        return GetOptionalString(leg, "commander") ?? "legal";
    }

    private static IReadOnlyList<TokenPartReference> ExtractTokenParts(JsonElement element)
    {
        if (!element.TryGetProperty("all_parts", out var parts) || parts.ValueKind != JsonValueKind.Array) return [];
        var list = new List<TokenPartReference>();
        foreach (var part in parts.EnumerateArray())
        {
            if (!string.Equals(GetOptionalString(part, "component"), "token", StringComparison.OrdinalIgnoreCase)) continue;
            var name = GetString(part, "name");
            var uri = GetString(part, "uri");
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(uri)) continue;
            list.Add(new TokenPartReference(name, uri, CardNameNormalizer.GetTokenImagePath(name)));
        }
        return list;
    }

    private static IReadOnlyList<string> GetStringArray(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var list = new List<string>();
        foreach (var item in prop.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { } text)
            {
                list.Add(text);
            }
        }

        return list;
    }
}
