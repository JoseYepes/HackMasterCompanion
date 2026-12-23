# Investigación: F028

Condiciones comprobadas en la documentación oficial el 2026-12-23. Se vuelven a comprobar antes de
desplegar (constitución VII).

## R1. Dónde vive la web de pruebas

- **Decisión**: una segunda Azure Static Web App, plan Free, que aloja la web **y** la API de pruebas.
  La de los usuarios sigue en GitHub Pages, con su API actual.
- **Por qué**: tiene otro origen, así que el navegador separa solo localStorage, IndexedDB, las copias
  sin conexión y la instalación (FR-006). El plan Free admite 10 aplicaciones por suscripción (hoy hay
  una), 100 GB de tráfico al mes por suscripción sin excedente de pago, 250 MB por entorno y API
  gestionada incluida
  ([Quotas](https://learn.microsoft.com/en-us/azure/static-web-apps/quotas), 2026-09-28;
  [Plans](https://learn.microsoft.com/en-us/azure/static-web-apps/plans), 2026-01-23). La aplicación
  publicada ocupa unos 15 MB.
- **Riesgo**: el tráfico es por suscripción; si las pruebas lo agotaran, la API de los usuarios se
  pararía hasta el mes siguiente (su web no, está en Pages). Con uno o dos probadores no es realista.
- **Descartado**:
  - Otra carpeta en GitHub Pages: mismo origen (`joseyepes.github.io`), así que las fichas del
    dispositivo de las dos aplicaciones se mezclarían.
  - Entornos de vista previa de la Static Web App actual: la documentación consultada no aclara si
    tienen ajustes propios en el plan Free, y compartirían recurso con los usuarios.

## R2. Datos de pruebas

- **Decisión**: otra base de datos, `hackmaster-pruebas`, en la **misma** cuenta de Cosmos DB, con
  400 RU/s; la de los usuarios baja de 1000 a 600. Total: 1000.
- **Por qué**: solo hay una cuenta gratuita por suscripción, y sus primeros 1000 RU/s y 25 GB son
  gratis sumando todas sus bases
  ([Free tier](https://learn.microsoft.com/en-us/azure/cosmos-db/free-tier), 2026-04-27). El mínimo de
  una base compartida es de 400 RU/s
  ([Set throughput](https://learn.microsoft.com/en-us/azure/cosmos-db/set-throughput), 2026-05-14).
  Con caudal separado, las pruebas no pueden dejar sin servicio a los usuarios; 600 RU/s sobran para
  una mesa de juego.
- **Orden obligatorio**: primero bajar la de los usuarios a 600 y después crear la de pruebas. Al
  revés habría 1400 RU/s y se cobraría el exceso. El flujo de pruebas lee el caudal de la base de los
  usuarios y se para si pasa de 600.
- **La hora importa**: Cosmos cobra el máximo de RU/s de cada hora de reloj
  ([Understanding your bill](https://learn.microsoft.com/en-us/azure/cosmos-db/understand-your-bill)),
  así que la base de pruebas se crea a partir de la hora siguiente a la bajada. `azure.yml` se para si
  las dos bases sumaran más de 1000.
- **Límite conocido**: la clave de Cosmos es de la cuenta, así que la API de pruebas podría abrir la
  otra base si se configurase mal. La base la fija el Bicep y lo vigila una prueba. La API no
  tiene base por defecto: sin `COSMOS_DATABASE` no arranca los datos.
- **Descartado**: segunda cuenta de Cosmos (de pago) y contenedores de pruebas dentro de la misma base
  (compartirían caudal con los usuarios).

## R3. Inicio de sesión

- **Decisión**: el mismo inquilino y los mismos registros de Entra. El usuario añade a «HackMaster Web»
  la dirección de vuelta `https://<web de pruebas>/authentication/login-callback`. Google y Microsoft
  no cambian, porque vuelven a Entra y no a la aplicación.
- **Consecuencia**: el identificador de cada cuenta es el mismo en los dos entornos; los datos y las
  invitaciones no, porque están en bases distintas.

## R4. Configuración de la web de pruebas

- **Decisión**: publicar con `-p:WasmApplicationEnvironmentName=Pruebas`; la aplicación carga entonces
  `appsettings.Pruebas.json` y muestra la marca. En .NET 10 es la forma prevista para aplicaciones
  independientes ([Blazor environments](https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/environments?view=aspnetcore-10.0)).
- El flujo escribe la dirección de la API con la salida del despliegue y cambia el nombre de
  `manifest.webmanifest` y el título de `index.html` **antes** de publicar, para que los resúmenes del
  trabajador de servicio (F013) salgan bien.
- `staticwebapp.config.json` de pruebas: direcciones internas a `index.html`, API en .NET 10 aislado y
  cabecera `X-Robots-Tag: noindex` (FR-012).

## R5. Ramas y despliegue

- **Decisión**: `main` conserva `pages.yml` y `azure.yml`. Un flujo nuevo, `pruebas.yml`, se lanza al
  cambiar `develop`, reutiliza `ci.yml` y despliega. `ci.yml` se ejecuta también en los pull requests
  hacia `develop`.
- Se reutiliza el entorno `azure` de GitHub: no hace falta otra credencial federada.
- Las entregas (`develop` → `main`) y la vuelta de un arreglo urgente (`main` → `develop`) se fusionan
  con **commit de fusión**, no con squash: si no, las dos ramas divergen y cada entrega da conflictos.
  Las funcionalidades siguen entrando en `develop` con squash.
