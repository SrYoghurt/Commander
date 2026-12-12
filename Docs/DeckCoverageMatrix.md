# Matriz de cobertura de cartas

## Ygra — `Data/decks/ygra_beatdown.txt`

Inventario por nombre único, no por cantidad de copias: **86 cartas únicas**. La categoría refleja la evidencia disponible en este repositorio al actualizar la matriz; “soporte genérico” solo acredita el flujo genérico indicado y no implica que el texto específico de la carta esté completo.

| Carta | Estado | Evidencia / alcance |
|---|---|---|
| Ygra, Eater of All | Efecto específico probado | Capa Food y Ward; `NewDeckCommanderMechanicsTests`. |
| Altar of the Brood | Efecto específico probado | Trigger de entrada y mill; `NewDeckCommanderMechanicsTests`. |
| Bag End Banquet | Efecto específico probado | Al entrar crea tres Food y puede girarse para agregar `{C}` por cada Food que controla su controlador; `YgraAdditionalCoverageTests` (P-21). El test de maná excluye los Foods de oponentes. |
| Lightning Greaves | Efecto específico probado | Equip `{0}` anexa a criatura controlada y concede Haste y Shroud en capas; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| Phyrexian Altar | Efecto específico probado | Sacrificio, elección de color y sinergias; `NewDeckCommanderMechanicsTests`. |
| Skullclamp | Efecto específico probado | Equipar modifica fuerza/resistencia y robar al morir la criatura equipada; `NewDeckCommanderMechanicsTests`. |
| Bilbo, Fellow Conspirator | Efecto específico probado | Al crear fichas Food también crea la misma cantidad de fichas Treasure; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| Carrion Feeder | Efecto específico probado | Habilidad de sacrificio probada al concederse a Food con Hazel's Brewmaster. |
| Circle of Dreams Druid | Efecto específico probado | Produce un maná verde por cada criatura que controla su controlador al activar la habilidad; `YgraAdditionalCoverageTests` (P-21). |
| Collector Ouphe | Efecto específico probado | Bloquea habilidades activadas de artefactos (incluyendo habilidades de maná como Sol Ring) para todos los jugadores; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| Disciple of the Vault | Efecto específico probado | Trigger y selección de oponente; `NewDeckCommanderMechanicsTests`. |
| Elves of Deep Shadow | Efecto específico probado | Al girarse para producir maná negro, hace 1 daño a su controlador; `YgraAdditionalCoverageTests` (P-21). |
| Fyndhorn Elves | Efecto específico probado | Produce `{G}` al girarse; `YgraAdditionalCoverageTests` (P-21). |
| Haywire Mite | Efecto específico probado | Exiliar artefacto/encantamiento no criatura y ganar vida al morir; `NewDeckCommanderMechanicsTests`. |
| Hazel of the Rootbloom | Efecto específico probado | Copia de token al final del turno, dos copias si es Squirrel; habilidad de maná por cada token propio, con colores elegidos y uso restringido a hechizos de criatura; `NewDeckCommanderMechanicsTests` y `TableSpellCastSpecialOptionsTests`. |
| Insatiable Frugivore | Sin soporte identificado | Sin resolución específica identificada. |
| Marionette Master | Efecto específico probado | Fabricate 3 y pérdida de vida igual a la fuerza por artefacto propio al cementerio. |
| Mazirek, Kraul Death Priest | Efecto específico probado | Trigger de sacrificio y contadores; `NewDeckCommanderMechanicsTests`. |
| Prosperous Innkeeper | Efecto específico probado | Crea Treasure al entrar y ganas 1 vida cuando otra criatura propia entra; se prueba que no cuenta su propia entrada, criaturas rivales ni permanentes no criatura; `NewDeckCommanderMechanicsTests` (P-21). |
| Savvy Hunter | Efecto específico probado | Robar al girarse/sacrificar dos Foods; triggers de ataque/bloqueo registrados sin prueba directa. |
| Marionette Apprentice | Efecto específico probado | Fabricate 1 y pérdida de vida al morir otra criatura/artefacto propio. |
| Mirkwood Bats | Efecto específico probado | Creación/sacrificio de fichas, pérdida de vida y ganancia propia; pruebas de `NewDeckCommanderMechanicsTests` y `ActivatedAbilitiesAndTriggersTests`. |
| Deadly Dispute | Sin soporte identificado | Sin resolución específica identificada. |
| Greta, Sweettooth Scourge | Efecto específico probado | ETB Food y las dos habilidades activadas probadas. |
| Peregrin Took | Efecto específico probado | Food adicional en lote de creación y robo al sacrificar tres Foods. |
| Season of Gathering | Sin soporte identificado | Sin resolución específica identificada. |
| Guardian Project | Efecto específico probado | Al entrar criatura no ficha propia con nombre único en mesa y cementerio roba 1 carta; `MultiDeckStapleTriggersTests` (P-21). |
| Necropotence | Sin soporte identificado | Sin resolución específica identificada. |
| Parallel Lives | Efecto específico probado | Duplica todas las fichas creadas bajo tu control; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| Chord of Calling | Solo definición o script | Búsqueda registrada; sin prueba de resolución específica. |
| Fog | Efecto específico probado | Previene todo el daño de combate durante el turno; `MultiDeckStapleSpellsTests` (P-21). |
| Legolas's Quick Reflexes | Sin soporte identificado | Sin resolución específica identificada. |
| Nature's Claim | Efecto específico probado | Destruye artefacto y su controlador gana 4 vidas; `RulingComplianceTests`. |
| Saw in Half | Sin soporte identificado | Sin resolución específica identificada. |
| Second Harvest | Sin soporte identificado | Sin resolución específica identificada. |
| Supernatural Stamina | Efecto específico probado | Da `+2/+0` hasta fin de turno y devuelve la criatura girada si muere; `MultiDeckStapleSpellsTests` (P-21). |
| Supper for Spiders | Sin soporte identificado | Sin resolución específica identificada. |
| Tainted Strike | Sin soporte identificado | Sin resolución específica identificada. |
| Tear Asunder | Efecto específico probado | Rama con Kicker exilia permanente no tierra y se valida la legalidad del objetivo; `MultiTargetAndCastOptionsBlockFourTests`. La rama sin Kicker no se resuelve en esa prueba. |
| Barren Moor | Soporte genérico probado | Flujo genérico para jugar una tierra; cycling no verificado. |
| Bojuka Bog | Efecto específico probado | ETB permite elegir un jugador y exilia su cementerio; `GroupThreeTargetChoiceTests`. |
| Boseiju, Who Endures | Efecto específico probado | Channel desde la mano, coste reducido por Korvold y destrucción de artefacto; `DiscardCostAndHandAbilitiesTests`. Otros tipos de objetivo no se cubren ahí. |
| Command Tower | Efecto específico probado | Produce maná dentro de la identidad de color del comandante; `TutorsAndLandsRulingTests`. |
| Forest | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| Grim Backwoods | Soporte genérico probado | Flujo genérico para jugar una tierra; texto específico no verificado. |
| Haunted Mire | Soporte genérico probado | Flujo genérico para jugar una tierra; texto específico no verificado. |
| Jungle Hollow | Soporte genérico probado | Flujo genérico para jugar una tierra; texto específico no verificado. |
| Llanowar Wastes | Soporte genérico probado | Flujo genérico para jugar una tierra; producción/daño específico no verificado. |
| Necroblossom Snarl | Soporte genérico probado | Flujo genérico para jugar una tierra; condición de entrada no verificada. |
| Oran-Rief, the Vastwood | Soporte genérico probado | Flujo genérico para jugar una tierra; habilidad específica no verificada. |
| Overgrown Tomb | Soporte genérico probado | Flujo genérico para jugar una tierra; elección de entrada no verificada. |
| Path of Ancestry | Efecto específico probado | Entra girada, añade maná de la identidad de color del comandante y dispara Scry 1 al lanzar criatura que comparte tipo con el comandante; `BelloManaAndLandsTests` (P-21). |
| Swamp | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| Tainted Wood | Soporte genérico probado | Flujo genérico para jugar una tierra; producción específica no verificada. |
| Temple of Malady | Soporte genérico probado | Flujo genérico para jugar una tierra; Scry no verificado. |
| Terramorphic Expanse | Efecto específico probado | `{T}`, sacrificar: busca una tierra básica y la pone en el campo girada; `BelloManaAndLandsTests` (P-21). |
| The Shire | Soporte genérico probado | Flujo genérico para jugar una tierra; habilidad específica no verificada. |
| Twilight Mire | Solo definición o script | Habilidades de filtro registradas; sin prueba de resolución específica. |
| Viridescent Bog | Solo definición o script | Habilidad de maná registrada; sin prueba de resolución específica. |
| Woodland Cemetery | Soporte genérico probado | Flujo genérico para jugar una tierra; condición de entrada no verificada. |
| Gyome, Master Chef | Sin soporte identificado | Sin resolución específica identificada. |
| Heroic Intervention | Efecto específico probado | Da hexproof e indestructible hasta el final del turno a todos los permanentes propios, incluidos terrenos; no afecta al oponente. `YgraAdditionalCoverageTests` (P-21). |
| Campsite Cuisine | Efecto específico probado | Crea Food al entrar el encantamiento o una criatura legendaria propia; la rama de ataque que sacrifica X Foods no está cubierta. `YgraFoodEngineTests` (P-21). |
| Arcane Signet | Efecto específico probado | Produce solo maná de la identidad de color del comandante y rechaza colores ajenos; `ProsperManaAndArtifactsTests` (P-24). |
| Ashnod's Altar | Solo definición o script | Habilidad activada registrada; sin prueba de resolución específica. |
| Birds of Paradise | Efecto específico probado | Su habilidad de maná permite elegir cualquiera de los cinco colores; `YgraAdditionalCoverageTests` (P-21), se resuelve una elección roja. |
| Gilded Goose | Efecto específico probado | Crea Food al entrar, puede crear otro pagando `{1}{G}` y girándose, y puede girarse/sacrificar Food para un maná de color elegido; `YgraAdditionalCoverageTests` (P-21). |
| Kodama's Reach | Solo definición o script | Efecto de ramp registrado; sin prueba de resolución específica. |
| Night of the Sweets' Revenge | Sin soporte identificado | Sin resolución específica identificada. |
| Sol Ring | Efecto específico probado | Al girarse agrega `{C}{C}`; `YgraAdditionalCoverageTests` (P-21). |
| The Cabbage Merchant | Efecto específico probado | Crea Food cuando un oponente lanza un hechizo no criatura, pide sacrificar Food tras daño de combate a su controlador y gira dos Food propios para maná de color elegido; `YgraFoodEngineTests` (P-21). La prueba de daño inyecta el evento de combate en el gestor de triggers. |
| Tireless Provisioner | Efecto específico probado | Landfall permite elegir Food o Treasure y crear la ficha elegida; `ActivatedAbilitiesAndTriggersTests`. |
| Altar of Dementia | Sin soporte identificado | Sin resolución específica identificada. |
| Viscera Seer | Solo definición o script | Habilidad activada registrada; sin prueba de resolución específica. |
| Beseech the Mirror | Efecto específico probado | Búsqueda de cualquier carta a la mano cuando se lanza sin Bargain; `DeckLibrarySearchTests`. Lanzar la carta exiliada mediante Bargain sigue pendiente. |
| Culling Ritual | Efecto específico probado | Destruye todos los permanentes no tierra con valor de maná 2 o menos y permite elegir negro o verde por cada uno destruido; `YgraAdditionalCoverageTests` (P-21). |
| Nature's Rhythm | Efecto específico probado | Busca criatura con valor de maná hasta `{X}` y la pone en el campo; `DeckLibrarySearchTests`. La alternativa Harmonize sigue pendiente. |
| Rootcast Apprenticeship | Sin soporte identificado | Sin resolución específica identificada. |
| Three Visits | Solo definición o script | Efecto de ramp registrado; sin prueba de resolución específica. |
| Karn, the Great Creator | Efecto específico probado | Estática bloquea habilidades activadas y de maná de artefactos rivales, `+1` anima artefacto según MV y `-2` devuelve artefacto propio del exilio; `MultiversePlaneswalkerBatchFourToSixTests` (P-21). |
| Academy Manufactor | Efecto específico probado | En conjunto con Peregrin, reemplaza el lote de Food por Clue/Food/Treasure; `NewDeckCommanderMechanicsTests`. |
| Camellia, the Seedmiser | Efecto específico probado | Forage pagando Food o exiliando tres cartas; una Squirrel por lote sacrificado. |
| Hazel's Brewmaster | Efecto específico probado | ETB permite exiliar criatura opcional y crear Food; concede sus habilidades activadas mientras siga exiliada. Ataque no probado directamente. |
| Finale of Devastation | Solo definición o script | Búsqueda registrada; sin prueba de resolución específica. |
| Green Sun's Zenith | Efecto específico probado | Con `{X}=1`, filtra y pone en el campo una criatura verde de MV 1 o menos; `AllSearchersPromptTests`. |
| Worldly Tutor | Solo definición o script | Búsqueda registrada; sin prueba de resolución específica. |

