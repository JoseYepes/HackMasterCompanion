# Feature Specification: Creación de PJ (F010)

**Feature Branch**: `025-creacion-pj`

**Created**: 2026-12-26

**Status**: Aclarada

**Input**: F010 de `docs/PRODUCTO.md`: «una función o pestaña que me guíe al crear un personaje, con sus Puntos de Construcción (raza, clase,
defectos y peculiaridades, características sacrificadas, repeticiones de tiradas y lo que sobra en oro o puntos fraccionales; MJ p. 75 y 80) y
las compras iniciales de habilidades».

## Resumen

Un asistente por pasos que acaba en una ficha normal (F004, F020). Hace las tiradas y las cuentas que hoy se llevan en un papel aparte: qué
Puntos de Construcción (PC) entran, en qué se gastan y cuántos quedan. Las tablas largas de trasfondo y de peculiaridades y defectos se
siguen tirando con el libro delante: aquí se escribe el resultado y sus PC.

## Clarifications

### Session 2026-12-26

- Q: ¿Cuánto hace la aplicación en la primera versión? → A: Guía con cálculos: tiradas de características, raza y clase, cuenta de los PC,
  compra de habilidades, Honor inicial y conversión de los PC que sobran. Trasfondo, peculiaridades y defectos se escriben a mano con sus PC.
- Q: ¿Qué libros admite? → A: El Manual del Jugador y los libros de clase.
- Q: ¿Se añaden los talentos? → A: Los del MJ (Apéndice H), con coste, quién puede tenerlos, página y un resumen propio. Los demás, a mano.
- Q: ¿Dónde se guardan las tablas nuevas? → A: En un Excel nuevo, `Hackpersonajes.xlsx`, fuera del repositorio, que el usuario corrige.

## User Scenarios & Testing

### User Story 1 - Características, raza y clase (Priority: P1)

Como jugador, quiero que la aplicación tire las características y me diga qué razas y clases puedo elegir, para no ir y venir entre tablas.

**Acceptance Scenarios**:

1. **Given** un personaje nuevo, **When** tiro las características, **Then** salen 3d6 y un d100 fraccional para cada una de las siete, y
   puedo escribir en su lugar lo que haya sacado con dados de verdad.
2. **Given** las características, **When** sacrifico un punto en una, **Then** gano 2 PC; **When** sacrifico dos de la misma, **Then** puedo
   subir un punto en otra. No me deja bajar de 3 (la Fuerza de un hada duende, de 1), y con la opción de subir otra el Aspecto no cambia (MJ p. 16).
   Los PC no se pueden sacar bajando del mínimo de la raza o la clase (MJ p. 75).
3. **Given** unas características, **When** voy a elegir raza, **Then** veo cuáles cumplo y, de las otras, qué me falta; al elegirla se
   aplican sus ajustes y sus PC.
4. **Given** una raza, **When** elijo clase, **Then** veo solo como posibles las que admite la raza y cuyos mínimos cumplo, con el motivo en las demás.
5. **Given** dos o más clases, **When** creo un multiclase, **Then** cuenta el mayor de los PC de sus clases, no la suma. Solo se ofrecen las combinaciones de su
   raza; el humano no puede (MJ p. 73).

### User Story 2 - La cuenta de los PC (Priority: P1)

Como jugador, quiero ver siempre cuántos PC me quedan y de dónde han salido, para gastarlos sin equivocarme.

**Acceptance Scenarios**:

1. **Given** cualquier paso, **When** miro la cuenta, **Then** veo los PC que quedan y el desglose de entradas y gastos.
2. **Given** una tirada de trasfondo o de una peculiaridad, **When** la repito, **Then** se apunta 1 PC gastado; sin PC no se puede repetir.
3. **Given** peculiaridades y defectos elegidos, **When** los apunto, **Then** admite dos menores (2 PC cada uno) y uno mayor (4 PC).
4. **Given** peculiaridades y defectos tirados, **When** los apunto, **Then** admite el resultado de hasta nueve tiradas declaradas, con los PC de la tabla.
5. **Given** el Honor inicial calculado, **When** llego a su paso, **Then** suma o resta los PC de la tabla 1H.
6. **Given** un paso anterior que cambio, **When** vuelvo adelante, **Then** todo se recalcula y se avisa de lo que ya no es posible.

### User Story 3 - Comprar habilidades y terminar (Priority: P1)

Como jugador, quiero gastar los PC en habilidades y obtener mi ficha hecha, para empezar a jugar.

**Acceptance Scenarios**:

1. **Given** PC disponibles, **When** compro una habilidad, **Then** se descuenta su coste, se tiran o se escriben su dado de maestría y el
   Dado de Honor, y no me deja terminar con una de otra clase o sin sus prerrequisitos si el máster no lo permite (cambiado por el usuario en F011, 2026-12-26). Puedo pagarla más veces para tirar de nuevo y sumar, hasta el 125 %.
