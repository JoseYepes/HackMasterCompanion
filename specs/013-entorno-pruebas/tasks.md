# Tasks: Entorno de pruebas separado del de los usuarios (F028)

**Input**: `spec.md`, `plan.md`, `research.md`, `contracts/entornos.md`, `quickstart.md`

Las pruebas van **antes** del código y se ven fallar.

## Fase 1: Infraestructura sin coste (base de todo)

- [x] T001 Pruebas en `tests/HackMaster.Api.Tests/InfraTests.cs`: la suma de RU/s de `main.bicep` y `pruebas.bicep` es ≤ 1000 (600 + 400); `pruebas.bicep` solo referencia la cuenta de Cosmos (`existing`), todo lleva etiqueta, la web es Free y `COSMOS_DATABASE` es `hackmaster-pruebas` (FR-006, FR-009). Ver fallar.
- [x] T002 `infra/main.bicep` a 600 RU/s, `infra/pruebas.bicep` e `infra/pruebas/staticwebapp.config.json` (direcciones internas, API .NET 10, `noindex`; FR-012). T001 en verde.

## Fase 2: Probar sin que lo vean los usuarios (US1, P1)

- [x] T003 [US1] Pruebas bUnit `tests/HackMaster.Web.Tests/TestEnvironmentNoticeTests.cs`: la marca sale en el entorno `Pruebas` y no en `Production` ni `Development` (FR-007). Ver fallar.
- [x] T004 [US1] `src/HackMaster.Web/Components/TestEnvironmentNotice.razor` en `Layout/MainLayout.razor`. T003 en verde.
- [x] T005 [US1] Pruebas del sitio publicado `tests/HackMaster.Web.Tests/Published/TestEnvironmentTests.cs`: con la publicación de pruebas, a 390 y 820 px y en los dos modos, la marca se ve sin desbordamiento, el nombre es «HackMaster Pruebas», funciona sin conexión y la configuración no apunta a la API de los usuarios; con la de los usuarios, sin marca y sin `appsettings.Pruebas.json`. Ver fallar.
- [x] T006 [US1] `tools/pages/prepare-pruebas.sh`. T005 en verde.
- [x] T007 [US1] Pruebas de los flujos en `InfraTests.cs`: `pruebas.yml` solo con `develop`; `pages.yml` y `azure.yml` solo con `main`; los tres dependen de `ci.yml`; `ci.yml` cubre los pull requests a las dos ramas; `pruebas.yml` comprueba los 600 RU/s antes de crear nada (FR-002 a FR-004, FR-009). Ver fallar.
- [x] T008 [US1] `.github/workflows/pruebas.yml` y cambios de `ci.yml`. T007 en verde.

## Fase 3: Entregar a los usuarios (US2, P1)

- [x] T009 [US2] Reglas de ramas en `CLAUDE.md` (aprobadas por el usuario el 2026-12-23): `develop`, entrega con lista de cambios y permiso del usuario, arreglo urgente y tipo de fusión (FR-003, FR-010, FR-011).
- [x] T010 [US2] `infra/README.md`, `tests/README.md`, `README.md` si nombra las ramas, y `docs/ESTADO.md`.

## Fase 4: Revisión y puesta en marcha

- [x] T011 Revisión independiente con un subagente; corregir con prueba cada hallazgo.
- [x] T012 Pull request a `main`, CI en verde y fusión. Comprobar que `hackmaster` queda en 600 RU/s y que la web de los usuarios funciona (FR-008).
- [x] T013 A partir de la hora de reloj siguiente (research R2), crear `develop` desde `main`; `pruebas.yml` crea los recursos y publica.

## Fase 5: Probar con cuenta (US3, P2)

- [x] T014 [US3] El usuario añade en Entra la dirección de vuelta de pruebas, con la guía de `quickstart.md`.
- [x] T015 [US3] Comprobar `quickstart.md`: datos separados, invitaciones propias, instalación y coste. Cerrar en `docs/ESTADO.md` y `docs/PRODUCTO.md`. El usuario entró con su cuenta, dio por buena la prueba y vio 0,00 € (2026-12-24). No se ha probado a mano la instalación en un móvil ni una invitación hecha en pruebas (pendientes en `docs/ESTADO.md`).

## Dependencias

T001–T002 → T008. T003–T006 → T008. T008 → T011 → T012 → T013 → T014 → T015. T009 y T010 antes de T011.
