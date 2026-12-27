# Feature Specification: Retirar los dados 3D (F030)

**Feature Branch**: `031-retirar-dados`

**Created**: 2026-12-26

**Status**: Aprobada

**Input**: el usuario, 2026-12-26: «¿Había una función para retirar los dados al agitar el teléfono? Porque no hace nada». No existía. Amplía F003.

## Clarifications

### Session 2026-12-26

- Q: ¿Se hace el gesto de agitar? → A: Sí, y además un botón «Retirar dados» para quien no pueda o no quiera agitar.

## User Scenarios & Testing

### User Story 1 - Retirar los dados (Priority: P1)

Como jugador, quiero quitar los dados de la mesa cuando ya los he leído.

1. **Given** dados parados en la mesa, **When** pulso «Retirar dados», **Then** la mesa queda vacía y el resultado y el historial siguen como estaban.
2. **Given** dados parados en la mesa, **When** agito el teléfono, **Then** pasa lo mismo.
3. **Given** un iPhone, **When** pulso «Retirar al agitar» y doy permiso, **Then** agitar funciona hasta que cierre la aplicación.

### Edge Cases

- La mesa vacía o los dados rodando: agitar no hace nada y no hay botón.
- Andar, dejar el teléfono en la mesa o darle un golpe no los retira.
- Permiso denegado o teléfono sin sensor: queda el botón.
- Un ordenador: solo el botón, sin hablar de agitar.

## Requirements

- **FR-001**: DEBE haber un botón «Retirar dados» mientras haya dados parados en la mesa.
- **FR-002**: Agitar el teléfono DEBE hacer lo mismo que el botón, y solo entonces.
- **FR-003**: Retirar los dados NO DEBE cambiar el resultado, el historial ni el aspecto elegido.
- **FR-004**: El permiso del sensor solo DEBE pedirse cuando el jugador pulsa el botón que lo explica.
- **FR-005**: Los datos del sensor NO DEBEN guardarse ni salir del dispositivo.

## Success Criteria

- **SC-001**: Un gesto de unos dos vaivenes fuertes en un segundo los retira; tres golpes sueltos separados, no.
- **SC-002**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- La fuerza necesaria se ajusta con la prueba del usuario en su teléfono: aquí solo se puede simular.
- iPhone no recuerda el permiso de una vez para otra, así que se pide cada vez que se abre la aplicación.
