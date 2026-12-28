# Feature Specification: Mejoras de la ficha de personaje (F032)

**Feature Branch**: `033-mejoras-ficha`

**Created**: 2026-12-28

**Status**: Aprobada

**Input**: el usuario, 2026-12-28, tras probar la ficha en su teléfono: editar y quitar habilidades, modificador al valor, Dado de Honor automático, equipo y
armas con peso y localización, peso que lleva encima, valores que salen de cada característica, modificadores temporales, añadir desde la consulta y agrupar los
cuadros. Amplía F004, F005, F011 y F020.

## Clarifications

### Session 2026-12-28

- Q: ¿Qué hace el modificador de una prueba? → A: Solo cambia el valor de la habilidad: +10 ayuda y −10 perjudica. Desaparece el modificador a la tirada.
- Q: ¿Cómo se sabe qué lleva encima? → A: Localización en texto libre y una casilla «Lo llevo encima»; solo suma lo marcado.
- Q: ¿Y las listas de la ficha avanzada? → A: Son las mismas; lo escrito en una ficha se ve en la otra. El texto libre de Equipo se conserva.
- Q: ¿Dado de Honor fijo? → A: Automático, y se puede elegir otro a mano. El que ya estuviera elegido se conserva y avisa si no es el de la tabla.

## User Scenarios & Testing

### User Story 1 - Habilidades a mano (Priority: P1)

1. **Given** una habilidad de la ficha, **When** escribo su valor sin desplegar nada, **Then** se tira con él; si lo borro, vuelve el calculado.
2. **Given** una habilidad del 40 %, **When** tiro con modificador +10, **Then** tiene éxito con 50 o menos y el resultado dice las dos cifras.
3. **Given** una habilidad, **When** pulso «Quitar», **Then** desaparece y puedo deshacerlo antes de salir.
4. **Given** la página de una habilidad o de un conjunto, **When** elijo una ficha y pulso «Añadir a la ficha», **Then** queda guardada en ella, una sola vez.

### User Story 2 - Características y Honor (Priority: P1)

1. **Given** FUE 15/47, **When** abro la ficha, **Then** veo al lado +1 a dar, +3 al daño, 86 lb transportadas y lo demás de su tabla.
2. **Given** un modificador temporal de FUE +3, **When** lo escribo, **Then** los valores son los de 18/47, y al borrarlo vuelven los de antes.
3. **Given** nivel 3 y Honor 40, **When** los escribo, **Then** el Dado de Honor es d6+1 sin elegirlo.

### User Story 3 - Armas, equipo y peso (Priority: P1)

1. **Given** la ficha normal, **When** añado filas de armas y de equipo, **Then** escribo en columnas y salen también en la avanzada y al imprimir.
2. **Given** objetos marcados «Lo llevo encima», **When** su peso pasa del que el personaje transporta, **Then** la ficha avisa del estorbo y de sus efectos.

### Edge Cases

- Característica vacía o fuera de la tabla: no se enseña ningún valor.
- Peso que no es un número («ligero»): no suma y se dice cuál es. Valen «3,5», «3.5» y «3 lb».
- Filas de antes, sin casilla: no suman hasta marcarlas, y se dice cuántas son.
- Nivel mayor de 20: la columna 20. Sin nivel u Honor no hay dado automático.
- Las dos fichas abiertas a la vez: guardar una no pisa lo que solo cambió la otra.

## Requirements

- **FR-001**: El valor de una habilidad DEBE poder escribirse, y la habilidad quitarse, sin desplegar «Mejoras y datos». Quitar DEBE poder deshacerse.
- **FR-002**: El modificador de la prueba DEBE sumarse al valor, no a la tirada; 01–05 y 98–00 siguen siendo automáticos (MJ p. 356).
- **FR-003**: El Dado de Honor DEBE salir de la tabla 5C (MJ p. 85; cada fila es el máximo, errata de la p. 85) salvo que el jugador elija otro.
- **FR-004**: Junto a cada característica DEBEN verse los valores de su tabla (MJ pp. 16 a 21, con las erratas).
- **FR-005**: Cada característica DEBE admitir un modificador temporal, que se guarda aparte y no cambia la puntuación. Afecta a sus valores, a las
  habilidades y al peso; el de CAR mueve también ASP punto por punto (MJ p. 21).
- **FR-006**: La ficha normal DEBE tener armas, armas a distancia y equipo en filas, con peso, localización y «Lo llevo encima»: las mismas listas que la avanzada.
- **FR-007**: DEBE sumarse el peso de lo marcado más 5 lb de ropa y decir el estorbo según la FUE (tabla 9Y, MJ p. 121).
- **FR-008**: Las páginas de habilidades y conjuntos DEBEN ofrecer añadirlos a la ficha que se elija, sin repetirlos.
- **FR-009**: Los datos de la ficha DEBEN verse en grupos con su título.
- **FR-010**: Nada de lo guardado DEBE perderse, tampoco al sincronizar con una aplicación sin actualizar.

## Success Criteria

- **SC-001**: Las tablas coinciden con el manual: pruebas de filas representativas y de que no falta ninguna, y repaso independiente contra las páginas.
- **SC-002**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- Interpretaciones del agente: los temporales cambian también las habilidades; un multiclase de nivel 1 usa la columna del nivel 2, como al crearlo; la
  fracción «00» vale 100, como en el resto de la ficha.
- Las monedas no se suman (no se ha pedido) y la ficha lo dice.
