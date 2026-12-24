# Contrato de las pruebas de navegador (F017)

| Categoría | Contra qué | Dónde corre | Se omite en local sin |
|---|---|---|---|
| `E2E` | servidor de desarrollo, Chromium | trabajo `e2e` | `HACKMASTER_E2E_URL` |
| `Timed` | lo mismo, las clases que miden tiempo: solas, de una en una | trabajo `e2e` | `HACKMASTER_E2E_URL` |
| `Accounts` | servidor de desarrollo, sesión de prueba y emulador | trabajo `e2e` | las dos variables: `HACKMASTER_E2E_URL` y `COSMOS_EMULATOR_ENDPOINT` |
| `WebKit` | servidor de desarrollo, motor de Safari | trabajo `e2e` | `HACKMASTER_E2E_URL` y `HACKMASTER_BROWSER=webkit` |
| `Published` | carpeta publicada (F013, F028) | trabajos `published…` | su carpeta |
| `Live` | dirección real | `live.yml`, desde `pruebas.yml`, `pages.yml` y `azure.yml` | `HACKMASTER_LIVE_URL` |

Reglas:

- En la CI, un trabajo falla si se omite alguna de sus pruebas (`tools/tests/run-category.sh`); en `Published`, que se reparte
  entre dos trabajos, si pasan menos de las previstas.
- `Accounts` nunca llega a un sitio real y solo se ejecuta con la aplicación en local; `Live` nunca inicia sesión ni escribe.
- Con `HACKMASTER_TRACES`, cada página deja su registro en esa carpeta.
