# Implementation Plan: Ficha avanzada (F020)

**Branch**: `024-ficha-avanzada` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md) | **Datos**: [data-model.md](data-model.md) |
**Decisiones**: [research.md](research.md)

- **Dominio**: `AdvancedSheet` (textos y listas por clave) dentro de `Character`, y `SheetLayout`, la lista única de apartados,
  campos, tablas y listas. El editor, la impresión y la vista del máster salen de ella: así un campo no puede faltar en una de las tres.
- **Guardado**: las fichas pasan al formato 4. Sin apartados avanzados no se escribe nada nuevo en la ficha.
- **Cuenta**: la API no deja que un documento de un formato anterior sustituya a uno más nuevo (FR-009). La aplicación actualizada
  relee la nube una vez (`SheetsRead`, como `BooksRead` en F024) y recupera lo avanzado que la anterior no entendía.
- **Web**:
  - `CharacterBasics`: los campos comunes, sacados de `CharacterEditor` para usarlos en las dos fichas.
  - `/fichas/{id}/avanzada`: apartados plegados con botón; solo se dibuja el que está abierto, para que un móvil no mueva cientos de
    casillas. Guardado explícito y aviso al salir, como en la normal.
  - `/fichas/{id}/imprimir`: elección de apartados, vista previa y botón que llama a `window.print`.
  - `SheetView`: enseña los apartados; con huecos para imprimir o solo lo escrito para el máster.
- **CSS**: `@page` A4 y `@media print` (tinta negra sobre blanco, sin cabecera, pie ni avisos). Las cabeceras de tabla se repiten en
  cada página y las filas no se parten.
- **Azure**: nada nuevo. Al guardar una ficha que ya existe, la API hace una lectura más (1 RU).

## Constitution Check

I: los campos salen del libro del usuario; las siglas que el libro no explica se dejan como están. III: sin paquetes ni capas; una sola
definición para tres usos reales. IV: pruebas antes del código. V: funciona sin conexión; formato con versión y migración con prueba.
VII: sin recursos nuevos. Diseño propio, sin material gráfico del libro (FR-005).

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`, y las pruebas de navegador de
`tests/README.md`, que incluyen sacar el PDF con Chromium y contar sus páginas.
