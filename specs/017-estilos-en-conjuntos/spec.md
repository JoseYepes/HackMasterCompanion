# Feature Specification: Conjuntos de habilidades con los estilos de combate dentro (F019)

**Feature Branch**: `017-estilos-en-conjuntos`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F019 — Conjuntos de habilidades con los estilos de combate dentro (cambia F002). Como jugador, quiero que la pestaña «Conjuntos» se llame «Conjuntos de habilidades» y que los estilos de combate estén dentro de ella, no en una pestaña aparte."

## Clarifications

### Session 2026-12-25

- Q: ¿Los estilos van con un selector arriba o como tercer apartado al final? → A: al final.

## User Scenarios & Testing

### User Story 1 - Encontrar los estilos dentro de los conjuntos (Priority: P1)

Como jugador, abro «Conjuntos de habilidades» y ahí tengo los conjuntos y los estilos de combate, sin una pestaña aparte.

**Why this priority**: es toda la funcionalidad.

**Independent Test**: abrir la pestaña, llegar a los 5 estilos y abrir la ficha de uno.

**Acceptance Scenarios**:

1. **Given** cualquier pantalla, **When** miro el menú, **Then** veo «Conjuntos de habilidades» y no veo «Conjuntos» a secas ni «Estilos».
2. **Given** «Conjuntos de habilidades», **When** busco los estilos, **Then** veo los 5 con los mismos datos que hoy (características, dado, precio, dificultad y libro).
3. **Given** la ficha de un estilo, **When** pulso volver, **Then** llego a los estilos dentro de «Conjuntos de habilidades».
4. **Given** la dirección antigua `/estilos` guardada en favoritos, **When** la abro, **Then** llego a los estilos en su sitio nuevo.
5. **Given** la búsqueda por nombre, **When** escribo «yunque», **Then** aparece también el estilo que coincide.

### Edge Cases

- Las direcciones de las fichas de estilo (`/estilos/{slug}`) no cambian: hay enlaces desde las dudas.
- Sin conexión, `/estilos` también lleva a su sitio nuevo.
- Con el nombre más largo, el menú no desborda a 390 px.

## Requirements

- **FR-001**: El menú, el título de la página, el de la pestaña del navegador y la pantalla de inicio DEBEN decir «Conjuntos de habilidades».
- **FR-002**: El menú y la pantalla de inicio NO DEBEN tener una entrada aparte para los estilos.
- **FR-003**: Los estilos DEBEN verse dentro de «Conjuntos de habilidades» como tercer apartado, después de los conjuntos oficiales.
- **FR-004**: El grupo que hoy se llama «Conjuntos de habilidades» dentro de la página DEBE tener otro nombre, para no repetir el del título: «Conjuntos personalizados».
- **FR-005**: La búsqueda por nombre DEBE encontrar también los estilos.
- **FR-006**: `/estilos` DEBE llevar a los estilos en su sitio nuevo; las fichas de estilo conservan su dirección y su contenido.
- **FR-007**: DEBE verse sin desbordamiento horizontal a 390 y 820 px, en los dos modos.

## Success Criteria

- **SC-001**: Los 5 estilos se ven en «Conjuntos de habilidades» sin abrir ninguna otra página, y `/estilos` abre la página ya en su apartado.
- **SC-002**: Ninguna dirección que hoy funciona deja de hacerlo.

## Assumptions

- No cambian los datos ni la importación.
- Crear un conjunto sigue igual: los estilos no se añaden a los conjuntos del jugador.
