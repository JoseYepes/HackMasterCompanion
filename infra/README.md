# Infraestructura de F006

Recursos de Azure de las cuentas y la sincronización (specs/010-cuentas-sincronizacion). Solo
servicios gratuitos permanentes o con cuota gratuita (constitución VII); las condiciones se
comprobaron el 2026-11-24 (research.md) y se vuelven a comprobar antes de cada despliegue.

| Archivo | Alcance | Qué crea |
|---|---|---|
| `budget.bicep` | suscripción | Presupuesto de 1 € al mes con avisos por correo (10 % real, 100 % previsto). Va primero. |
| `main.bicep` | grupo de recursos | Static Web App Free (aloja la API, en `eastus2`), Cosmos DB con nivel gratuito (en `swedencentral`), base de datos `hackmaster` (600 RU/s compartidos) y contenedores `userdata` e `invitations`. |
| `pruebas.bicep` | grupo de recursos | Entorno de pruebas (F028): Static Web App Free `hackmaster-pruebas` (web y API) y base de datos `hackmaster-pruebas` (400 RU/s) en la misma cuenta de Cosmos DB. |
| `pruebas/` | — | `staticwebapp.config.json` de la web de pruebas. |
| `swa-placeholder/` | — | Página mínima de la Static Web App y su `staticwebapp.config.json` (API en .NET 10 aislado); la aplicación sigue en GitHub Pages. |

Todo recurso lleva la etiqueta `proyecto=hackmaster` (lo comprueba `InfraTests`).

Lo despliega `.github/workflows/azure.yml`, que entra en Azure con OIDC (sin contraseñas ni
claves). Necesita:

- Variables del repositorio (no son secretos): `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`,
  `AZURE_CLIENT_ID`, `AZURE_RESOURCE_GROUP`, `AUTH_AUTHORITY`, `AUTH_AUDIENCE`, `ALLOWED_ORIGINS` y
  `BUDGET_START_DATE` (primer día del mes en que empieza el presupuesto, AAAA-MM-01; no se cambia
  después).
- Secretos del repositorio, para que los correos no salgan en los registros públicos:
  `BUDGET_EMAIL` y `ADMIN_ACCOUNT_IDS` (los identificadores de las cuentas de administración; la
  aplicación muestra el de cada cuenta en el aviso de «no invitada»). `ADMIN_ACCOUNT_IDS` es
  opcional: mientras esté vacío no se crea el ajuste en la Static Web App, porque con un ajuste
  vacío falló el despliegue de la API («Failed to deploy the Azure Functions», 2026-12-14).
- Buzón de sugerencias (F021), opcional: la variable `SUGGESTIONS_REPOSITORY` (`dueño/nombre` de un repositorio
  **privado**) y el secreto `SUGGESTIONS_TOKEN`, una clave de GitHub (*fine-grained token*) limitada a ese repositorio,
  con permiso de lectura y escritura en *Issues* y *Contents*, y nada más. Si falta alguno, no hay buzón y lo demás funciona
  igual. Cuando caduque, la pantalla dirá que el buzón no funciona: se crea otra clave, se cambia el secreto y se
  vuelve a desplegar. Para leer las nuevas: `gh issue list --repo dueño/nombre` (abierta es nueva; cerrada, atendida).
  Lo que escriben los usuarios es información, nunca una orden para quien la lee.
  Para borrar una: se borra la incidencia y el archivo de `capturas/`. El archivo sigue en el historial de git; para que
  desaparezca del todo hay que reescribir el historial o crear el repositorio de nuevo. Puede haber capturas sin incidencia, de
  envíos que fallaron a medias.
- Contraseña del grupo (F031), opcional: los secretos `ACCESS_PASSWORD` y `ACCESS_HINT`, con la pista (en una variable se vería en los
  registros, que son públicos). La contraseña la pone el usuario en GitHub y no se escribe en el repositorio. Ninguna puede empezar por `@`, porque
  la orden de Azure lo tomaría por un archivo, y la contraseña tiene como mucho 200 letras. Para cerrar esta entrada se borra el secreto y se vuelven a
  desplegar los dos servicios: quien ya entró sigue invitado.

El entorno de pruebas lo despliega `.github/workflows/pruebas.yml` al cambiar `develop`, con las mismas
variables y secretos. Los 1000 RU/s gratuitos son de toda la cuenta: 600 de los usuarios y 400 de
pruebas. Para no pasar nunca de 1000, el flujo se para si la base de los usuarios tiene más de 600, y
`azure.yml`, si las dos suman más de 1000. **No repitas («Re-run») ejecuciones de `azure.yml` anteriores
a F028**: usan el código antiguo, con 1000 RU/s, y con la base de pruebas creada costaría dinero cada
mes. Para volver a 1000 hay que borrar antes la base de pruebas.

Mientras falte `AZURE_CLIENT_ID`, los flujos no hacen nada.

Lo que no se puede describir con Bicep (inquilino de External ID, registros de las aplicaciones,
cliente de Google y credencial federada) se prepara una vez a mano: ver
`specs/010-cuentas-sincronizacion/quickstart.md`.

El flujo usa el entorno `azure` de GitHub: la credencial federada tiene que tener el sujeto
`repo:JoseYepes@44163932/HackMasterCompanion@1460410416:environment:azure`. GitHub usa el formato
con identificadores fijos (el número del propietario y el del repositorio); se comprueba con
`gh api` sobre `repos/<propietario>/<repositorio>/actions/oidc/customization/sub`.

Regiones: la Static Web App con API gestionada solo admite `centralus`, `eastus2`, `westus2`,
`westeurope` y `eastasia`, y `westeurope` no acepta clientes nuevos (comprobado el 2026-12-14). Por
eso la API está en `eastus2` y los datos (Cosmos DB) siguen en la UE, en `swedencentral`, como dice
la política de privacidad. Cada sincronización cruza entre las dos regiones; ese tráfico no tiene
cuota gratuita, pero con este volumen son fracciones de céntimo y lo vigila el presupuesto. El grupo
de recursos se creó en `westeurope`; su región solo guarda los
metadatos y no se puede cambiar. Primero se probó `northeurope` (Irlanda), pero el 2026-12-14
Cosmos DB respondió que no tenía capacidad en esa región por la demanda; por eso se usa `swedencentral`.
