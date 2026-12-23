# Contrato de las pruebas de navegador (F017)

| Categoría | Contra qué | Dónde corre | Se omite en local sin |
|---|---|---|---|
| `E2E` | servidor de desarrollo, Chromium | trabajo `e2e` | `HACKMASTER_E2E_URL` |
| `Accounts` | servidor de desarrollo, sesión de prueba y emulador | trabajo `e2e-cuentas` | las dos variables: `HACKMASTER_E2E_URL` y `COSMOS_EMULATOR_ENDPOINT` |
| `WebKit` | servidor de desarrollo, motor de Safari | trabajo `e2e-webkit` | `HACKMASTER_WEBKIT` |
| `Published` | carpeta publicada (F013, F028) | trabajos `published…` | su carpeta |
| `Live` | dirección real | final de `pruebas.yml` y `pages.yml` | `HACKMASTER_LIVE_URL` |

Reglas:

- En la CI, un trabajo cuyas pruebas se omiten todas falla.
- `Accounts` nunca llega a un sitio real; `Live` nunca inicia sesión ni escribe.
- Con `HACKMASTER_TRACES`, cada página deja su registro en esa carpeta.
