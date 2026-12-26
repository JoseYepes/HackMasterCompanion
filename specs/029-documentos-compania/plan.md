# Implementation Plan: Documentos de la compañía (F026)

**Branch**: `029-documentos-compania` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **Dominio**: `Company.cs`: `CompanyLayout` (los cuatro documentos, con los mismos bloques que `SheetLayout`) y `CompanyDocument` (formato 1, límites y
  lectura). El contenido es un `AdvancedSheet`: textos por clave y listas, que conserva las claves que no conoce. `SheetLayout` gana el apartado `will`.
- **API**: `DataApi.Company.cs`. **Web**: `/compania`, `/compania/{id}/editar` y `/compania/{id}/imprimir`, con `SheetSectionEditor` y `SheetView`.
- **Azure**: nada nuevo; partición `_company` del contenedor `userdata`, como la crónica. **Paquetes**: ninguno.

## Rutas

| Ruta | Qué hace | Errores |
|---|---|---|
| `GET company` | documentos escritos: `id`, `author`, `updatedAt`, `etag`, `schemaVersion`, `payload` | |
| `PUT company/{id}` | crea (`If-None-Match: *`) o cambia (`If-Match`) | 400, 409 `conflict`, 413 |

`id`: `charter`, `contract`, `procedures` o `treasure`. No se borran: se dejan en blanco.

## Decisiones

- **Reutilizar los bloques de la ficha avanzada**: mismos campos, listas, impresión y pruebas; la alternativa, un modelo por documento, repetiría todo.
- **El testamento no cambia el formato de la ficha**: es un apartado más del mismo diccionario, y las versiones anteriores conservan lo que no conocen.
- **Sin sincronización**: como la crónica, se guarda en el dispositivo la última copia para leer, y no hay cambios pendientes que mezclar.
- **Repetir un guardado** idéntico al que ya está responde bien, por si la primera respuesta se perdió.
- **Al borrar la cuenta** se quitan el autor y el nombre de los documentos que cambió por última vez. No van en «Descargar mis datos»: son del grupo.

## Constitution Check

I: apartados con su página; nada copiado ni inventado. II: no aplica, no hay datos importados. III: reglas en el dominio, sin capas nuevas. IV: pruebas
antes. V: lo local sigue igual; lo común pide cuenta y se lee sin conexión. VII: sin recursos nuevos; permisos en el servicio.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`; en GitHub, API con el emulador y recorrido con dos cuentas.
