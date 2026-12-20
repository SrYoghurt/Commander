using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Filtro puro y formateo de etiquetas para objetivos, maná y prompts de acción en cliente.
/// </summary>
public static class TableTargetFilter
{
    public static bool IsCardValidTarget(CardView card, TargetKind kind, int viewerPlayerId)
    {
        if (card.CurrentZone == Zone.Exile)
            return kind == TargetKind.CardInExile;

        if (card.CurrentZone == Zone.Graveyard)
        {
            return kind switch
            {
                TargetKind.LandInOwnGraveyard => card.OwnerId == viewerPlayerId && HasType(card, "Land"),
                TargetKind.NonlandPermanentInOwnGraveyard => card.OwnerId == viewerPlayerId
                    && !HasType(card, "Land") && !HasType(card, "Instant") && !HasType(card, "Sorcery"),
                TargetKind.InstantOrSorceryInOwnGraveyard => card.OwnerId == viewerPlayerId
                    && (HasType(card, "Instant") || HasType(card, "Sorcery")),
                TargetKind.CreatureInGraveyard => HasType(card, "Creature"),
                TargetKind.CardInGraveyard => true,
                _ => false
            };
        }

        if (card.CurrentZone != Zone.Battlefield) return false;
        return kind switch
        {
            TargetKind.Creature => HasType(card, "Creature"),
            TargetKind.CreatureOrPlayer or TargetKind.CreatureOrPlaneswalker => HasType(card, "Creature") || HasType(card, "Planeswalker"),
            TargetKind.Planeswalker => HasType(card, "Planeswalker"),
            TargetKind.ControlledCreature => card.ControllerId == viewerPlayerId && HasType(card, "Creature"),
            TargetKind.Land => HasType(card, "Land"),
            TargetKind.ControlledLand => card.ControllerId == viewerPlayerId && HasType(card, "Land"),
            TargetKind.NonbasicLand => HasType(card, "Land") && !HasType(card, "Basic"),
            TargetKind.OpponentNonbasicLand => card.ControllerId != viewerPlayerId
                && HasType(card, "Land") && !HasType(card, "Basic"),
            TargetKind.Permanent or TargetKind.SpellOrPermanent => true,
            TargetKind.OwnedPermanent => card.OwnerId == viewerPlayerId,
            TargetKind.NonlandPermanent => !HasType(card, "Land"),
            TargetKind.Artifact => HasType(card, "Artifact"),
            TargetKind.ArtifactOrEnchantment => HasType(card, "Artifact") || HasType(card, "Enchantment"),
            TargetKind.NoncreatureArtifactOrEnchantment => !HasType(card, "Creature")
                && (HasType(card, "Artifact") || HasType(card, "Enchantment")),
            TargetKind.ControlledToken => card.IsToken && card.ControllerId == viewerPlayerId,
            TargetKind.CreatureOrEnchantment => HasType(card, "Creature") || HasType(card, "Enchantment"),
            TargetKind.ColoredPermanent => card.Colors.Count > 0,
            TargetKind.OpponentCreatureWithManaValueThreeOrMore => card.ControllerId != viewerPlayerId
                && HasType(card, "Creature") && card.ManaValue >= 3,
            TargetKind.NoncreaturePermanent => !HasType(card, "Creature"),
            TargetKind.ControlledCreatureOrPlaneswalker => card.ControllerId == viewerPlayerId
                && (HasType(card, "Creature") || HasType(card, "Planeswalker")),
            TargetKind.LegendaryCreature => HasType(card, "Creature") && HasType(card, "Legendary"),
            TargetKind.AttackingOrBlockingCreature => HasType(card, "Creature"),
            _ => false
        };
    }

    public static bool IsSpellCastSource(int viewerPlayerId, CardView card) =>
        (card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId && !HasType(card, "Land"))
        || (card.CurrentZone == Zone.Command && card.OwnerId == viewerPlayerId && card.IsCommander);

    public static bool IsPlayableExileCard(PlayerViewState state, CardView card) =>
        card.CurrentZone == Zone.Exile
        && state.ViewerPlayableExile.Any(exiled => exiled.InstanceId == card.InstanceId);

    public static string BuildTargetPromptText(string name, TargetKind kind) => kind switch
    {
        TargetKind.SpellOnStack or TargetKind.StackItem => $"Elige hechizo o habilidad en la pila para {name}:",
        TargetKind.CardInExile => $"Elige carta exiliada para {name}:",
        TargetKind.SpellOrPermanent => $"Elige hechizo en la pila o permanente en mesa para {name}:",
        TargetKind.Player => $"Elige jugador objetivo para {name}:",
        TargetKind.CreatureOrPlayer => $"Clic en criatura/planeswalker o elige jugador para {name}:",
        TargetKind.LandInOwnGraveyard or TargetKind.NonlandPermanentInOwnGraveyard
            or TargetKind.InstantOrSorceryInOwnGraveyard
            or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard => $"Elige carta del cementerio para {name}:",
        _ => $"Haz clic en el objetivo en mesa para {name}:"
    };

    public static string BuildAdditionalCostPromptText(CardView spell) => spell.RequiredAdditionalCost switch
    {
        SpellAdditionalCostKind.SacrificeArtifactOrDiscardCard => $"Descarta una carta o sacrifica un artefacto para {spell.Name}:",
        SpellAdditionalCostKind.SacrificeLand => $"Elige tierra a sacrificar para {spell.Name}:",
        SpellAdditionalCostKind.SacrificeCreature => $"Elige criatura a sacrificar para {spell.Name}:",
        _ => $"Elige carta a descartar para {spell.Name}:"
    };

