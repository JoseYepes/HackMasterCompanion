# Feature Specification: Ficha avanzada como la de papel (F020)

**Feature Branch**: `024-ficha-avanzada`

**Created**: 2026-12-26

**Status**: Borrador, a falta de dos decisiones del usuario

**Input**: F020 de `docs/PRODUCTO.md`: «una ficha avanzada que se parezca a la ficha original de papel pero editable, donde rellene cada
campo, y que se pueda descargar en un archivo imprimible. Sin copiar la ficha oficial tal cual».

## Resumen

La ficha de F004 guarda lo básico. La avanzada añade los apartados de las hojas de papel que usa el grupo, con un diseño propio.
Es **la misma ficha**, no otra: lo común (nombre, características, PG, Honor, habilidades) se escribe una vez y sale en las dos.
Las hojas de referencia son archivos locales del usuario y no se versionan: aquí solo se listan sus campos.

## User Scenarios & Testing

### User Story 1 - Rellenar la ficha avanzada (Priority: P1)

Como jugador, quiero escribir en la aplicación todos los apartados de mi hoja de papel, para no llevar dos fichas.

**Acceptance Scenarios**:

1. **Given** una ficha guardada, **When** abro su ficha avanzada, **Then** veo ya escritos los datos comunes y los demás apartados vacíos.
2. **Given** la ficha avanzada, **When** cambio un dato común y guardo, **Then** cambia también en la ficha normal, y al revés.
3. **Given** una lista (armas, equipo), **When** añado o quito filas, **Then** se guardan en su orden.
4. **Given** un móvil de 390 px, **When** la uso, **Then** los apartados se pliegan y nada se desborda.

### User Story 2 - Llevarla en papel (Priority: P1)

Como jugador, quiero un archivo imprimible de mi ficha, para usarla en la mesa sin el móvil.

**Acceptance Scenarios**:

1. **Given** una ficha, **When** pido imprimirla, **Then** sale en A4, en blanco y negro legible, sin menús ni botones.
2. **Given** apartados vacíos, **When** la imprimo, **Then** salen con hueco para escribir a mano.
3. **Given** más filas de las que caben, **When** la imprimo, **Then** siguen en otra página y no se pierde ninguna.

### Edge Cases

- Una ficha antigua, sin apartados avanzados, se abre y se guarda igual que antes.
- Una aplicación sin actualizar no puede borrar los apartados avanzados al guardar la misma ficha.
- La ficha compartida con el máster (F015) enseña también lo avanzado, sin poder cambiarlo.

## Requirements

- **FR-001**: Los apartados DEBEN ser los de la hoja elegida por el usuario. [NEEDS CLARIFICATION: hoja básica o libro de registro]
- **FR-002**: Todos los campos nuevos son opcionales y se guardan como los escribe el jugador; la aplicación no los calcula ni los
  corrige con reglas. Calcular ajustes a partir de las tablas del manual queda fuera (no se ha pedido).
- **FR-003**: Los datos comunes DEBEN ser los mismos en las dos fichas.
- **FR-004**: DEBE poder descargarse en un archivo imprimible. [NEEDS CLARIFICATION: impresión del navegador o PDF propio]
- **FR-005**: El diseño DEBE ser propio: sin el logotipo, el escudo ni la maquetación de las hojas oficiales.
- **FR-006**: DEBE sincronizarse, exportarse, importarse y duplicarse como el resto de la ficha (F004, F006).
- **FR-007**: Sin desbordamiento horizontal a 390 y 820 px, en los modos día y noche, y usable con teclado y lector de pantalla.

## Success Criteria

- **SC-001**: Todos los campos de la hoja elegida tienen su sitio en la ficha avanzada.
- **SC-002**: Exportar e importar una ficha avanzada la deja idéntica.
- **SC-003**: La ficha impresa se lee en A4 sin ampliar y no pierde ningún dato escrito.

## Assumptions

- F012 (descargar en las hojas de PJ que ya se usan) sigue aparte: rellena las hojas originales y necesitará una biblioteca de PDF.
