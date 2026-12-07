# AGENTS.md — Commander (MtgEngine)

Instrucciones para agentes de código (Junie y otros).

## Regla obligatoria: revisar lo implementado antes de programar

Nunca des por faltante una mecánica o carta, ni escribas código nuevo para ella, sin haber verificado antes que no existe ya.

1. Busca el nombre de la carta y de la mecánica en `MtgEngine.Tests/**` y en `MtgEngine.Core/**`. Un test que ejercita la carta cuenta como implementación probada aunque los docs no la mencionen.
2. Abre `Docs/07-Plan-de-Pendientes-y-Sincronia.md`, sección 9. Ahí están las mecánicas ya probadas y la lista de archivos de test que **no** fueron revisados. Si el archivo que podría contener la mecánica figura como no revisado, ábrelo antes de decidir.
3. No te fíes de `Docs/DeckCoverageMatrix.md` para afirmar que algo "no tiene soporte": su regla es conservadora y subestima lo probado.
4. Si encuentras algo implementado y no documentado, documéntalo en la sección 9 del doc 07 en el mismo commit.
5. Si no pudiste revisar todos los archivos relevantes, dilo explícitamente en tu respuesta y en el commit. No lo presentes como revisión completa.

## Otras reglas del proyecto

- Sigue `GEMINI.md`: ningún archivo de `MtgEngine.Core` supera 250 líneas.
- Los nombres de carta viven solo en los registros; el motor consulta propiedades declarativas.
- Cada tarea lleva su ID del doc 07 (`P-xx`) en el commit y en el test.
- Ejecuta `dotnet test MtgCommander.sln` y actualiza el contador `N/N` en `Docs/05-Pendientes-Pre-Arena.md` y en `Docs/tests-and-engine-improvements.md`.