    public static bool IsValidAdditionalCostCard(CardView card, CardView spell, int viewerPlayerId) => spell.RequiredAdditionalCost switch
    {
        SpellAdditionalCostKind.DiscardCard =>
            card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId && card.InstanceId != spell.InstanceId,
        SpellAdditionalCostKind.SacrificeArtifactOrDiscardCard =>
            (card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId && card.InstanceId != spell.InstanceId)
            || (card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerPlayerId && HasType(card, "Artifact")),
        SpellAdditionalCostKind.SacrificeLand =>
            card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerPlayerId && HasType(card, "Land"),
        SpellAdditionalCostKind.SacrificeCreature =>
            card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerPlayerId && HasType(card, "Creature"),
        _ => false
    };

    public static bool IsValidSpellCostCard(CardView card, PendingSpellCastPrompt prompt, int viewerPlayerId) => prompt.CastOption switch
    {
        CastOptionKind.Escape => card.CurrentZone == Zone.Graveyard && card.OwnerId == viewerPlayerId
            && card.InstanceId != prompt.Card.InstanceId
            && !(prompt.ChosenExileCostCardIds?.Contains(card.InstanceId) ?? false),
        CastOptionKind.Retrace => card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId && HasType(card, "Land"),
        CastOptionKind.ExplorationBroodship => card.CurrentZone == Zone.Battlefield
            && card.ControllerId == viewerPlayerId && HasType(card, "Land"),
        CastOptionKind.Alternative => IsValidAlternativeCostCard(card, prompt.Card, viewerPlayerId, prompt.ChosenAlternativeCostCardIds),
        _ => IsValidAdditionalCostCard(card, prompt.Card, viewerPlayerId)
    };

    public static bool IsValidAlternativeCostCard(
        CardView card, CardView spell, int viewerPlayerId, IReadOnlyList<int>? selectedCardIds = null)
    {
        var cost = spell.AlternativeCost;
        if (cost is null) return false;
        if (selectedCardIds?.Contains(card.InstanceId) == true) return false;
        var validZone = cost.CardPaymentKind switch
        {
            SpellAlternativeCostCardPaymentKind.ExileFromHand => card.CurrentZone == Zone.Hand
                && card.OwnerId == viewerPlayerId && card.InstanceId != spell.InstanceId,
            SpellAlternativeCostCardPaymentKind.SacrificeCreature => card.CurrentZone == Zone.Battlefield
                && card.ControllerId == viewerPlayerId && HasType(card, "Creature"),
            SpellAlternativeCostCardPaymentKind.ReturnToHand => card.CurrentZone == Zone.Battlefield
                && card.ControllerId == viewerPlayerId,
            _ => false
        };
        return validZone
            && (cost.RequiredCardColor is null || card.Colors.Any(color => color.Equals(cost.RequiredCardColor, StringComparison.OrdinalIgnoreCase)))
            && (cost.RequiredCardSubtype is null || card.TypeLine.Contains(cost.RequiredCardSubtype, StringComparison.OrdinalIgnoreCase));
    }

    public static string BuildAbilityCostPromptText(PendingAbilityDiscardPrompt prompt)
    {
        if (prompt.Ability.ForageCost)
            return $"{prompt.Card.Name}: elige un Food o tres cartas de tu cementerio para Forage. Luego confirma el coste.";
        if (!string.IsNullOrWhiteSpace(prompt.Ability.SacrificeControlledType))
        {
            var remaining = prompt.Ability.SacrificeControlledCount - prompt.ChosenCardIds.Count;
            return $"{prompt.Card.Name}: elige {remaining} {prompt.Ability.SacrificeControlledType} para sacrificar:";
        }
        if (!string.IsNullOrWhiteSpace(prompt.Ability.TapControlledTypeCost))
        {
            var remaining = prompt.Ability.TapControlledTypeCount - prompt.ChosenCardIds.Count;
            return $"{prompt.Card.Name}: elige {remaining} {prompt.Ability.TapControlledTypeCost} enderezado(s) para girar:";
        }
        var rem = prompt.Ability.DiscardFromHandCount - prompt.ChosenCardIds.Count;
        return $"{prompt.Card.Name}: elige {rem} {(prompt.Ability.DiscardLandOnly ? "tierra(s)" : "carta(s)")} para descartar:";
    }

    public static bool IsValidAbilityCostCard(CardView card, CardView source, ActivatedAbilityView ab, int viewerPlayerId)
    {
        if (ab.ForageCost)
            return card.CurrentZone == Zone.Battlefield
                    && card.ControllerId == viewerPlayerId
                    && HasType(card, "Food")
                || card.CurrentZone == Zone.Graveyard && card.OwnerId == viewerPlayerId;
        if (!string.IsNullOrWhiteSpace(ab.SacrificeControlledType))
        {
            return card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerPlayerId
                && (!ab.SacrificeCannotBeSelf || card.InstanceId != source.InstanceId)
                && HasType(card, ab.SacrificeControlledType);
        }
        if (!string.IsNullOrWhiteSpace(ab.TapControlledTypeCost))
            return card.CurrentZone == Zone.Battlefield && card.ControllerId == viewerPlayerId
                && !card.IsTapped && HasType(card, ab.TapControlledTypeCost);

        return card.CurrentZone == Zone.Hand && card.OwnerId == viewerPlayerId
            && (!ab.DiscardLandOnly || HasType(card, "Land"));
    }

    public static string FormatManaLabel(ManaColor color) => color switch
    {
        ManaColor.White => "Blanco",
        ManaColor.Blue => "Azul",
        ManaColor.Black => "Negro",
        ManaColor.Red => "Rojo",
        ManaColor.Green => "Verde",
        _ => "Incoloro"
    };

    private static bool HasType(CardView card, string typeName) =>
        card.TypeLine.Contains(typeName, StringComparison.OrdinalIgnoreCase);
}
