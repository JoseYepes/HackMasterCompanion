# Implementation Plan: Solicitudes de acceso (F029)

**Branch**: `030-solicitudes-acceso` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **API**: `DataApi.AccessRequests.cs`. Cada solicitud es un documento de la partición `_requests` de `userdata`: `id` es la cuenta, `ownerName` el nombre,
  `payload` el correo y `deleted` marca una rechazada, ya sin nombre ni correo.
- **Aviso**: `SuggestionBox.NotifyAccessRequestAsync`, con la clave y el repositorio de F021. Si falla, no pasa nada: la solicitud ya está guardada.
- **Web**: `AccountSync` (estado de la solicitud y número de pendientes), `AccountNotices` (pedir, comprobar, retirar), `LoginDisplay` (número),
  `Invitations` (aceptar y rechazar) y `Privacy`.
- **Azure**: nada nuevo. **Paquetes**: ninguno.

## Rutas

| Ruta | Quién | Qué hace | Errores |
|---|---|---|---|
| `GET me` | sin invitación | el 403 lleva `request`: `none`, `pending` o `rejected` | |
| `POST access-request` | sin invitación | pide acceso; repetirlo responde igual | 403 `rejected`, 409 `already-invited`, 429 `too-many` |
| `DELETE access-request` | sin invitación | retira la suya si está pendiente | 409 `already-invited` |
| `GET access-requests` | administrador | pendientes: `id`, `name`, `email`, `requestedAt` | 403 |
| `PUT access-requests/{id}` | administrador | acepta: invita y borra la solicitud | 403, 404 |
| `DELETE access-requests/{id}` | administrador | rechaza | 403 |

## Decisiones

- **Aceptar por la solicitud y no por el correo**: el servicio invita el correo del token con el que se pidió, no uno que mande el navegador.
- **Sin invitación se sigue respondiendo 403** en todo lo demás; las rutas nuevas son la única excepción y no devuelven datos.
- **El número de solicitudes** sale de la lista, que solo pide el administrador al abrir: `me` no hace más consultas.
- **Al volver a la aplicación no se entra solo**: si ya le han aceptado, sale «Entrar». Cambiar de cuenta a mitad de una ficha la guardaría en otro sitio.
- **El tope de avisos** reutiliza `SuggestionLimiter` con una clave común: vive en memoria y basta.

- **Los topes son aproximados**: varias peticiones a la vez pueden pasar de 50, y quien pide y retira gasta avisos de la hora. Las solicitudes se ven
  igual en la aplicación.
- **Si se retira justo mientras se acepta**, gana aceptar: queda invitada una persona que lo había pedido, y se puede quitar.

## Constitution Check

III: sin capas nuevas; se reutilizan almacén y buzón. IV: pruebas antes. V: sin cuenta todo sigue igual. VII: sin recursos nuevos; permisos en el servicio.
I y II: no aplican.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`; en GitHub, API con el emulador y recorrido con dos cuentas.