### Resumen reproducible

| Estado | Cartas |
|---|---:|
| Efecto específico probado | 50 |
| Soporte genérico probado | 14 |
| Solo definición o script | 9 |
| Sin soporte identificado | 13 |
| Script externo solamente | 0 confirmadas |
| Total único | 86 |

No se encontró `Data/cache/card_scripts.json` en el checkout, así que los scripts locales/de Forge no se han usado para clasificar cartas. Una definición registrada no cuenta como efecto probado; el soporte genérico de tierras solo cubre jugar la tierra, no su texto impreso particular.

## Y’shtola — resultados de la ampliación específica

Selección de cartas de `Data/decks/neko waifu.txt` auditadas durante esta iteración; no es aún el inventario completo del mazo.

| Carta | Estado | Evidencia / alcance |
|---|---|---|
| Y’shtola, Night’s Blessed | Efecto específico probado | Drenaje por hechizos no criatura y robo al final del turno; `NewDeckCommanderMechanicsTests`. |
| Archaeomancer's Map | Efecto específico probado | ETB busca hasta dos Plains básicas a la mano; el landfall rival permite poner una tierra propia de la mano al campo; `DeckLibrarySearchTests`. |
| Demolition Field | Efecto específico probado | Destruye tierra no básica de oponente y ofrece búsqueda básica a ambos jugadores; `DeckLibrarySearchTests`. |
| Despark | Efecto específico probado | Exilia un permanente de MV 4 o más; `NewDeckCardCoverageTests` (P-21). |
| Liliana of the Dark Realms | Efecto específico probado | `+1` busca cualquier carta con subtipo Swamp; `DeckLibrarySearchTests`. Las habilidades `-3` y `-6` siguen pendientes. |
| Kambal, Consul of Allocation | Efecto específico probado | Dispara por hechizo no criatura lanzado por oponente, pierde y gana vidas; `NewDeckCommanderMechanicsTests`. |
| Lotho, Corrupt Shirriff | Efecto específico probado | Primer hechizo que lanza cada oponente en el turno crea Treasure y hace perder 1 vida; `NewDeckCommanderMechanicsTests`. |
| Narset, Parter of Veils | Efecto específico probado | El controlador limita a cada oponente a una carta robada por turno; probado desde el flujo central de robo en `NewDeckCommanderMechanicsTests`. |
| Psychosis Crawler | Efecto específico probado | Al robar su controlador, cada oponente pierde 1 vida; el cálculo estático de fuerza/resistencia no está cubierto por esta prueba. |
| Bolas’s Citadel | Sin soporte identificado | La habilidad de jugar desde la biblioteca y el pago de vidas no están implementados. |
| Torrential Gearhulk | Sin soporte identificado | El objetivo de instantáneo en cementerio y lanzarlo sin pagar coste no están implementados. |

## Rootha — resultados de la ampliación específica

Selección de cartas de `Data/decks/rootha_casino mage.txt` auditadas durante esta iteración; no es aún el inventario completo del mazo.

| Carta | Estado | Evidencia / alcance |
|---|---|---|
| Rootha, Mastering the Moment | Efecto específico probado | Crea un Elemental según el mayor valor de maná de instantáneo/conjuro lanzado; `NewDeckCommanderMechanicsTests`. |
| Veyran, Voice of Duality | Efecto específico probado | Duplica triggers que causa un instantáneo/conjuro propio; no duplica el trigger de Kambal por un hechizo de oponente; `NewDeckCommanderMechanicsTests`. |
| Storm-Kiln Artist | Efecto específico probado | Crea Treasure al lanzar/copiar instantáneos y conjuros; interacción de duplicación con Veyran probada. |
| Double Vision | Efecto específico probado | Copia el primer instantáneo/conjuro lanzado por su controlador cada turno; la copia dispara Storm-Kiln Artist. |
| Alania, Divergent Storm | Sin soporte identificado | Trigger de copia y decisión del oponente pendientes. |
| Arcane Bombardment | Sin soporte identificado | Exilio aleatorio, memoria de cartas y copias lanzables pendientes. |
| Lutri, the Spellchaser | Sin soporte identificado | Restricción de construcción y trigger de copia pendientes. |
| Brudiclad, Telchor Engineer | Sin soporte identificado | Creación y conversión masiva de tokens a copias pendientes. |
| Zaffai and the Tempests | Sin soporte identificado | No hay una regla específica identificada para esta carta del catálogo. |
| Magma Opus | Sin soporte identificado | Resolución de daño dividido, fichas, Treasure y robo pendiente. |
| Creative Technique | Sin soporte identificado | Resolución y elección de Demonstrate pendientes. |
| Aminatou’s Augury | Sin soporte identificado | Revelar cartas y lanzar hechizos desde la biblioteca pendiente. |
| Mnemonic Deluge | Sin soporte identificado | Selección y copias lanzables desde el cementerio pendientes. |
| Surge to Victory | Sin soporte identificado | Trigger de daño de combate y copias desde el exilio pendientes. |

## Station — cobertura específica en los mazos actuales

La habilidad base y las habilidades específicas de `Hearthhull, the Worldseed`, `U.S.S. Discovery, at Black Alert`, `U.S.S. Prometheus, Prototype`, `Evendo, Waking Haven` y `The Eternity Elevator` ya están registradas en `StationRules`. Se cierra la excepción de `Exploration Broodship` con permiso para lanzar un hechizo permanente propio desde el cementerio durante el turno de su controlador, sacrificando una tierra propia como coste adicional; la prueba cubre pago, resolución, límite de un uso por turno y las restricciones por tipo de carta/turno.

| Carta | Estado | Evidencia / alcance |
|---|---|---|
| Exploration Broodship | Efecto específico probado | Station y capas registradas; permiso desde el cementerio, sacrificio de tierra, restricción de turno/tipo y límite por turno; `StationAndGiftTests` y `TableSpellCastSpecialOptionsTests`. |

## Hallazgos del barrido de suites de efectos — línea base de nueve mazos

Se buscaron nombres de cartas de las nueve listas antiguas en las suites de pruebas y se inspeccionaron métodos coincidentes de `Effects`; no se revisaron exhaustivamente todos los nombres ni todos los archivos/carpetas del proyecto. Las categorías siguientes indican que hay evidencia ejecutada para una parte concreta de la carta; las limitaciones anotadas siguen pendientes y la etiqueta **no** significa que todo su texto esté completo. Las cartas ya listadas en la sección de Ygra no se duplican aquí.

