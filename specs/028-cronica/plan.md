# Implementation Plan: Crónica de las aventuras (F025)

**Branch**: `028-cronica` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **Dominio**: `Chronicle.cs`: `ChronicleEntry` (formato 1, límites y lectura) y `ChronicleUpload` (tamaño, extensión y primeros bytes).
- **API**: `DataApi.Chronicle.cs` y rutas nuevas. **Web**: `/cronica`, `/cronica/nueva` y `/cronica/{id}/editar`; menú, inicio y privacidad.
- **Azure**: nada nuevo. Se usa el contenedor `userdata` con una partición propia, `_chronicle`, que no puede ser una cuenta (el guion bajo no vale en
  un identificador). Las consultas de una cuenta van por su partición, así que no la ven. **Paquetes**: ninguno.

## Datos

| Documento | Campos además de los comunes |
|---|---|
| `chronicle-entry` | `authorId`, `ownerName` (nulo si la cuenta se llama como su correo), `createdAt`, `payload` = la entrada |
| `chronicle-file` | `authorId`, `entryId`, `payload` = nombre y contenido en base 64 |

Los adjuntos van en documentos aparte: Cosmos admite 2 MB por documento y así la lista no los trae. Borrar es borrar de verdad, sin marca.

## Rutas

| Ruta | Qué hace | Errores |
|---|---|---|
| `GET chronicle` | entradas: `id`, `author`, `mine`, `createdAt`, `etag`, `payload` | |
| `PUT chronicle/{id}` | crea (`If-None-Match: *`) o cambia (`If-Match`) | 400, 403 `not-author`, 409 `conflict`, 413 |
| `DELETE chronicle/{id}` | borra primero los adjuntos y luego la entrada, para poder repetirlo si falla | 403 `not-author` |
| `PUT chronicle-files/{id}` | sube un adjunto; repetirlo es inocuo | 400, 403, 413 |
| `GET chronicle-files/{id}` | nombre y contenido | 404 |

Al guardar se suben primero los adjuntos nuevos y después la entrada. El servicio rechaza una entrada que cite un adjunto ajeno o que falte
(`missing-file`) y, tras guardarla, borra los suyos que ya no cita.

## Decisiones

- **Sin conexión**: la última lista de textos se guarda en el dispositivo, con la clave de la cuenta. No pasa por la sincronización: no hay cambios
  pendientes que mezclar entre varias personas.
- **Adjuntos bajo demanda**: las imágenes se piden al abrir la entrada; el Excel, al descargarlo.
- **`.xlsm` no**: lleva macros. Los archivos solo se descargan, nunca se abren en la aplicación.

- **Límite conocido**: los adjuntos subidos para una entrada que no llega a guardarse se quedan en la base de datos, sin que nadie los vea, hasta que se
  guarde esa entrada o se borre la cuenta. Hay un tope de 20 por entrada, no por cuenta; solo pueden subir las cuentas invitadas.
- **Repetir un guardado** idéntico al que ya está responde bien, por si la primera respuesta se perdió.

## Constitution Check

I y II: no hay datos de manuales. III: reglas en el dominio, sin capas nuevas. IV: pruebas antes. V: lo local sigue igual; la crónica es común y pide
cuenta, y se lee sin conexión. VII: sin recursos nuevos; permisos en el servicio.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`; en GitHub, API con el emulador y recorrido con dos cuentas.
