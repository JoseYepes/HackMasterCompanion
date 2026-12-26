# Feature Specification: Hoja básica para imprimir o guardar en PDF (F012)

**Feature Branch**: `027-hoja-basica`

**Created**: 2026-12-26

**Status**: Aprobada

**Input**: F012 de `docs/PRODUCTO.md`: descargar la ficha en las hojas de PJ que ya se usan. El libro de registro lo cubre la ficha avanzada
(F020); falta la hoja básica de dos caras.

## Clarifications

### Session 2026-12-26

- Q: La ficha avanzada ya se imprime o se guarda como PDF. ¿Qué falta? → A: La hoja básica: una segunda forma de imprimir, corta, con los
  apartados de la «Hoja de pejota» de dos caras, diseño propio y sin bibliotecas nuevas; sale por la ventana de impresión del navegador.

## User Scenarios & Testing

### User Story 1 - Imprimir la hoja básica (Priority: P1)

Como jugador, quiero sacar mi ficha en la hoja corta de dos caras para llevarla a la mesa o guardarla en PDF.

1. **Given** una ficha, **When** voy a «Imprimir» y elijo «Hoja básica», **Then** veo sus dos caras y el botón «Imprimir» saca solo eso.
2. **Given** una ficha con datos normales y avanzados, **When** saco la hoja básica, **Then** los que tienen sitio en ella ya están escritos.
3. **Given** un campo vacío o que la aplicación no guarda (por ejemplo «Señor/patrón»), **When** la imprimo, **Then** sale el hueco para escribir a mano.
4. **Given** más armas, habilidades o equipo de los que caben en el papel, **When** la imprimo, **Then** salen todos, aunque ocupe más de dos páginas.
5. **Given** la pantalla de imprimir, **When** elijo «Por apartados», **Then** funciona como hasta ahora.

### Edge Cases

- Ficha casi vacía: dos páginas con huecos. Textos muy largos: siguen en otra página, sin cortarse.
- Modo oscuro: en papel, negro sobre blanco.

## Requirements

- **FR-001**: «Imprimir» DEBE dejar elegir entre la hoja básica y los apartados de la ficha avanzada.
- **FR-002**: La hoja básica DEBE llevar los apartados de la de papel: datos y familia; características con sus ajustes, Honor y fama; movimiento;
  salvaciones; armadura y puntos de golpe; combate; talentos; habilidades y conjuntos; equipo; suministros; experiencia; tesoro; información
  miscelánea; retrato; enemistades hereditarias; allegados y animales; testamento.
- **FR-003**: Lo que la aplicación guarda DEBE salir escrito; lo demás, con hueco. No se añaden campos ni se calcula nada nuevo.
- **FR-004**: Ningún texto con sitio en la hoja DEBE cortarse ni perderse. La pantalla DEBE decir que lo que no tiene sitio está en la avanzada.
- **FR-005**: El diseño DEBE ser propio: sin logotipos ni copia de la hoja original.

## Success Criteria

- **SC-001**: Una ficha con lo que cabe en el papel ocupa exactamente dos páginas A4.
- **SC-002**: Letra de 8 puntos o más, negro sobre blanco y nada fuera del margen.
- **SC-003**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- El libro de registro (F020) queda como está. «Por apartados» sigue siendo lo que sale al abrir.
- Fuera: rellenar el PDF original y la hoja de ampliación (las filas de más ya salen todas).
