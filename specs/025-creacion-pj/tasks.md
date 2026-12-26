# Tasks: Creación de PJ (F010)

**Input**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [research.md](research.md). Las pruebas van antes del código.

## Phase 1: Datos del MJ

- [X] T001 Cotejar los talentos (Apéndice H, MJ p. 336–342, con sus erratas) y los alineamientos de las clases en `specs/025-creacion-pj/research.md`
- [X] T002 Crear `Hackpersonajes.xlsx` fuera del repositorio (Razas, Clases, Talentos, Dudas) y avisar al usuario de dónde está
- [X] T003 [P] Pruebas del importador en `tests/HackMaster.DataImport.Tests/CreationImportTests.cs`
- [X] T004 Importador en `tools/DataImport/CreationImporter.cs` y orden `personajes` en `tools/DataImport/Cli.cs`; modelos en `src/HackMaster.Domain/CreationData.cs`
- [X] T005 Generar `data/creation.json` y `docs/dudas-personajes.md`; prueba de los datos contra las tablas de research.md en `tests/HackMaster.Domain.Tests/CreationDataTests.cs`

## Phase 2: Características, raza y clase (US1)

- [X] T006 [P] [US1] Pruebas por regla en `tests/HackMaster.Domain.Tests/CreationAbilityTests.cs`: tiradas, 2 por 1, sacrificio, mínimos, límites antes de ajustes, Aspecto por Carisma
- [X] T007 [P] [US1] Pruebas de raza, clase y multiclase en `tests/HackMaster.Domain.Tests/CreationChoiceTests.cs`
- [X] T008 [US1] `src/HackMaster.Domain/CharacterCreation.cs` y `src/HackMaster.Domain/CreationRules.cs`
- [X] T009 [US1] Pruebas bUnit y página `src/HackMaster.Web/Pages/CharacterCreator.razor` con los pasos 1, 2, 3 y 5

## Phase 3: Cuenta de PC (US2)

- [X] T010 [P] [US2] Pruebas de la cuenta, tabla 1H, peculiaridades, repeticiones y Honor inicial en `tests/HackMaster.Domain.Tests/CreationPointsTests.cs`
- [X] T011 [US2] Cálculo de la cuenta y del Honor en `src/HackMaster.Domain/CreationRules.cs`
- [X] T012 [US2] Cuenta siempre visible en `src/HackMaster.Web/Components/Creation/PointsLedger.razor` y pasos 4, 6, 7 y 8, con pruebas bUnit

## Phase 4: Habilidades y terminar (US3)

- [X] T013 [P] [US3] Pruebas de costes, prerrequisitos, pagos repetidos, tope de 125 %, oro y ficha final en `tests/HackMaster.Domain.Tests/CreationFinishTests.cs`
- [X] T014 [US3] Compras y `Finish` en `src/HackMaster.Domain/CreationRules.cs`; pasos 9 y 10 con pruebas bUnit

## Phase 5: Dejarlo a medias (US4)

- [X] T015 [US4] Pruebas y guardado con versión en `src/HackMaster.Domain/StoredData.cs` y `src/HackMaster.Web/PendingCreation.cs`; separado por cuenta; descartar pregunta antes

## Phase 6: Libros de clase

- [X] T016 Leer en imagen las razas y clases de las guías CG, GrG, SSG, ZG y PFG; añadirlas a la hoja con libro, página y dudas; regenerar los datos

## Phase 7: Cierre

- [X] T017 Pruebas de navegador a 390 y 820 px, teclado, modos día y noche en `tests/HackMaster.Web.Tests/E2E/CreatorTests.cs`; sin conexión en `Published/OfflineTests.cs`
- [ ] T018 Comprobar SC-001 con un personaje del usuario hecho en papel
- [ ] T019 Actualizar `docs/ESTADO.md`, `docs/PRODUCTO.md`, `CLAUDE.md` (orden de importar) y `tests/README.md`; revisión independiente; pull request a `develop`

**Dependencias**: 1 → 2 → 3 → 4; la 5 puede ir tras la 2; la 6, tras la 1. **Mínimo útil**: fases 1 a 5, solo con el MJ.
