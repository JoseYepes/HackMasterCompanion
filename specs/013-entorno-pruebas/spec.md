# Feature Specification: Entorno de pruebas separado del de los usuarios (F028)

**Feature Branch**: `013-entorno-pruebas`

**Created**: 2026-12-23

**Status**: Draft

**Input**: User description: "F028 — Entorno de pruebas separado del de los usuarios (cambia F000 y F006). Como desarrollador, quiero separar la rama de desarrollo de la rama que ven los usuarios, para probar y hacer cambios en un entorno propio antes de entregarlos. Hoy todo lo que se fusiona en `main` se publica al momento en la web y en la API. Al especificarla se decide cómo (por ejemplo, una rama de desarrollo con su propia web y API de prueba) y se comprueba que el entorno de prueba sigue siendo gratuito (CLAUDE.md, Azure). Cambia las reglas de ramas de `CLAUDE.md`, que necesitan el visto bueno del usuario."

## Clarifications

### Session 2026-12-23

- Q: ¿Qué reglas de ramas? → A: dos ramas, `develop` (pruebas) y `main` (usuarios); el usuario
  aprueba cambiar así `CLAUDE.md`.
- Q: ¿Qué tiene copia propia en pruebas? → A: la web, el servicio de cuentas y los datos. Los
  recursos nuevos se le consultan antes de crearlos.
- Q: ¿Quién decide que algo pase a los usuarios? → A: el usuario, en cada entrega.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Probar un cambio sin que lo vean los usuarios (Priority: P1)

Como desarrollador, quiero que un cambio terminado se publique primero en una dirección de pruebas,
para verlo en mi móvil y en mi ordenador mientras la mesa sigue usando la versión de siempre.

**Why this priority**: es el motivo de la funcionalidad. Hoy el primer sitio donde se puede probar un
cambio publicado es el mismo que usan los jugadores.

**Independent Test**: integrar un cambio visible en la línea de desarrollo; comprobar que aparece en
la dirección de pruebas y que la dirección de los usuarios sigue igual.

**Acceptance Scenarios**:

1. **Given** un cambio con todas las comprobaciones correctas, **When** se integra en la línea de
   desarrollo, **Then** se publica solo en el entorno de pruebas y la aplicación de los usuarios no
   cambia.
2. **Given** un cambio con alguna comprobación fallida, **When** se intenta publicar en pruebas,
   **Then** no se publica y sigue disponible la versión de pruebas anterior.
3. **Given** el entorno de pruebas abierto, **When** miro cualquier pantalla, **Then** una marca
   visible me dice que es el entorno de pruebas; en el de los usuarios esa marca no existe.
4. **Given** el entorno de pruebas, **When** recargo o abro directamente una dirección interna, lo
   instalo o lo uso sin conexión, **Then** se comporta igual que el de los usuarios.

---

### User Story 2 - Entregar a los usuarios lo que ya está probado (Priority: P1)

Como desarrollador, quiero pasar a los usuarios, con un paso expreso, lo que ya he comprobado en
pruebas.

**Why this priority**: sin una forma clara de entregar, los cambios se quedarían en pruebas; con una
entrega automática se perdería la separación.

**Independent Test**: con un cambio ya publicado en pruebas, hacer la entrega y comprobar que la
dirección de los usuarios lo muestra y que lo entregado es lo mismo que se probó.

**Acceptance Scenarios**:

1. **Given** cambios comprobados en pruebas, **When** se hace la entrega, **Then** la aplicación de
   los usuarios se actualiza con esos mismos cambios, tras pasar otra vez las comprobaciones.
2. **Given** cambios en pruebas que nadie ha entregado, **When** pasa el tiempo, **Then** la
   aplicación de los usuarios no cambia.
3. **Given** que se va a entregar, **When** se prepara la entrega, **Then** queda por escrito qué
   funcionalidades y arreglos incluye.

---

### User Story 3 - Probar con cuenta sin tocar los datos de los jugadores (Priority: P2)

Como desarrollador, quiero iniciar sesión y sincronizar en el entorno de pruebas sin que mis pruebas
lean, cambien o borren las fichas de nadie.

**Why this priority**: los cambios de cuentas y sincronización son los más delicados, y F015 (roles)
y F024 (mi grimorio) van a tocarlos.

**Independent Test**: con la misma cuenta, crear una ficha en pruebas y borrar otra; comprobar que
las fichas de esa cuenta en la aplicación de los usuarios siguen igual, y al revés.

**Acceptance Scenarios**:

1. **Given** una cuenta con fichas en la aplicación de los usuarios, **When** inicio sesión con ella
   en pruebas, **Then** no veo esas fichas, y lo que cree, cambie o borre en pruebas no les afecta.
2. **Given** el mismo navegador sin sesión, **When** uso los dos entornos, **Then** las fichas, los
   conjuntos y el historial guardados en el dispositivo por uno no aparecen en el otro.
3. **Given** una cuenta invitada solo en la aplicación de los usuarios, **When** entra en pruebas,
   **Then** recibe el aviso de cuenta no invitada.

---

### Edge Cases

- ¿Qué pasa con un arreglo urgente para los usuarios cuando en pruebas hay cambios a medias? Debe
  poder entregarse solo, sin arrastrar lo demás, y quedar también en la línea de desarrollo.
- ¿Qué pasa si se agota la cuota gratuita por culpa de las pruebas? No debe generar coste ni dejar
  sin servicio a los usuarios de forma prolongada.
