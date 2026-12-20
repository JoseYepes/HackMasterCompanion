# Contrato: `js/pwa.js` y el trabajador de servicio (F013)

`js/pwa.js` es un script clásico cargado en `index.html` antes de Blazor. Expone
`window.hackmasterPwa`:

| Función | Qué hace |
|---|---|
| `subscribe(dotnetRef)` → `id` | Llama ya y en cada cambio a `dotnetRef.invokeMethodAsync('OnPwaState', estado)`. |
| `unsubscribe(id)` | Deja de avisar. |
| `install()` → `bool` | Abre el aviso de instalar del navegador; `true` si se aceptó. |
| `applyUpdate()` | Manda `{ type: 'SKIP_WAITING' }` al trabajador que espera; la página se recarga al cambiar. |
| `isOffline()` → `bool` | `true` si el navegador dice que no hay conexión (`navigator.onLine === false`). |
| `watchReturn(dotnetRef)` → `id` | Llama a `dotnetRef.invokeMethodAsync('OnReturned')` al volver a la aplicación (`visibilitychange` a visible) y al recuperar la conexión (`online`). Lo usa la cuenta (F006 FR-006). |
| `unwatchReturn(id)` | Deja de avisar. |

`estado` (se lee en C# como `PwaState`):

```json
{ "updateReady": false, "canInstall": false, "isIos": false, "isStandalone": false,
  "isAndroid": false, "isInstalled": false }
```

- `updateReady`: hay un trabajador nuevo esperando y la página ya estaba bajo uno anterior.
- `canInstall`: el navegador lanzó `beforeinstallprompt` y aún no se ha instalado.
- `isIos`: iPhone, iPad o iPod (también iPad que se presenta como Mac con pantalla táctil).
- `isStandalone`: abierta como aplicación instalada.
- `isAndroid`: móvil o tableta Android (también si se presenta como Linux con pantalla táctil; un
  portátil Linux táctil cuenta como Android).
- `isInstalled`: se ha aceptado instalar o se ha instalado (`appinstalled`) desde que se abrió esta
  página; vuelve a `false` si el navegador ofrece instalar otra vez.

`install()` no cambia el estado hasta que la persona responde al diálogo del navegador.

Registro: con la primera suscripción (la aplicación ya se ve, FR-013; la revisión vio que tras `load`
la copia competía con la descarga de Blazor), `navigator.serviceWorker.register('service-worker.js',
{ updateViaCache: 'none' })`; sin `serviceWorker` no hace nada. Al volver a la pestaña
(`visibilitychange`) llama a `registration.update()`. En `controllerchange`, si la página ya estaba
bajo un trabajador, recarga. `applyUpdate()` sin trabajador esperando (otra pestaña ya actualizó) recarga
la página.

## Trabajador publicado (`service-worker.published.js`)

- Caché `hackmaster-offline-{version}`; en `install` guarda todos los recursos del manifiesto salvo
  `service-worker.js`, `*.br` y `*.gz`, con su resumen de integridad.
- En `activate` borra las cachés `hackmaster-offline-*` de otras versiones.
- En `message` con `SKIP_WAITING` llama a `skipWaiting()`.
- En `fetch` solo responde si: método GET, mismo origen y dentro del ámbito.
  Navegación que no es un archivo (también `authentication/…`) → `index.html` de la caché; resto →
  caché o, si no está, la red.
