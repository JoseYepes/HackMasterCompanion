# Feature Specification: Icono de yelmo (F018)

**Feature Branch**: `019-icono-yelmo`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F018 — Icono de yelmo (cambia F013 y F007). Como jugador, quiero que el icono de la aplicación sea un yelmo parecido al del logotipo de HackMaster, o algo similar, en lugar de un dado. Sin copiar el logotipo oficial (marca registrada): un diseño propio inspirado en él."

## Clarifications

### Session 2026-12-25

- Q: ¿Qué yelmo, de los tres dibujados: A cerrado, B con cimera o C con cuernos? → A: el A, cerrado.

## User Scenarios & Testing

### User Story 1 - Reconocer la aplicación por su yelmo (Priority: P1)

Como jugador, veo un yelmo en el icono de la aplicación instalada y en la pestaña del navegador.

**Why this priority**: es toda la funcionalidad.

**Independent Test**: instalar la aplicación y mirar su icono; abrir la web y mirar la pestaña.

**Acceptance Scenarios**:

1. **Given** la aplicación recién instalada, **When** miro el icono, **Then** es el yelmo elegido, también en iPhone.
2. **Given** un Android que recorta el icono en círculo, **When** lo miro, **Then** no se corta ninguna parte del yelmo.
3. **Given** la web abierta, **When** miro la pestaña del navegador, **Then** veo el mismo yelmo (hoy sale el icono de la plantilla de Blazor).

### Edge Cases

- Quien ya la tiene instalada: el icono DEBE poder actualizarse solo donde el sistema lo permita; en iPhone y en algunos móviles
  hay que reinstalarla.

## Requirements

- **FR-001**: Los iconos de 192 y 512 px y el de la pestaña DEBEN mostrar un yelmo cerrado, con visera, cruz central y respiraderos.
- **FR-002**: El diseño DEBE ser propio, sin partir del logotipo oficial, con los colores de la aplicación (F007).
- **FR-003**: Todo el yelmo DEBE caber en el círculo central del 80 % del icono, que Android no recorta.
- **FR-004**: DEBE generarse con código del repositorio, sin descargas.

## Success Criteria

- **SC-001**: El yelmo se reconoce a 48 px.
- **SC-002**: Ningún punto del yelmo queda fuera del círculo central del 80 %.

## Assumptions

- Los dados de dentro de la aplicación (F003, F008) no cambian.
