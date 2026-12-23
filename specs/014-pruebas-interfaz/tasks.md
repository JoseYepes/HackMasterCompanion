# Tasks: Pruebas de interfaz automáticas (F017)

**Input**: `spec.md`, `plan.md`, `research.md`, `contracts/pruebas.md`, `quickstart.md`

La función ya existe, así que las pruebas nuevas se ven fallar estropeando a propósito lo que vigilan (research R6).

## Fase 1: Base (US3, P2; la usan las demás)

- [X] T001 [US3] `E2E/BrowserFixture.cs`: espera común de 20 s y quitar las esperas sueltas que la repiten (FR-006).
- [X] T002 [US3] Registro de pasos por página con `HACKMASTER_TRACES` y subida en `ci.yml` solo al fallar (FR-005).

## Fase 2: Recorridos con cuenta (US1, P1)

- [X] T003 [US1] `Accounts/TestDevice.cs`: Entra simulado y corte de toda petición no simulada (FR-002, research R1), con una prueba de que el corte hace fallar.
- [X] T004 [US1] `Accounts/TestDevice.cs`: peticiones de la API a `DataApi` con el emulador (FR-001, research R2). `Web.Tests` referencia `HackMaster.Api`.
- [X] T005 [US1] `Accounts/AccountJourneyTests.cs`: los siete recorridos de la historia 1, a 390 px.
- [X] T006 [US1] Grupo `Accounts` del trabajo `e2e` de `ci.yml`, con el emulador; falla si las pruebas se omiten.

## Fase 3: Lo publicado (US2, P1)

- [X] T007 [US2] `Live/LiveSiteTests.cs`: comprobaciones de research R3, solo de lectura (FR-004).
- [X] T008 [US2] `live.yml`, al final de `pruebas.yml`, `pages.yml` y `azure.yml`. Quitar de «Pendiente» en `docs/ESTADO.md` la prueba de `/privacidad`.

## Fase 4: Motor de Safari (US4, P3)

- [X] T009 [US4] `WebKit/EssentialJourneysTests.cs` y grupo `WebKit` del trabajo `e2e` de `ci.yml` (FR-007).

## Fase 5: Cierre

- [X] T010 `tests/README.md` y `docs/ESTADO.md` (FR-009).
- [ ] T011 Medir SC-002 (hecho: unos 9 minutos, research R6) y SC-003 (faltan las 20 ejecuciones) y anotarlos.
- [X] T012 Revisión independiente con un subagente; corregir cada hallazgo.
- [ ] T013 Pull request a `develop`, CI en verde, fusión y comprobación en la web de pruebas.

## Dependencias

T001–T002 → T003 → T004 → T005 → T006. T007 → T008. T009 tras T001. Todo → T010 a T013.
