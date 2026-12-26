# Tasks: Conjuntos y muchas habilidades en la ficha (F011)

**Input**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [research.md](research.md). Las pruebas van antes del código.

## Phase 1: Base

- [X] T001 Pruebas en `tests/HackMaster.Domain.Tests/SheetSuiteTests.cs`: copia, componentes finales sin repetir, mejor maestría, igualdad, formato 5 y migración desde 4 (FR-001 a FR-004, FR-009)
- [X] T002 `src/HackMaster.Domain/SheetSuite.cs`, `Character.cs` y `StoredData.cs`
- [X] T003 Pruebas y código de la fusión con un formato anterior en `tests/HackMaster.Domain.Tests/Sync/LocalDocsTests.cs`, `src/HackMaster.Domain/Sync/LocalDocs.cs` y `src/HackMaster.Web/Account/AccountSync.cs` (FR-005)

## Phase 2: Conjunto en la ficha (US1)

- [X] T004 [US1] Pruebas bUnit en `tests/HackMaster.Web.Tests/CharacterSuiteTests.cs`: buscar, añadir, desplegar, tirar un componente con la mejor, mejorar, conjunto propio borrado
- [X] T005 [US1] `src/HackMaster.Web/SheetSkill.cs`, `Components/CharacterSkillList.razor`, `Pages/CharacterEditor.razor`
- [X] T006 [US1] Impresión, ficha avanzada y fichas compartidas, con pruebas: `Components/SheetView.razor`, `Pages/AdvancedSheetEditor.razor`, `Pages/SharedCharacters.razor`

## Phase 3: Muchas habilidades (US2)

- [X] T007 [US2] Pruebas y código del filtro y del orden en `CharacterSkillList.razor`; estilos en `wwwroot/css/app.css` (FR-006)

## Phase 4: Creación (US3)

- [X] T008 [US3] Pruebas en `tests/HackMaster.Domain.Tests/CreationSuiteTests.cs`: coste, sin requisitos, componentes que cuentan, clases, ficha final, permiso (FR-007, FR-008)
- [X] T009 [US3] `src/HackMaster.Domain/CreationRules.cs` y `src/HackMaster.Web/Components/Creation/StepPurchases.razor`, con pruebas bUnit; actualizar FR-007 y US3.1 en `specs/025-creacion-pj/spec.md`

## Phase 5: Cierre

- [X] T010 Prueba de navegador con 40 habilidades y conjuntos a 390 y 820 px (SC-001, SC-003) en `tests/HackMaster.Web.Tests/E2E/CharacterTests.cs`
- [ ] T011 `docs/ESTADO.md` y `docs/PRODUCTO.md`; revisión independiente; pull request a `develop`
- [ ] T012 Usuario: apuntar en la pestaña «Dudas» de su hoja, o resolver, el dado de los conjuntos, comerciante/trueque y el coste para magos (`research.md`); después, reimportar para que salgan en `docs/dudas.md`

**Dependencias**: 1 → 2 → 3; la 4 solo necesita la 1.
