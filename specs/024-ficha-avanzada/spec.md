# Feature Specification: Ficha avanzada como la de papel (F020)

**Feature Branch**: `024-ficha-avanzada`

**Created**: 2026-12-26

**Status**: Aclarada

**Input**: F020 de `docs/PRODUCTO.md`: «una ficha avanzada que se parezca a la ficha original de papel pero editable, donde rellene cada
campo, y que se pueda descargar en un archivo imprimible. Sin copiar la ficha oficial tal cual».

## Resumen

La ficha de F004 guarda lo básico. La avanzada añade los apartados del libro de registro que usa el grupo («Player Character Record
Book 3.0» en castellano), con un diseño propio. Es **la misma ficha**, no otra: lo común (nombre, características, PG, Honor,
habilidades, equipo y notas) se escribe una vez y sale en las dos. Las hojas de referencia son archivos locales del usuario y no se
versionan: aquí solo se listan sus campos ([campos.md](campos.md)).

## Clarifications

### Session 2026-12-26

- Q: ¿Qué hoja de papel sigue la ficha avanzada? → A: El libro de registro 3.0.
- Q: ¿Cómo se saca para imprimir? → A: Con la impresión del navegador, en A4 («Guardar como PDF» para tener el archivo).
- Q: ¿Qué se hace con las páginas que se cruzan con otras partes de la aplicación? → A: No se repite nada: el libro de conjuros se toma
  de «Mi grimorio» (F024); la compañía, el tesoro del grupo y el testamento se hacen en F026.
- Q: ¿Qué se hace con el retrato? → A: Un hueco en la hoja impresa para dibujarlo o pegarlo; no se suben imágenes.

## User Scenarios & Testing

### User Story 1 - Rellenar la ficha avanzada (Priority: P1)

Como jugador, quiero escribir en la aplicación todos los apartados de mi hoja de papel, para no llevar dos fichas.

**Acceptance Scenarios**:

1. **Given** una ficha guardada, **When** abro su ficha avanzada, **Then** veo ya escritos los datos comunes y los demás apartados vacíos.
2. **Given** la ficha avanzada, **When** cambio un dato común y guardo, **Then** cambia también en la ficha normal, y al revés.
3. **Given** una lista (armas, equipo), **When** añado o quito filas, **Then** se guardan en su orden.
4. **Given** un móvil de 390 px, **When** la uso, **Then** los apartados se pliegan y nada se desborda.
5. **Given** cambios sin guardar, **When** salgo, **Then** la aplicación pregunta antes de perderlos.

### User Story 2 - Llevarla en papel (Priority: P1)

Como jugador, quiero un archivo imprimible de mi ficha, para usarla en la mesa sin el móvil.

**Acceptance Scenarios**:

1. **Given** una ficha, **When** pido imprimirla, **Then** sale en A4, en blanco y negro legible, sin menús ni botones.
2. **Given** apartados vacíos, **When** los elijo para imprimir, **Then** salen con hueco para escribir a mano.
3. **Given** más filas de las que caben, **When** la imprimo, **Then** siguen en otra página y no se pierde ninguna.
4. **Given** que solo uso parte del libro, **When** voy a imprimir, **Then** elijo qué apartados salen; vienen marcados el principal y los
   que tienen algo escrito.

### Edge Cases

- Una ficha antigua, sin apartados avanzados, se abre y se guarda igual que antes.
- Una aplicación sin actualizar no puede borrar los apartados avanzados al guardar la misma ficha, y al actualizarse los recupera.
- La ficha compartida con el máster (F015) enseña también lo avanzado, sin poder cambiarlo.
- Las filas que se dejan enteras en blanco no se guardan.
- Un texto más largo que su casilla se parte en líneas al imprimir; no se corta.

## Requirements

- **FR-001**: Los apartados DEBEN ser los del libro de registro 3.0, enumerados en [campos.md](campos.md), menos los que se cruzan con
  otras partes (FR-008).
- **FR-002**: Todos los campos nuevos son opcionales y se guardan como los escribe el jugador; la aplicación no los calcula ni los
  corrige con reglas. Calcular ajustes a partir de las tablas del manual queda fuera (no se ha pedido).
- **FR-003**: Los datos comunes DEBEN ser los mismos en las dos fichas. Las habilidades se ven en la avanzada y se cambian en la normal.
- **FR-004**: DEBE poder imprimirse desde el navegador en A4, eligiendo los apartados, y así guardarse como PDF.
- **FR-005**: El diseño DEBE ser propio: sin el logotipo, el escudo, las ilustraciones ni la maquetación de las hojas oficiales.
- **FR-006**: DEBE sincronizarse, exportarse, importarse y duplicarse como el resto de la ficha (F004, F006).
- **FR-007**: Sin desbordamiento horizontal a 390 y 820 px, en los modos día y noche, y usable con teclado y lector de pantalla.
- **FR-008**: Los libros de conjuros asignados a la ficha (F024) DEBEN salir en la avanzada y en la impresa sin volver a escribirlos. La
  compañía, el tesoro del grupo y el testamento quedan para F026.
- **FR-009**: Una aplicación sin actualizar NO DEBE borrar en la cuenta los apartados avanzados; su cambio se queda en ese dispositivo.
- **FR-010**: La ficha compartida DEBE enseñar al máster lo avanzado que esté escrito, solo para leer.

## Success Criteria

- **SC-001**: Todos los campos de [campos.md](campos.md) tienen su sitio en la ficha avanzada y en la impresa.
- **SC-002**: Exportar e importar una ficha avanzada la deja idéntica.
- **SC-003**: La ficha impresa se lee en A4 sin ampliar (letra de 8 puntos o más) y no pierde ningún dato escrito.

## Assumptions

- F012 (descargar en las hojas de PJ que ya se usan) sigue aparte: rellena las hojas originales y necesitará una biblioteca de PDF.
- Las casillas de marcar daño, munición o memorizados del papel son un número en la aplicación.
- La segunda hoja del libro, para un compadre o un protegido, es otra ficha: se crea una nueva y se apunta de quién es.
- El mapa de colocación de objetos guarda una sola disposición; el libro admite adjuntar más hojas.