- ¿Qué pasa si un cambio altera el formato de los datos guardados? La migración se prueba primero con
  los datos de pruebas; la aplicación de los usuarios no lee nunca datos escritos por pruebas.
- ¿Qué pasa si alguien instala las dos aplicaciones en el mismo móvil? Se distinguen por el nombre y
  cada una se actualiza por su cuenta.
- ¿Qué pasa si falla la publicación en pruebas? La aplicación de los usuarios no se ve afectada.
- ¿Qué pasa con los cambios propuestos antes de esta separación que siguen abiertos (la nota de
  instalación en Android)? Pasan a entrar por la línea de desarrollo.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: DEBE haber un entorno de pruebas con dirección propia, distinta de la de los usuarios,
  que se abre desde el móvil y el ordenador.
- **FR-002**: Integrar un cambio en la línea de desarrollo DEBE publicarlo solo en el entorno de
  pruebas, y únicamente si pasa todas las comprobaciones.
- **FR-003**: La aplicación de los usuarios (web y servicio de cuentas) DEBE cambiar solo con una
  entrega expresa, que decide el usuario cada vez. Integrar en la línea de desarrollo no necesita su
  permiso si el cambio tiene la revisión independiente hecha y las comprobaciones correctas.
- **FR-004**: Las comprobaciones que hoy se exigen antes de publicar DEBEN exigirse en los dos
  entornos, sin quitar ni debilitar ninguna.
- **FR-005**: El entorno de pruebas DEBE comprender la web, el servicio de cuentas y unos datos propios, de modo
  que se pueda iniciar sesión y sincronizar en él.
- **FR-006**: Los datos de cuenta, las invitaciones y los datos guardados en el dispositivo de un
  entorno NO DEBEN ser visibles ni modificables desde el otro.
- **FR-007**: El entorno de pruebas DEBE llevar una marca visible en todas las pantallas y un nombre
  distinto al instalarse, sin desbordamiento horizontal a 390 px y 820 px en los dos modos. La
  aplicación de los usuarios NO DEBE mostrarla.
- **FR-008**: La dirección actual de los usuarios, sus cuentas y sus datos DEBEN seguir igual, sin que
  tengan que hacer nada.
- **FR-009**: Los dos entornos juntos DEBEN mantenerse dentro de cuotas gratuitas permanentes, con la
  alerta de presupuesto activa. Las condiciones se verifican en la documentación oficial y el
  usuario aprueba cada recurso nuevo antes de crearlo (constitución VII).
- **FR-010**: Un arreglo urgente DEBE poder entregarse sin incluir los cambios pendientes en pruebas,
  y DEBE incorporarse después a la línea de desarrollo.
- **FR-011**: Las reglas de ramas de `CLAUDE.md` DEBEN describir el nuevo recorrido de un cambio:
  las funcionalidades entran por pull request en `develop` (pruebas); una entrega es un pull request
  de `develop` a `main` (usuarios); un arreglo urgente va a `main` y después se lleva a `develop`.
  Se mantienen: siempre pull request, nunca subir directamente a `main`, nunca push
  forzado y revisión independiente antes de fusionar.
- **FR-012**: El entorno de pruebas NO DEBE aparecer en los buscadores ni enlazarse desde la
  aplicación de los usuarios.

### Key Entities

- **Entorno**: dónde se ejecuta la aplicación (pruebas o usuarios); tiene dirección, nombre visible,
  datos e invitaciones propios.
- **Línea de desarrollo**: el conjunto de cambios integrados que se ve en pruebas.
- **Entrega**: paso expreso que lleva cambios probados a los usuarios; tiene fecha y lista de cambios.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de los cambios integrados en desarrollo se ve en pruebas sin modificar la
  aplicación de los usuarios.
- **SC-002**: Un cambio integrado se puede probar en el móvil en menos de 45 minutos, sin pasos
  manuales.
- **SC-003**: Tras crear, cambiar y borrar datos en pruebas, el 100 % de los datos de la misma cuenta
  y del mismo dispositivo en la aplicación de los usuarios sigue idéntico.
- **SC-004**: El coste mensual de los dos entornos es de 0 €, salvo las fracciones de céntimo de
  tráfico ya conocidas de F006.
- **SC-005**: Quien abre cualquiera de las dos aplicaciones distingue en cuál está sin mirar la
  dirección.
- **SC-006**: Tras el cambio, los usuarios siguen entrando en la misma dirección con todos sus datos.

## Assumptions

- El entorno de pruebas es público pero discreto: cualquiera con la dirección puede abrirlo, porque
  el repositorio también es público; para usar cuenta hace falta una invitación propia de pruebas.
- Se inicia sesión con los mismos proveedores (Google y Microsoft) en los dos entornos; lo que se
  separa son los datos y las invitaciones, no la identidad.
- Los datos de pruebas se pueden borrar en cualquier momento y no se copian de los usuarios.
- Un solo entorno de pruebas, compartido por todos los cambios integrados; no uno por propuesta.
- El primer pull request de esta funcionalidad entra todavía con las reglas actuales, porque es el que
  crea las nuevas. Lleva también las ideas F015 a F028 de `docs/PRODUCTO.md`.
- Las pruebas automáticas con cuenta e inicio de sesión son de F017, que usará este entorno.
- Los pasos en Azure los hace el usuario, guiado, y ninguno se da sin su aprobación.
