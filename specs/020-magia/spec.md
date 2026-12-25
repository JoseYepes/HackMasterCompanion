# Feature Specification: «Grimorio» pasa a «Magia» (F023)

**Feature Branch**: `020-magia`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F023 — «Grimorio» pasa a «Magia» (cambia F009). Como jugador, quiero que la pestaña «Grimorio» se llame «Magia»; que el filtro de clase separe mago, clérigo y druida; y que la lista de conjuros muestre más datos sin desplegar (alcance, componentes V, S y M, libro y página), pero no la descripción."

## Clarifications

### Session 2026-12-25

Decididas por el agente:

- Hoy no hay conjuros de druida cargados: F009 los dejó fuera hasta que el usuario los pidiera, y el filtro los pide. Se leen del
  Apéndice D del MJ (p. 276–294) por tandas, como los demás: el nivel 1 entra con la pantalla y los niveles 2 a 7, después.
- Las direcciones pasan a `/magia`. Las de `/grimorio` siguen valiendo y llevan a la misma página con sus filtros.
- «Grimorio» queda libre para el libro de conjuros propio (F024).

## User Scenarios & Testing

### User Story 1 - Ver más datos en la lista (Priority: P1)

Como jugador, comparo conjuros en la lista sin abrir cada ficha.

**Independent Test**: abrir «Magia», buscar «proyectil mágico» y leer su alcance, componentes, libro y página en la lista.

**Acceptance Scenarios**:

1. **Given** la lista, **Then** cada conjuro muestra nombre, clase, nivel, escuela, alcance, componentes, libro y página.
2. **Given** la lista, **Then** no muestra la descripción ni el resumen.
3. **Given** un alcance o unos componentes pendientes de verificar, **Then** se marcan como en la ficha.

### User Story 2 - Filtrar por druida (Priority: P1)

Como jugador de un druida, veo solo mis conjuros.

**Acceptance Scenarios**:

1. **Given** «Magia», **When** elijo «Druida», **Then** solo salen los conjuros de druida cargados.
2. **Given** un conjuro que comparten varias clases, **Then** cada clase tiene el suyo, con sus datos.

### User Story 3 - La pestaña se llama «Magia» (Priority: P1)

**Acceptance Scenarios**:

1. **Given** el menú y el inicio, **Then** pone «Magia» y no «Grimorio».
2. **Given** un enlace guardado a `/grimorio`, a un conjuro o a sus reglas, **When** lo abro, **Then** llego a la misma página en
   `/magia`, con sus filtros y con la pestaña marcada.

### Edge Cases

- Alcances largos («100' por nivel, con un máximo de 1 milla») a 390 px: ocupan varias líneas, sin desbordar.
- Niveles de druida sin cargar todavía: la lista dice que ningún conjuro cumple los filtros.

## Requirements

- **FR-001**: La pestaña, el inicio, los títulos y los enlaces DEBEN decir «Magia».
- **FR-002**: El filtro de clase DEBE ofrecer mago, clérigo y druida.
- **FR-003**: Cada fila DEBE mostrar alcance, componentes, libro y página, además de lo que ya mostraba, y NO la descripción.
- **FR-004**: Las direcciones antiguas DEBEN llevar a las nuevas conservando ruta y filtros.
- **FR-005**: Los conjuros de druida DEBEN venir de la hoja `Hackconjuros.xlsx`, leídos del MJ, con resumen del autor y nunca el texto
  del manual; lo dudoso va a la pestaña «Dudas».
- **FR-006**: Sin desbordamiento a 390 y 820 px en los dos modos.

## Success Criteria

- **SC-001**: Alcance, componentes y libro de un conjuro se leen sin abrir su ficha.
- **SC-002**: Todos los conjuros de druida de nivel 1 del MJ están cargados y cotejados con la imagen de su página.
- **SC-003**: Ninguna dirección antigua del Grimorio deja de funcionar.

## Assumptions

- Los niveles de los conjuros de druida van de 1 a 7, como los de clérigo.
