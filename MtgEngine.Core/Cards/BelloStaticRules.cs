using MtgEngine.Core.State;

namespace MtgEngine.Core.Cards;

/// <summary>
/// Reglas estáticas de capas (Capa 4, 6 y 7c) para cartas del mazo Bello (P-21):
/// Keen-Eyed Curator (4+ tipos de carta exiliados) e Impending (no es criatura con contadores de tiempo).
/// </summary>
public static class BelloStaticRules
{
    private static readonly string[] TrackedCardTypes =
    [
        "Artifact", "Battle", "Creature", "Enchantment", "Instant", "Kindred", "Land", "Planeswalker", "Sorcery"
    ];

    public static void ApplyImpendingTypeRemoval(CardInstance card, List<string> types)
    {
        if (card.CurrentZone != Zone.Battlefield) return;
        if (card.Counters.GetValueOrDefault(CounterType.Time, 0) <= 0) return;
        if (!card.Definition.OracleText.Contains("Impending ", StringComparison.OrdinalIgnoreCase)) return;

        types.RemoveAll(t => t.Equals("Creature", StringComparison.OrdinalIgnoreCase));
    }

    public static void ApplySelfKeywords(GameState state, CardInstance card, List<string> keywords)
    {
        if (!HasKeenEyedCuratorBonus(state, card)) return;
        if (!keywords.Any(kw => kw.Equals("Trample", StringComparison.OrdinalIgnoreCase)))
            keywords.Add("Trample");
    }

    public static (int PowerDelta, int ToughnessDelta) GetSelfStatBonus(GameState state, CardInstance card) =>
        HasKeenEyedCuratorBonus(state, card) ? (4, 4) : (0, 0);

    public static int CountExiledCardTypes(GameState state, CardInstance card)
    {
        var distinctTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var exiledId in card.ExiledLinkedCardIds)
        {
            if (!state.Cards.TryGetValue(exiledId, out var exiled) || exiled.CurrentZone != Zone.Exile) continue;
            foreach (var type in exiled.Definition.Types)
            {
                if (TrackedCardTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
                    distinctTypes.Add(type);
            }
        }

        return distinctTypes.Count;
    }

    private static bool HasKeenEyedCuratorBonus(GameState state, CardInstance card) =>
        card.CurrentZone == Zone.Battlefield
        && CardFaceHelper.GetName(card).Equals("Keen-Eyed Curator", StringComparison.OrdinalIgnoreCase)
        && CountExiledCardTypes(state, card) >= 4;
}
