# Feature Specification: Pantalla principal con el índice de las pestañas (F022)

**Feature Branch**: `018-indice-inicio`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F022 — Pantalla principal con el índice de las pestañas (cambia F000). Como jugador, quiero que la pantalla principal muestre un índice con el resto de pestañas (dados, fichas…), para llegar a cada una desde ahí."

## User Scenarios & Testing

### User Story 1 - Llegar a cualquier pestaña desde el inicio (Priority: P1)

Como jugador, abro la aplicación y veo todas las pestañas con una frase que dice para qué sirve cada una; toco una y entro.

**Why this priority**: es toda la funcionalidad. Hoy el inicio solo enlaza a tres de las seis pestañas.

**Independent Test**: abrir el inicio y entrar en cada pestaña desde el índice.

**Acceptance Scenarios**:

1. **Given** el inicio, **When** miro el índice, **Then** están todas las pestañas del menú, con el mismo nombre y en el mismo orden.
2. **Given** el índice, **When** toco cualquier parte de una entrada, **Then** se abre esa pestaña.

### Edge Cases

- Si una pestaña cambia de nombre o desaparece del menú (F016, F023), el índice DEBE cambiar a la vez; una prueba falla si no coinciden.
- El botón o la nota para instalar siguen encima del índice.

## Requirements

- **FR-001**: El inicio DEBE mostrar una entrada por cada pestaña del menú, con el mismo nombre, destino y orden.
- **FR-002**: Cada entrada DEBE tener una frase que diga qué hay en la pestaña, y toda ella DEBE poder tocarse.
- **FR-003**: La frase de presentación DEBE describir lo que hay hoy en la aplicación, no solo las habilidades.
- **FR-004**: DEBE verse sin desbordamiento horizontal a 390 y 820 px, en los dos modos, y usarse con teclado.

## Success Criteria

- **SC-001**: Desde el inicio se llega a cualquier pestaña con un toque.

## Assumptions

- «El resto de pestañas» son las del menú; Privacidad y Cuenta siguen en su sitio.
