# Feature Specification: Mi grimorio, libro de conjuros propio (F024)

**Feature Branch**: `022-mi-grimorio`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F024 — Mi grimorio: libro de conjuros propio. Como jugador, quiero armar mi propio libro de conjuros siguiendo las reglas de la guía de magos (Spellslinger's Guide to Wurld Domination, SSG), con enlace a las reglas de libros de conjuros y de transcripción, guardarlo y asignarlo a mi PJ. Va como subsección de «Magia» (F023)."

## Fuentes

Resumen propio de las reglas que se aplican; el texto está en los libros.

- **Tipos de libro** (SSG 82–83): normal, de 64 a 112 páginas; de viaje, de 24 a 52; las páginas van de cuatro en cuatro. Los no
  normales (tablillas, cintas…) no tienen tope de páginas ni de conjuros.
- **Tope de conjuros** (SSG 82–83): normal, 36 trucos, o 24 conjuros de nivel 1 a 3, o 16 de nivel 4 a 6, u 8 de nivel 7 a 9. De
  viaje, 9, 6, 4 o 2.
- **Páginas de cada conjuro** (SSG 84): su nivel más 1d6-1; un truco, 1d3. En un libro no normal, su nivel más 1d6. Si la tirada
  de aprender sale entre 01 y 10, el mínimo: tantas como su nivel (SSG 83).
- **Coste y tiempo de copiar** (SSG 84): 15 po por página más la tinta, y un día por nivel del conjuro.
- **Inteligencia** (MJ 18, Tabla 1D): nivel máximo de conjuro, probabilidad de aprender y máximo de conjuros conocidos por nivel.
- **Fabricar el libro** (SSG 85–87, tablas 7J a 7L): se elige material de las páginas, tinta, encuadernación y cubierta, más mejoras
  opcionales. El coste, las horas y el peso son la suma de lo elegido. Referencias del propio libro: el normal básico cuesta 700 po,
  lleva 36 horas y pesa 5 libras; el de viaje básico cuesta 288 po.
- **Tamaño** (SSG 85–86): páginas de 11×11 pulgadas y cubierta de 12×12 (de viaje, 8×5 y 9×6), con ampliaciones hasta 17×11 y 18×12
  (de viaje, 11×8 y 12×9). El modificador de carga es la altura entre 5, redondeada hacia arriba.
- **Encuadernar** (SSG 85): 25 % más 5 % por nivel del mago. Si falla por 10 o menos, otras 10 horas y la mitad más de materiales dan
  una segunda prueba; si no, se pierden los materiales.
- **Solo magos**: el clérigo y el druida no usan libro (MJ 125).

## Clarifications

### Session 2026-12-25

Decididas por el agente:

- Los límites avisan, no impiden guardar: el Máster puede permitir excepciones, y hay casos (investigación, especialistas) que la
  aplicación no conoce.
- Un PJ puede tener varios libros, como el de casa y el de viaje. Un libro puede no estar asignado a nadie.
- El máximo de conjuros por nivel se cuenta sobre los distintos de todos los libros del PJ: una copia no cuenta dos veces.
- Las páginas se pueden tirar en la aplicación o escribir a mano, para quien tira en la mesa.
- Si el libro mezcla niveles, cada conjuro ocupa su parte del tope (1/24 uno de nivel 1 a 3, 1/8 uno de nivel 7 a 9…). La SSG no
  dice cómo se mezclan: va a la lista de dudas.

### Session 2026-12-26

Decidida por el usuario:

- Se incluye también la fabricación del libro.

Decididas por el agente:

- La fabricación es opcional en cada libro: uno comprado o encontrado no la necesita. No vale para los libros no normales, que la SSG
  no dice cómo se hacen.
- Las mejoras incompatibles se avisan, como el resto de los límites.
- El precio de una piel y el de una cerradura los escribe el jugador: la SSG los deja abiertos.
- Se admiten desde 48 páginas (de viaje, 16), el mínimo de la Tabla 7J1, aunque los libros corrientes empiecen en 64 (24).
- El pergamino resta media libra al total, como en las tablas 7G2 y 7I1. La nota de la 7J1 dice además que no puede dejar las páginas
  sin peso, y con libros pequeños no cuadra con la 7I1: va a la lista de dudas.

## User Scenarios & Testing

### User Story 1 - Armar mi libro (Priority: P1)

Como jugador de un mago, creo un libro, le añado los conjuros que ha aprendido y veo cuánto espacio queda.

**Independent Test**: crear un libro normal de 64 páginas, añadir tres conjuros de mago y comprobar las páginas usadas y libres.

**Acceptance Scenarios**:

1. **Given** «Magia», **When** entro en «Mi grimorio», **Then** veo mis libros y puedo crear uno con nombre, tipo y páginas.
2. **Given** un libro, **When** busco un conjuro de mago y lo añado, **Then** elijo tirar sus páginas o escribirlas, y se suman.
3. **Given** un conjuro del libro, **Then** su nombre abre su ficha, y puedo corregir sus páginas o quitarlo.
4. **Given** un libro sin sitio, por páginas o por conjuros, **Then** lo avisa y dice la regla y su página, pero deja guardar.
5. **Given** el libro, **Then** hay un enlace a las reglas de libros de conjuros y de transcripción.

### User Story 2 - Asignarlo a mi PJ (Priority: P1)

Como jugador, asigno el libro a uno de mis personajes y veo si su Inteligencia le permite esos conjuros.

**Independent Test**: asignar un libro con un conjuro de nivel 8 a un PJ con INT 14 y ver el aviso de que su máximo es 7.

**Acceptance Scenarios**:

1. **Given** un libro y una ficha, **When** lo asigno, **Then** la ficha enlaza al libro y el libro al PJ.
2. **Given** un PJ con Inteligencia, **Then** el libro muestra su nivel máximo, su probabilidad de aprender y cuántos conjuros de cada
   nivel conoce de los que puede.
3. **Given** un PJ sin Inteligencia apuntada, **Then** se dice que falta y no se avisa de nada más.
4. **Given** que borro la ficha, **Then** el libro se conserva sin asignar.

### User Story 3 - Conservarlo (Priority: P2)

Como jugador, tengo mis libros guardados en el dispositivo y, con la sesión iniciada, en mi cuenta.

**Acceptance Scenarios**:

1. **Given** un libro guardado, **When** recargo o estoy sin conexión, **Then** sigue ahí.
2. **Given** la sesión iniciada, **When** entro en otro dispositivo, **Then** veo mis libros.
3. **Given** que comparto la ficha con el máster, **Then** sus libros no se comparten todavía.

### User Story 4 - Fabricarlo (Priority: P2)

Como jugador, elijo los materiales y las mejoras de un libro y veo cuánto cuesta, cuánto tarda, cuánto pesa y qué ventajas tiene.

**Independent Test**: calcular el libro normal básico de 64 páginas y ver 700 po, 36 horas y 5 libras.

**Acceptance Scenarios**:

1. **Given** un libro normal o de viaje, **When** activo la fabricación, **Then** parte del libro básico de su tipo.
2. **Given** la fabricación, **When** cambio páginas, materiales, tamaño o mejoras, **Then** se actualizan coste, horas, peso, medidas,
   modificador de carga y bonificadores a las salvaciones del libro.
3. **Given** dos mejoras incompatibles o un tamaño no permitido, **Then** lo avisa y cita la página, pero deja guardar.
4. **Given** un PJ asignado con nivel, **Then** se muestra su porcentaje para encuadernar.
5. **Given** tinta extrafina, **When** tiro las páginas de un conjuro, **Then** ocupa una menos, sin bajar de su nivel (SSG 87).

### Edge Cases

- Un conjuro que ya no está en los datos: se conserva con su nombre y se dice que no se encuentra.
- El mismo conjuro dos veces en un libro: no se añade de nuevo.
- Una aplicación sin actualizar en otro dispositivo: no pierde ni borra los libros.
- Reducir las páginas por debajo de las usadas: avisa.

## Requirements

- **FR-001**: Los usuarios DEBEN poder crear, cambiar, duplicar y borrar libros, con confirmación al borrar.
- **FR-002**: Un libro DEBE tener nombre, tipo (normal, de viaje o no normal) y, salvo el no normal, páginas permitidas por su tipo.
- **FR-003**: Solo se DEBEN poder añadir conjuros de mago, con búsqueda por nombre y nivel.
- **FR-004**: Las páginas de un conjuro DEBEN poder tirarse según la regla o escribirse a mano.
- **FR-005**: El libro DEBE mostrar páginas usadas y libres y la parte ocupada del tope de conjuros.
- **FR-006**: Los avisos DEBEN citar la fuente y NO DEBEN impedir guardar.
- **FR-007**: Un libro DEBE poder asignarse a una ficha, y la ficha DEBE enlazar a sus libros.
- **FR-008**: Con la Inteligencia del PJ se DEBEN aplicar los límites de la Tabla 1D.
- **FR-009**: Los libros DEBEN guardarse en el dispositivo y sincronizarse con la cuenta, y estar en la descarga y el borrado de datos.
- **FR-010**: Las páginas nuevas DEBEN verse sin desbordamiento a 390 y 820 px, en los dos modos.

- **FR-011**: Un libro normal o de viaje DEBE poder llevar su fabricación: material, tinta, encuadernación, cubierta, ampliaciones y las
  mejoras de la Tabla 7K.
- **FR-012**: Con ella se DEBEN calcular coste, horas, peso, medidas, modificador de carga y bonificadores a las salvaciones.
- **FR-013**: Cada mejora DEBE llevar un resumen propio de lo que hace y su disponibilidad.

## Success Criteria

- **SC-001**: Crear un libro y añadir tres conjuros lleva menos de dos minutos en un móvil.
- **SC-002**: Los límites coinciden con la SSG y con las 26 filas de la Tabla 1D.
- **SC-004**: Los libros básicos dan 700 po, 36 horas y 5 libras, y 288 po; los pesos coinciden con las tablas 7G1, 7G2 y 7I1.
- **SC-003**: Las fichas, los conjuntos y los datos que ya existen no cambian.

## Assumptions

- El libro solo de trucos (SSG 84) no se distingue de los demás tipos en esta versión.
- La prueba de encuadernar se tira con el tirador; aquí se muestra el porcentaje y qué pasa al fallar.
- La tirada de aprender, copiar un conjuro ya sabido y las licencias de conjuros quedan fuera de esta versión.
