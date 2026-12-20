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
| Insatiable Frugivore | Efecto específico probado | ETB crea Food y bucle opcional de exiliar 3 del cementerio para repetir; `{3}{B}`, sacrificar X Foods da `+X/+0` y Menace EOT; `YgraDeckCompletionTests` (P-21). |
| Marionette Master | Efecto específico probado | Fabricate 3 y pérdida de vida igual a la fuerza por artefacto propio al cementerio. |
| Mazirek, Kraul Death Priest | Efecto específico probado | Trigger de sacrificio y contadores; `NewDeckCommanderMechanicsTests`. |
| Prosperous Innkeeper | Efecto específico probado | Crea Treasure al entrar y ganas 1 vida cuando otra criatura propia entra; se prueba que no cuenta su propia entrada, criaturas rivales ni permanentes no criatura; `NewDeckCommanderMechanicsTests` (P-21). |
| Savvy Hunter | Efecto específico probado | Robar al girarse/sacrificar dos Foods; triggers de ataque/bloqueo registrados sin prueba directa. |
| Marionette Apprentice | Efecto específico probado | Fabricate 1 y pérdida de vida al morir otra criatura/artefacto propio. |
| Mirkwood Bats | Efecto específico probado | Creación/sacrificio de fichas, pérdida de vida y ganancia propia; pruebas de `NewDeckCommanderMechanicsTests` y `ActivatedAbilitiesAndTriggersTests`. |
| Deadly Dispute | Efecto específico probado | Coste adicional de sacrificar artefacto o criatura (`SacrificeArtifactOrCreature`); roba 2 y crea Treasure; `YgraDeckCompletionTests` (P-21). |
| Greta, Sweettooth Scourge | Efecto específico probado | ETB Food y las dos habilidades activadas probadas. |
| Peregrin Took | Efecto específico probado | Food adicional en lote de creación y robo al sacrificar tres Foods. |
| Season of Gathering | Efecto específico probado | Bucle interactivo de 5 `{P}` con modos repetibles (`+1/+1`/Vigilance/Trample, destruir artefactos/encantamientos y robar según mayor fuerza); `YgraDeckCompletionTests` (P-21). |
| Guardian Project | Efecto específico probado | Al entrar criatura no ficha propia con nombre único en mesa y cementerio roba 1 carta; `MultiDeckStapleTriggersTests` (P-21). |
| Necropotence | Efecto específico probado | Omite paso de robo, exilia al descartar y paga 1 vida para exiliar tope bocabajo que vuelve a la mano en End Step; `YgraDeckCompletionTests` (P-21). |
| Parallel Lives | Efecto específico probado | Duplica todas las fichas creadas bajo tu control; `MultiDeckStaticAndManaStaplesTests` (P-21). |
| Chord of Calling | Efecto específico probado | Busca criatura con MV <= X al campo (Convoke soportado); `YgraDeckCompletionTests` (P-21). |
| Fog | Efecto específico probado | Previene todo el daño de combate durante el turno; `MultiDeckStapleSpellsTests` (P-21). |
| Legolas's Quick Reflexes | Efecto específico probado | Split Second bloquea hechizos/habilidades no-maná, endereza criatura, concede Hexproof/Reach y dispara daño al girarse; `YgraDeckCompletionTests` (P-21). |
| Nature's Claim | Efecto específico probado | Destruye artefacto y su controlador gana 4 vidas; `RulingComplianceTests`. |
| Saw in Half | Efecto específico probado | Destruye criatura objetivo y crea 2 copias ficha con P/T a la mitad redondeando hacia arriba; `YgraDeckCompletionTests` (P-21). |
| Second Harvest | Efecto específico probado | Duplica cada ficha controlada; `YgraDeckCompletionTests` (P-21). |
| Supernatural Stamina | Efecto específico probado | Da `+2/+0` hasta fin de turno y devuelve la criatura girada si muere; `MultiDeckStapleSpellsTests` (P-21). |
| Supper for Spiders | Efecto específico probado | Devuelve bajo tu control criaturas de cementerios rivales que murieron este turno como Artifact — Food únicamente (Capa 4); `YgraDeckCompletionTests` (P-21). |
| Tainted Strike | Efecto específico probado | Da `+1/+0` e Infect EOT (daño de combate a jugador como veneno y a criatura como `-1/-1`); `YgraDeckCompletionTests` (P-21). |
| Tear Asunder | Efecto específico probado | Rama con Kicker exilia permanente no tierra y se valida la legalidad del objetivo; `MultiTargetAndCastOptionsBlockFourTests`. La rama sin Kicker no se resuelve en esa prueba. |
| Barren Moor | Efecto específico probado | Entra girada, añade `{B}` y soporta `Cycling {B}`; `YgraDeckCompletionTests` (P-21). |
| Bojuka Bog | Efecto específico probado | ETB permite elegir un jugador y exilia su cementerio; `GroupThreeTargetChoiceTests`. |
| Boseiju, Who Endures | Efecto específico probado | Channel desde la mano, coste reducido por Korvold y destrucción de artefacto; `DiscardCostAndHandAbilitiesTests`. Otros tipos de objetivo no se cubren ahí. |
| Command Tower | Efecto específico probado | Produce maná dentro de la identidad de color del comandante; `TutorsAndLandsRulingTests`. |
| Forest | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| Grim Backwoods | Efecto específico probado | `{2}{B}{G}`, `{T}`, sacrificar criatura roba 1 carta; `YgraDeckCompletionTests` (P-21). |
| Haunted Mire | Efecto específico probado | Entra girada y produce `{B}` o `{G}` (subtipos Swamp/Forest); `YgraDeckCompletionTests` (P-21). |
| Jungle Hollow | Efecto específico probado | Entra girada y gana 1 vida al entrar; `YgraDeckCompletionTests` (P-21). |
| Llanowar Wastes | Efecto específico probado | Produce `{C}` sin daño y `{B}`/`{G}` haciéndose 1 daño; `YgraDeckCompletionTests` (P-21). |
| Necroblossom Snarl | Efecto específico probado | Entra girada salvo revelar Swamp o Forest de la mano; `YgraDeckCompletionTests` (P-21). |
| Oran-Rief, the Vastwood | Efecto específico probado | `{T}` pone un contador `+1/+1` en cada criatura verde que entró este turno; `YgraDeckCompletionTests` (P-21). |
| Overgrown Tomb | Efecto específico probado | Shockland Swamp/Forest con pago opcional de 2 vidas para entrar enderezada; `YgraDeckCompletionTests` (P-21). |
| Path of Ancestry | Efecto específico probado | Entra girada, añade maná de la identidad de color del comandante y dispara Scry 1 al lanzar criatura que comparte tipo con el comandante; `BelloManaAndLandsTests` (P-21). |
| Swamp | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| Tainted Wood | Efecto específico probado | Produce `{C}` siempre y `{B}`/`{G}` solo si controlas un Swamp; `YgraDeckCompletionTests` (P-21). |
| Temple of Malady | Efecto específico probado | Entra girada y dispara Scry 1 al entrar; `YgraDeckCompletionTests` (P-21). |
| Terramorphic Expanse | Efecto específico probado | `{T}`, sacrificar: busca una tierra básica y la pone en el campo girada; `BelloManaAndLandsTests` (P-21). |
| The Shire | Efecto específico probado | Entra girada salvo controlar criatura legendaria y `{1}{G}`, `{T}`, girar criatura crea Food; `YgraDeckCompletionTests` (P-21). |
| Twilight Mire | Efecto específico probado | Habilidad de filtro `{B/G}, {T}` validada; `YgraDeckCompletionTests` (P-21). |
| Viridescent Bog | Efecto específico probado | `{1}, {T}` añade `{B}{G}`; `YgraDeckCompletionTests` (P-21). |
| Woodland Cemetery | Efecto específico probado | Entra girada salvo controlar un Swamp o Forest; `YgraDeckCompletionTests` (P-21). |
| Gyome, Master Chef | Efecto específico probado | Rastrea entradas no-ficha para End Step y `{1}`, sacrificar Food da Indestructible y gira criatura; `YgraDeckCompletionTests` (P-21). |
| Heroic Intervention | Efecto específico probado | Da hexproof e indestructible hasta el final del turno a todos los permanentes propios, incluidos terrenos; no afecta al oponente. `YgraAdditionalCoverageTests` (P-21). |
| Campsite Cuisine | Efecto específico probado | Crea Food al entrar el encantamiento o una criatura legendaria propia; la rama de ataque que sacrifica X Foods no está cubierta. `YgraFoodEngineTests` (P-21). |
| Arcane Signet | Efecto específico probado | Produce solo maná de la identidad de color del comandante y rechaza colores ajenos; `ProsperManaAndArtifactsTests` (P-24). |
| Ashnod's Altar | Efecto específico probado | Sacrificar criatura añade `{C}{C}`; `YgraDeckCompletionTests` (P-21). |
| Birds of Paradise | Efecto específico probado | Su habilidad de maná permite elegir cualquiera de los cinco colores; `YgraAdditionalCoverageTests` (P-21), se resuelve una elección roja. |
| Gilded Goose | Efecto específico probado | Crea Food al entrar, puede crear otro pagando `{1}{G}` y girándose, y puede girarse/sacrificar Food para un maná de color elegido; `YgraAdditionalCoverageTests` (P-21). |
| Kodama's Reach | Efecto específico probado | Busca 2 tierras básicas (una al campo girada y otra a mano); `YgraDeckCompletionTests` (P-21). |
| Night of the Sweets' Revenge | Efecto específico probado | ETB crea Food, concede `{T}: Add {G}` a tus Foods y `{5}{G}{G}`, sacrificar da `+X/+X` EOT; `YgraDeckCompletionTests` (P-21). |
| Sol Ring | Efecto específico probado | Al girarse agrega `{C}{C}`; `YgraAdditionalCoverageTests` (P-21). |
| The Cabbage Merchant | Efecto específico probado | Crea Food cuando un oponente lanza un hechizo no criatura, pide sacrificar Food tras daño de combate a su controlador y gira dos Food propios para maná de color elegido; `YgraFoodEngineTests` (P-21). La prueba de daño inyecta el evento de combate en el gestor de triggers. |
| Tireless Provisioner | Efecto específico probado | Landfall permite elegir Food o Treasure y crear la ficha elegida; `ActivatedAbilitiesAndTriggersTests`. |
| Altar of Dementia | Efecto específico probado | Sacrificar criatura muele al jugador objetivo igual a su fuerza capturada; `YgraDeckCompletionTests` (P-21). |
| Viscera Seer | Efecto específico probado | Sacrificar criatura activa Scry 1; `YgraDeckCompletionTests` (P-21). |
| Beseech the Mirror | Efecto específico probado | Búsqueda de cualquier carta a la mano cuando se lanza sin Bargain; `DeckLibrarySearchTests`. Lanzar la carta exiliada mediante Bargain sigue pendiente. |
| Culling Ritual | Efecto específico probado | Destruye todos los permanentes no tierra con valor de maná 2 o menos y permite elegir negro o verde por cada uno destruido; `YgraAdditionalCoverageTests` (P-21). |
| Nature's Rhythm | Efecto específico probado | Busca criatura con valor de maná hasta `{X}` y la pone en el campo; `DeckLibrarySearchTests`. La alternativa Harmonize sigue pendiente. |
| Rootcast Apprenticeship | Efecto específico probado | Bucle interactivo de 3 modos repetibles (contadores `+1/+1`, copia de ficha, Squirrel 1/1 y sacrificio de artefacto rival no ficha); `YgraDeckCompletionTests` (P-21). |
| Three Visits | Efecto específico probado | Busca Forest al campo enderezado; `YgraDeckCompletionTests` (P-21). |
| Karn, the Great Creator | Efecto específico probado | Estática bloquea habilidades activadas y de maná de artefactos rivales, `+1` anima artefacto según MV y `-2` devuelve artefacto propio del exilio; `MultiversePlaneswalkerBatchFourToSixTests` (P-21). |
| Academy Manufactor | Efecto específico probado | En conjunto con Peregrin, reemplaza el lote de Food por Clue/Food/Treasure; `NewDeckCommanderMechanicsTests`. |
| Camellia, the Seedmiser | Efecto específico probado | Forage pagando Food o exiliando tres cartas; una Squirrel por lote sacrificado. |
| Hazel's Brewmaster | Efecto específico probado | ETB permite exiliar criatura opcional y crear Food; concede sus habilidades activadas mientras siga exiliada. Ataque no probado directamente. |
| Finale of Devastation | Efecto específico probado | Busca criatura con MV <= X al campo y con X >= 10 da `+X/+X` y Haste EOT; `YgraDeckCompletionTests` (P-21). |
| Green Sun's Zenith | Efecto específico probado | Con `{X}=1`, filtra y pone en el campo una criatura verde de MV 1 o menos; `AllSearchersPromptTests`. |
| Worldly Tutor | Efecto específico probado | Busca criatura, baraja y la coloca al tope; `YgraDeckCompletionTests` (P-21). |