2. **Given** PC sin gastar, **When** termino, **Then** cada uno se convierte en 25 po (errata del MJ p. 80). Los puntos fraccionales, 25 por
   PC, se compran antes, al ajustar las características; al pasar de 100 sube un punto.
3. **Given** el último paso, **When** confirmo, **Then** se crea una ficha normal con todo lo decidido, que se edita como cualquier otra.

### User Story 4 - Dejarlo a medias (Priority: P2)

Como jugador, quiero cerrar la aplicación y seguir después, porque crear un personaje puede llevar una hora.

**Acceptance Scenarios**:

1. **Given** una creación empezada, **When** cierro y vuelvo, **Then** sigue en el mismo paso con todo lo escrito, también sin conexión.
2. **Given** una creación empezada, **When** la descarto, **Then** se pregunta antes de borrarla.

### Edge Cases

- Una característica que sale de los límites de la raza por sus propios ajustes: es válida (MJ p. 23).
- Una característica por encima del máximo de la raza: se puede bajar a propósito, y esos puntos se pierden sin dar PC (MJ p. 23).
- Los PC quedan en negativo por un Honor inicial bajo: se avisa y hay que compensarlos antes de terminar.
- Algo de un libro que no está en la aplicación (un kit, una escuela): se apunta a mano como entrada o gasto de PC, con su nombre.
- Un máster que permite otra cosa: se puede seguir aunque no se cumpla un requisito, y queda dicho en el resumen final.
- Magos (salvo los de batalla): las habilidades de combate cuestan el doble y las académicas la mitad (MJ p. 100).

## Requirements

- **FR-001**: Los pasos DEBEN seguir el orden del manual (Apéndice J) y poder recorrerse hacia atrás sin perder lo escrito.
- **FR-002**: Cada tirada DEBE poder hacerla la aplicación o escribirse a mano.
- **FR-003**: DEBE haber datos de las razas (ajustes, mínimos y máximos, PC, clases permitidas) y de las clases (mínimos, razas permitidas, PC,
  dado de golpe) del MJ y de los libros de clase, cada uno con libro y página. Lo que no se pueda leer con seguridad se marca «pendiente de verificar».
- **FR-004**: La cuenta de PC DEBE estar a la vista en todos los pasos, con el origen de cada entrada y de cada gasto.
- **FR-005**: El Honor inicial DEBE ser la media de las siete características, redondeada al entero más cercano, más el ajuste por Carisma (MJ
  p. 22) y los demás ajustes que apunte el jugador; de él salen los PC de la tabla 1H y el Dado de Honor (F005).
- **FR-011**: El Aspecto inicial DEBE recibir una sola vez el ajuste por Carisma de la tabla 1F, además del de la raza (MJ p. 20 y 21).
- **FR-006**: Los talentos DEBEN salir del Apéndice H del MJ. Las habilidades DEBEN salir de las que ya tiene la aplicación (F001), con su coste, su dado y sus prerrequisitos.
- **FR-007**: Incumplir un requisito DEBE avisarse sin impedir seguir si el jugador confirma que su máster lo permite, salvo gastar PC que no hay.
- **FR-008**: Al terminar DEBE crearse una ficha normal; la creación a medias no aparece como ficha.
- **FR-009**: Una creación a medias DEBE conservarse en el dispositivo hasta terminarla o descartarla.
- **FR-010**: Sin desbordamiento horizontal a 390 y 820 px, en los modos día y noche, usable con teclado y lector de pantalla, y sin conexión.

### Key Entities

- **Raza** y **Clase**: datos del juego, con su fuente.
- **Creación**: lo decidido en cada paso; de ahí se calcula todo lo demás.
- **Movimiento de PC**: entrada o gasto, con su origen y su cantidad.

## Success Criteria

- **SC-001**: Un personaje de ejemplo del grupo, creado antes en papel, da los mismos PC, Honor y características en la aplicación.
- **SC-002**: Hay una prueba por cada regla de cálculo, con el libro y la página en su nombre.
- **SC-003**: Se puede crear un personaje completo en un móvil de 390 px sin más ayuda que el libro para las tablas que no están dentro.

## Assumptions

- Los libros mandan sobre la «Guía de Creación de Personajes»: esta redondea el Honor hacia abajo y el MJ (p. 22), al más cercano. La
  discrepancia se apunta en la pestaña de dudas de la hoja nueva, de la que se genera su documento de dudas.
- Fuera: tirar las tablas de trasfondo y de peculiaridades, el Método de Reserva Genética, comprar equipo, los kits y las tablas de conjuros de las escuelas (las escuelas sí se
  eligen, como una clase más).
- Los talentos de otros libros y las competencias que no estén en los datos se apuntan a mano con su coste.
- Las erratas oficiales (23-01-2009) mandan sobre el MJ; cada cambio que traen queda en la pestaña de dudas para que el usuario lo revise.
- Ningún texto de los libros se copia: solo datos (números, nombres y página).
