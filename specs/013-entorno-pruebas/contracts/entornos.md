# Contrato de los dos entornos (F028)

| | Pruebas | Usuarios |
|---|---|---|
| Rama | `develop` | `main` |
| Se publica | al fusionar en `develop` | al fusionar una entrega aprobada por el usuario |
| Flujos | `pruebas.yml` | `pages.yml` y `azure.yml` |
| Web | Static Web App `hackmaster-pruebas` | GitHub Pages, `/HackMasterCompanion/` |
| API | la misma Static Web App | Static Web App `hackmaster-api` |
| Base de datos | `hackmaster-pruebas`, 400 RU/s | `hackmaster`, 600 RU/s |
| Entorno de Blazor | `Pruebas` | `Production` |
| Nombre al instalar | HackMaster Pruebas (corto: HM Pruebas) | HackMaster Companion (corto: HackMaster) |
| Marca «Entorno de pruebas» | en todas las pantallas | nunca |
| Buscadores | `X-Robots-Tag: noindex` | como hasta ahora |

Invariantes, con prueba automática:

- La suma de RU/s de `infra/main.bicep` e `infra/pruebas.bicep` es ≤ 1000.
- `pruebas.bicep` solo usa la cuenta de Cosmos existente (`existing`), nunca la crea ni la cambia, y
  `COSMOS_DATABASE` apunta a `hackmaster-pruebas`.
- Todo recurso nuevo lleva la etiqueta `proyecto=hackmaster` y es Free.
- `pruebas.yml` solo se lanza con `develop`; `pages.yml` y `azure.yml`, solo con `main`.
- Los tres flujos dependen de `ci.yml`.
