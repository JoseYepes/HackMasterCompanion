# Tasks: Ficha avanzada (F020)

Pruebas antes del código. Las rutas son del repositorio.

## Fase 1: base común

- [X] T001 Pruebas en `tests/HackMaster.Domain.Tests/AdvancedSheetTests.cs`: textos y listas en su orden, limpieza («se quitan los textos en blanco, las filas enteras en blanco y las listas vacías»), claves desconocidas conservadas, igualdad; y de `SheetLayout`: claves sin repetir y los apartados de `campos.md` (FR-001, FR-002, SC-001).
- [X] T002 Pruebas en `CharacterStorageTests.cs`: formato 4, migración 3 → 4, exportar e importar idéntica, copia, y sin nada avanzado no se escribe (FR-006, SC-002).
- [X] T003 Pruebas en `Sync/LocalDocsTests.cs`, `Sync/SyncMergeTests.cs`, `Account/AccountSyncTests.cs` y `HackMaster.Api.Tests/DataApiTests.cs`: la API rechaza un formato anterior sobre uno más nuevo, y al actualizar se recupera lo avanzado, también con un cambio pendiente (FR-009).
- [X] T004 `src/HackMaster.Domain/AdvancedSheet.cs` y `SheetLayout.cs`.
- [X] T005 `src/HackMaster.Domain/Character.cs` y `StoredData.cs`: formato 4.
- [X] T006 `src/HackMaster.Domain/Sync/`, `src/HackMaster.Web/Account/AccountSync.cs` y `src/HackMaster.Api/DataApi.cs`: no pisar y recuperar (FR-009).

## Fase 2: rellenar la ficha (US1)

Se comprueba sola: abrir la avanzada de una ficha, escribir, guardar y verlo al volver y en la normal.

- [ ] T007 [US1] Pruebas en `tests/HackMaster.Web.Tests/AdvancedSheetPagesTests.cs`: datos comunes en las dos, listas, apartados plegados, aviso al salir, ficha que no existe y libros de «Mi grimorio» (FR-003, FR-007, FR-008).
- [ ] T008 [US1] `src/HackMaster.Web/Components/CharacterBasics.razor`, sacado de `Pages/CharacterEditor.razor` sin cambiar lo que hace.
- [ ] T009 [US1] `src/HackMaster.Web/Components/SheetSectionEditor.razor` y `Pages/AdvancedSheetEditor.razor`; enlace desde la ficha normal.
- [ ] T010 [US1] Estilos en `src/HackMaster.Web/wwwroot/css/app.css`.

## Fase 3: imprimir y compartir (US2)

Se comprueba sola: elegir apartados, imprimir a PDF y encontrar en él todo lo escrito.

- [ ] T011 [US2] Pruebas en `AdvancedSheetPagesTests.cs` y `Account/RolePagesTests.cs`: apartados marcados de entrada, huecos, ninguna fila perdida, llamada a imprimir y vista del máster solo con lo escrito (FR-004, FR-010).
- [ ] T012 [US2] `src/HackMaster.Web/Components/SheetView.razor` y `Pages/SheetPrint.razor`, con los estilos de impresión.
- [ ] T013 [US2] `src/HackMaster.Web/Pages/SharedCharacters.razor`.

## Fase 4: cierre

- [ ] T014 Pruebas de navegador en `tests/HackMaster.Web.Tests/E2E/AdvancedSheetTests.cs`: escribir, recargar, exportar e importar; anchura a 390 y 820 px en los dos modos con todo abierto; PDF en A4 con todo lo escrito (FR-005, FR-007, SC-002, SC-003). Y con cuenta en `Accounts/`, verla en otro dispositivo.
- [ ] T015 `tests/README.md`, `docs/ESTADO.md`, `docs/PRODUCTO.md` y contrato del archivo de ficha.
- [ ] T016 Revisión independiente, pull request a `develop`, CI en verde y comprobación en la web de pruebas.

## Orden

T001–T003 → T004–T006 → fase 2 → fase 3 → fase 4. Las tres de pruebas de la fase 1 van en archivos distintos y se pueden escribir a la
vez. La fase 2 ya sirve sola; la 3 usa la misma definición de campos.