| Mazo(s) | Carta | Estado | Evidencia y alcance comprobado |
|---|---|---|---|
| `Bello The bard.txt` | Asceticism | Efecto específico probado | Reduce el coste de `Herald of the Pantheon`, da Hexproof a criaturas y `{1}{G}` regenera criatura objetivo; `CardAuditAndPhyrexianTests`, `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Bello, Bard of the Brambles | Efecto específico probado | Anima artefacto/encantamiento con capas, da habilidades y roba al hacer daño de combate; `LayerAndDamageReplacementTests`. |
| `Bello The bard.txt` | Bramble Familiar // Fetch Quest | Efecto específico probado | Adventure muele, pone permanente en campo y permite lanzar criatura desde exilio; `{1}{G}, {T}`, descartar devuelve a mano; `PreparedAdventureRoomAndMorbidTests`, `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | City on Fire | Efecto específico probado | Modifica daño y permite pagar parte del coste con Convoke; `DamageReplacementAndPowerDoublerTests`, `EmblemsAndConvokeTests`. |
| `Bello The bard.txt` | Heartwood Crafter // Soul Tether | Efecto específico probado | Entrada preparada, activación de Soul Tether y creación de Heartwood; el resto de interacciones no está exhaustivamente probado; `PreparedAdventureRoomAndMorbidTests`. |
| `Bello The bard.txt` | Herald of the Pantheon | Efecto específico probado | Reduce el coste de encantamientos y dispara ganancia de vida; `CardAuditAndPhyrexianTests`. |
| `Bello The bard.txt` | Raging Ravine | Efecto específico probado | Se anima, ataca, obtiene contador +1/+1 y vuelve a ser tierra al acabar el turno; `StarStatsAndLandAnimationTests`. |
| `Bello The bard.txt` | Restless Ridgeline | Efecto específico probado | Se anima como Dinosaurio 3/4 hasta fin de turno; `StarStatsAndLandAnimationTests`. |
| `Bello The bard.txt` | Unnatural Growth | Efecto específico probado | Duplica fuerza/resistencia al comienzo de combate, incluido el turno rival; los aumentos expiran al final del turno; `DamageReplacementAndPowerDoublerTests`. |
| `Bello The bard.txt` | Warstorm Surge | Efecto específico probado | Una criatura propia entra y permite elegir jugador, criatura o planeswalker; el daño usa su fuerza al resolver y se atribuye a esa criatura, aplicando `Gratuitous Violence`. No incluye Battles; `BelloDeckCoverageTests` (P-21). |
| `Bello The bard.txt` | Woodwork Prodigy // Soul Tether | Efecto específico probado | Se prepara en el mantenimiento del controlador; la cara Soul Tether no se cubre en esa prueba; `PreparedAdventureRoomAndMorbidTests`. |
| `Bello The bard.txt`, `lord_windgrace.txt` | Gruul Turf | Efecto específico probado | ETB permite elegir la tierra a devolver e incluso devolverse a sí misma; maná/entrada girada no se verifican en esa prueba; `CardChoiceTriggerTests`. |
| `chunli.txt`, `neko waifu.txt` | Brainstorm | Efecto específico probado | Roba tres y permite elegir dos cartas para devolver a la biblioteca; `GroupOneCardChoiceTests`. |
| `chunli.txt` | Deekah, Fractal Theorist | Efecto específico probado | El trigger crea Fractal con fuerza/resistencia ligadas al valor de maná del hechizo; `RulingComplianceTests`. |
| `chunli.txt` | Dovin's Veto | Solo definición o script | Se prueba que rechaza hacer objetivo a un hechizo de criatura; su resolución y “no puede ser contrarrestado” no se comprueban; `RulingComplianceTests`. |
| `chunli.txt` | Faithful Mending | Efecto específico probado | Pruebas de ganancia de vida, elección de descartes y Flashback; el robo y todas las ramas no quedan cubiertos conjuntamente; `CardChoiceSpellsTests`, `MultiTargetAndCastOptionsBlockFourTests`. |
| `chunli.txt`, `neko waifu.txt` | Frantic Search | Efecto específico probado | Permite elegir las dos cartas descartadas; el robo y enderezar tierras no se verifican en esa prueba; `CardChoiceSpellsTests`. |
| `chunli.txt` | Gush | Efecto específico probado | Coste alternativo devuelve dos Islas propias a la mano antes de resolver; valida cantidad/filtro y roba dos cartas; `AlternativeSpellCostTests` (P-25). |
| `chunli.txt` | Zethi, Arcane Blademaster | Efecto específico probado | Multikicker limita la selección de instantáneos del cementerio, añade contadores Kick y conserva el valor al salir antes del ETB; `ZethiMultikickerTests`. |
| `Korvold.txt` | Abrupt Decay | Efecto específico probado | Restringe objetivo a MV ≤3, no puede ser contrarrestado y destruye el objetivo; `RulingComplianceTests`. |
| `Korvold.txt`, `Kuja.txt` | Ancient Tomb | Efecto específico probado | Produce `{C}{C}` y el autodaño se procesa con reemplazos; `RulingComplianceTests`, `DamageReplacementAndPowerDoublerTests`. |
| `Korvold.txt` | Animate Dead | Efecto específico probado | Reanima criatura y prueba el aura, modificación y sacrificio al salir; `AurasAndVehiclesBlockThreeTests`. |
| `Korvold.txt` | Assassin's Trophy | Efecto específico probado | Destruye permanente y permite al controlador buscar una básica que entra enderezada; `RulingComplianceTests`. |
| `Korvold.txt` | Beledros Witherbloom | Efecto específico probado | Paga 10 vidas para enderezar tierras; respeta el límite de una vez por turno; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Blood Crypt | Efecto específico probado | La fetchland la busca y la opción de pagar 2 vidas hace que entre enderezada; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Bloodstained Mire | Efecto específico probado | Paga vida, se sacrifica, filtra Swamp/Mountain y permite pagar la vida de la shockland; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Culling the Weak | Efecto específico probado | Se prueba el sacrificio como coste antes de la pila y que no se agrega maná si el hechizo es contrarrestado; no se verifica su resolución exitosa; `DiscardCostAndHandAbilitiesTests`. |
| `Korvold.txt`, `Kuja.txt` | Dark Ritual | Efecto específico probado | Añade `{B}{B}{B}`; `SpellEffectsAndTargetingTests`. |
| `Korvold.txt` | Demonic Tutor | Efecto específico probado | Búsqueda genérica a la mano, con selección obligatoria; `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Eldritch Evolution | Efecto específico probado | Sacrifica criatura, limita la búsqueda por MV y se exilia al resolver; `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Elvish Spirit Guide | Efecto específico probado | Habilidad desde la mano exilia la carta y agrega `{G}`; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Icetill Explorer | Efecto específico probado | Permite jugar una tierra del cementerio; `StaticAndReplacementCardsTests`. |
| `Korvold.txt` | Korvold, Fae-Cursed King | Efecto específico probado | ETB obliga a sacrificar otro permanente y el sacrificio dispara contador y robo; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Life from the Loam | Efecto específico probado | Permite elegir hasta tres tierras del cementerio para devolver a la mano; Dredge no está cubierto; `CardChoiceSpellsTests`. |
| `Korvold.txt` | Lotus Petal | Efecto específico probado | Se sacrifica y agrega el color elegido; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Mayhem Devil | Efecto específico probado | Sacrificar Treasure abre elección de objetivo y hace daño a la criatura elegida; `GroupThreeTargetChoiceTests`. |
| `Korvold.txt` | Nurturing Peatland | Efecto específico probado | Paga 1 vida para producir maná de color permitido; `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Orcish Lumberjack | Efecto específico probado | Solo acepta Forest y agrega `{R}{R}{G}`; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Reanimate | Efecto específico probado | Devuelve criatura de cementerio rival bajo control propio; el coste de vida no se valida en esa prueba; `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Six | Efecto específico probado | Permite Retrace de permanente no tierra descartando tierra; permisos de jugar tierras del cementerio también se comprueban; `MultiTargetAndCastOptionsBlockFourTests`, `StaticAndReplacementCardsTests`. |
| `Korvold.txt` | Sylvan Safekeeper | Efecto específico probado | Sacrifica tierra y da Shroud a criatura; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Underworld Breach | Efecto específico probado | Escape exige exiliar otras tres cartas y el hechizo se exilia incluso si es contrarrestado; `MultiTargetAndCastOptionsBlockFourTests`. |
| `Korvold.txt` | Unearth | Solo definición o script | Se valida objetivo propio criatura de MV ≤3; no se lanza ni resuelve la carta; `RulingComplianceTests`. |
| `Korvold.txt` | Vampiric Tutor | Efecto específico probado | Busca carta al tope y paga 2 vidas; `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Warren Soultrader | Efecto específico probado | Paga vida, sacrifica otra criatura y crea Treasure; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Wrenn and Seven | Efecto específico probado | Ultimate devuelve permanentes del cementerio y concede emblema sin tamaño máximo de mano; `EmblemsAndConvokeTests`. |
| `Korvold.txt` | Zuran Orb | Solo definición o script | La prueba solo confirma rechazo cuando no queda tierra que sacrificar; no activa la habilidad con éxito; `CardAuditAndPhyrexianTests`. |
| `Kuja.txt` | Cornered by Black Mages | Efecto específico probado | El oponente elige criatura a sacrificar, se crea Wizard y se resuelve sin prompt si solo hay una criatura; `CardChoiceSpellsTests`. |
| `Kuja.txt` | Infernal Plunge | Efecto específico probado | Sacrifica criatura como coste adicional antes de la pila y agrega `{R}{R}{R}` al resolver; `DiscardCostAndHandAbilitiesTests`. |
| `Kuja.txt` | Insatiable Avarice | Efecto específico probado | Prueba Spree con tutor y pérdida de 3 vidas; la rama de robar tres no se verifica ahí; `MultiTargetAndCastOptionsBlockFourTests`. |
| `Kuja.txt` | Lethal Scheme | Efecto específico probado | Con Convoke destruye planeswalker y genera dos elecciones de Connive; `EmblemsAndConvokeTests`. |
| `Kuja.txt` | Light Up the Stage | Efecto específico probado | Se valida Spectacle y se exilian dos cartas con permiso jugable; `MultiTargetAndCastOptionsBlockFourTests`. |
| `Kuja.txt` | Lightning Bolt | Efecto específico probado | Resuelve 3 puntos a criatura/jugador; pruebas adicionales comprueban cómo interactúa con modificadores de daño; `DamageReplacementAndPowerDoublerTests`, `GroupTwoRulingFixesTests`. |
| `Kuja.txt` | Valakut Awakening | Efecto específico probado | Permite elegir cartas para poner al fondo y roba esa cantidad más una; cara tierra no cubierta; `GroupOneCardChoiceTests`. |
| `lord_windgrace.txt` | Blasphemous Act | Efecto específico probado | Reducción de coste por criaturas y resolución que mata criaturas, generando triggers APNAP; `ActivatedAbilitiesAndTriggersTests`. |
| `lord_windgrace.txt` | Cabaretti Courtyard | Efecto específico probado | Sacrifica al entrar, busca básica y gana 1 vida; `CardAuditAndPhyrexianTests`. |
| `lord_windgrace.txt` | Cultivate | Efecto específico probado | Busca dos básicas: una al campo girada y otra a la mano; `SpellEffectsAndTargetingTests`. |
| `lord_windgrace.txt` | The Gitrog Monster | Efecto específico probado | Upkeep fuerza elección de tierra a sacrificar o sacrifica al propio Gitrog; `CardChoiceCommanderTests`. |
| `lord_windgrace.txt` | Golgari Rot Farm | Efecto específico probado | Pruebas cubren devolver una tierra al entrar y producir `{B}{G}`; `CardChoiceTriggerTests`, `RulingComplianceTests`. |
| `lord_windgrace.txt` | Harrow | Efecto específico probado | Coste adicional de sacrificar tierra y búsqueda de dos básicas enderezadas; `ActivatedAbilitiesAndTriggersTests`, `RulingComplianceTests`. |
| `lord_windgrace.txt` | Lord Windgrace | Efecto específico probado | `+2` descarta y roba según tipo; `-3` recupera hasta dos tierras; `CardChoiceTriggerTests`, `ActivatedAbilitiesAndTriggersTests`. |
| `lord_windgrace.txt` | Mightform Harmonizer | Efecto específico probado | Landfall permite elegir criatura propia y duplicar su fuerza; `DamageReplacementAndPowerDoublerTests`. |
| `lord_windgrace.txt` | Nissa, Vastwood Seer // Nissa, Sage Animist | Efecto específico probado | ETB, transformación por Landfall y habilidad de la cara trasera; `DoubleFacedAndTokenTests`, `GroupOneCardChoiceTests`. |
| `lord_windgrace.txt` | Nissa, Vital Force | Efecto específico probado | Animación de tierra con `+1`, recuperación de permanente con `-3` y emblema Landfall con `-6`; `StarStatsAndLandAnimationTests`, `CardChoiceCommanderTests`, `EmblemsAndConvokeTests`. |
| `lord_windgrace.txt` | Omnath, Locus of Rage | Efecto específico probado | Trigger de Elemental muerto abre elección de objetivo válida y hace daño; creación de Elementales no cubierta ahí; `GroupThreeTargetChoiceTests`. |
| `lord_windgrace.txt` | Pest Infestation | Efecto específico probado | Con `{X}=2` destruye dos objetivos y crea cuatro Pest; `MultiTargetAndCastOptionsBlockFourTests`. |
| `lord_windgrace.txt` | Planar Engineering | Efecto específico probado | Permite sacrificar dos tierras elegidas y crea búsqueda; la selección de cartas buscadas no se resuelve en esa prueba; `CardChoiceContinuationTests`. |
| `lord_windgrace.txt` | Planetary Annihilation | Efecto específico probado | Se prueba la decisión de mover el comandante muerto a Command Zone; no toda la resolución del hechizo; `DeckCardsBlockTwoTests`. |
| `lord_windgrace.txt` | Rakdos Carnarium | Efecto específico probado | ETB permite elegir una tierra a devolver; no comprueba su producción de maná; `CardChoiceTriggerTests`. |
| `lord_windgrace.txt` | Roiling Regrowth | Efecto específico probado | Sacrifica tierra y busca hasta dos básicas giradas, incluso si no controla tierras; `CardChoiceContinuationTests`. |
| `lord_windgrace.txt` | Scapeshift | Efecto específico probado | Permite elegir y sacrificar tierras y ajusta el máximo de búsqueda; la elección de las tierras buscadas queda pendiente; `GroupOneCardChoiceTests`. |
| `lord_windgrace.txt` | Scute Swarm | Efecto específico probado | Landfall crea Insecto antes de seis tierras y duplica Scute Swarm desde seis; `GroupTwoRulingFixesTests`. |
| `lord_windgrace.txt` | Soul of Windgrace | Efecto específico probado | Se prueba devolver tierra de cementerio y una habilidad que descarta tierra/gana vidas; no cubre todas sus habilidades; `GroupOneCardChoiceTests`, `DiscardCostAndHandAbilitiesTests`. |
| `lord_windgrace.txt` | Valakut, the Molten Pinnacle | Efecto específico probado | Con seis Mountains permite elegir criatura objetivo o declinar el trigger; `GroupThreeTargetChoiceTests`. |
| `lord_windgrace.txt` | Vesuva | Efecto específico probado | Entra girada como copia de tierra válida y recupera su identidad al salir; `StaticAndReplacementCardsTests`. |
| `lord_windgrace.txt` | Worldsoul's Rage | Efecto específico probado | `{X}` daña jugador y permite elegir tierras de mano/cementerio para poner en el campo; `CardChoiceSpellsTests`. |
| `polilla.txt` | Anger of the Gods | Efecto específico probado | Daño global de 3 y reemplazo de muerte por exilio en el turno; `RulingComplianceTests`. |
| `polilla.txt`, `Kuja.txt` | Bedevil | Solo definición o script | Solo se valida la legalidad por tipo de objetivo, incluida una criatura animada; no se resuelve el hechizo; `GroupTwoRulingFixesTests`. |
| `polilla.txt` | Chandra, Awakened Inferno | Efecto específico probado | Emblema de daño en Upkeep, `-3` y `-X` con exilio; `EmblemsAndConvokeTests`. |
| `polilla.txt` | Dismember | Efecto específico probado | Paga maná Phyrexiano con vidas y resuelve `-5/-5`; `CardAuditAndPhyrexianTests`. |
| `polilla.txt` | Spiked Corridor // Torture Pit | Efecto específico probado | Desbloquea puertas, crea Devils y añade 2 al daño no-combate a oponente; `PreparedAdventureRoomAndMorbidTests`. |
| `polilla.txt` | Valgavoth, Harrower of Souls | Efecto específico probado | Una vez por turno rival, daño al oponente dispara contador y robo; `ActivatedAbilitiesAndTriggersTests`. |
| `neko waifu.txt` | Snuff Out | Efecto específico probado | Coste alternativo paga cuatro vidas si controlas un Swamp; prueba el rechazo por falta de Swamp y por restricción de vida, y destruye solo criatura no negra de un oponente; `AlternativeSpellCostTests` (P-25). |
| `Aminatou_control_B3.txt` | Mindbreak Trap | Efecto específico probado | Coste alternativo gratis si un mismo oponente lanzó al menos tres hechizos este turno; exilia un hechizo objetivo. Cobertura parcial: el texto permite hasta cuatro objetivos y el motor/UI solo implementan uno; `AlternativeConditionalCostTests` (P-25). |
| `Aminatou_control_B3.txt` | Necromancy | Efecto específico probado | El objetivo se elige al resolver el disparador ETB, la criatura vuelve bajo tu control y queda anexada; permite lanzarla como si tuviera flash y si se lanzó fuera de una ventana de conjuro se sacrifica al siguiente cleanup. Se prueba además sacrificar la criatura al salir Necromancy; no se cubren todas las interacciones con objetivos que cambian de zona/control; `NewDeckCardCoverageTests` (P-21). |
| `Multiverse_Reforged.txt` | Farewell | Efecto específico probado | Permite elegir uno o más modos y exilia artefactos, criaturas, encantamientos y/o todos los cementerios; prueba modos combinados, cada cementerio y que las categorías no elegidas permanecen. `NewDeckSweepSpellTests` (P-21). |
| `Multiverse_Reforged.txt` | Vandalblast | Efecto específico probado | El modo normal destruye un artefacto de oponente; Overload destruye artefactos de oponentes y deja intactos los propios y no artefactos. `NewDeckSweepSpellTests` (P-21). |
| `Multiverse_Reforged.txt`, `prosper.txt` | Toxic Deluge | Efecto específico probado | Se elige X, se paga X vidas como coste adicional y todas las criaturas reciben `-X/-X` hasta el final del turno; se comprueba vida insuficiente, varios controladores y una criatura que sobrevive. `NewDeckSweepSpellTests` (P-21). |
| `Bello The bard.txt` | Talisman of Impulse | Efecto específico probado | `{T}` añade `{C}` gratis o `{R}`/`{G}` con 1 daño al controlador; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `Kuja.txt`, `Multiverse_Reforged.txt` | Worn Powerstone | Efecto específico probado | Entra girado y al enderezarse genera `{C}{C}`; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `lord_windgrace.txt` | Amulet of Vigor | Efecto específico probado | Endereza permanentes propios que entran girados; `MultiDeckStapleTriggersTests` (P-21). |
| `lord_windgrace.txt` | Horn of Greed | Efecto específico probado | Hace robar 1 carta solo al jugar una tierra (no con ramp); `MultiDeckStapleTriggersTests` (P-21). |
| `neko waifu.txt` | Anguished Unmaking | Efecto específico probado | Exilia permanente no tierra objetivo y resta 3 vidas al lanzador; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt`, `Aminatou_control_B3.txt`, `Multiverse_Reforged.txt` | Authority of the Consuls | Efecto específico probado | Criaturas rivales entran giradas y disparan ganancia de 1 vida; `MultiDeckStapleTriggersTests` (P-21). |
| `neko waifu.txt` | Baleful Strix | Efecto específico probado | ETB roba 1 carta; `MultiDeckStapleTriggersTests` (P-21). |
| `neko waifu.txt`, `Multiverse_Reforged.txt` | Chromatic Lantern | Efecto específico probado | Concede a tierras propias generar cualquier color de maná; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `neko waifu.txt` | Cleansing Nova | Efecto específico probado | Modal: destruye criaturas o destruye artefactos y encantamientos; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Cut a Deal | Efecto específico probado | Cada oponente roba 1 y el lanzador roba 1 por cada oponente que robó; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Decanter of Endless Water | Efecto específico probado | Elimina el límite máximo de mano y genera cualquier color; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `neko waifu.txt` | Essence Scatter | Efecto específico probado | Contrarresta hechizo de criatura y rechaza hechizos no criatura; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Final Judgment | Efecto específico probado | Exilia todas las criaturas en mesa; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Hermes, Overseer of Elpis | Efecto específico probado | Crea ficha Bird 1/1 flying/vigilance al lanzar no criatura y dispara Scry 2 al atacar con Birds; `MultiDeckStapleTriggersTests` (P-21). |
| `neko waifu.txt` | Mortify | Efecto específico probado | Destruye criatura o encantamiento y rechaza artefactos; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Overkill | Efecto específico probado | Aplica `-0/-9999` hasta fin de turno, eliminando incluso Indestructible por SBA; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Sinister Sabotage | Efecto específico probado | Contrarresta hechizo objetivo y dispara Surveil 1; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt`, `Multiverse_Reforged.txt` | Talisman of Dominance | Efecto específico probado | `{T}` añade `{C}` gratis o `{U}`/`{B}` con 1 daño al controlador; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `neko waifu.txt`, `Multiverse_Reforged.txt` | Talisman of Hierarchy | Efecto específico probado | `{T}` añade `{C}` gratis o `{W}`/`{B}` con 1 daño al controlador; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `neko waifu.txt`, `Multiverse_Reforged.txt` | Talisman of Progress | Efecto específico probado | `{T}` añade `{C}` gratis o `{W}`/`{U}` con 1 daño al controlador; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `neko waifu.txt` | Unsummon | Efecto específico probado | Devuelve criatura objetivo a la mano de su dueño; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Utter End | Efecto específico probado | Exilia permanente no tierra objetivo; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Vindicate | Efecto específico probado | Destruye cualquier permanente objetivo, incluidas tierras; `MultiDeckStapleSpellsTests` (P-21). |
| `neko waifu.txt` | Void Rend | Efecto específico probado | No puede ser contrarrestado y destruye permanente no tierra objetivo; `MultiDeckStapleSpellsTests` (P-21). |
| `polilla.txt` | Blood Seeker | Efecto específico probado | Criatura rival que entra hace perder 1 vida a ese oponente; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Kederekt Parasite | Efecto específico probado | Oponente que roba recibe 1 daño si controlas un permanente rojo; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Manabarbs | Efecto específico probado | Girar tierra para maná hace 1 daño a su controlador; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Morbid Opportunist | Efecto específico probado | Roba 1 carta al morir otra criatura, limitado a una vez por turno; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Nightshade Harvester | Efecto específico probado | Tierra rival que entra resta 1 vida y agrega contador `+1/+1`; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Razorkin Needlehead | Efecto específico probado | First strike solo en turno propio y 1 daño a oponente al robar; `MultiDeckStapleTriggersTests` (P-21). |
| `polilla.txt` | Underworld Dreams | Efecto específico probado | Oponente que roba recibe 1 daño; `MultiDeckStapleTriggersTests` (P-21). |
| `rootha_casino mage.txt` | Big Score | Efecto específico probado | Coste adicional de descartar carta; roba 2 y crea 2 Treasures; `MultiDeckStapleSpellsTests` (P-21). |
| `rootha_casino mage.txt` | Brass's Bounty | Efecto específico probado | Crea 1 Treasure por cada tierra controlada; `MultiDeckStapleSpellsTests` (P-21). |
| `rootha_casino mage.txt` | Prismari Pianist | Efecto específico probado | Crea 1 Elemental 1/1 (o 3 si MV ≥ 5) al lanzar instantáneo o conjuro; `MultiDeckStapleTriggersTests` (P-21). |
| `rootha_casino mage.txt` | Stormcatch Mentor | Efecto específico probado | Reduce `{1}` el coste de instantáneos y conjuros propios; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `rootha_casino mage.txt`, `Multiverse_Reforged.txt` | Talisman of Creativity | Efecto específico probado | `{T}` añade `{C}` gratis o `{U}`/`{R}` con 1 daño al controlador; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| `rootha_casino mage.txt` | Wisdom of Ages | Efecto específico probado | Devuelve instantáneos y conjuros del cementerio a la mano, elimina límite de mano y se exilia; `MultiDeckStapleSpellsTests` (P-21). |
| `Bello The bard.txt` | Beast Within | Efecto específico probado | Destruye permanente objetivo y su controlador crea ficha Beast 3/3 verde; `SpellEffectsAndTargetingTests`. |
| `Bello The bard.txt` | Berserkers' Onslaught | Efecto específico probado | Concede Double Strike a criaturas atacantes que controlas en capas; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Bolt Bend | Efecto específico probado | Reduce coste `{3}` con criatura de fuerza 4+ y cambia objetivo único en pila; `StackManipulationAndCopyTests`. |
| `Bello The bard.txt` | Chaos Warp | Efecto específico probado | Baraja permanente objetivo en la biblioteca de su dueño y pone permanente revelado en campo; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Cinder Glade | Efecto específico probado | Entra girada salvo 2+ tierras básicas y añade `{R}` o `{G}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Coati Scavenger | Efecto específico probado | Descend 4 al entrar devuelve permanente propio del cementerio a la mano; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Copperline Gorge | Efecto específico probado | Entra girada salvo 2 o menos otras tierras y añade `{R}` o `{G}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Earthrumbler | Efecto específico probado | Exilia artefacto o criatura del cementerio propio como coste para animarse 7/6 hasta fin de turno (+ Crew 3); `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Esika's Chariot | Efecto específico probado | ETB crea dos Cats 2/2 verdes; ataque copia ficha controlada objetivo (+ Crew 4); `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Farseek | Efecto específico probado | Busca Plains/Island/Swamp/Mountain al campo girada; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Foundry Inspector | Efecto específico probado | Reduce `{1}` el coste de hechizos de artefacto propios; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Game Trail | Efecto específico probado | Entra enderezada revelando Mountain/Forest en mano o girada sin ello; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Garruk's Uprising | Efecto específico probado | Concede Trample y roba al entrar criatura propia de fuerza 4+; `DeckCardsBlockTwoTests`, `GroupTwoRulingFixesTests`. |
| `Bello The bard.txt` | Giggling Skitterspike | Efecto específico probado | Indestructible, Monstrosity 5 (`{5}`) y daño igual a su fuerza a cada oponente al atacar, bloquear o ser objetivo; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Gilded Lotus | Efecto específico probado | `{T}` añade tres manás de cualquier color elegido y rechaza incoloro; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Glorious Sunrise | Efecto específico probado | Inicio de combate en tu turno elige entre los 4 modos (+1/+1 Trample, tierra `{G}{G}{G}`, robo si fuerza 3+, +3 vidas); `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Gratuitous Violence | Efecto específico probado | Duplica daño de criaturas que controlas; `BelloDeckCoverageTests`, `DamageReplacementAndPowerDoublerTests`. |
| `Bello The bard.txt` | Hoard Hauler | Efecto específico probado | Daño de combate a jugador crea Treasures por cada artefacto que controla (+ Crew 3); `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Jhoira's Familiar | Efecto específico probado | Reduce `{1}` el coste de hechizos históricos propios; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Karplusan Forest | Efecto específico probado | `{T}` añade `{C}` sin daño o `{R}`/`{G}` con 1 daño al controlador; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Keen-Eyed Curator | Efecto específico probado | `{1}` exilia carta de cementerio; con 4+ tipos exiliados obtiene `+4/+4` y Trample; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Kindred Charge | Efecto específico probado | Elige tipo de criatura, crea copias con Haste y las exilia al comienzo del siguiente End Step; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Konstrari Improviser // Soul Tether | Efecto específico probado | Entra preparado y Soul Tether desprepara creando ficha Heartwood; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Mosswort Bridge | Efecto específico probado | Hideaway 4 y lanzamiento gratis con fuerza total 10+; `PlayFromExileBlockTwoTests`. |
| `Bello The bard.txt` | Mountain | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná `{R}`. |
| `Bello The bard.txt` | Muerra, Trash Tactician | Efecto específico probado | Main 1 añade `{R}` o `{G}` por cada Raccoon; Expend 4 gana 3 vidas; Expend 8 exilia top 2 jugables hasta próximo fin de turno; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | N'Yami-Class Mother Ship | Efecto específico probado | Daño de combate pone permanente del tope en campo o no-permanente en mano; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Nature's Lore | Efecto específico probado | Busca carta Forest y la pone al campo enderezada; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Nautiloid Ship | Efecto específico probado | ETB exilia cementerio objetivo vinculado; daño de combate permite poner criatura exiliada al campo bajo tu control; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Overlord of the Boilerbilges | Efecto específico probado | Impending 4 (`{2}{R}{R}`) entra como encantamiento con 4 contadores Time (animable por Bello), quita 1 en End Step y hace 4 de daño al entrar/atacar; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Overprotect | Efecto específico probado | Da `+3/+3`, Trample, Hexproof e Indestructible hasta fin de turno; `StackManipulationAndCopyTests`. |
| `Bello The bard.txt` | Peerless Recycling | Efecto específico probado | Devuelve 1 permanente (o 2 con Gift) del cementerio a la mano; `StationAndGiftTests`. |
| `Bello The bard.txt` | Prosperous Bandit | Efecto específico probado | Offspring `{1}` crea ficha copia 1/1; daño de combate crea Treasures girados; `CombatTriggersAndTrampleTests`, `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Rampant Growth | Efecto específico probado | Busca tierra básica al campo girada; `TutorsAndLandsRulingTests`. |
| `Bello The bard.txt` | Reliquary Tower | Efecto específico probado | Elimina tamaño máximo de mano en Cleanup; `TurnAndSbaBlockTwoTests`. |
| `Bello The bard.txt` | Rockfall Vale | Efecto específico probado | Entra girada salvo 2+ otras tierras y añade `{R}` o `{G}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Rootbound Crag | Efecto específico probado | Entra girada salvo Mountain o Forest controlado; `TutorsAndLandsRulingTests`. |
| `Bello The bard.txt` | Scrapshooter | Efecto específico probado | Gift a card y ETB destruye artefacto o encantamiento rival; `StationAndGiftTests`. |
| `Bello The bard.txt` | Sheltered Thicket | Efecto específico probado | Entra girada, subtipos Mountain/Forest y Cycling `{2}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Sight of the Scalelords | Efecto específico probado | Inicio de combate en tu turno da `+2/+2` y Vigilance a criaturas con resistencia 4+; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Skitterbeam Battalion | Efecto específico probado | Prototype `{3}{R}{R}` 2/2 rojo y ETB si fue lanzado crea 2 fichas copia; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Skysovereign, Consul Flagship | Efecto específico probado | Crew 3 y ETB/ataque hace 3 daño a criatura o planeswalker rival; `AurasAndVehiclesBlockThreeTests`, `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Stomping Ground | Efecto específico probado | Shockland Mountain/Forest con pago opcional de 2 vidas; `SpellEffectsAndTargetingTests`, `TutorsAndLandsRulingTests`. |
| `Bello The bard.txt` | Street Riot | Efecto específico probado | Durante tu turno tus criaturas ganan `+1/+0` y Trample; `LayerAndDamageReplacementTests`. |
| `Bello The bard.txt` | Sylvan Library | Efecto específico probado | Paso de robo ofrece robar 2 adicionales y devolver 0–2 cartas robadas este turno pagando 4 vidas por cada una conservada; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Take Out the Trash | Efecto específico probado | Hace 3 daño a criatura o planeswalker (rechaza jugador) y con Raccoon ofrece descarte opcional para robar 1; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Teapot Slinger | Efecto específico probado | Expend 4 hace 2 de daño a cada oponente; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Temple of Abandon | Efecto específico probado | Entra girada y ETB dispara Scry 1; `SpellEffectsAndTargetingTests`. |
| `Bello The bard.txt` | The Eternity Elevator | Efecto específico probado | Station 20+ añade X maná de un color igual a contadores Charge; `StationAndGiftTests`. |
| `Bello The bard.txt` | The Regalia | Efecto específico probado | Al atacar revela del tope hasta tierra, la pone al campo girada y envía el resto al fondo; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Thickest in the Thicket | Efecto específico probado | ETB añade contadores `+1/+1` iguales a la fuerza objetivo; End Step roba 2 si controlas la mayor fuerza; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Thornspire Verge | Efecto específico probado | `{T}` añade `{R}`, o `{G}` si controlas Mountain o Forest; `TutorsAndLandsRulingTests`. |
| `Bello The bard.txt` | Thran Dynamo | Efecto específico probado | `{T}` añade `{C}{C}{C}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | Tibalt's Trickery | Efecto específico probado | Contrarresta hechizo, muele 1–3, exilia hasta no-tierra con otro nombre con permiso gratis y envía resto al fondo; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Trailtracker Scout | Efecto específico probado | `{T}` añade cualquier color; Expend 8 devuelve hasta 1 permanente propio del cementerio a la mano; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Tranquil Thicket | Efecto específico probado | Entra girada, añade `{G}` y Cycling `{G}`; `BelloManaAndLandsTests` (P-21). |
| `Bello The bard.txt` | U.S.S. Discovery, at Black Alert | Efecto específico probado | ETB/ataque Discover 5 y Station 6+ Flying; `StationAndGiftTests`. |
| `Bello The bard.txt` | U.S.S. Prometheus, Prototype | Efecto específico probado | Station 4+ criatura Flying y 8+ Multivector Assault Mode; `StationAndGiftTests`. |
| `Bello The bard.txt` | Utopia Sprawl | Efecto específico probado | Encanta Forest y suma maná adicional al girarlo; `AurasAndVehiclesBlockThreeTests`. |
| `Bello The bard.txt` | Vibranium Mining Mech | Efecto específico probado | ETB/ataque crea ficha Vibranium girada indestructible (maná `{C}` solo artefactos) y `{2}` da `+1/+0`; `BelloVehiclesEnchantmentsAndSpellsTests` (P-21). |
| `Bello The bard.txt` | Wandertale Mentor | Efecto específico probado | `{T}` añade `{R}` o `{G}` y Expend 4 pone contador `+1/+1`; `BelloCreaturesAndExpendTests` (P-21). |
| `Bello The bard.txt` | Wear Down | Efecto específico probado | Destruye 1 artefacto/encantamiento o 2 con Gift; `StationAndGiftTests`. |
| `Bello The bard.txt` | Weatherlight | Efecto específico probado | Daño de combate busca carta histórica en top 5; `AllSearchersPromptTests`. |

## Inventario de los nueve mazos

El test `YgraDeckCoverageMatrixTests` parsea las cantidades con o sin `x`, elimina los sufijos de edición/coleccionista y deduplica por nombre sin distinguir mayúsculas. Para clasificar los nombres aún no listados individualmente, aplica una regla conservadora y reproducible: las filas de evidencia explícita mantienen su categoría; una coincidencia literal del nombre en el código de `MtgEngine.Core` (excluidos `bin`, `obj` y `Testing`) queda como **Solo definición o script** (no demuestra resolución ni prueba); sin fila ni coincidencia, queda como **Sin soporte identificado**. El test no considera un nombre mencionado en una prueba como cobertura si no hay una fila con evidencia revisada.

La línea base reproducible es de **671 nombres distintos en la unión** y **793 entradas únicas sumadas entre listas**. Los conteos de categorías por lista (las listas se solapan) son:

| Archivo del mazo | Cartas únicas | Efecto específico probado | Soporte genérico probado | Solo definición o script | Sin soporte identificado |
|---|---:|---:|---:|---:|---:|
| `Bello The bard.txt` | 85 | 83 | 2 | 0 | 0 |
| `chunli.txt` | 88 | 10 | 0 | 57 | 21 |
| `Korvold.txt` | 97 | 39 | 2 | 35 | 21 |
| `Kuja.txt` | 79 | 17 | 2 | 47 | 13 |
| `lord_windgrace.txt` | 91 | 35 | 4 | 38 | 14 |
| `neko waifu.txt` | 92 | 37 | 1 | 15 | 39 |
| `polilla.txt` | 88 | 20 | 2 | 48 | 18 |
| `rootha_casino mage.txt` | 87 | 16 | 1 | 7 | 63 |
| `ygra_beatdown.txt` | 86 | 50 | 14 | 9 | 13 |
| Unión de los nueve catálogos | 671 | 242 | 15 | 224 | 190 |

La unión clasifica cada nombre una sola vez; los subtotales por mazo cuentan las apariciones únicas de cada carta en cada lista. Las lecturas focalizadas previas y P-21 acreditan `Culling the Weak`, `Infernal Plunge`, `Lightning Bolt`, `Prosperous Innkeeper`, `Warstorm Surge` y el lote Ygra (Food, maná dinámico de criaturas y Foods, `Heroic Intervention`, `Culling Ritual` y otras cartas). La línea base reproducible queda en `133/15/257/266`; no es cobertura funcional completa ni porcentaje de cartas terminadas: la coincidencia literal identifica una referencia en código, no el alcance de su comportamiento. La verificación exhaustiva de efectos sigue requiriendo pruebas de resolución por carta. Scripts externos/de Forge se consideran aparte; no hay `Data/cache/card_scripts.json` versionado en este checkout. **No se calcula un porcentaje global de cobertura funcional.**

## Aminatou y Multiverse Reforged — clasificación P-21

Se buscaron las 197 entradas únicas sumadas entre ambos catálogos en `MtgEngine.Tests/**` y `MtgEngine.Core/**`, y se inspeccionaron las coincidencias que podían probar comportamiento. Una mención en parser/importación/validación no cuenta como prueba del efecto. **Soporte genérico probado** cubre únicamente el flujo general de jugar una tierra; no confirma su texto impreso. **Solo definición o script** identifica una referencia/registro sin prueba directa del efecto. **Sin soporte identificado** es un resultado conservador de esta búsqueda, no una afirmación de ausencia funcional.

Los dos mazos tienen 97 y 100 nombres únicos, respectivamente; comparten 30 y forman una unión de 167 nombres. Los resultados se mantienen separados de la matriz histórica de nueve mazos; `YgraDeckCoverageMatrixTests` comprueba la clasificación y sus conteos.

| Archivo | Nombres únicos |
|---|---:|
| `Aminatou_control_B3.txt` | 97 |
| `Multiverse_Reforged.txt` | 100 |

### `Aminatou_control_B3.txt` — 97 nombres únicos

| Estado | Cantidad | Cartas |
|---|---:|---|
| Efecto específico probado | 39 | `Aminatou, the Fateshifter`; `Animate Dead`; `Authority of the Consuls`; `Blind Obedience`; `Buried Alive`; `Command Tower`; `Consecrated Sphinx`; `Dance of the Dead`; `Dark Ritual`; `Deadly Rollick`; `Demonic Tutor`; `Despark`; `Entomb`; `Erode`; `Exotic Orchard`; `Faerie Mastermind`; `Flare of Denial`; `Fracture`; `Force of Despair`; `Force of Negation`; `Force of Will`; `Grand Abolisher`; `Gray Merchant of Asphodel`; `Living Death`; `Massacre Wurm`; `Mental Misstep`; `Mindbreak Trap`; `Necromancy`; `Path to Exile`; `Peregrine Drake`; `Persist`; `Reanimate`; `Sevinne's Reclamation`; `Snuff Out`; `Stitch Together`; `Swan Song`; `Swords to Plowshares`; `Vanquish the Horde`; `Victimize` |
| Soporte genérico probado | 22 | `Adarkar Wastes`; `Caves of Koilos`; `Fetid Heath`; `Gleaming Bastion`; `Godless Shrine`; `Grand Coliseum`; `Hallowed Fountain`; `Hidden Lair`; `Island`; `Meticulous Archive`; `Plains`; `Raffine's Tower`; `Reflecting Pool`; `Sea of Clouds`; `Shadowy Backstreet`; `Starting Town`; `Sunken Ruins`; `Swamp`; `Undercity Sewers`; `Underground River`; `Vault of Champions`; `Watery Grave` |
| Solo definición o script | 4 | `Flooded Strand`; `Marsh Flats`; `Mystic Gate`; `Polluted Delta` |
| Sin soporte identificado | 32 | `Abhorrent Oculus`; `Airbender Ascension`; `Angel of the Ruins`; `Angel's Grace`; `Arcane Signet`; `Archaeomancer`; `Aven Mindcensor`; `Blasphemous Edict`; `Eldrazi Displacer`; `Elesh Norn, Mother of Machines`; `Fellwar Stone`; `Into the Flood Maw`; `Jin-Gitaxias, Core Augur`; `Malcolm, Alluring Scoundrel`; `Mana Drain`; `Nezahal, Primal Tide`; `Nowhere to Run`; `Orim's Chant`; `Overlord of the Floodpits`; `Pact of Negation`; `Phial of Galadriel`; `Psychic Frog`; `Pull from Eternity`; `Raffine, Scheming Seer`; `Sister Hospitaller`; `Sol Ring`; `Stifle`; `Summon: Bahamut`; `Tale's End`; `Trickbind`; `Venser, Shaper Savant`; `Voice of Victory` |

### `Multiverse_Reforged.txt` — 100 nombres únicos

| Estado | Cantidad | Cartas |
|---|---:|---|
| Efecto específico probado | 49 | `Ajani Unrelenting`; `Aminatou, the Fateshifter`; `All Will Be One`; `Arid Mesa`; `Authority of the Consuls`; `Blasphemous Act`; `Blind Obedience`; `Blood Crypt`; `Bloodstained Mire`; `Chandra, Torch of Defiance`; `Chromatic Lantern`; `Command Tower`; `Commodore Guff`; `Dack Fayden`; `Dark Ritual`; `Deadly Rollick`; `Elspeth, Storm Slayer`; `Exotic Orchard`; `Farewell`; `Jace, Multiverse Architect`; `Jace, Reality Sculptor`; `Jace, the Mind Sculptor`; `Karn, the Great Creator`; `Kaya the Inexorable`; `Loyal Tutor`; `Nicol Bolas, Dragon-God`; `Nicol Bolas, Planeswalker`; `Oath of Gideon`; `Path to Exile`; `Return to the Light Realms`; `Swords to Plowshares`; `Talisman of Conviction`; `Talisman of Creativity`; `Talisman of Dominance`; `Talisman of Hierarchy`; `Talisman of Progress`; `Teferi, Temporal Archmage`; `The Eternal Wanderer`; `The Theorist, Jace Beleren`; `Toxic Deluge`; `Ugin, Eye of the Storms`; `Ugin, the Ineffable`; `Ugin, the Spirit Dragon`; `Vampiric Tutor`; `Vandalblast`; `Vanquish the Horde`; `Vraska, Betrayal's Sting`; `Will Kenrith`; `Worn Powerstone` |
| Soporte genérico probado | 24 | `Cascade Bluffs`; `Clifftop Retreat`; `Dragonskull Summit`; `Drowned Catacomb`; `Fetid Heath`; `Glacial Fortress`; `Godless Shrine`; `Great Hall of the Citadel`; `Hallowed Fountain`; `Interplanar Beacon`; `Island`; `Isolated Chapel`; `Mountain`; `Plains`; `Plaza of Heroes`; `Reflecting Pool`; `Rugged Prairie`; `Sacred Foundry`; `Spire of Industry`; `Steam Vents`; `Sulfur Falls`; `Sunken Ruins`; `Swamp`; `Watery Grave` |
| Solo definición o script | 6 | `Flooded Strand`; `Graven Cairns`; `Marsh Flats`; `Mystic Gate`; `Polluted Delta`; `Scalding Tarn` |
| Sin soporte identificado | 21 | `Arcane Signet`; `As Foretold`; `Astral Cornucopia`; `Blasphemous Edict`; `Fellwar Stone`; `Gideon's Memorial`; `Ichormoon Gauntlet`; `Improvisation Capstone`; `Mana Drain`; `Oath of Teferi`; `One with the Multiverse`; `Phial of Galadriel`; `Restoration Seminar`; `Sol Ring`; `Tale's End`; `Talisman of Indulgence`; `The Elderspell`; `The Meathook Massacre`; `Way of the Mentor`; `Way of the Necromancer`; `Way of the Pyromancer` |

Los efectos específicos se basan en estas pruebas revisadas: `NewDeckCardCoverageTests` (ocho cartas P-21) y `NewDeckMissingEffectsTests` (cuatro cartas P-21); `AurasAndVehiclesBlockThreeTests` (`Animate Dead`); `SpellEffectsAndTargetingTests` (`Dark Ritual`, `Swords to Plowshares`); `TutorsAndLandsRulingTests` (`Demonic Tutor`, `Vampiric Tutor`, `Command Tower`, `Exotic Orchard`); `AllSearchersPromptTests` (`Entomb`, `Arid Mesa`); `DeckCardsBlockTwoTests` (`Faerie Mastermind`, `Gray Merchant of Asphodel`, `All Will Be One`); `GroupTwoRulingFixesTests` (`Massacre Wurm`); `ActivatedAbilitiesAndTriggersTests` (`Reanimate`, `Bloodstained Mire`, `Blood Crypt`); `AminatouDeckCoverageTests` (P-21: `Aminatou, the Fateshifter`, `Living Death`, `Swan Song`, `Peregrine Drake` y `Path to Exile`). `NewDeckMissingEffectsTests` verifica `Buried Alive` (hasta tres criaturas al cementerio), `Erode` (destruye criatura o planeswalker y permite a su controlador buscar básica), `Loyal Tutor` (revela y coloca un planeswalker al tope) y `Ugin, Eye of the Storms` (disparadores, `+2`, `0`, `-11`, filtro por colores impresos/Devoid y fichas declaradas, y permiso de lanzamiento gratis hasta fin del turno). El filtro de Ugin no evalúa efectos continuos que cambien el color de un permanente. Las pruebas P-21 de `Dance of the Dead` comprueban retorno girado, bono +1/+1, restricción de enderezado, mantenimiento con pago/declinación y sacrificio al salir el Aura. `AminatouDeckCoverageTests` prueba las tres etapas de `Living Death`, el filtro y token de `Swan Song`, la elección de hasta cinco tierras de cualquier jugador para `Peregrine Drake` (incluye tierras ya enderezadas), la búsqueda básica girada tras `Path to Exile`, las tres habilidades de lealtad de `Aminatou` y ambas direcciones del intercambio en una mesa de cuatro jugadores. La prueba no cubre todas las interacciones con permanentes modificados o jugadores eliminados. Las otras fetchlands/filtro registradas no tienen prueba directa identificada para su habilidad. `Necromancy`, *Flashback* de `Sevinne's Reclamation`, los modos de `Farewell`, *Overload* de `Vandalblast` y la reducción por pago de vida de `Toxic Deluge` quedan pendientes de cobertura específica.

## Prosper — avance P-24/P-25

`prosper.txt` contiene 88 nombres únicos. La validación local de `NewDeckProsperTests` confirma 100 cartas, definiciones e imágenes para todas las entradas del mazo; la caché no se versiona. Tras la ampliación P-24 del motor y las suites `ProsperManaAndArtifactsTests`, `ProsperSpellsTests` y `ProsperCreaturesTests`, las 88 cartas únicas quedan clasificadas en **86 con evidencia específica probada** (61 del lote P-24, 2 de P-25, 21 de pruebas previas, 1 de P-21 y `Blightstep Pathway // Searstep Pathway` en P-27) y **2 con soporte genérico probado** (las tierras básicas `Snow-Covered Mountain` y `Snow-Covered Swamp`), con 0 cartas en «Solo definición o script» y 0 en «Sin soporte identificado». Las categorías describen evidencia ejecutada; casos borde complejos fuera de las pruebas explícitas pueden requerir refinamiento futuro.

| Archivo | Nombres únicos |
|---|---:|
| `prosper.txt` | 88 |

| Carta | Estado | Evidencia y límites de la prueba |
|---|---|---|
| `Prosper, Tome-Bound` | Efecto específico probado | Disparo de fin de turno, permiso hasta el final del próximo turno propio, Treasure al lanzar hechizo o jugar tierra desde exilio; no al lanzar desde la mano. `NewDeckProsperTests`. |
| `Wishclaw Talisman` | Efecto específico probado | Entra con tres contadores Wish; activa pagando `{1}`, girando y quitando uno, busca a la mano y transfiere el control a un oponente elegido tras la búsqueda. `NewDeckProsperTests`. |
| `Apex of Power` | Efecto específico probado | Añade diez manás rojos solo si se lanzó desde la mano y concede lanzamiento gratis de hechizos exiliados; la prueba no incluye tierras entre las siete cartas. `NewDeckProsperTests`. |
| `Commune with Lava` | Efecto específico probado | Exilia X cartas de arriba y concede permiso hasta el fin del próximo turno; `NewDeckProsperTests`. |
| `Galvanic Relay` | Efecto específico probado | Storm cuenta hechizos previos de todos los jugadores, no los posteriores; cada copia y el original exilian una carta con permiso hasta el fin del próximo turno. `NewDeckProsperTests`. |
| `Glimpse the Impossible` | Efecto específico probado | Exilia tres, permite jugarlas en el turno y en el fin de turno pone las que sigan exiliadas en el cementerio y crea un Eldrazi Spawn por carta; se comprueba la habilidad de sacrificio del token. `NewDeckProsperTests`. |
| `Ignite the Future` | Efecto específico probado | Con Flashback concede lanzamiento gratis hasta el fin del próximo turno; `NewDeckProsperTests`. |
| `Inspired Tinkering` | Efecto específico probado | Exilia tres con permiso hasta el fin del próximo turno y crea tres Treasures; `NewDeckProsperTests`. |
| `March of Reckless Joy` | Efecto específico probado | Coste opcional de exiliar cartas rojas de la mano reduce `{2}` genéricos por carta; permite elegir hasta dos cartas exiliadas. Se prueban coste, rechazo de carta azul y permiso selectivo. `NewDeckProsperTests`. |
| `Reckless Impulse` | Efecto específico probado | Exilia las dos superiores con permiso que expira al final del turno actual; `NewDeckProsperTests`. |
| `Bloodstained Mire` | Efecto específico probado | Paga 1 vida, se sacrifica, filtra por subtipo y permite pagar 2 vidas para que `Blood Crypt` entre enderezada; `ActivatedAbilitiesAndTriggersTests`. |
| `Blood Crypt` | Efecto específico probado | La prueba de fetch confirma que puede buscarse como Swamp/Mountain y pagar 2 vidas para que entre enderezada; otras condiciones de entrada no se cubren ahí. `ActivatedAbilitiesAndTriggersTests`. |
| `Bojuka Bog` | Efecto específico probado | ETB permite elegir un jugador y exilia su cementerio; `GroupThreeTargetChoiceTests`. |
| `Command Tower` | Efecto específico probado | Se verifica que los colores de maná disponibles se limitan a la identidad del comandante; `TutorsAndLandsRulingTests`. |
| `Culling the Weak` | Efecto específico probado | Se prueba el sacrificio como coste adicional antes de la pila y que no agrega maná si el hechizo es contrarrestado; no se comprueba la resolución exitosa; `DiscardCostAndHandAbilitiesTests`. |
| `Dark Ritual` | Efecto específico probado | Se lanza y resuelve para agregar `{B}{B}{B}`; `SpellEffectsAndTargetingTests`. |
| `Entomb` | Efecto específico probado | Busca cualquier carta y la pone en el cementerio; `AllSearchersPromptTests`. |
| `Exsanguinate` | Efecto específico probado | Con `{X}=3` los oponentes pierden vidas y su controlador gana vida; la prueba comprueba un oponente y el total ganado por el lanzador. `ActivatedAbilitiesAndTriggersTests`. |
| `Infernal Plunge` | Efecto específico probado | Sacrifica criatura como coste adicional antes de la pila y agrega `{R}{R}{R}` al resolver; `DiscardCostAndHandAbilitiesTests`. |
| `Light Up the Stage` | Efecto específico probado | Se valida Spectacle y se exilian dos cartas con permiso jugable; la prueba no ejercita cada carta exiliada ni su caducidad. `MultiTargetAndCastOptionsBlockFourTests`. |
| `Lightning Bolt` | Efecto específico probado | Resuelve 3 puntos a criatura/jugador; otras aserciones cubren daño a oponente, daño propio y modificadores; `DamageReplacementAndPowerDoublerTests`, `GroupTwoRulingFixesTests`. |
| `Lotus Petal` | Efecto específico probado | Se sacrifica para agregar un maná del color elegido; `CardAuditAndPhyrexianTests`. |
| `Malakir Rebirth // Malakir Mire` | Efecto específico probado | Se prueban la cara tierra girada y su maná negro, y la cara frontal devuelve girada una criatura que muere pagando 2 vidas; `DoubleFacedAndTokenTests`. |
| `Mayhem Devil` | Efecto específico probado | Sacrificar Treasure dispara la habilidad, permite elegir criatura y le hace daño; `GroupThreeTargetChoiceTests`. |
| `Rakdos Charm` | Efecto específico probado | Se validan y resuelven sus tres modos; el modo de daño también se prueba con modificadores de daño en `DamageReplacementAndPowerDoublerTests`. |
| `Reanimate` | Efecto específico probado | Devuelve una criatura del cementerio rival bajo control propio; el pago de vida no se valida en esas pruebas (`ActivatedAbilitiesAndTriggersTests`, `DeckCardsBlockTwoTests`). |
| `Storm-Kiln Artist` | Efecto específico probado | Magecraft crea Treasure (con duplicación de Veyran en `NewDeckCommanderMechanicsTests`) y Capa 7c añade `+1/+0` por cada artefacto controlado en `ProsperCreaturesTests` (P-24). |
| `Underworld Breach` | Efecto específico probado | Permite lanzar un hechizo del cementerio con Escape pagando el coste de exiliar otras tres cartas; se cubre también el exilio del hechizo tras resolver o ser contrarrestado. `MultiTargetAndCastOptionsBlockFourTests`. |
| `Ragavan, Nimble Pilferer` | Efecto específico probado | El daño de combate a jugador pone el disparador en la pila y crea un Treasure al resolver; no se prueban sus otras habilidades/keywords. `CombatTriggersAndTrampleTests`. |
| `Sol Ring` | Efecto específico probado | `ManaProductionRules` comprueba que la definición ofrece maná incoloro; no se activa la habilidad ni se comprueba que agregue dos manás. `SpellEffectsAndTargetingTests`. |
| `Urborg, Tomb of Yawgmoth` | Efecto específico probado | Se juega, concede subtipo Swamp y maná negro a tierras, y al salir se revierten los tipos/colores derivados. `SpellEffectsAndTargetingTests`. |
| `Xorn` | Efecto específico probado | Añade un Treasure por cada Xorn controlado a una tanda de creación de Treasure, incluso al crear copias; no afecta Food ni fichas de otro jugador. Se comprueba también la tanda de tres Treasure de `Inspired Tinkering`. `NewDeckProsperTests` (P-24). |
| `Aetherflux Reservoir` | Efecto específico probado | Gana vidas según el número de hechizos lanzados este turno; al girarse y pagar 50 vidas hace 50 daños a un jugador. Se valida como objetivo jugador/criatura/planeswalker, se rechazan tierras y jugadores protegidos; no se prueba la resolución de daño a permanentes. `NewDeckProsperTests` (P-24). |
| `Gut Shot` | Efecto específico probado | Coste alternativo de 2 vidas para hacer 1 daño a criatura o jugador; se rechaza pagar con 1 vida. `AlternativeSpellCostTests` (P-25). |
| `Snuff Out` | Efecto específico probado | Coste alternativo de 4 vidas condicionado a controlar un Swamp; destruye criatura no negra de oponente. Se prueban falta de Swamp y restricción de pago de vidas. `AlternativeSpellCostTests` (P-25). |
| `Toxic Deluge` | Efecto específico probado | Paga X vidas como coste adicional y da `-X/-X` a todas las criaturas; se comprueba vida insuficiente y reducción de fuerza/resistencia al resolver. `NewDeckSweepSpellTests` (P-21). |
| `Arcane Signet` | Efecto específico probado | Produce únicamente colores de la identidad del comandante y rechaza otros colores; `ProsperManaAndArtifactsTests` (P-24). |
| `Fellwar Stone` | Efecto específico probado | Produce únicamente colores que una tierra rival puede generar y rechaza colores ausentes; `ProsperManaAndArtifactsTests` (P-24). |
| `Mox Amber` | Efecto específico probado | Produce solo colores de criaturas legendarias o planeswalkers controlados; sin ellos no produce maná; `ProsperManaAndArtifactsTests` (P-24). |
| `Talisman of Indulgence` | Efecto específico probado | Produce `{C}` sin daño y `{B}`/`{R}` haciéndose 1 daño con `DamageDealtEvent`; `ProsperManaAndArtifactsTests` (P-24). |
| `Ruby Medallion` | Efecto específico probado | Reduce `{1}` el coste de hechizos rojos controlados; `ProsperManaAndArtifactsTests` (P-24). |
| `Helm of Awakening` | Efecto específico probado | Reduce `{1}` el coste de hechizos propios y de oponentes; `ProsperManaAndArtifactsTests` (P-24). |
| `Springleaf Drum` | Efecto específico probado | Gira el artefacto y una criatura enderezada controlada (incluso con mareo) para agregar 1 maná de cualquier color; `ProsperManaAndArtifactsTests` (P-24). |
| `Liquimetal Torque` | Efecto específico probado | Convierte un permanente no tierra objetivo en artefacto en Capa 4 hasta fin de turno y revierte en cleanup; `ProsperManaAndArtifactsTests` (P-24). |
| `Sensei's Divining Top` | Efecto específico probado | `{1}` reordena interactivamente las 3 cartas superiores; `{T}` roba 1 carta y coloca el Top en el tope de la biblioteca; `ProsperManaAndArtifactsTests` (P-24). |
| `Bolas's Citadel` | Efecto específico probado | Permite ver el tope, jugar tierra y lanzar hechizo desde el tope pagando vidas iguales al MV, y sacrificar 10 permanentes no tierra para drenar 10 vidas a cada oponente; `ProsperManaAndArtifactsTests` (P-24). |
| `Cabal Coffers` | Efecto específico probado | `{2}, {T}` añade `{B}` por cada Swamp controlado, incluyendo tierras afectadas por `Urborg, Tomb of Yawgmoth`; `ProsperManaAndArtifactsTests` (P-24). |
| `Shadowblood Ridge` | Efecto específico probado | `{1}, {T}` añade `{B}{R}`; `ProsperManaAndArtifactsTests` (P-24). |
| `Command Beacon` | Efecto específico probado | `{T}`, sacrificar mueve al comandante desde la Command Zone a la mano; `ProsperManaAndArtifactsTests` (P-24). |
| `Emergence Zone` | Efecto específico probado | `{1}, {T}`, sacrificar permite lanzar conjuros como si tuvieran Flash hasta fin de turno; `ProsperManaAndArtifactsTests` (P-24). |
| `Dragonskull Summit` | Efecto específico probado | Entra girada salvo controlar Swamp o Mountain; `ProsperManaAndArtifactsTests` (P-24). |
| `Foreboding Ruins` | Efecto específico probado | Entra girada salvo revelar Swamp o Mountain de la mano; `ProsperManaAndArtifactsTests` (P-24). |
| `Haunted Ridge` | Efecto específico probado | Entra girada salvo controlar dos o más otras tierras; `ProsperManaAndArtifactsTests` (P-24). |
| `Luxury Suite` | Efecto específico probado | Entra enderezada con dos o más oponentes (3P/4P); `ProsperManaAndArtifactsTests` (P-24). |
| `Smoldering Marsh` | Efecto específico probado | Entra girada salvo controlar dos o más tierras básicas; `ProsperManaAndArtifactsTests` (P-24). |
| `Blightstep Pathway // Searstep Pathway` | Efecto específico probado | Permite elegir cara frontal o posterior tierra con proyección y maná exclusivo `{B}`/`{R}`; `DoubleFacedAndTokenTests` (P-27). |
| `Lindblum, Industrial Regency // Mage Siege` | Efecto específico probado | Lanza `Mage Siege` (Adventure) para crear Wizard 0/1 con ping no-criatura y permite jugar `Lindblum` girada desde exilio; `ProsperManaAndArtifactsTests` (P-24). |
| `Seething Song` | Efecto específico probado | Añade `{R}{R}{R}{R}{R}`; `ProsperSpellsTests` (P-24). |
| `Cabal Ritual` | Efecto específico probado | Añade `{B}{B}{B}` o `{B}{B}{B}{B}{B}` con Threshold (7+ cartas en cementerio); `ProsperSpellsTests` (P-24). |
| `Rite of Flame` | Efecto específico probado | Añade `{R}{R}` más `{R}` por cada `Rite of Flame` en cementerios; `ProsperSpellsTests` (P-24). |
| `Mana Geyser` | Efecto específico probado | Añade `{R}` por cada tierra girada de oponentes; `ProsperSpellsTests` (P-24). |
| `Bubbling Muck` | Efecto específico probado | Añade `{B}` adicional al girar Swamps durante el turno; `ProsperSpellsTests` (P-24). |
| `Faithless Looting` | Efecto específico probado | Roba 2, descarta 2 elegidas y admite `Flashback {2}{R}` exiliándose al resolver; `ProsperSpellsTests` (P-24). |
| `Peer into the Abyss` | Efecto específico probado | El jugador objetivo roba la mitad de su biblioteca y pierde la mitad de sus vidas, redondeando hacia arriba; `ProsperSpellsTests` (P-24). |
| `Abrade` | Efecto específico probado | Modal: 3 daños a criatura objetivo o destruir artefacto objetivo; `ProsperSpellsTests` (P-24). |
| `Jeska's Will` | Efecto específico probado | Permite elegir ambos modos solo al controlar comandante; agrega `{R}` igual a la mano del oponente y exilia top 3 jugables este turno; `ProsperSpellsTests` (P-24). |
| `You Find Some Prisoners` | Efecto específico probado | Modal: destruye artefacto o exilia top 3 de un oponente y permite elegir 1 jugable hasta fin del próximo turno con maná de cualquier color; `ProsperSpellsTests` (P-24). |
| `Bloodsoaked Insight // Sanguine Morass` | Efecto específico probado | Reduce `{1}` por cada vida perdida por oponentes este turno y exilia top 3 del oponente jugables hasta fin del próximo turno con maná de cualquier color; `ProsperSpellsTests` (P-24). |
| `Bonus Round` | Efecto específico probado | Copia instantáneos y conjuros lanzados durante el turno permitiendo elegir nuevos objetivos; `ProsperSpellsTests` (P-24). |
| `Past in Flames` | Efecto específico probado | Otorga Flashback hasta fin de turno a instantáneos y conjuros ya en cementerio (no a criaturas); `ProsperSpellsTests` (P-24). |
| `Tendrils of Agony` | Efecto específico probado | Storm crea copias por hechizos previos y cada copia drena 2 vidas con redirección opcional; `ProsperSpellsTests` (P-24). |
| `Zenith Festival` | Efecto específico probado | Exilia top X hasta fin del próximo turno y soporta `Harmonize` girando una criatura para descontar genérico según su fuerza y exiliándose al resolver; `ProsperSpellsTests` (P-24). |
| `Improvisation Capstone` | Efecto específico probado | Exilia hasta MV acumulado >= 4 concediendo lanzamiento gratis a no-tierras, se exilia y dispara `Paradigm` en Main 1 posterior ofreciendo una copia gratis; `ProsperSpellsTests` (P-24). |
| `Reckless Fireweaver` | Efecto específico probado | Hace 1 daño a cada oponente cuando entra un artefacto bajo tu control; `ProsperCreaturesTests` (P-24). |
| `Nadier's Nightblade` | Efecto específico probado | Cuando un token controlado sale del campo, cada oponente pierde 1 vida y ganas 1 vida; `ProsperCreaturesTests` (P-24). |
| `Winter, Team Player` | Efecto específico probado | Convoke paga el coste y los hechizos no criatura dan `+1/+0` hasta fin de turno a tus criaturas; `ProsperCreaturesTests` (P-24). |
| `The Scarlet Witch` | Efecto específico probado | Reduce instantáneos y conjuros de MV >= 4 según su fuerza efectiva; `ProsperCreaturesTests` (P-24). |
| `Treasonous Ogre` | Efecto específico probado | Paga 3 vidas para agregar `{R}` y Dethrone pone `+1/+1` al atacar al jugador con mayor vida; `ProsperCreaturesTests` (P-24). |
| `Grinning Ignus` | Efecto específico probado | `{R}`, devolver a la mano a velocidad de conjuro agrega `{C}{C}{R}`; `ProsperCreaturesTests` (P-24). |
| `Dragon's Rage Channeler` | Efecto específico probado | Hechizo no criatura dispara Surveil 1 y Delirium otorga `+2/+2` y Flying en Capa 6/7c; `ProsperCreaturesTests` (P-24). |
| `Goldspan Dragon` | Efecto específico probado | Crea Treasure al atacar y al ser objetivo de un hechizo; Treasures propios agregan 2 manás de un color; `ProsperCreaturesTests` (P-24). |
| `Professional Face-Breaker` | Efecto específico probado | Crea un único Treasure por jugador dañado en combate por tus criaturas y sacrifica Treasure para exiliar top 1 jugable este turno; `ProsperCreaturesTests` (P-24). |
| `Birgi, God of Storytelling // Harnfel, Horn of Bounty` | Efecto específico probado | Birgi agrega `{R}` al lanzar hechizos y retiene maná rojo entre pasos/fases hasta fin de turno; Harnfel se lanza por cara trasera y descarta 1 para exiliar 2 jugables este turno; `ProsperCreaturesTests` (P-24). |
| `Electro, Assaulting Battery` | Efecto específico probado | Retiene maná rojo incluso entre turnos, agrega `{R}` por instantáneo/conjuro y al salir permite pagar maná flotante para hacer ese daño a jugador objetivo; `ProsperCreaturesTests` (P-24). |
| `Party Thrasher` | Efecto específico probado | Concede Convoke a hechizos no criatura desde exilio y en Main 1 permite descartar opcional para exiliar top 2 y elegir 1 jugable este turno; `ProsperCreaturesTests` (P-24). |
| `Pyre Rhymer // Molten Tide` | Efecto específico probado | Entra preparado, Prowess y `Molten Tide` desprepara para sumar `{R}` adicional al girar Mountains este turno; `ProsperCreaturesTests` (P-24). |

### `prosper.txt` — clasificación de las 60 cartas que estaban pendientes (P-24)

Las categorías de abajo reflejan el estado actualizado tras completar la ampliación P-24 del mazo Prosper. Las únicas dos cartas restantes en «Soporte genérico probado» son tierras básicas de nieve (`Snow-Covered Mountain` y `Snow-Covered Swamp`), que funcionan con el flujo estándar de tierras básicas.

| Estado | Cantidad | Cartas |
|---|---:|---|
| Efecto específico probado | 58 | `Abrade`; `Aetherflux Reservoir`; `Arcane Signet`; `Birgi, God of Storytelling // Harnfel, Horn of Bounty`; `Blightstep Pathway // Searstep Pathway`; `Bloodsoaked Insight // Sanguine Morass`; `Bolas's Citadel`; `Bonus Round`; `Bubbling Muck`; `Cabal Coffers`; `Cabal Ritual`; `Command Beacon`; `Dragon's Rage Channeler`; `Dragonskull Summit`; `Electro, Assaulting Battery`; `Emergence Zone`; `Faithless Looting`; `Fellwar Stone`; `Foreboding Ruins`; `Goldspan Dragon`; `Grinning Ignus`; `Gut Shot`; `Haunted Ridge`; `Helm of Awakening`; `Improvisation Capstone`; `Jeska's Will`; `Lindblum, Industrial Regency // Mage Siege`; `Liquimetal Torque`; `Luxury Suite`; `Mana Geyser`; `Mox Amber`; `Nadier's Nightblade`; `Party Thrasher`; `Past in Flames`; `Peer into the Abyss`; `Professional Face-Breaker`; `Pyre Rhymer // Molten Tide`; `Ragavan, Nimble Pilferer`; `Reckless Fireweaver`; `Rite of Flame`; `Ruby Medallion`; `Seething Song`; `Sensei's Divining Top`; `Shadowblood Ridge`; `Smoldering Marsh`; `Snuff Out`; `Sol Ring`; `Springleaf Drum`; `Talisman of Indulgence`; `Tendrils of Agony`; `The Scarlet Witch`; `Toxic Deluge`; `Treasonous Ogre`; `Urborg, Tomb of Yawgmoth`; `Winter, Team Player`; `Xorn`; `You Find Some Prisoners`; `Zenith Festival` |
| Soporte genérico probado | 2 | `Snow-Covered Mountain`; `Snow-Covered Swamp` |
| Solo definición o script | 0 | |
| Sin soporte identificado | 0 | |

Las 88 cartas únicas de `prosper.txt` suman 86 con efecto específico probado y 2 tierras básicas con soporte genérico probado (`86/2/0/0`).