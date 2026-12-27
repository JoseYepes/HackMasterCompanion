# Contrato de la API (F006)

Base: `https://{static-web-app}/api`. Todas las peticiones llevan `X-HackMaster-Token: Bearer {token}`
(token de acceso de External ID, ámbito `api://…/data`). No se usa `Authorization` porque la Static
Web App la sustituye por la suya antes de llegar a la función (despliegue real, 2026-12-15). Respuestas
JSON. CORS solo para el origen de GitHub Pages y `http://localhost:*`.

| Código | Cuándo |
|---|---|
| 401 | sin token, token caducado o firma, emisor o audiencia incorrectos |
| 403 | correo no invitado (`{ "error": "not-invited" }`; `GET me` añade `request` y las solicitudes de acceso tienen sus rutas en `specs/030-solicitudes-acceso/plan.md`, F029), o ruta de administración sin ser administrador |
| 400 | JSON no válido, `id` distinto del de la ruta, tipo desconocido, o sin `If-Match` ni `If-None-Match: *`; o una ficha en un formato anterior al que ya hay en la nube (`{ "error": "older-version" }`, F020) |
| 409 | `If-Match` no coincide, o ya existe con `If-None-Match: *`; el cuerpo es el documento de la nube |
| 413 | documento mayor de 2 MB una vez guardado (se cuentan los bytes en UTF-8) |
| 503 | Cosmos no responde o cuota agotada (`{ "error": "unavailable" }`) |

## `GET /api/me`
200 `{ "name": "…", "email": "…", "isAdmin": false, "role": "player", "suggestions": true }`. `role` es `player`, `master` o `admin`
(F015); `isAdmin` se queda para las aplicaciones sin actualizar. `suggestions` dice si hay buzón (F021).

## `GET /api/data?since={segundos Unix}`
200 `{ "items": [Doc…], "serverTime": 1795000000 }`. `serverTime` es la hora de la base de datos
(el `_ts` más reciente de la cuenta, en segundos Unix; 0 si no hay nada), no la del reloj de la
función. Se pasa tal cual como `since` en la siguiente petición; el último documento puede volver a
llegar, lo que no cambia nada. Sin `since`, todo. Incluye las marcas de borrado.
`Doc` = `{ id, kind, schemaVersion, updatedAt, deleted, payload, etag }`.
Lleva también `generation`: un número al azar que identifica la copia de la cuenta y cambia al borrarla (partición `_generations`).

## `PUT /api/data/{id}`
Cabecera `If-Match: {etag}` o `If-None-Match: *` si es nuevo. Cuerpo: `Doc` sin `etag`. El
`userId` lo pone la API. 200 con el `Doc` guardado (nuevo `etag`), o 409.
Con la cabecera `X-HackMaster-Generation`, si ya no es la copia actual de la cuenta: 410 `{ "error": "account-deleted" }` y no se guarda
nada. Sin ella (una aplicación sin actualizar), como antes.
Mientras se borra la cuenta, leer y guardar responden 503 `{ "error": "deleting" }`. Si el borrado se quedó a medias, lo termina la primera
lectura pasados 2 minutos; hasta entonces no se dice a ningún dispositivo que está borrada.

## `GET /api/export`
200, archivo `hackmaster-cuenta.json`: `{ "schemaVersion": 1, "exportedAt", "items": [Doc…] }`.

## `DELETE /api/account`
Cambia primero la copia actual (`generation`) por una marca de que se está borrando; después borra todos los documentos de `userdata` de la cuenta. 204. La exportación no incluye las marcas de borrado.

## `GET /api/shared-characters` (F015)
Solo máster y administrador; si no, 403 `{ "error": "not-master" }`. 200 `[{ id, owner, schemaVersion, updatedAt, payload }]`:
las fichas de otras cuentas cuyo contenido tiene `"sharedWithMaster": true`. La API apunta esa marca y el nombre de la
cuenta al guardar la ficha (`shared`, `ownerName`); lo que mande el cliente en esos campos se ignora.

## `POST /api/suggestions` (F021)
`{ id, text, screen, version, withName, image }`; `id`, 32 cifras hexadecimales; `image`, un JPEG en base 64 o nada. Los límites están en
`Suggestion` (dominio). 204 si ha llegado a GitHub, también si el mismo `id` ya había llegado. 400 no válida; 409
`in-progress`, el mismo `id` sigue en marcha; 413 demasiado grande; 429 `too-many`, más de 5 en una hora; 503 `suggestions-closed`, no hay
buzón o su clave no vale, o `unavailable`.

## Administración (solo las cuentas de `ADMIN_ACCOUNT_IDS`, por su `oid`; nunca por el correo)
- `GET /api/invitations` → 200 `[{ email, invitedAt, role }]`
- `PUT /api/invitations/{email}?role=player|master` → 204. Si ya estaba invitado, solo cambia el rol; sin `role`,
  conserva el que tuviera (jugador si es nuevo). Otro rol, 400 `{ "error": "invalid-role" }`
- `DELETE /api/invitations/{email}` → 204. Las sesiones abiertas reciben 403 en la siguiente
  petición.
