# Investigación: F017

## R1. Inicio de sesión de prueba

- **Decisión**: Playwright intercepta en el navegador las peticiones a la autoridad de Entra y responde
  como un proveedor OIDC mínimo (metadatos, `authorize`, `token` y cierre de sesión), con cuentas
  inventadas y tokens firmados con una clave creada en cada ejecución (`TestTokens`). La aplicación se
  prueba tal cual, con su `appsettings.json` real.
- **Regla de seguridad**: toda petición a otro sitio que no esté simulada se corta y hace fallar la
  prueba. Así no se puede llegar por error a Entra ni a la API de los usuarios.
- **Comprobado (2026-12-23)** con un ensayo: MSAL completa la entrada, el nombre sale en la cabecera y
  se piden `api/me` y `api/data`. `authorize` responde una página que redirige.
- **Por qué**: no añade nada a la aplicación publicada (FR-003), ni certificados ni servicios (MSAL exige
  HTTPS en la autoridad, y así no hace falta servirlo).
- **Descartado**: un servidor OIDC propio (necesita HTTPS y cambiar la configuración), un modo de prueba
  dentro de la aplicación (incumple FR-003) y Entra con una cuenta real (decisión del usuario).

## R2. Servicio de cuentas

- **Decisión**: las peticiones a la API se pasan a `DataApi`, el código real, con el `TokenValidator`
  real, contra el emulador de Cosmos DB que ya usa la CI. Cada prueba usa cuentas nuevas.
- **Qué no cubre**: la capa HTTP de Azure Functions (rutas y CORS), que son unas líneas sin lógica. La
  cubre la comprobación de la web publicada (R3), además de `CorsTests`.
- **Descartado**: arrancar Azure Functions Core Tools en la CI: herramienta nueva, lenta de instalar y con
  otra autoridad que simular fuera del navegador.
- **Sin emulador**: en local se omiten, como las de la API; en la CI, la falta del emulador es un fallo.

## R3. Comprobar lo publicado

- **Decisión**: pruebas `Category=Live` contra `HACKMASTER_LIVE_URL`, al final de `pruebas.yml` y de
  `pages.yml`. Solo leen: búsqueda, dirección interna, tirada, `/privacidad` con código 200 y `api/me`
  sin sesión con 401 y CORS correcto. Para no probar la versión anterior, primero esperan a que se sirva la
  recién publicada.
- **Consecuencia**: un fallo marca la publicación como fallida, pero no la deshace.

## R4. Fallos claros y sin intermitencias

- **Decisión**: un solo tiempo de espera de 20 s para todas las comprobaciones de Playwright
  (`SetDefaultExpectTimeout`) en lugar de corregir prueba a prueba. Una espera larga no tapa un error: si
  no aparece lo esperado, falla igual.
- Se graba el registro de pasos de cada página, con capturas, y la CI lo sube solo si el trabajo falla,
  durante 7 días. Son datos inventados, sin secretos.
- Sin reintentos automáticos.

## R5. Motor de Safari

- **Decisión**: WebKit de Playwright, en un grupo paralelo de la CI con la imagen oficial de Playwright
  (instalarlo sobre Ubuntu tardó entre 2,5 y 12 minutos según la red), con una clase de recorridos
  esenciales sin 3D ni sonido. No es un iPhone real, pero comparte motor.

## R6. Qué detectan las pruebas

Roturas hechas a propósito en ramas temporales, que se cerraron sin fusionar (2026-12-23):

- **La API devuelve los datos de otras cuentas**: fallan `Two_Accounts_On_One_Device…`,
  `Device_Data_Is_Kept_Apart…` y 6 pruebas de la API.
- **Subir los datos del dispositivo no hace nada, dejarlos aparte no se recuerda, quitar una invitación no la
  quita y borrar la cuenta no borra**: falla el recorrido de cada una (`Device_Data_Is_Uploaded…`,
  `Device_Data_Is_Kept_Apart…`, `An_Invitation_Gives_And_Removes…` y `Data_Is_Downloaded…`).
- **Sin rotura propia**: la ficha en otro dispositivo, el cambio sin conexión y la cuenta sin invitar.
  Comprueban el resultado en la nube o en pantalla, pero no se han visto fallar.

Tiempo de la verificación completa (SC-002): unos 9 minutos; el grupo más lento es `E2E`.
