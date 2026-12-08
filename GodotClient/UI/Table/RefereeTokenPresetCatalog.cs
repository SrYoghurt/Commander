using System.Collections.Generic;
using Godot;

namespace GodotClient.UI.Table;

internal static class RefereeTokenPresetCatalog
{
    public readonly record struct TokenPreset(string Name, int Power, int Toughness, IReadOnlyList<string>? Keywords = null);

    private static readonly TokenPreset[] Presets =
    [
        new("Beast", 3, 3),
        new("Beast", 4, 4),
        new("Bird", 2, 2, ["Flying"]),
        new("Cat", 2, 2),
        new("Devil", 1, 1),
        new("Elemental", 5, 5),
        new("Fish", 1, 1),
        new("Insect", 1, 1),
        new("Pest", 1, 1),
        new("Plant", 0, 1),
        new("Squirrel", 1, 1),
        new("Wizard", 0, 1)
    ];

    public static void Populate(OptionButton option)
    {
        for (var index = 0; index < Presets.Length; index++)
        {
            var token = Presets[index];
            var keywords = token.Keywords is { Count: > 0 } ? $" · {string.Join(", ", token.Keywords)}" : string.Empty;
            option.AddItem($"{token.Name} {token.Power}/{token.Toughness}{keywords}", index);
        }

        option.Select(0);
    }

    public static TokenPreset? Get(int index) =>
        (uint)index < (uint)Presets.Length ? Presets[index] : null;
}