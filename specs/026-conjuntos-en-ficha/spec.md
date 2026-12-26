# Feature Specification: Conjuntos y muchas habilidades en la ficha (F011)

**Feature Branch**: `026-conjuntos-en-ficha`

**Created**: 2026-12-26

**Status**: Aclarada

**Input**: F011 de `docs/PRODUCTO.md`: «añadir a la ficha conjuntos de habilidades como si fueran una habilidad más (ese es el objetivo de un
conjunto) y manejar con comodidad fichas con muchas habilidades».

## Clarifications

### Session 2026-12-26

- Q: ¿Cómo se lleva un conjunto en la ficha? → A: Una sola línea, con una sola maestría que se mejora toda a la vez. Al desplegarla salen sus
  habilidades y se puede tirar cualquiera con esa maestría. Si una de ellas ya estaba suelta y es mejor, se usa la mejor.
- Q: ¿Se compran conjuntos con PC al crear un personaje (F010)? → A: Sí, los de la aplicación y los propios.
- Q: Al crear, ¿se puede comprar una habilidad de otra clase, o sin su requisito? → A: Sí, si el máster lo permite: aviso con la casilla «Mi
  máster lo permite», como en la raza y la clase, y queda escrito en las notas.
- Q: ¿Qué debía poder «compararse» (petición del 2026-11-20)? → A: Quiso decir «comprarse». Cubierto por la compra al crear el personaje.
- Q: ¿Cambia el coste de un conjunto para un mago o un gnomo titán? → A: No, coste fijo para todos.
- Q: El HJ 4.05 p. 10 redondea el dado del conjunto al más cercano; ¿cuál se usa? → A: La media y, si ese dado no existe (d7), el inmediato
  inferior (d6). Se queda como estaba.

## User Scenarios & Testing

### User Story 1 - Un conjunto en la ficha (Priority: P1)

Como jugador, quiero añadir un conjunto a mi ficha y usarlo como una habilidad más.

**Acceptance Scenarios**:

1. **Given** el buscador de habilidades de la ficha, **When** escribo «acró», **Then** sale también el conjunto «Acróbata», señalado como
   conjunto, y al añadirlo ocupa una sola línea.
2. **Given** un conjunto en la ficha, **When** miro su línea, **Then** veo una maestría: su característica (o la media de ellas) más sus
   mejoras, con tope de 125 %. Se mejora, se escribe a mano y se quita como una habilidad.
3. **Given** un conjunto con componentes, **When** lo despliego, **Then** veo sus habilidades, cada una con un botón para tirarla.
4. **Given** «Saltar» suelta al 60 % y un conjunto que la incluye al 40 %, **When** la tiro desde cualquiera de los dos sitios, **Then** se usa
   el 60 % y se dice de dónde sale.
5. **Given** un conjunto propio en la ficha, **When** lo cambio o lo borro en «Conjuntos», **Then** la ficha sigue como estaba.
6. **Given** una ficha con conjuntos, **When** la imprimo, la exporto, la comparto con el máster o la abro en otro dispositivo, **Then** salen
   con su maestría y sus habilidades.

### User Story 2 - Muchas habilidades (Priority: P1)

Como jugador con 40 habilidades, quiero encontrar y tirar una sin recorrer toda la lista.

**Acceptance Scenarios**:

1. **Given** una ficha con más de 8 habilidades, **When** escribo parte de un nombre en el filtro, **Then** quedan solo las que lo cumplen y los
   conjuntos que contienen una que lo cumple; sin acentos ni mayúsculas.
2. **Given** la lista, **When** elijo el orden, **Then** sale por orden de añadir, por nombre o de mayor a menor maestría. No cambia lo guardado.
3. **Given** un filtro u otro orden, **When** tiro, mejoro o quito una habilidad, **Then** el cambio es en esa habilidad.

### User Story 3 - Conjuntos y permisos al crear (Priority: P2)

Como jugador, quiero gastar PC en conjuntos y, con permiso del máster, en habilidades que mi clase no tiene.

**Acceptance Scenarios**:

1. **Given** el paso de compras, **When** busco, **Then** salen también los conjuntos con su coste; se tira su maestría una vez por pago.
2. **Given** un conjunto, **When** lo compro, **Then** no se piden los requisitos de sus habilidades (HJ 4.05 p. 10), y las que contiene cuentan
   como tenidas para los requisitos de otras compras.
3. **Given** una habilidad de otra clase o sin su requisito, **When** la compro, **Then** sale el aviso y no se puede terminar hasta marcar «Mi
   máster lo permite» o quitarla. Lo permitido queda en las notas de la ficha.
4. **Given** un conjunto comprado, **When** termino, **Then** está en la ficha con sus tiradas.

### Edge Cases

- Conjunto oficial sin componentes en los datos: se añade y se tira entero; al desplegarlo dice que la fuente no los detalla.
- Conjunto sin dado de maestría conocido: la mejora se apunta a mano, como en una habilidad.
- Conjunto dentro de otro: se muestran las habilidades finales, sin repetir.
- Un conjunto y una habilidad, o un conjunto oficial y otro de la hoja, con el mismo nombre: son cosas distintas y caben los dos.
- Una aplicación sin actualizar no puede borrar los conjuntos de una ficha guardada con la nueva.

## Requirements

- **FR-001**: La ficha DEBE admitir conjuntos de la hoja, oficiales y propios, junto a las habilidades y sin repetir el mismo.
- **FR-002**: Cada conjunto DEBE tener una sola maestría, con las reglas de una habilidad (MJ p. 100–101 y 307; HJ 4.05 p. 10).
- **FR-003**: Se DEBE poder tirar cada habilidad de un conjunto, siempre con la mejor maestría que tenga el personaje para ella.
- **FR-004**: La ficha DEBE guardar una copia de lo que contiene el conjunto. En los de la aplicación mandan los datos vigentes si existen; en los
  propios, la copia.
- **FR-005**: Impresión, exportación, fichas compartidas y sincronización DEBEN llevar los conjuntos.
- **FR-006**: La lista DEBE poder filtrarse y ordenarse, y cada habilidad DEBE ocupar menos que antes: la ayuda del modificador sale una vez.
- **FR-007**: La creación DEBE permitir comprar conjuntos. Coste: el del conjunto, igual para todas las
  clases y razas (decisión del usuario).
- **FR-008**: La creación DEBE permitir, con permiso del máster, habilidades de otra clase o sin requisito (amplía FR-007 de F010).
- **FR-009**: Las fichas anteriores DEBEN abrirse igual, sin perder nada.

## Success Criteria

- **SC-001**: En una ficha con 40 habilidades y conjuntos, a 390 px, se encuentra y se tira cualquiera sin desplazar la lista más de una pantalla.
- **SC-002**: Una ficha con conjuntos vuelve idéntica tras exportar e importar, y tras pasar por la cuenta.
- **SC-003**: Sin desbordamiento horizontal a 390 px y 820 px.

## Assumptions

- El orden elegido no se guarda: al abrir la ficha vuelve al de añadir.
- La media del dado de un conjunto propio va a la baja, regla del usuario aunque el HJ 4.05 p. 10 diga «al más cercano».
