# Tasks: Documentos de la compañía (F026)

- [x] T001 [US1] Pruebas en `tests/HackMaster.Domain.Tests/CompanyTests.cs`: documentos, claves únicas, límites y lectura (FR-002, FR-007)
- [x] T002 [US1] [US2] `src/HackMaster.Domain/Company.cs`
- [x] T003 [US1] Pruebas en `tests/HackMaster.Api.Tests/CompanyTests.cs`: permisos, versiones, nombre, borrar la cuenta (FR-001, FR-003, FR-004, FR-007, FR-008)
- [x] T004 [US1] `src/HackMaster.Api/DataApi.Company.cs`, `Storage/CosmosStore.cs` y `Functions/HttpFunctions.cs`
- [x] T005 [US1] [US2] Pruebas en `tests/HackMaster.Web.Tests/CompanyPagesTests.cs` y `Account/AccountSyncTests.cs`: ver, cambiar, conflicto, sin conexión (US1, US2)
- [x] T006 [US1] [US2] `Account/AccountSync.cs`, `Pages/Company.razor`, `Pages/CompanyEditor.razor`, menú e inicio (FR-009)
- [x] T007 [US3] Testamento: pruebas y apartado en `src/HackMaster.Domain/SheetLayout.cs`; recuadro de `BasicSheetView.razor` (FR-005)
- [x] T008 [US4] `Pages/CompanyPrint.razor` y su prueba (FR-006)
- [x] T009 `Pages/Privacy.razor` y su prueba (FR-008)
- [x] T010 Recorrido con dos cuentas en `Accounts/AccountJourneyTests.cs` y anchura en `E2E/CompanyTests.cs` (SC-001 a SC-004)
- [x] T011 `docs/ESTADO.md`, `docs/PRODUCTO.md` y `tests/README.md`; revisión independiente; pull request a `develop`

**Dependencias**: en orden.

## Phase 1: Convergence

- [x] T012 Si se pierde la respuesta de un guardado que sí llegó y se sigue escribiendo, dejar reintentar sin avisar de que «alguien» ha cambiado el documento, en `src/HackMaster.Web/Pages/CompanyEditor.razor` y `src/HackMaster.Web/Account/AccountSync.cs`, con su prueba antes per Edge Cases: «Falla al guardar» (partial)
