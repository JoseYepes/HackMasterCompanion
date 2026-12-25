# Implementation Plan: Roles y dudas solo para el administrador (F015 y F016)

**Branch**: `021-roles` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

- **Rol**: `AccountRole` en Domain (jugador < máster < administrador), con su identificador (`player`, `master`, `admin`) y su nombre.
  Se guarda en la invitación (`role`); sin él o desconocido, jugador. El administrador sigue saliendo de `ADMIN_ACCOUNT_IDS`.
- **Compartir**: `Character.SharedWithMaster`, que solo se escribe si es verdadero: las fichas ya guardadas no cambian y no hace
  falta otra `SchemaVersion`. Viaja con la sincronización de F006, también sin conexión. Duplicar e importar lo quitan.
- **API**: al guardar una ficha, la API lee esa marca del contenido y la apunta en el documento (`shared`, `ownerName`); así el
  filtro del máster se hace en la base de datos y no se le puede pedir otra cosa. No hay índice que cambiar.
- **Web**: `RoleOnly` muestra su contenido a partir de un rol y sigue los cambios de sesión. Lo usan el menú, el inicio, «Dudas», los
  avisos de duda, «Fichas» y la ficha. `/fichas/compartidas` es una página de solo lectura, sin nada del editor salvo el cálculo de
  la maestría, que pasa a una clase común.
- **Azure**: nada nuevo. Consulta entre particiones con pocos documentos, dentro de los 1000 RU/s gratuitos.

## Cambios en el contrato de la API (specs/010-cuentas-sincronizacion/contracts/api.md)

- `GET /api/me` añade `role`; `isAdmin` se mantiene para las aplicaciones sin actualizar.
- `GET /api/invitations` añade `role`. `PUT /api/invitations/{email}?role=player|master`: sin `role` conserva el que tuviera; otro valor, 400.
- `GET /api/shared-characters` (máster o administrador; si no, 403 `not-master`): `[{ id, owner, schemaVersion, updatedAt, payload }]`.

## Constitution Check

I: las marcas «pendiente de verificar» no cambian. III: sin capas ni paquetes nuevos. IV: pruebas antes. V: sin sesión todo sigue igual,
salvo «Dudas». VII: sin recursos nuevos; el servicio comprueba el rol. Privacidad: la política cuenta el rol y lo que ve el máster.