### Resumen reproducible

| Estado | Cartas |
|---|---:|
| Efecto específico probado | 84 |
| Soporte genérico probado | 2 |
| Solo definición o script | 0 |
| Sin soporte identificado | 0 |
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
| Bolas’s Citadel | Efecto específico probado | Permite ver el tope, jugar tierras y lanzar hechizos desde el tope pagando vidas iguales al MV, y sacrificar 10 permanentes no tierra para drenar 10 vidas; `ProsperManaAndArtifactsTests` (P-24). |
| Torrential Gearhulk | Efecto específico probado | Flash; ETB permite elegir y lanzar un instantáneo del cementerio gratis y lo exilia en vez de ir al cementerio; `NekoWaifuCompletionTests` (P-21). |

## Rootha — resultados de la ampliación específica

Selección de cartas de `Data/decks/rootha_casino mage.txt` auditadas durante esta iteración; no es aún el inventario completo del mazo.

| Carta | Estado | Evidencia / alcance |
|---|---|---|
| Rootha, Mastering the Moment | Efecto específico probado | Crea un Elemental según el mayor valor de maná de instantáneo/conjuro lanzado; `NewDeckCommanderMechanicsTests`. |
| Veyran, Voice of Duality | Efecto específico probado | Duplica triggers que causa un instantáneo/conjuro propio; no duplica el trigger de Kambal por un hechizo de oponente; `NewDeckCommanderMechanicsTests`. |
| Storm-Kiln Artist | Efecto específico probado | Crea Treasure al lanzar/copiar instantáneos y conjuros; interacción de duplicación con Veyran probada. |
| Double Vision | Efecto específico probado | Copia el primer instantáneo/conjuro lanzado por su controlador cada turno; la copia dispara Storm-Kiln Artist. |
| Alania, Divergent Storm | Efecto específico probado | Al lanzar el primer instantáneo, conjuro u Otter del turno permite hacer robar 1 a un oponente para copiar el hechizo; `RoothaCompletionTests` (P-21). |
| Arcane Bombardment | Efecto específico probado | Primer instantáneo/conjuro del turno exilia uno del cementerio y lanza copias gratis de todas las cartas vinculadas; `RoothaCompletionTests` (P-21). |
| Lutri, the Spellchaser | Efecto específico probado | Flash; ETB copia instantáneo o conjuro propio en la pila; `RoothaCompletionTests` (P-21). |
| Brudiclad, Telchor Engineer | Efecto específico probado | Concede Haste a tus fichas criatura; inicio de combate crea Myr 2/1 y convierte todas tus demás fichas en copias de la ficha elegida; `RoothaCompletionTests` (P-21). |
| Zaffai and the Tempests | Efecto específico probado | Permite lanzar un instantáneo o conjuro de la mano sin pagar su coste una vez en cada uno de tus turnos; `RoothaCompletionTests` (P-21). |
| Magma Opus | Efecto específico probado | 4 daños, Elemental 4/4, roba 2 y habilidad de mano `{U/R}{U/R}` descartar para crear Treasure; `RoothaCompletionTests` (P-21). |
| Creative Technique | Efecto específico probado | Demonstrate opcional (tú y un oponente copian), baraja y exilia hasta no tierra lanzable gratis; `RoothaCompletionTests` (P-21). |
| Aminatou’s Augury | Efecto específico probado | Exilia top 8, permite poner 1 tierra en el campo y concede lanzamiento gratis este turno a las no tierras exiliadas; `RoothaCompletionTests` (P-21). |
| Mnemonic Deluge | Efecto específico probado | Exilia instantáneo/conjuro objetivo de cementerio, lanza 3 copias gratis y se exilia; `RoothaCompletionTests` (P-21). |
| Surge to Victory | Efecto específico probado | Exilia instantáneo/conjuro de tu cementerio, da `+X/+0` EOT a tus criaturas y al hacer daño de combate a jugador lanza copia gratis; `RoothaCompletionTests` (P-21). |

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
| `chunli.txt` | Dovin's Veto | Efecto específico probado | No puede ser contrarrestado, rechaza hechizo de criatura y contrarresta hechizo no criatura objetivo; `RulingComplianceTests`, `ChunLiCompletionTests` (P-21). |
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
| `Korvold.txt` | Unearth | Efecto específico probado | Valida objetivo propio de criatura MV ≤3, reanima al campo y soporta Cycling `{2}`; `RulingComplianceTests`, `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Vampiric Tutor | Efecto específico probado | Busca carta al tope y paga 2 vidas; `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Warren Soultrader | Efecto específico probado | Paga vida, sacrifica otra criatura y crea Treasure; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Wrenn and Seven | Efecto específico probado | Ultimate devuelve permanentes del cementerio y concede emblema sin tamaño máximo de mano; `EmblemsAndConvokeTests`. |
| `Korvold.txt` | Zuran Orb | Efecto específico probado | Sacrificar una tierra controlada gana 2 vidas y rechaza activación sin tierras; `CardAuditAndPhyrexianTests`, `KorvoldCompletionTests` (P-21). |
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
| `polilla.txt`, `Kuja.txt` | Bedevil | Efecto específico probado | Valida legalidad por tipo y destruye artefacto, criatura o planeswalker objetivo; `GroupTwoRulingFixesTests`, `KujaCompletionTests` (P-21). |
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
| `lord_windgrace.txt` | Abundance | Efecto específico probado | Reemplaza robo por tierra o no-tierra elegida y conserva biblioteca vacía sin derrota; `StaticAndReplacementCardsTests`. |
| `lord_windgrace.txt` | Ancient Greenwarden | Efecto específico probado | Jugar tierras desde cementerio y duplicación de disparadores Landfall; `StaticAndReplacementCardsTests`. |
| `lord_windgrace.txt` | Augur of Autumn | Efecto específico probado | Tope visible, jugar tierras desde el tope y criaturas con Coven; `StaticAndReplacementCardsTests`. |
| `lord_windgrace.txt` | Avenger of Zendikar | Efecto específico probado | ETB crea Plants 0/1 por tierra controlada y Landfall pone +1/+1 en cada Plant; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Azusa, Lost but Seeking | Efecto específico probado | Permite jugar dos tierras adicionales por turno; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Baloth Prime | Efecto específico probado | Disparo por tierra al cementerio y habilidad activada de sacrificio; `DeckCardsBlockTwoTests`. |
| `lord_windgrace.txt` | Binding the Old Gods | Efecto específico probado | Busca carta Forest al campo girada y destrucción de permanente no tierra; `AllSearchersPromptTests`, `GroupOneCardChoiceTests`. |
| `lord_windgrace.txt` | Burgeoning | Efecto específico probado | Cuando un oponente juega tierra, permite poner una tierra de la mano al campo; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Canyon Slough | Efecto específico probado | Cycling `{2}` desde la mano y subtipos Swamp/Mountain; `DiscardCostAndHandAbilitiesTests`. |
| `lord_windgrace.txt` | Craterhoof Behemoth | Efecto específico probado | ETB otorga `+X/+X` y Trample hasta fin de turno a tus criaturas según tu cantidad de criaturas; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Crucible of Worlds | Efecto específico probado | Permite jugar tierras desde tu cementerio; `StaticAndReplacementCardsTests`. |
| `lord_windgrace.txt` | Cultivator Colossus | Efecto específico probado | Estadísticas `*/*` iguales a tus tierras controladas en Capa 7a; `StarStatsAndLandAnimationTests`. |
| `lord_windgrace.txt` | Dark Depths | Efecto específico probado | Entra con 10 contadores Ice; `{3}` quita contador; al quedar en 0 crea Marit Lage 20/20 Flying Indestructible; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Dread Presence | Efecto específico probado | Entra Swamp propio: elige robar y perder 1 vida o hacer 2 daño a cualquier objetivo y ganar 2 vidas; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Druid of Purification | Efecto específico probado | ETB permite a cada jugador destruir un artefacto o encantamiento que no controle su dueño; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Dryad of the Ilysian Grove | Efecto específico probado | Tierra adicional por turno y todas tus tierras ganan todos los tipos básicos; `SpellEffectsAndTargetingTests`. |
| `lord_windgrace.txt` | Escape Tunnel | Efecto específico probado | Sacrificio busca básica girada y habilidad de imbloqueable para fuerza ≤ 2; `GroupFourRulingTests`. |
| `lord_windgrace.txt` | Exsanguinate | Efecto específico probado | Con `{X}` drena vida a oponentes y suma vida al lanzador; `ActivatedAbilitiesAndTriggersTests`, `ModalAndXSpellTests`. |
| `lord_windgrace.txt` | Fabled Passage | Efecto específico probado | Busca básica girada y la endereza si controlas 4+ tierras; `TutorsAndLandsRulingTests`. |
| `lord_windgrace.txt` | Festering Thicket | Efecto específico probado | Entra girada, subtipos Swamp/Forest y Cycling `{2}`; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Gaze of Granite | Efecto específico probado | Destruye cada permanente no tierra con MV `<= X`; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Horizon Explorer | Efecto específico probado | Tierras propias entran enderezadas y busca básica con Lander; `AllSearchersPromptTests`. |
| `lord_windgrace.txt` | Maestros Theater | Efecto específico probado | ETB se sacrifica, busca Island/Swamp/Mountain básica girada y gana 1 vida; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Moraug, Fury of Akoum | Efecto específico probado | Landfall en fase principal otorga combate adicional enderezando criaturas y `+1/+0` por cada ataque en el turno; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Mountain Valley | Efecto específico probado | Entra girada; `{T}`, sacrificar busca Mountain o Forest; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Need for Speed | Efecto específico probado | Sacrifica tierra para dar Haste hasta fin de turno a criatura objetivo; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Oracle of Mul Daya | Efecto específico probado | Tierra adicional por turno y permite ver/jugar tierras desde el tope de la biblioteca; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Prismatic Omen | Efecto específico probado | Concede los 5 tipos de tierra básica a todas tus tierras controladas; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Rampaging Baloths | Efecto específico probado | Landfall crea ficha Beast 4/4 verde; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Realms Uncharted | Efecto específico probado | Busca hasta 4 tierras de nombres distintos con división elegida por oponente; `GroupFourRulingTests`. |
| `lord_windgrace.txt` | Reshape the Earth | Efecto específico probado | Busca hasta 10 tierras cualesquiera y las pone al campo giradas; `TutorsAndLandsRulingTests`. |
| `lord_windgrace.txt` | Riveteers Overlook | Efecto específico probado | ETB se sacrifica, busca Swamp/Mountain/Forest básica girada y gana 1 vida; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Rocky Tar Pit | Efecto específico probado | Entra girada; `{T}`, sacrificar busca Swamp o Mountain; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Roiling Canopy | Efecto específico probado | Sacrifica tierra y busca básica girada; `GroupOneCardChoiceTests`. |
| `lord_windgrace.txt` | Skyshroud Claim | Efecto específico probado | Busca hasta dos cartas Forest y las pone al campo enderezadas; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Smoldering Marsh | Efecto específico probado | Entra girada salvo controlar dos o más tierras básicas; `ProsperManaAndArtifactsTests`. |
| `lord_windgrace.txt` | Spelunking | Efecto específico probado | Tierras propias entran enderezadas y ETB roba 1, permite poner tierra de la mano (+4 vidas si es Cave); `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Splendid Reclamation | Efecto específico probado | Devuelve al campo giradas todas las tierras de tu cementerio; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Sulfurous Springs | Efecto específico probado | `{T}` añade `{C}` gratis o `{B}`/`{R}` con 1 daño al controlador; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Szarel, Genesis Shepherd | Efecto específico probado | Permite jugar tierras del cementerio y al sacrificar otro permanente no-ficha en tu turno pone `+1/+1` igual a su fuerza; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Through the Forest Gate | Efecto específico probado | Búsqueda interactiva de tierras en biblioteca; `AllSearchersPromptTests`. |
| `lord_windgrace.txt` | Tiller Engine | Efecto específico probado | Cuando una tierra propia entra girada elige enderezarla o girar permanente no tierra rival; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Tireless Tracker | Efecto específico probado | Landfall investiga (Clue) y sacrificar Clue añade contador `+1/+1`; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Titania, Protector of Argoth | Efecto específico probado | ETB devuelve tierra del cementerio y tierra propia al cementerio crea Elemental 5/3; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Torment of Hailfire | Efecto específico probado | Ejecuta X iteraciones de perder 3 vidas / sacrificar / descartar por oponente; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Vernal Fen | Efecto específico probado | Entra girada salvo controlar dos o más tierras básicas y produce `{B}` o `{G}`; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Will of the Sultai | Efecto específico probado | Modal (ambos modos si controlas comandante): muele 3 y recupera tierras giradas, y/o pone X contadores `+1/+1` + Trample; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | World Shaper | Efecto específico probado | Al atacar muele 3; al morir devuelve giradas todas las tierras del cementerio; `WindgraceCompletionTests` (P-21). |
| `lord_windgrace.txt` | Ziatora's Proving Ground | Efecto específico probado | Entra girada, subtipos Swamp/Mountain/Forest y Cycling `{3}`; `WindgraceCompletionTests` (P-21). |
| `Kuja.txt` | Act on Impulse | Efecto específico probado | Exilia las 3 cartas superiores con permiso jugable este turno; `PlayFromExileBlockTwoTests`. |
| `Kuja.txt` | Battle Hymn | Efecto específico probado | Añade `{R}` por cada criatura controlada; `GroupTwoRulingFixesTests`. |
| `Kuja.txt` | Chef's Kiss | Efecto específico probado | Toma control, copia y redirige objetivo único en pila; `StackManipulationAndCopyTests`. |
| `Kuja.txt` | Circle of Power | Efecto específico probado | Roba 2, pierde 2 vidas, crea Wizard 0/1 y da `+1/+0` y Lifelink a Wizards; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Collective Inferno | Efecto específico probado | Convoke y reemplazo de daño adicional según contadores/tipo elegido; `StaticAndReplacementCardsTests`, `EmblemsAndConvokeTests`. |
| `Kuja.txt` | Commander's Sphere | Efecto específico probado | `{T}` añade color de identidad del comandante y sacrificar roba 1 carta; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Dark Petition | Efecto específico probado | Busca cualquier carta a la mano y con Spell Mastery añade `{B}{B}{B}`; `TutorsAndLandsRulingTests`. |
| `Kuja.txt` | Demand Answers | Efecto específico probado | Coste adicional sacrificar artefacto o descartar carta; roba 2 cartas; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Desperate Ritual | Efecto específico probado | Añade `{R}{R}{R}`; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Diabolic Intent | Efecto específico probado | Coste adicional sacrificar criatura y busca cualquier carta a la mano; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Dragonskull Summit | Efecto específico probado | Entra girada salvo controlar Swamp o Mountain; `ProsperManaAndArtifactsTests`. |
| `Kuja.txt` | Dreadhorde Arcanist | Efecto específico probado | Al atacar lanza instantáneo o conjuro del cementerio (MV <= fuerza) gratis y lo exilia al resolver; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Dual Casting | Efecto específico probado | Aura que concede habilidad activada de copiar instantáneo o conjuro; `StackManipulationAndCopyTests`. |
| `Kuja.txt` | Dualcaster Mage | Efecto específico probado | Flash y ETB copia instantáneo o conjuro en la pila con nuevos objetivos; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Fatal Push | Efecto específico probado | Destruye criatura de MV <= 2 o MV <= 4 con Revolt; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Fated Firepower | Efecto específico probado | Reemplazo de daño adicional ligado a contadores Fire; `StaticAndReplacementCardsTests`. |
| `Kuja.txt` | Feed the Swarm | Efecto específico probado | Destruye criatura o encantamiento rival y pierde vida igual a su MV; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Fellwar Stone | Efecto específico probado | Produce colores que pueda generar una tierra rival; `ProsperManaAndArtifactsTests`. |
| `Kuja.txt` | Fury Storm | Efecto específico probado | Copia hechizo objetivo más copias adicionales por lanzamientos del comandante; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Great Hall of the Biblioplex | Efecto específico probado | `{T}, Pay 1 life` añade color, `{5}` anima como Wizard 2/4 que gana `+1/+0` con instantáneos/conjuros; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Guttersnipe | Efecto específico probado | Cada instantáneo o conjuro propio hace 2 daños a cada oponente; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Harmonic Prodigy | Efecto específico probado | Prowess y duplica disparadores de Wizards/Shamans propios; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Hellish Rebuke | Efecto específico probado | Permanentes rivales que dañen al lanzador este turno se sacrifican y su controlador pierde 2 vidas; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Kuja, Genome Sorcerer | Efecto específico probado | End Step crea Wizard 0/1 girado, transforma con 4+ Wizards en Trance Kuja y duplica daño de Wizards; `KujaCompletionTests` (P-21), `DamageReplacementAndPowerDoublerTests`. |
| `Kuja.txt` | Luxury Suite | Efecto específico probado | Entra enderezada con dos o más oponentes; `ProsperManaAndArtifactsTests`. |
| `Kuja.txt` | Mages' Contest | Efecto específico probado | Puja interactiva de vidas; el ganador pierde esas vidas y si gana el lanzador contrarresta el hechizo; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Might of the Meek | Efecto específico probado | Otorga Trample hasta fin de turno (+1/+0 con Mouse) y roba 1 carta; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Mind Stone | Efecto específico probado | `{T}` añade `{C}` y `{1}, {T}`, sacrificar roba 1 carta; `MultiDeckStaticAndManaStaplesTests`, `YgraDeckCompletionTests`. |
| `Kuja.txt` | Mishra's Bauble | Efecto específico probado | `{T}`, sacrificar revela el tope de biblioteca objetivo y roba 1 carta en el próximo Upkeep; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Night's Whisper | Efecto específico probado | Roba 2 cartas y pierde 2 vidas; `MultiDeckStapleTriggersTests`. |
| `Kuja.txt` | Peer into the Abyss | Efecto específico probado | Jugador objetivo roba mitad de biblioteca y pierde mitad de vidas; `ProsperSpellsTests`. |
| `Kuja.txt` | Phyrexian Arena | Efecto específico probado | Upkeep roba 1 carta y pierde 1 vida; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Pile On | Efecto específico probado | Convoke, destruye criatura o planeswalker y Surveil 2; `EmblemsAndConvokeTests`. |
| `Kuja.txt` | Plumb the Forbidden | Efecto específico probado | Sacrifica criaturas opcionales creando 1 copia por sacrificio; roba 1 y pierde 1 vida; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Pyretic Ritual | Efecto específico probado | Añade `{R}{R}{R}`; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Pyroblast | Efecto específico probado | Modal: contrarresta hechizo azul o destruye permanente azul; `ModalAndXSpellTests`. |
| `Kuja.txt` | Rakdos Locket | Efecto específico probado | `{T}` añade `{B}` o `{R}` y `{4}, {T}`, sacrificar roba 2 cartas; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Rakdos Signet | Efecto específico probado | `{1}, {T}` añade `{B}{R}`; `ManaCostAndPaymentTests`. |
| `Kuja.txt` | Red Elemental Blast | Efecto específico probado | Modal: contrarresta hechizo azul o destruye permanente azul; `ModalAndXSpellTests`. |
| `Kuja.txt` | Repeated Reverberation | Efecto específico probado | Copia dos veces el siguiente instantáneo, conjuro o habilidad de lealtad; `StackManipulationAndCopyTests`. |
| `Kuja.txt` | Reverberate | Efecto específico probado | Copia instantáneo o conjuro objetivo en la pila con nuevos objetivos; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Sazacap's Brew | Efecto específico probado | Gift Fish, descarte adicional, roba 2 y `+2/+0`; `StationAndGiftTests`. |
| `Kuja.txt` | Scheming Symmetry | Efecto específico probado | Dos jugadores buscan carta al tope de su biblioteca; `AllSearchersPromptTests`. |
| `Kuja.txt` | Seer's Lantern | Efecto específico probado | `{T}` añade `{C}` y `{2}, {T}` ejecuta Scry 1; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Sign in Blood | Efecto específico probado | Jugador objetivo roba 2 cartas y pierde 2 vidas; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Solemn Simulacrum | Efecto específico probado | ETB busca básica girada y al morir roba 1 carta; `ActivatedAbilitiesAndTriggersTests`. |
| `Kuja.txt` | Terminate | Efecto específico probado | Destruye criatura objetivo sin regeneración; `AurasAndVehiclesBlockThreeTests`, `BelloVehiclesEnchantmentsAndSpellsTests`. |
| `Kuja.txt` | Thrill of Possibility | Efecto específico probado | Coste adicional de descartar 1 carta y roba 2; `DiscardCostAndHandAbilitiesTests`. |
| `Kuja.txt` | Tomik, Izzet Sparkmage | Efecto específico probado | Añade `+1` al daño no-combate a oponentes o sus permanentes; `DamageReplacementAndPowerDoublerTests`. |
| `Kuja.txt` | Tormenting Voice | Efecto específico probado | Coste adicional de descartar 1 carta y roba 2; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Transpose | Efecto específico probado | Roba 1, descarta 1, pierde 1 vida, crea Wizard 0/1 desde mano y Rebound al siguiente Upkeep; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Twinflame | Efecto específico probado | Crea ficha copia con Haste de criatura controlada y la exilia en el próximo End Step; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Unexpected Windfall | Efecto específico probado | Descarta 1 carta, roba 2 y crea 2 Treasures; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Wayfarer's Bauble | Efecto específico probado | `{2}, {T}`, sacrificar busca básica al campo girada; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Wheel of Misfortune | Efecto específico probado | Elección secreta de número por jugador: el máximo recibe daño y quienes no eligen el mínimo descartan y roban 7; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Wrenn's Resolve | Efecto específico probado | Exilia las 2 cartas superiores con permiso jugable hasta fin del próximo turno; `KujaCompletionTests` (P-21). |
| `Kuja.txt` | Zada, Hedron Grinder | Efecto específico probado | Copia hechizo de objetivo único para cada otra criatura propia; `StackManipulationAndCopyTests`. |
| `Kuja.txt` | Zealous Conscripts | Efecto específico probado | Haste y ETB toma control de permanente objetivo hasta fin de turno, lo endereza y le da Haste; `KujaCompletionTests` (P-21). |
| `polilla.txt` | All Will Be One | Efecto específico probado | Poner contadores en permanente dispara daño a objetivo rival; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Ash Barrens | Efecto específico probado | `{T}` añade `{C}` y Basic landcycling `{1}` busca básica a la mano; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Basilisk Collar | Efecto específico probado | Equip `{2}` concede Deathtouch y Lifelink en Capa 6; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Blackcleave Cliffs | Efecto específico probado | Entra girada salvo controlar dos o menos otras tierras y añade `{B}` o `{R}`; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Blood Artist | Efecto específico probado | Criatura que muere drena 1 vida a jugador objetivo; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Bloodfell Caves | Efecto específico probado | Entra girada, ETB gana 1 vida y añade `{B}` o `{R}`; `KeywordsAndPreventionBlockThreeTests`. |
| `polilla.txt` | Brash Taunter | Efecto específico probado | Indestructible, lucha activada y al recibir daño hace ese daño a oponente; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Enchanter's Bane | Efecto específico probado | End Step ofrece al controlador del encantamiento objetivo sacrificarlo o recibir daño igual a su MV; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Exotic Orchard | Efecto específico probado | Produce colores que pueda generar una tierra rival sin recursión infinita; `TutorsAndLandsRulingTests`. |
| `polilla.txt` | Falkenrath Noble | Efecto específico probado | Criatura que muere drena 1 vida a jugador objetivo; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Fate Unraveler | Efecto específico probado | Cada vez que un oponente roba una carta recibe 1 daño; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Fear of Burning Alive | Efecto específico probado | ETB y Delirium disparan daño adicional; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Foreboding Ruins | Efecto específico probado | Entra enderezada revelando Swamp o Mountain de la mano; `ProsperManaAndArtifactsTests`, `TutorsAndLandsRulingTests`. |
| `polilla.txt` | Geothermal Bog | Efecto específico probado | Entra girada con subtipos Swamp y Mountain; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Grab the Prize | Efecto específico probado | Coste adicional de descartar 1 carta, roba 2 y 2 daño si no era tierra; `DiscardCostAndHandAbilitiesTests`. |
| `polilla.txt` | Graven Cairns | Efecto específico probado | Filterland `{B/R}` produce `{B}{B}`, `{B}{R}` o `{R}{R}`; `MultiverseCompletionLandsTests`. |
| `polilla.txt` | Gray Merchant of Asphodel | Efecto específico probado | ETB drena vida según devoción a negro; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Imp's Mischief | Efecto específico probado | Redirige objetivo único en la pila y pierde vida igual al MV; `StackManipulationAndCopyTests`. |
| `polilla.txt` | Infernal Grasp | Efecto específico probado | Destruye criatura objetivo y el lanzador pierde 2 vidas; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Jet Medallion | Efecto específico probado | Reduce `{1}` el coste de hechizos negros controlados; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Karazikar, the Eye Tyrant | Efecto específico probado | Al atacar gira criatura defensora; ataque entre oponentes hace robar 1 y perder 1 vida a ambos; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Leechridden Swamp | Efecto específico probado | Entra girada, subtipo Swamp y `{B}, {T}` drena 1 con 2+ permanentes negros; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Malakir Rebirth // Malakir Mire | Efecto específico probado | Cara frontal devuelve criatura al morir pagando 2 vidas; cara posterior tierra girada `{B}`; `DoubleFacedAndTokenTests`. |
| `polilla.txt` | Massacre Wurm | Efecto específico probado | ETB da `-2/-2` a criaturas rivales y drenaje de 2 vidas al morir; `GroupTwoRulingFixesTests`. |
| `polilla.txt` | Mogis, God of Slaughter | Efecto específico probado | Devoción B+R < 7 quita tipo Creature; Upkeep rival ofrece sacrificar criatura o 2 daño; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Ob Nixilis Reignited | Efecto específico probado | `+1` roba/pierde vida, `-3` destruye criatura y `-8` emblema; `EmblemsAndConvokeTests`, `PlaneswalkerCombatAndDamageTests`. |
| `polilla.txt` | Ob Nixilis, Captive Kingpin | Efecto específico probado | Oponente pierde exactamente 1 vida → `+1/+1` y exilia tope jugable; `PlayFromExileBlockTwoTests`. |
| `polilla.txt` | Painful Quandary | Efecto específico probado | Cada hechizo rival exige descartar 1 carta o perder 5 vidas; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Persistent Constrictor | Efecto específico probado | Upkeep rival pierde 1 vida y `-1/-1` opcional a criatura rival; Persist devuelve con `-1/-1`; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Pestilence | Efecto específico probado | `{B}` hace 1 daño a cada criatura y jugador; End Step sin criaturas se sacrifica; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Rakdos Charm | Efecto específico probado | Tres modos: exiliar cementerio, destruir artefacto o daño por criaturas; `ModalAndXSpellTests`, `DamageReplacementAndPowerDoublerTests`. |
| `polilla.txt` | Rakdos, Lord of Riots | Efecto específico probado | Restricción de lanzamiento y reducción de coste de criaturas por vida perdida rival; `StaticAndReplacementCardsTests`. |
| `polilla.txt` | Roiling Vortex | Efecto específico probado | Upkeep 1 daño, castigo a hechizos gratis y `{R}` impide ganar vida ese turno; `DeckCardsBlockTwoTests`, `KeywordsAndPreventionBlockThreeTests`. |
| `polilla.txt` | Scorpion's Sting | Efecto específico probado | Criatura objetivo recibe `-3/-3` hasta fin de turno; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Séance Board | Efecto específico probado | Morbid añade contadores Soul y genera maná según contadores; `PreparedAdventureRoomAndMorbidTests`. |
| `polilla.txt` | Shadowblood Ridge | Efecto específico probado | `{1}, {T}` añade `{B}{R}`; `ProsperManaAndArtifactsTests`. |
| `polilla.txt` | Shivan Gorge | Efecto específico probado | `{T}` añade `{C}` y `{2}{R}, {T}` hace 1 daño a cada oponente; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Solphim, Mayhem Dominus | Efecto específico probado | Duplica daño no-combate a oponentes y sus permanentes; `DamageReplacementAndPowerDoublerTests`, `LayerAndDamageReplacementTests`. |
| `polilla.txt` | Spinerock Knoll | Efecto específico probado | Hideaway 4 al entrar y permiso gratis si un oponente recibió 7+ daño; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Sulfuric Vortex | Efecto específico probado | Upkeep hace 2 daño al jugador activo e impide ganar vidas; `KeywordsAndPreventionBlockThreeTests`, `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Syr Konrad, the Grim | Efecto específico probado | Dispara 1 daño a cada oponente cuando mueren/dejan cementerio criaturas y `{1}{B}` muele; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Tainted Peak | Efecto específico probado | `{T}` añade `{C}`, o `{B}`/`{R}` si controlas un Swamp; `TutorsAndLandsRulingTests`. |
| `polilla.txt` | Talisman of Indulgence | Efecto específico probado | `{T}` añade `{C}` gratis o `{B}`/`{R}` haciéndose 1 daño; `ProsperManaAndArtifactsTests`. |
| `polilla.txt` | Temple of Malice | Efecto específico probado | Entra girada, ETB dispara Scry 1 y añade `{B}` o `{R}`; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Temple of the False God | Efecto específico probado | Añade `{C}{C}` solo si controlas 5 o más tierras; `TutorsAndLandsRulingTests`. |
| `polilla.txt` | The Lord of Pain | Efecto específico probado | Oponentes no ganan vida y el primer hechizo de cada turno hace daño igual a su MV a otro jugador; `KeywordsAndPreventionBlockThreeTests`, `PolillaCompletionTests` (P-21). |
| `polilla.txt` | The Red Terror | Efecto específico probado | Cada vez que una fuente roja propia hace daño añade contador `+1/+1`; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | The Rollercrusher Ride | Efecto específico probado | Con Delirium duplica daño no-combate a criaturas rivales; `DeckCardsBlockTwoTests`. |
| `polilla.txt` | Thought Vessel | Efecto específico probado | Elimina tamaño máximo de mano y añade `{C}`; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Torbran, Thane of Red Fell | Efecto específico probado | Fuentes rojas propias hacen `+2` daño adicional a oponentes y sus permanentes; `LayerAndDamageReplacementTests`. |
| `polilla.txt` | Tragic Slip | Efecto específico probado | Da `-1/-1` o `-13/-13` con Morbid hasta fin de turno; `CardAuditAndPhyrexianTests`. |
| `polilla.txt` | Untimely Malfunction | Efecto específico probado | Modal: destruye artefacto, redirige objetivo o impide bloquear; `StackManipulationAndCopyTests`. |
| `polilla.txt` | Witch's Clinic | Efecto específico probado | `{T}` añade `{C}` y `{2}, {T}` concede Lifelink al comandante objetivo; `PolillaCompletionTests` (P-21). |
| `polilla.txt` | Withering Torment | Efecto específico probado | Destruye criatura o encantamiento objetivo y pierde 2 vidas; `PolillaCompletionTests` (P-21). |
| `Korvold.txt` | Ad Nauseam | Efecto específico probado | Revela tope a la mano perdiendo vida igual al MV con bucle opcional de continuar o detener; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Aftermath Analyst | Efecto específico probado | ETB muele 3 cartas y `{3}{G}`, sacrificar devuelve todas las tierras del cementerio giradas; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Cabal Coffers | Efecto específico probado | `{2}, {T}` añade `{B}` por cada Swamp controlado (incluyendo efecto de Urborg); `ProsperManaAndArtifactsTests` (P-24). |
| `Korvold.txt` | Cavalier of Flame | Efecto específico probado | `{1}{R}` da `+1/+0` y Haste, ETB descarta/roba y al morir hace daño por tierras en cementerio; `DiscardCostAndHandAbilitiesTests`, `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Chandra's Ignition | Efecto específico probado | Criatura objetivo hace daño igual a su fuerza a cada otra criatura y cada oponente; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Chatterfang, Squirrel General | Efecto específico probado | Al crear fichas crea además igual cantidad de Squirrels 1/1 y `{B}`, sacrificar Squirrels da `+X/-X`; `NewDeckCommanderMechanicsTests`, `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Chthonian Nightmare | Efecto específico probado | ETB otorga 3 `{E}` y a velocidad de conjuro sacrifica criatura y vuelve a la mano pagando `{E}` para reanimar criatura; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | City of Brass | Efecto específico probado | `{T}` añade cualquier color de maná y dispara 1 daño al controlador al girarse; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Deathcap Glade | Efecto específico probado | Entra girada salvo controlar 2+ otras tierras y añade `{B}` o `{G}`; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Deathrite Shaman | Efecto específico probado | Exilia tierra de cementerio para 1 maná de cualquier color, instantáneo/conjuro para drenar 2 a oponentes y criatura para ganar 2 vidas; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Defense Grid | Efecto específico probado | Aumenta en `{3}` el coste de hechizos lanzados fuera del turno propio; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Dosan the Falling Leaf | Efecto específico probado | Restringe el lanzamiento de hechizos únicamente al turno del jugador activo; `StaticAndReplacementCardsTests`. |
| `Korvold.txt` | Dryad Arbor | Efecto específico probado | Tierra criatura Forest 1/1 verde con mareo de invocación y buscable por subtipo; `TutorsAndLandsRulingTests`, `DeckLibrarySearchTests`. |
| `Korvold.txt` | Evendo Brushrazer | Efecto específico probado | Sacrifica tierra para exiliar tope jugable este turno y añade `{R}`/`{G}` según sacrificios; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Evendo, Waking Haven | Efecto específico probado | Station acumula contadores y al umbral genera `{G}` por cada criatura controlada; `StationAndGiftTests`. |
| `Korvold.txt` | Exploration | Efecto específico probado | Permite jugar una tierra adicional en cada turno propio; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Hearthhull, the Worldseed | Efecto específico probado | Station desbloquea robo/tierras adicionales y drenaje al sacrificar tierras; `StationAndGiftTests`. |
| `Korvold.txt` | Ignoble Hierarch | Efecto específico probado | Exalted da `+1/+1` al atacante solitario y `{T}` añade `{B}`, `{R}` o `{G}`; `CombatTriggersAndTrampleTests`. |
| `Korvold.txt` | Imperial Recruiter | Efecto específico probado | ETB busca criatura de fuerza 2 o menos en la biblioteca y la pone en la mano; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Impulsive Pilferer | Efecto específico probado | Al morir crea un Treasure y soporta Encore desde el cementerio; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Lotus Cobra | Efecto específico probado | Landfall permite añadir 1 maná del color elegido; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Lumra, Bellow of the Woods | Efecto específico probado | P/T iguales a tierras controladas; ETB muele 4 y devuelve todas las tierras del cementerio giradas; `StarStatsAndLandAnimationTests`, `ActivatedAbilitiesAndTriggersTests`. |
| `Korvold.txt` | Mahadi, Emporium Master | Efecto específico probado | End Step crea un Treasure por cada criatura que murió este turno; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Nissa, Resurgent Animist | Efecto específico probado | Landfall añade `{G}` o cualquier color y la segunda vez cada turno revela hasta Elf/Elemental a la mano; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Opposition Agent | Efecto específico probado | Flash e intercepta búsquedas rivales exiliando la carta para que puedas jugarla; `StaticAndReplacementCardsTests`, `TutorsAndLandsRulingTests`. |
| `Korvold.txt` | Polluted Delta | Efecto específico probado | Paga 1 vida y se sacrifica para buscar Island o Swamp al campo; `MultiverseCompletionLandsTests` (P-21). |
| `Korvold.txt` | Ragavan, Nimble Pilferer | Efecto específico probado | Daño de combate a jugador crea Treasure y exilia tope rival jugable; `CombatTriggersAndTrampleTests`. |
| `Korvold.txt` | Rain of Filth | Efecto específico probado | Concede a tus tierras hasta fin de turno «Sacrificar esta tierra: añade `{B}`»; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Ruthless Technomancer | Efecto específico probado | ETB ofrece sacrificar otra criatura para crear Treasures iguales a su fuerza; `{2}{B}`, sacrificar X artefactos reanima criatura de fuerza <= X; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Rydia, Summoner of Mist | Efecto específico probado | Landfall ofrece descartar 1 para robar 1; `{X}, {T}` a conjuro reanima Saga del cementerio con contador Finality y Haste; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Shifting Woodland | Efecto específico probado | Entra girada salvo Forest y con Delirium `{2}{G}{G}` copia permanente de tu cementerio hasta fin de turno; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Simian Spirit Guide | Efecto específico probado | Habilidad de maná desde la mano exilia la carta y añade `{R}`; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Skittering Precursor | Efecto específico probado | Al sacrificar otro permanente no ficha crea un Eldrazi Spawn 0/1; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Snow-Covered Forest | Soporte genérico probado | Tierra básica de nieve usada en pruebas de juego y producción de maná. |
| `Korvold.txt` | Snow-Covered Mountain | Soporte genérico probado | Tierra básica de nieve usada en pruebas de juego y producción de maná. |
| `Korvold.txt` | Snow-Covered Swamp | Soporte genérico probado | Tierra básica de nieve usada en pruebas de juego y producción de maná. |
| `Korvold.txt` | Spire Garden | Efecto específico probado | Entra enderezada con dos o más oponentes (3P/4P) y añade `{R}` o `{G}`; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Squandered Resources | Efecto específico probado | Sacrificar una tierra añade 1 maná de un color que pueda producir; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Strip Mine | Efecto específico probado | `{T}` añade `{C}` y `{T}`, sacrificar destruye tierra objetivo; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Summer Bloom | Efecto específico probado | Permite jugar hasta tres tierras adicionales este turno; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Temur Battle Rage | Efecto específico probado | Concede Double Strike y con Ferocious (fuerza >= 4) también Trample hasta fin de turno; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Tinder Wall | Efecto específico probado | Sacrificar añade `{R}{R}` y `{R}`, sacrificar hace 2 daño a criatura bloqueada; `CardAuditAndPhyrexianTests`. |
| `Korvold.txt` | Undergrowth Stadium | Efecto específico probado | Entra enderezada con dos o más oponentes (3P/4P) y añade `{B}` o `{G}`; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Urborg, Tomb of Yawgmoth | Efecto específico probado | Concede subtipo Swamp y producción de `{B}` a todas las tierras en Capa 4; `SpellEffectsAndTargetingTests`. |
| `Korvold.txt` | Veil of Summer | Efecto específico probado | Roba 1 si un oponente lanzó azul/negro este turno, protege hechizos propios de contrarrestar y da Hexproof de azul/negro; `StaticAndReplacementCardsTests`, `KeywordsAndPreventionBlockThreeTests`. |
| `Korvold.txt` | Verdant Catacombs | Efecto específico probado | Paga 1 vida y se sacrifica para buscar Swamp o Forest al campo; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Warrior's Oath | Efecto específico probado | Concede un turno extra tras el actual y hace perder la partida en el End Step de ese turno extra; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Wasteland | Efecto específico probado | `{T}` añade `{C}` y `{T}`, sacrificar destruye tierra no básica objetivo; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Wooded Foothills | Efecto específico probado | Paga 1 vida y se sacrifica para buscar Mountain o Forest al campo; `KorvoldCompletionTests` (P-21). |
| `Korvold.txt` | Yavimaya, Cradle of Growth | Efecto específico probado | Concede subtipo Forest y producción de `{G}` a todas las tierras en Capa 4; `StaticAndReplacementCardsTests`. |
| `neko waifu.txt` | Alisaie Leveilleur | Efecto específico probado | First strike, Partner with Alphinaud ETB y Dualcast reduce en `{2}` el segundo hechizo del turno; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Alphinaud Leveilleur | Efecto específico probado | Vigilance, Partner with Alisaie ETB y Eukrasia roba 1 carta al lanzar el segundo hechizo del turno; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | An Offer You Can't Refuse | Efecto específico probado | Contrarresta hechizo no criatura objetivo y su controlador crea 2 fichas Treasure; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Arcane Sanctum | Efecto específico probado | Entra girada y añade `{W}`, `{U}` o `{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Azorius Chancery | Efecto específico probado | Entra girada, ETB devuelve una tierra propia a la mano y `{T}` añade `{W}{U}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Baral, Chief of Compliance | Efecto específico probado | Reduce `{1}` instantáneos/conjuros y dispara loot al contrarrestar hechizos; `DeckCardsBlockTwoTests`. |
| `neko waifu.txt` | Censor | Efecto específico probado | Contrarresta hechizo objetivo salvo pagar `{1}` y soporta Cycling `{U}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Choked Estuary | Efecto específico probado | Entra girada salvo revelar Island o Swamp de la mano y añade `{U}` o `{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Contaminated Aquifer | Efecto específico probado | Entra girada con subtipos Island y Swamp; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Counterspell | Efecto específico probado | Contrarresta hechizo objetivo en la pila; `SpellEffectsAndTargetingTests`. |
| `neko waifu.txt` | Curiosity | Efecto específico probado | Aura; cuando la criatura encantada hace daño a un oponente permite robar 1 carta; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Darkwater Catacombs | Efecto específico probado | `{1}, {T}` añade `{U}{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Desolate Mire | Efecto específico probado | `{1}, {T}` añade `{W}{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Dimir Aqueduct | Efecto específico probado | Entra girada, ETB devuelve una tierra propia a la mano y `{T}` añade `{U}{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Disallow | Efecto específico probado | Contrarresta hechizo, habilidad activada o habilidad disparada objetivo en la pila; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Drowned Catacomb | Efecto específico probado | Entra girada salvo controlar Island o Swamp; `MultiverseCompletionLandsTests` (P-21). |
| `neko waifu.txt` | Emet-Selch of the Third Seat | Efecto específico probado | Reduce `{2}` hechizos desde cementerio y al perder vida un oponente (1/turno) lanza instantáneo/conjuro del cementerio exiliándolo al resolver; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Fandaniel, Telophoroi Ascian | Efecto específico probado | Instantáneo/conjuro dispara Surveil 1 y en End Step cada oponente sacrifica criatura no-ficha o pierde 2 vidas por instantáneo/conjuro en tu cementerio; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Fetid Heath | Efecto específico probado | Filterland `{W/B}` añade `{W}{W}`, `{W}{B}` o `{B}{B}`; `MultiverseCompletionLandsTests` (P-21). |
| `neko waifu.txt` | Glacial Fortress | Efecto específico probado | Entra girada salvo controlar Plains o Island; `MultiverseCompletionLandsTests` (P-21). |
| `neko waifu.txt` | Grand Arbiter Augustin IV | Efecto específico probado | Reduce `{1}` hechizos blancos y `{1}` azules propios y suma `{1}` de impuesto a oponentes; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Helm of the Ghastlord | Efecto específico probado | Aura; da `+1/+1` y robo si la criatura es azul, `+1/+1` y descarte rival si es negra; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Idyllic Beachfront | Efecto específico probado | Entra girada con subtipos Plains e Island; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Into the Story | Efecto específico probado | Cuesta `{3}` menos si un oponente tiene 7+ cartas en cementerio y roba 4 cartas; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Island | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| `neko waifu.txt` | Isolated Chapel | Efecto específico probado | Entra girada salvo controlar Plains o Swamp; `MultiverseCompletionLandsTests` (P-21). |
| `neko waifu.txt` | Jin-Gitaxias | Efecto específico probado | Cara frontal roba con no criatura MV ≥3 y `{3}{U}` con 7+ cartas transforma en `The Great Synthesis` (Capítulos I–III y regreso frontal); `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Lyse Hext | Efecto específico probado | Prowess, reduce `{1}` hechizos no criatura y gana Double strike tras lanzar 2+ hechizos no criatura en el turno; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Mana Leak | Efecto específico probado | Contrarresta hechizo objetivo salvo que su controlador pague `{3}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Observed Stasis | Efecto específico probado | Flash, encanta criatura rival, ETB saca de combate y roba por criaturas giradas; quita habilidades y bloquea atacar/bloquear; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Ophidian Eye | Efecto específico probado | Flash Aura; cuando la criatura encantada hace daño a un oponente permite robar 1 carta; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Path to Exile | Efecto específico probado | Exilia criatura objetivo y permite a su controlador buscar una tierra básica girada; `AminatouDeckCoverageTests` (P-21). |
| `neko waifu.txt` | Plains | Soporte genérico probado | Tierra básica usada en pruebas de juego y producción de maná. |
| `neko waifu.txt` | Port Town | Efecto específico probado | Entra girada salvo revelar Plains o Island de la mano y añade `{W}` o `{U}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Prairie Stream | Efecto específico probado | Entra girada salvo controlar 2+ tierras básicas con subtipos Plains e Island; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Primal Amulet | Efecto específico probado | Reduce `{1}` instantáneos/conjuros, acumula contadores de carga y transforma en `Primal Wellspring`; `DoubleFacedAndTokenTests`. |
| `neko waifu.txt` | Propaganda | Efecto específico probado | Impone coste de ataque `{2}` por cada criatura que te ataque; `StaticAndReplacementCardsTests`. |
| `neko waifu.txt` | Relic of Legends | Efecto específico probado | `{T}` o girar una criatura legendaria enderezada propia añade 1 maná de cualquier color; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Scavenger Grounds | Efecto específico probado | `{T}` añade `{C}` y `{2}, {T}`, sacrificar un Desert exilia todos los cementerios; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Shineshadow Snarl | Efecto específico probado | Entra girada salvo revelar Plains o Swamp de la mano y añade `{W}` o `{B}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Skycloud Expanse | Efecto específico probado | `{1}, {T}` añade `{W}{U}`; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Starfall Invocation | Efecto específico probado | Destruye todas las criaturas y con Gift devuelve criatura del cementerio; `StationAndGiftTests`. |
| `neko waifu.txt` | Sunken Hollow | Efecto específico probado | Entra girada salvo controlar 2+ tierras básicas con subtipos Island y Swamp; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Sunken Ruins | Efecto específico probado | Filterland `{U/B}` añade `{U}{U}`, `{U}{B}` o `{B}{B}`; `MultiverseCompletionLandsTests` (P-21). |
| `neko waifu.txt` | Sunlit Marsh | Efecto específico probado | Entra girada con subtipos Plains y Swamp; `NekoWaifuCompletionTests` (P-21). |
| `neko waifu.txt` | Swords to Plowshares | Efecto específico probado | Exilia criatura objetivo y su controlador gana vida igual a su fuerza; `SpellEffectsAndTargetingTests`. |
| `neko waifu.txt` | Underground River | Efecto específico probado | Painland añade `{C}` sin daño o `{U}`/`{B}` haciéndose 1 daño; `AminatouCompletionLandsTests` (P-21). |
| `neko waifu.txt` | White Auracite | Efecto específico probado | `{T}` añade `{W}` y ETB exilia permanente no tierra rival hasta que salga del campo; `NekoWaifuCompletionTests` (P-21). |
| `chunli.txt` | Adarkar Wastes | Efecto específico probado | Painland añade `{C}` sin daño o `{W}`/`{U}` haciéndose 1 daño; `AminatouCompletionLandsTests` (P-21). |
| `chunli.txt` | Aetherize | Efecto específico probado | Devuelve todas las criaturas atacantes a las manos de sus propietarios; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Arch of Orazca | Efecto específico probado | `{5}, {T}` roba 1 carta si controlas 10 o más permanentes; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Archmage Emeritus | Efecto específico probado | Magecraft roba 1 carta cada vez que lanzas o copias un instantáneo o conjuro; `NewDeckCommanderMechanicsTests`, `ActivatedAbilitiesAndTriggersTests`. |
| `chunli.txt` | Bilbo's Gambit | Efecto específico probado | Gift carta; roba cartas y dispara efectos de Gift; `StationAndGiftTests`. |
| `chunli.txt` | Case of the Ransacked Lab | Efecto específico probado | Reduce `{1}` instantáneos/conjuros, se resuelve en End Step con 4+ lanzados y resuelto roba 1 por cada instantáneo/conjuro; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Castle Vantress | Efecto específico probado | Entra girada salvo Island y `{2}{U}{U}, {T}` ejecuta Scry 2; `CardChoiceContinuationTests`. |
| `chunli.txt` | Condemn | Efecto específico probado | Pone criatura atacante objetivo al fondo de la biblioteca y su controlador gana vida igual a su resistencia; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Consider | Efecto específico probado | Surveil 1 interactivo y roba 1 carta; `CardChoiceSpellsTests`. |
| `chunli.txt` | Curate | Efecto específico probado | Surveil 2 interactivo y roba 1 carta; `CardChoiceSpellsTests`. |
| `chunli.txt` | Cyclonic Rift | Efecto específico probado | Devuelve permanente no tierra rival o con Overload todos los permanentes no tierra rivales; `MultiTargetAndCastOptionsBlockFourTests`. |
| `chunli.txt` | Dig Through Time | Efecto específico probado | Delve exilia cartas del cementerio para descontar `{1}` cada una; mira top 7, pone 2 en mano y el resto al fondo; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Disenchant | Efecto específico probado | Destruye artefacto o encantamiento objetivo; `SpellEffectsAndTargetingTests`. |
| `chunli.txt` | Enlightened Tutor | Efecto específico probado | Busca artefacto o encantamiento, baraja y lo coloca al tope de la biblioteca; `TutorsAndLandsRulingTests`. |
| `chunli.txt` | Faerie Mastermind | Efecto específico probado | Roba 1 cuando un oponente roba su segunda carta en un turno y `{3}{U}` hace robar 1 a cada jugador; `DeckCardsBlockTwoTests`. |
| `chunli.txt` | Final Showdown | Efecto específico probado | Spree multimodo: quita habilidades, da Indestructible o destruye todas las criaturas; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Flooded Strand | Efecto específico probado | Paga 1 vida y se sacrifica para buscar Plains o Island al campo; `MultiverseCompletionLandsTests` (P-21). |
| `chunli.txt` | Fortified Beachhead | Efecto específico probado | Entra girada salvo revelar/controlar Soldier y `{5}, {T}` da `+1/+1` a tus Soldiers hasta fin de turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Hallowed Fountain | Efecto específico probado | Shockland Plains/Island con pago opcional de 2 vidas para entrar enderezada; `MultiverseCompletionLandsTests` (P-21). |
| `chunli.txt` | High Tide | Efecto específico probado | Durante el turno, girar un Island añade `{U}` adicional; `GroupTwoRulingFixesTests`. |
| `chunli.txt` | Hurkyl, Master Wizard | Efecto específico probado | End Step revela top 5 y permite poner en mano cartas cuyos tipos coincidan con hechizos no criatura lanzados este turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Irrigated Farmland | Efecto específico probado | Entra girada con subtipos Plains e Island y soporta Cycling `{2}`; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Leap | Efecto específico probado | Criatura objetivo gana Flying hasta fin de turno y roba 1 carta; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Leonin Lightscribe | Efecto específico probado | Magecraft da `+1/+1` a todas tus criaturas hasta fin de turno al lanzar o copiar instantáneo/conjuro; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Mangara, the Diplomat | Efecto específico probado | Lifelink; roba 1 cuando un oponente te ataca con 2+ criaturas y cuando lanza su segundo hechizo en un turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Maze of Ith | Efecto específico probado | `{T}` endereza criatura atacante objetivo y previene todo su daño de combate durante el turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Merchant Scroll | Efecto específico probado | Busca instantáneo azul en la biblioteca y lo pone en la mano; `TutorsAndLandsRulingTests`. |
| `chunli.txt` | Mercurial Spelldancer | Efecto específico probado | Acumula contadores Oil al lanzar no criatura y al hacer daño de combate permite copiar el siguiente instantáneo/conjuro; `StackManipulationAndCopyTests`. |
| `chunli.txt` | Metallurgic Summonings | Efecto específico probado | Instantáneo/conjuro crea Construct X/X; `{3}{U}{U}`, exiliar devuelve instantáneos/conjuros del cementerio con 6+ artefactos; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Mindsplice Apparatus | Efecto específico probado | Upkeep añade contador Oil y reduce en 1 por contador el coste de instantáneos y conjuros; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Mother of Runes | Efecto específico probado | `{T}` otorga protección contra color a criatura controlada objetivo hasta fin de turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Mystic Gate | Efecto específico probado | Filterland `{W/U}` añade `{W}{W}`, `{W}{U}` o `{U}{U}`; `MultiverseCompletionLandsTests` (P-21). |
| `chunli.txt` | Mystic Sanctuary | Efecto específico probado | Entra girada salvo 3+ otros Islands; ETB enderezada permite poner instantáneo/conjuro del cementerio al tope; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Mystical Tutor | Efecto específico probado | Busca instantáneo o conjuro, baraja y lo coloca al tope de la biblioteca; `TutorsAndLandsRulingTests`. |
| `chunli.txt` | Nexus of Fate | Efecto específico probado | Concede turno extra y se baraja en la biblioteca en vez de ir al cementerio desde cualquier zona; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Nimbus Maze | Efecto específico probado | `{T}` añade `{C}`, `{W}` si controlas Island y `{U}` si controlas Plains; `TutorsAndLandsRulingTests`. |
| `chunli.txt` | Opt | Efecto específico probado | Scry 1 interactivo y roba 1 carta; `CardChoiceSpellsTests`. |
| `chunli.txt` | Otawara, Soaring City | Efecto específico probado | Channel desde la mano devuelve artefacto, criatura, encantamiento o planeswalker rival a la mano; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Peel from Reality | Efecto específico probado | Multi-objetivo: devuelve criatura propia objetivo y criatura rival objetivo a sus manos; `MultiTargetAndCastOptionsBlockFourTests`. |
| `chunli.txt` | Perch Protection | Efecto específico probado | Crea Birds 2/2 voladores y con Gift concede protección y turno extra al oponente; `StationAndGiftTests`. |
| `chunli.txt` | Primal Amulet // Primal Wellspring | Efecto específico probado | Reduce `{1}` instantáneos/conjuros, acumula contadores de carga y transforma en `Primal Wellspring`; `DoubleFacedAndTokenTests`. |
| `chunli.txt` | Pull from Eternity | Efecto específico probado | Coloca carta exiliada boca arriba objetivo en el cementerio de su propietario; `AminatouCompletionSpellsAndPermanentsTests` (P-21). |
| `chunli.txt` | Reins of Power | Efecto específico probado | Endereza e intercambia el control de criaturas con oponente objetivo hasta fin de turno con Haste; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Restoration Magic | Efecto específico probado | Tiered (Cure/Cura/Curaga): Hexproof e Indestructible a objetivo o todos tus permanentes y ganancia de 0/3/6 vidas; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Rivendell | Efecto específico probado | `{1}{U}, {T}` ejecuta Scry 2 si controlas una criatura legendaria; `CardChoiceContinuationTests`. |
| `chunli.txt` | Seachrome Coast | Efecto específico probado | Fastland: entra girada salvo controlar 2 o menos otras tierras y añade `{W}` o `{U}`; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Sentinel Tower | Efecto específico probado | Cada instantáneo o conjuro lanzado en tu turno hace daño igual al conteo acumulado del turno a cualquier objetivo; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Shadow Rift | Efecto específico probado | Criatura objetivo gana Shadow hasta fin de turno y roba 1 carta; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Show of Confidence | Efecto específico probado | Da contador `+1/+1` y Vigilance hasta fin de turno a criatura objetivo; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Single Combat | Efecto específico probado | Cada jugador elige 1 criatura/planeswalker y sacrifica el resto; bloquea lanzar criaturas/planeswalkers hasta tu próximo fin de turno; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Snap | Efecto específico probado | Devuelve criatura objetivo a la mano y endereza hasta dos tierras; `SpellEffectsAndTargetingTests`. |
| `chunli.txt` | Solve the Equation | Efecto específico probado | Busca instantáneo o conjuro en la biblioteca y lo pone en la mano; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Sphinx-Bone Wand | Efecto específico probado | Instantáneo/conjuro permite poner contador Charge y hacer daño igual a los contadores a cualquier objetivo; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Stenn, Paranoid Partisan | Efecto específico probado | `{1}{W}{U}` parpadea/endereza a Stenn y limpia el daño marcado; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Supreme Verdict | Efecto específico probado | No puede ser contrarrestado y destruye todas las criaturas; `RulingComplianceTests`. |
| `chunli.txt` | Swiftfoot Boots | Efecto específico probado | Equip `{1}` anexa a criatura controlada y concede Hexproof y Haste en Capa 6; `ActivatedAbilitiesAndTriggersTests`. |
| `chunli.txt` | Take Up the Shield | Efecto específico probado | Pone contador `+1/+1` y da Lifelink e Indestructible hasta fin de turno; `KeywordsAndPreventionBlockThreeTests`. |
| `chunli.txt` | Talrand, Sky Summoner | Efecto específico probado | Lanzar instantáneo o conjuro crea Drake 2/2 volador; `CardAuditAndPhyrexianTests`. |
| `chunli.txt` | Thought Scour | Efecto específico probado | Jugador objetivo muele 2 cartas y el lanzador roba 1 carta; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Time Wipe | Efecto específico probado | Devuelve criatura propia a la mano y destruye todas las demás criaturas; `CardChoiceSpellsTests`. |
| `chunli.txt` | Vega, the Watcher | Efecto específico probado | Roba 1 carta cuando lanzas un hechizo desde fuera de tu mano; `DeckCardsBlockTwoTests`. |
| `chunli.txt` | Whir of Invention | Efecto específico probado | Improvise/X busca artefacto con MV <= X al campo de batalla; `ChunLiCompletionTests` (P-21). |
| `chunli.txt` | Windfall | Efecto específico probado | Cada jugador descarta su mano y roba igual al mayor número de cartas descartadas; `ChunLiCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Abrade | Efecto específico probado | Modal: 3 daño a criatura objetivo o destruir artefacto objetivo; `ProsperSpellsTests` (P-24). |
| `rootha_casino mage.txt` | Abstract Paintmage | Efecto específico probado | En Main 1 añade `{U}{R}` para instantáneos y conjuros; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Abstract Performance | Efecto específico probado | Exilia dos pilas de 4; oponente envía una al cementerio y de la otra lanzas 1 gratis y el resto a la mano; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Ashling, Rekindled // Ashling, Rimebound | Efecto específico probado | ETB/transformar loot opcional; Main 1 paga `{U}`/`{R}` para transformar y en Rimebound añade 2 manás; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Ashling's Command | Efecto específico probado | Elige 2 de 4 modos: copiar Elemental, robar 2, 2 daño a criaturas de jugador o crear 2 Treasures; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Blatant Thievery | Efecto específico probado | Toma el control de un permanente elegido de cada oponente; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Cascade Bluffs | Efecto específico probado | Filterland `{U/R}` añade `{U}{U}`, `{U}{R}` o `{R}{R}`; `MultiverseCompletionLandsTests` (P-21). |
| `rootha_casino mage.txt` | Coastal Peak | Efecto específico probado | Entra girada con subtipos Island y Mountain y soporta Cycling `{2}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Cursed Mirror | Efecto específico probado | `{T}` añade `{R}` y ETB puede copiar cualquier criatura del campo hasta fin de turno con Haste; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Dirgur Focusmage // Braingeyser | Efecto específico probado | Reduce `{1}` instantáneos/conjuros, se prepara al lanzar instantáneo/conjuro MV ≥5 de mano y `Braingeyser` roba X; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Expressive Iteration | Efecto específico probado | Top 3: 1 a la mano, 1 exiliada jugable este turno y 1 al fondo; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Ferrous Lake | Efecto específico probado | `{1}, {T}` añade `{U}{R}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Flame of Anor | Efecto específico probado | Elige 1 modo (o 2 si controlas Wizard): robar 2, destruir artefacto o 5 daño a criatura; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Flood of Tears | Efecto específico probado | Devuelve no tierras a la mano y si devolviste 4+ no fichas propias permite poner un permanente de la mano al campo; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Flow State | Efecto específico probado | Top 3: 1 a la mano (o 2 si tienes instantáneo y conjuro en cementerio) y el resto al fondo; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Frostboil Snarl | Efecto específico probado | Entra girada salvo revelar Island o Mountain de la mano y añade `{U}` o `{R}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Furygale Flocking | Efecto específico probado | Reduce `{1}` por instantáneo/conjuro en tu cementerio y crea 2 Elementals 3/3 voladores con Haste por oponente; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Galazeth Prismari | Efecto específico probado | ETB crea Treasure y concede `{T}`: 1 maná de cualquier color a tus artefactos; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Goblin Electromancer | Efecto específico probado | Reduce `{1}` el coste de instantáneos y conjuros que lances; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Goldspan Dragon | Efecto específico probado | Crea Treasure al atacar/ser objetivo y tus Treasures producen 2 manás; `ProsperCreaturesTests` (P-24). |
| `rootha_casino mage.txt` | Goliath Daydreamer | Efecto específico probado | Exilia instantáneos/conjuros lanzados de mano con contador Dream y al atacar lanza uno gratis; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Hit the Mother Lode | Efecto específico probado | Discover 10 y crea fichas Treasure giradas iguales a la diferencia `10 - MV`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Mana Geyser | Efecto específico probado | Añade `{R}` por cada tierra girada de oponentes; `ProsperSpellsTests` (P-24). |
| `rootha_casino mage.txt` | Mana Sculpt | Efecto específico probado | Contrarresta hechizo objetivo y si controlas Wizard añade `{C}` igual al maná gastado en tu próximo Main 1; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Molten Tributary | Efecto específico probado | Entra girada con subtipos Island y Mountain; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Omniscience | Efecto específico probado | Permite lanzar hechizos de tu mano sin pagar sus costes de maná; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Prismari Campus | Efecto específico probado | Entra girada, añade `{U}`/`{R}` y `{4}, {T}` ejecuta Scry 1; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Prismari Charm | Efecto específico probado | Modal: Surveil 2 + robar 1, 1 daño a objetivo o devolver permanente no tierra; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Prismari Command | Efecto específico probado | Elige 2 de 4 modos: 2 daño, robar 2/descartar 2, crear Treasure o destruir artefacto; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Rain of Riches | Efecto específico probado | ETB crea 2 Treasures y el primer hechizo con maná de Treasure cada turno dispara Cascade; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Reality Shift | Efecto específico probado | Exilia criatura objetivo y su controlador manifiesta la carta superior de su biblioteca como 2/2 bocabajo; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Reckless Endeavor | Efecto específico probado | Lanza dos d12 y elige uno como daño global a criaturas y el otro como fichas Treasure; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Redoubled Stormsinger | Efecto específico probado | First strike; al atacar crea copias giradas atacantes de fichas criatura que entraron este turno (sacrificio en End Step); `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Relentless Assault | Efecto específico probado | Endereza criaturas que atacaron este turno y añade una fase de combate adicional; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Replication Technique | Efecto específico probado | Demonstrate opcional y crea una copia ficha de permanente propio objetivo; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Resonating Lute | Efecto específico probado | Concede `{T}`: 2 manás de un color a tus tierras y `{T}` roba 1 con 7+ cartas en mano; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Restless Spire | Efecto específico probado | Entra girada, `{U}{R}` anima Elemental 2/1 con First strike en tu turno y al atacar ejecuta Scry 1; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Rite of Replication | Efecto específico probado | Crea 1 copia ficha de criatura objetivo, o 5 copias si se lanzó con Kicker `{5}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Rousing Refrain | Efecto específico probado | Suspend 3—`{1}{R}`; añade `{R}` igual a la mano del oponente objetivo reteniendo maná rojo y se re-exilia con 3 contadores Time; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Scorched Geyser | Efecto específico probado | Entra girada salvo controlar 2+ tierras básicas con subtipos Island y Mountain; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Shantotto, Tactician Magician | Efecto específico probado | Hechizo no criatura da `+X/+0` EOT según maná gastado y roba 1 si X ≥ 4; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Shivan Reef | Efecto específico probado | Painland añade `{C}` sin daño o `{U}`/`{R}` haciéndose 1 daño; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Spectacle Summit | Efecto específico probado | Entra girada, añade `{U}`/`{R}` y `{2}{U}{R}, {T}` ejecuta Surveil 1; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Spirebluff Canal | Efecto específico probado | Fastland: entra girada salvo controlar 2 o menos otras tierras y añade `{U}` o `{R}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Steam Vents | Efecto específico probado | Shockland Island/Mountain con pago opcional de 2 vidas para entrar enderezada; `MultiverseCompletionLandsTests` (P-21). |
| `rootha_casino mage.txt` | Sulfur Falls | Efecto específico probado | Entra girada salvo controlar Island o Mountain; `MultiverseCompletionLandsTests` (P-21). |
| `rootha_casino mage.txt` | Tellah, Great Sage | Efecto específico probado | Hechizo no criatura crea Hero 1/1; con X ≥ 4 roba 2 y con X ≥ 8 se sacrifica haciendo X daño a cada oponente; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Temple of Epiphany | Efecto específico probado | Entra girada, ETB ejecuta Scry 1 y añade `{U}` o `{R}`; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Thunderclap Drake | Efecto específico probado | Flying, reduce `{1}` instantáneos/conjuros y `{2}{U}`, sacrificar copia el próximo instantáneo/conjuro por lanzamientos del comandante; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Treasure Cruise | Efecto específico probado | Delve exilia cartas del cementerio para descontar `{1}` cada una y roba 3 cartas; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Turbulent Springs | Efecto específico probado | Entra girada salvo que los oponentes controlen 8+ tierras con subtipos Island y Mountain; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Volcanic Salvo | Efecto específico probado | Reduce coste según la fuerza total de tus criaturas y hace 6 daño a hasta dos criaturas/planeswalkers; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Volcanic Torrent | Efecto específico probado | Cascade y hace X daño a cada criatura y planeswalker rival según hechizos lanzados este turno; `RoothaCompletionTests` (P-21). |
| `rootha_casino mage.txt` | Volcanic Vision | Efecto específico probado | Devuelve instantáneo/conjuro de tu cementerio a mano, hace su MV en daño a cada criatura rival y se exilia; `RoothaCompletionTests` (P-21). |

## Inventario de los nueve mazos

El test `YgraDeckCoverageMatrixTests` parsea las cantidades con o sin `x`, elimina los sufijos de edición/coleccionista y deduplica por nombre sin distinguir mayúsculas. Para clasificar los nombres aún no listados individualmente, aplica una regla conservadora y reproducible: las filas de evidencia explícita mantienen su categoría; una coincidencia literal del nombre en el código de `MtgEngine.Core` (excluidos `bin`, `obj` y `Testing`) queda como **Solo definición o script** (no demuestra resolución ni prueba); sin fila ni coincidencia, queda como **Sin soporte identificado**. El test no considera un nombre mencionado en una prueba como cobertura si no hay una fila con evidencia revisada.

La línea base reproducible es de **671 nombres distintos en la unión** y **793 entradas únicas sumadas entre listas**. Los conteos de categorías por lista (las listas se solapan) son:

| Archivo del mazo | Cartas únicas | Efecto específico probado | Soporte genérico probado | Solo definición o script | Sin soporte identificado |
|---|---:|---:|---:|---:|---:|
| `Bello The bard.txt` | 85 | 83 | 2 | 0 | 0 |
| `chunli.txt` | 88 | 86 | 2 | 0 | 0 |
| `Korvold.txt` | 97 | 93 | 4 | 0 | 0 |
| `Kuja.txt` | 79 | 77 | 2 | 0 | 0 |
| `lord_windgrace.txt` | 91 | 88 | 3 | 0 | 0 |
| `neko waifu.txt` | 92 | 89 | 3 | 0 | 0 |
| `polilla.txt` | 88 | 86 | 2 | 0 | 0 |
| `rootha_casino mage.txt` | 87 | 85 | 2 | 0 | 0 |
| `ygra_beatdown.txt` | 86 | 84 | 2 | 0 | 0 |
| Unión de los nueve catálogos | 671 | 663 | 8 | 0 | 0 |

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
| Efecto específico probado | 94 | `Abhorrent Oculus`; `Adarkar Wastes`; `Airbender Ascension`; `Aminatou, the Fateshifter`; `Angel of the Ruins`; `Angel's Grace`; `Animate Dead`; `Arcane Signet`; `Archaeomancer`; `Authority of the Consuls`; `Aven Mindcensor`; `Blasphemous Edict`; `Blind Obedience`; `Buried Alive`; `Caves of Koilos`; `Command Tower`; `Consecrated Sphinx`; `Dance of the Dead`; `Dark Ritual`; `Deadly Rollick`; `Demonic Tutor`; `Despark`; `Eldrazi Displacer`; `Elesh Norn, Mother of Machines`; `Entomb`; `Erode`; `Exotic Orchard`; `Faerie Mastermind`; `Fellwar Stone`; `Fetid Heath`; `Flare of Denial`; `Flooded Strand`; `Force of Despair`; `Force of Negation`; `Force of Will`; `Fracture`; `Gleaming Bastion`; `Godless Shrine`; `Grand Abolisher`; `Grand Coliseum`; `Gray Merchant of Asphodel`; `Hallowed Fountain`; `Hidden Lair`; `Into the Flood Maw`; `Jin-Gitaxias, Core Augur`; `Living Death`; `Malcolm, Alluring Scoundrel`; `Mana Drain`; `Marsh Flats`; `Massacre Wurm`; `Mental Misstep`; `Meticulous Archive`; `Mindbreak Trap`; `Mystic Gate`; `Necromancy`; `Nezahal, Primal Tide`; `Nowhere to Run`; `Orim's Chant`; `Overlord of the Floodpits`; `Pact of Negation`; `Path to Exile`; `Peregrine Drake`; `Persist`; `Phial of Galadriel`; `Polluted Delta`; `Psychic Frog`; `Pull from Eternity`; `Raffine, Scheming Seer`; `Raffine's Tower`; `Reanimate`; `Reflecting Pool`; `Sea of Clouds`; `Sevinne's Reclamation`; `Shadowy Backstreet`; `Sister Hospitaller`; `Snuff Out`; `Sol Ring`; `Starting Town`; `Stifle`; `Stitch Together`; `Summon: Bahamut`; `Sunken Ruins`; `Swan Song`; `Swords to Plowshares`; `Tale's End`; `Trickbind`; `Undercity Sewers`; `Underground River`; `Vanquish the Horde`; `Vault of Champions`; `Venser, Shaper Savant`; `Victimize`; `Voice of Victory`; `Watery Grave` |
| Soporte genérico probado | 3 | `Island`; `Plains`; `Swamp` |
| Solo definición o script | 0 | |
| Sin soporte identificado | 0 | |

### `Multiverse_Reforged.txt` — 100 nombres únicos

| Estado | Cantidad | Cartas |
|---|---:|---|
| Efecto específico probado | 96 | `Ajani Unrelenting`; `All Will Be One`; `Aminatou, the Fateshifter`; `Arcane Signet`; `Arid Mesa`; `As Foretold`; `Astral Cornucopia`; `Authority of the Consuls`; `Blasphemous Act`; `Blasphemous Edict`; `Blind Obedience`; `Blood Crypt`; `Bloodstained Mire`; `Cascade Bluffs`; `Chandra, Torch of Defiance`; `Chromatic Lantern`; `Clifftop Retreat`; `Command Tower`; `Commodore Guff`; `Dack Fayden`; `Dark Ritual`; `Deadly Rollick`; `Dragonskull Summit`; `Drowned Catacomb`; `Elspeth, Storm Slayer`; `Exotic Orchard`; `Farewell`; `Fellwar Stone`; `Fetid Heath`; `Flooded Strand`; `Gideon's Memorial`; `Glacial Fortress`; `Godless Shrine`; `Graven Cairns`; `Great Hall of the Citadel`; `Hallowed Fountain`; `Ichormoon Gauntlet`; `Improvisation Capstone`; `Interplanar Beacon`; `Isolated Chapel`; `Jace, Multiverse Architect`; `Jace, Reality Sculptor`; `Jace, the Mind Sculptor`; `Karn, the Great Creator`; `Kaya the Inexorable`; `Loyal Tutor`; `Mana Drain`; `Marsh Flats`; `Mystic Gate`; `Nicol Bolas, Dragon-God`; `Nicol Bolas, Planeswalker`; `Oath of Gideon`; `Oath of Teferi`; `One with the Multiverse`; `Path to Exile`; `Phial of Galadriel`; `Plaza of Heroes`; `Polluted Delta`; `Reflecting Pool`; `Restoration Seminar`; `Return to the Light Realms`; `Rugged Prairie`; `Sacred Foundry`; `Scalding Tarn`; `Sol Ring`; `Spire of Industry`; `Steam Vents`; `Sulfur Falls`; `Sunken Ruins`; `Swords to Plowshares`; `Tale's End`; `Talisman of Conviction`; `Talisman of Creativity`; `Talisman of Dominance`; `Talisman of Hierarchy`; `Talisman of Indulgence`; `Talisman of Progress`; `Teferi, Temporal Archmage`; `The Elderspell`; `The Eternal Wanderer`; `The Meathook Massacre`; `The Theorist, Jace Beleren`; `Toxic Deluge`; `Ugin, Eye of the Storms`; `Ugin, the Ineffable`; `Ugin, the Spirit Dragon`; `Vampiric Tutor`; `Vandalblast`; `Vanquish the Horde`; `Vraska, Betrayal's Sting`; `Watery Grave`; `Way of the Mentor`; `Way of the Necromancer`; `Way of the Pyromancer`; `Will Kenrith`; `Worn Powerstone` |
| Soporte genérico probado | 4 | `Island`; `Mountain`; `Plains`; `Swamp` |
| Solo definición o script | 0 | |
| Sin soporte identificado | 0 | |

Los efectos específicos se basan en estas pruebas revisadas: `NewDeckCardCoverageTests` (ocho cartas P-21), `NewDeckMissingEffectsTests` (cuatro cartas P-21), `NewDeckSweepSpellTests` (`Farewell`, `Vandalblast`, `Toxic Deluge`), `ProsperManaAndArtifactsTests` (`Arcane Signet`, `Fellwar Stone`, `Talisman of Indulgence`, `Dragonskull Summit`, `Sol Ring`), `ProsperSpellsTests` (`Improvisation Capstone`), `MultiverseCompletionSpellsAndPermanentsTests` (16 hechizos y permanentes de cierre P-21: `Blasphemous Edict`, `Mana Drain`, `Tale's End`, `Restoration Seminar`, `The Elderspell`, `As Foretold`, `Astral Cornucopia`, `One with the Multiverse`, `Phial of Galadriel`, `Gideon's Memorial`, `Ichormoon Gauntlet`, `Oath of Teferi`, `The Meathook Massacre`, `Way of the Mentor`, `Way of the Necromancer`, `Way of the Pyromancer`) y `MultiverseCompletionLandsTests` (25 tierras no básicas P-21: fetchlands, filterlands, checklands, shocklands, `Great Hall of the Citadel`, `Interplanar Beacon`, `Plaza of Heroes`, `Reflecting Pool` y `Spire of Industry`); además de `AurasAndVehiclesBlockThreeTests` (`Animate Dead`), `SpellEffectsAndTargetingTests` (`Dark Ritual`, `Swords to Plowshares`), `TutorsAndLandsRulingTests` (`Demonic Tutor`, `Vampiric Tutor`, `Command Tower`, `Exotic Orchard`), `AllSearchersPromptTests` (`Entomb`, `Arid Mesa`), `DeckCardsBlockTwoTests` (`Faerie Mastermind`, `Gray Merchant of Asphodel`, `All Will Be One`), `GroupTwoRulingFixesTests` (`Massacre Wurm`), `ActivatedAbilitiesAndTriggersTests` (`Reanimate`, `Bloodstained Mire`, `Blood Crypt`) y `AminatouDeckCoverageTests` (`Aminatou, the Fateshifter`, `Living Death`, `Swan Song`, `Peregrine Drake`, `Path to Exile`). Con esto **`Multiverse_Reforged.txt` queda completamente cubierto en `96/4/0/0`** (las 4 restantes son tierras básicas `Island`, `Mountain`, `Plains`, `Swamp`), y **`Aminatou_control_B3.txt` queda completamente cubierto en `94/3/0/0`** (las 3 restantes son tierras básicas `Island`, `Plains`, `Swamp`) tras añadir las pruebas `AminatouCompletionSpellsAndPermanentsTests` (25 cartas no tierra) y `AminatouCompletionLandsTests` (13 tierras no básicas).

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