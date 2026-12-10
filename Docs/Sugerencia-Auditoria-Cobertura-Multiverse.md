# Sugerencia: auditoría de cobertura de Multiverse Reforged

Estado: sugerencia pendiente de revisión. No hay código ni pruebas asociados. Redactado sin compilar ni ejecutar nada, solo leyendo el código de la rama `dev-perplexity-planeswalkers`.

## Contexto

Los lotes 1 a 6 de planeswalkers (commits `22388f9`, `368b894`, `14df349`, `f72502e`, `37e6110` y `9e1d0d0`) añadieron habilidades de lealtad para los planeswalkers del mazo `Data/decks/Multiverse_Reforged.txt`. Ninguno de esos cambios se ha compilado ni probado todavía. El siguiente paso en el PC es correr `dotnet build MtgCommander.sln` y `dotnet test MtgEngine.Tests/MtgEngine.Tests.csproj`.

## Cartas con efecto manual registrado (que no son planeswalkers)

Solo indica que existe un efecto registrado, no que funcione bien.

- Dark Ritual, Swords to Plowshares, Path to Exile, Blasphemous Act (`SpellEffectRegistry`).
- Vampiric Tutor, Loyal Tutor (`TutorSpellRegistry`).
- Vandalblast, Toxic Deluge (`DeckInteractionSpellRegistry`).
- Vanquish the Horde (`NewDeckSpellRegistry`; la reducción de coste se calcula aparte).
- Farewell (`ModalSpellRegistry`).
- Improvisation Capstone (`ProsperDeckSpellRegistry`).
- Deadly Rollick (`AlternativeCostSpellRegistry`).
- All Will Be One (`DeckSpecificTriggerRegistry`).

## Cartas sin registro manual encontrado

No se encontró registro manual en los registros revisados. Pueden funcionar mediante el respaldo de scripts de Forge, que depende de `Data/cache/card_scripts.json` (archivo local, no incluido en el repositorio).

- Hechizos: Blasphemous Edict, Mana Drain, The Elderspell, The Meathook Massacre, Tale's End, Restoration Seminar, Return to the Light Realms.
- Encantamientos y artefactos: Authority of the Consuls, Blind Obedience, Oath of Gideon, Oath of Teferi, Way of the Mentor, Way of the Necromancer, Way of the Pyromancer, Astral Cornucopia, As Foretold, Ichormoon Gauntlet, One with the Multiverse.
- Aceleradores de maná: Sol Ring, Arcane Signet, Fellwar Stone, Chromatic Lantern, Worn Powerstone, los seis Talismans y Phial of Galadriel.
- Tierras: no se revisaron `UtilityLandAbilityRegistry` ni `LandTriggerRegistry`.

Nota: Mana Drain necesita maná retrasado al siguiente turno y no se encontró ese mecanismo en lo revisado.

## Registros no revisados

`UtilityLandAbilityRegistry`, `LandTriggerRegistry`, `LandfallAndUpkeepTriggerRegistry`, `KeywordTriggerRegistry`, `CreatureAbilityRegistry`, `NewDeckCommanderRules` y `Tools/ForgeScriptImporter`. Tampoco se revisaron las pruebas existentes.

## Sugerencia

Añadir una prueba en `MtgEngine.Tests` que, para cada carta de `Multiverse_Reforged.txt`:

1. Cargue los scripts de Forge por la misma ruta que usa el juego al arrancar.
2. Compruebe si existe definición de hechizo, de habilidad activada o de disparador, ya sea manual o por script.
3. Imprima una tabla con el estado: `manual`, `script`, `ambos` o `ninguno`.

Limitaciones previstas:

- Debe ejecutarse en un PC con el archivo `card_scripts.json` generado.
- No cubre cartas cuyo efecto se resuelve fuera de esos tres registros (por ejemplo, maná de tierras y aceleradores).
- Que una carta tenga definición no implica que funcione correctamente.

Antes de escribirla conviene leer cómo `Tools/ForgeScriptImporter` genera `card_scripts.json` y cómo el juego lo carga.

## Pendientes de planeswalkers (resumen)

Pendientes por carta, a partir de los scripts de Forge:

- Chandra, Torch of Defiance: +1 alternativo y -7 (emblema).
- Kaya the Inexorable: +1 y -7 (emblema).
- Jace, the Mind Sculptor: +2.
- Nicol Bolas, Dragon-God: estática, +1 y -8.
- Ugin, the Ineffable: estática y +1.
- Vraska, Betrayal's Sting: proliferar en el 0 y -2.
- Dack Fayden: -6 (emblema).
- Teferi, Temporal Archmage: -1 y -10 (emblema).
- The Eternal Wanderer: restricción de ataque, +1 y -4.
- Will Kenrith: +2, reducción de coste del -2 y -8 (emblema).
- Karn, the Great Creator: estática; el -2 solo cubre artefactos en el exilio; el +1 exige objetivo.
- Nicol Bolas, Planeswalker: -9.
- The Theorist, Jace Beleren: -2 y disparador de robo.
- Jace, Multiverse Architect: disparador de combate rival.
- Jace, Reality Sculptor: +1 (Empower) y -3.
- Commodore Guff: disparador de fin de turno y maná restringido de la ficha Mago.
- Ajani Unrelenting y Elspeth, Storm Slayer: aproximaciones documentadas en el código.

El motor ya dispone de `EmblemRules`/`EmblemKind`, por lo que los emblemas pueden implementarse con ese mecanismo.
