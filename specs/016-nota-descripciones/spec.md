# Feature Specification: Quitar la nota de origen de las descripciones (F027)

**Feature Branch**: `016-nota-descripciones`

**Created**: 2026-12-24

**Status**: Draft

**Input**: User description: "F027 — Quitar la nota de origen de las descripciones (cambia F009). Como jugador, no quiero ver la nota «Descripción del documento del usuario, con el texto del Manual del Jugador.» en los conjuros (ni en las habilidades futuras); solo queda la nota de los resúmenes del autor. Al especificarla se comprueba que no choca con la excepción 1.1.0 del principio I de la constitución."

## User Scenarios & Testing

### User Story 1 - Leer un conjuro sin la nota de origen (Priority: P1)

Como jugador, abro un conjuro con descripción y leo solo la descripción, sin una frase al final que explica de dónde salió.

**Why this priority**: es toda la funcionalidad.

**Independent Test**: abrir «Proyectil mágico» y «Bendecir» y mirar el final del texto.

**Acceptance Scenarios**:

1. **Given** un conjuro con descripción, **When** abro su ficha, **Then** veo el título «Descripción» y el texto, sin nota de origen.
2. **Given** un conjuro sin descripción, **When** abro su ficha, **Then** sigo viendo «Resumen del autor» y la nota de que no es el texto del manual.

### Edge Cases

- El libro y la página siguen en la ficha de todos los conjuros: la fuente no se pierde.
- El aviso «Duda abierta» puede citar el documento del usuario: no es esta nota y lo trata F016.

## Requirements

- **FR-001**: La ficha de un conjuro con descripción NO DEBE mostrar ninguna nota sobre el origen del texto.
- **FR-002**: La ficha de un conjuro con resumen DEBE conservar el título «Resumen del autor» y su nota.
- **FR-003**: Si más adelante las habilidades muestran descripciones de un documento, tampoco DEBEN llevar esa nota. Hoy ninguna la lleva.

## Constitución

La excepción 1.1.0 del principio I permite publicar esas descripciones y dice para qué documento vale; no exige mostrar una nota.
No hace falta enmienda. La procedencia sigue documentada en F009 (FR-010) y en la constitución.

## Success Criteria

- **SC-001**: Ningún conjuro con descripción muestra la nota; todos los que tienen resumen conservan la suya.

## Assumptions

- No cambian los datos, la importación ni la cabecera de la columna de la hoja.
