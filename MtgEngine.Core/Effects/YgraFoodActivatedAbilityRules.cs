using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class YgraFoodActivatedAbilityRules
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        // P-21: cubre las dos habilidades activadas de Gilded Goose dentro del motor de Food de Ygra.
        map["Gilded Goose"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{G}, {T}: Crear un Food", ManaCost: "{1}{G}", RequiresTap: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Food", 0, 0, e,
                    "Artifact Token — Food")),
            new ActivatedAbilityDefinition(1, "{T}, Sacrificar un Food: agregar un maná de cualquier color",
                RequiresTap: true, IsManaAbility: true, RequiresManaColorChoice: true, SacrificeControlledType: "Food",
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];

        map["The Cabbage Merchant"] =
        [
            new ActivatedAbilityDefinition(0, "Girar dos Foods enderezados: agregar un maná de cualquier color",
                IsManaAbility: true, RequiresManaColorChoice: true, TapControlledTypeCost: "Food", TapControlledTypeCount: 2,
                Resolve: (s, i, choice, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, choice ?? ManaColor.Green, 1, e))
        ];
    }
}