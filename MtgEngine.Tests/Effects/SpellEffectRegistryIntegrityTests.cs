using System.Reflection;
using MtgEngine.Core.Effects;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// Protege el registro de efectos de hechizos contra nombres repetidos y definiciones incompletas.
/// El indexador de <see cref="Dictionary{TKey,TValue}"/> sobrescribe en silencio, asi que un registro podria pisar a otro.
/// Cada seccion se ejecuta sobre un diccionario propio con un comparador que anota las claves repetidas.
/// </summary>
public sealed class SpellEffectRegistryIntegrityTests
{
    private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const string EffectsNamespace = "MtgEngine.Core.Effects";

    // Debe reflejar las secciones que invoca SpellEffectRegistry.BuildRegistry.
    private static readonly (string Owner, string Method)[] Sections =
    [
        ("SpellEffectRegistry", "RegisterRampAndMana"),
        ("SpellEffectRegistry", "RegisterDrawAndGraveyard"),
        ("SpellEffectRegistry", "RegisterInteractionAndWipes"),
        ("DeckInteractionSpellRegistry", "Register"),
        ("ModalSpellRegistry", "Register"),
        ("TutorSpellRegistry", "Register"),
        ("LibrarySearchSpellRegistry", "Register"),
        ("GiftSpellRegistry", "Register"),
        ("StackManipulationSpellRegistry", "RegisterSpells"),
        ("NewDeckSpellRegistry", "Register")
    ];

    [Fact]
    public void EachSection_ShouldNotRegisterTheSameCardTwice()
    {
        foreach (var section in Sections)
        {
            var (_, duplicates) = RunSection(section);
            Assert.True(
                duplicates.Count == 0,
                $"{section.Owner}.{section.Method} registra mas de una vez: {string.Join(", ", duplicates)}");
        }
    }

    [Fact]
    public void Sections_ShouldNotOverrideEachOther()
    {
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new List<string>();

        foreach (var section in Sections)
        {
            var label = $"{section.Owner}.{section.Method}";
            foreach (var key in RunSection(section).Keys)
            {
                if (!owners.TryAdd(key, label))
                {
                    conflicts.Add($"{key} ({owners[key]} y {label})");
                }
            }
        }

        Assert.True(conflicts.Count == 0, $"Cartas definidas en mas de una seccion: {string.Join("; ", conflicts)}");
    }

    [Fact]
    public void Sections_ShouldCoverTheWholeManualRegistry()
    {
        var covered = Sections
            .SelectMany(section => RunSection(section).Keys)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var uncovered = LoadRegistry().Keys.Where(key => !covered.Contains(key)).ToArray();
        Assert.True(
            uncovered.Length == 0,
            $"Hay cartas registradas fuera de Sections (agrega la nueva seccion): {string.Join(", ", uncovered)}");
    }

    [Fact]
    public void ManualDefinitions_ShouldDeclareCompleteTargetingAndCostData()
    {
        var problems = new List<string>();

        foreach (var (name, definition) in LoadRegistry())
        {
            if (definition.Modes is { Count: > 0 })
            {
                if (definition.TargetKind != TargetKind.None)
                {
                    problems.Add($"{name}: un hechizo modal debe usar TargetKind.None en el nivel superior");
                }

                continue;
            }

            if (definition.TargetKind != TargetKind.None && string.IsNullOrWhiteSpace(definition.TargetPrompt))
            {
                problems.Add($"{name}: tiene objetivo ({definition.TargetKind}) pero no TargetPrompt");
            }

            if (definition.AdditionalCost != SpellAdditionalCostKind.None
                && definition.ExtraCastCheck is null
                && definition.AdditionalCost is not (SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.Delve))
            {
                problems.Add($"{name}: declara coste adicional ({definition.AdditionalCost}) sin una ruta de validación reconocida");
            }
        }

        Assert.True(problems.Count == 0, $"Definiciones incompletas: {string.Join("; ", problems)}");
    }

    [Fact]
    public void DuplicateRecordingComparer_ShouldDetectOverwrittenKeys()
    {
        var comparer = new DuplicateRecordingComparer();
        var map = new Dictionary<string, SpellEffectDefinition>(comparer);
        var definition = new SpellEffectDefinition(TargetKind.None, string.Empty, (_, _, _) => { });

        map["Opt"] = definition;
        map["opt"] = definition;

        Assert.Single(comparer.Duplicates);
    }

    private static Dictionary<string, SpellEffectDefinition> LoadRegistry()
    {
        var field = typeof(SpellEffectRegistry).GetField("Registry", StaticAny)
            ?? throw new InvalidOperationException("No existe SpellEffectRegistry.Registry; actualiza esta prueba.");
        return Assert.IsType<Dictionary<string, SpellEffectDefinition>>(field.GetValue(null));
    }

    private static (HashSet<string> Keys, List<string> Duplicates) RunSection((string Owner, string Method) section)
    {
        var owner = typeof(SpellEffectRegistry).Assembly.GetType($"{EffectsNamespace}.{section.Owner}", throwOnError: true)!;
        var method = owner.GetMethod(section.Method, StaticAny)
            ?? throw new InvalidOperationException($"No existe {section.Owner}.{section.Method}; actualiza Sections.");

        var comparer = new DuplicateRecordingComparer();
        var map = new Dictionary<string, SpellEffectDefinition>(comparer);
        method.Invoke(null, new object[] { map });

        return (new HashSet<string>(map.Keys, StringComparer.OrdinalIgnoreCase), comparer.Duplicates);
    }

    private sealed class DuplicateRecordingComparer : IEqualityComparer<string>
    {
        private readonly StringComparer _inner = StringComparer.OrdinalIgnoreCase;

        public List<string> Duplicates { get; } = [];

        public bool Equals(string? x, string? y)
        {
            var equal = _inner.Equals(x, y);
            if (equal)
            {
                Duplicates.Add(x ?? string.Empty);
            }

            return equal;
        }

        public int GetHashCode(string obj) => _inner.GetHashCode(obj);
    }
}
