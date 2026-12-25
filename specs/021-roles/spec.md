# Feature Specification: Roles y dudas solo para el administrador (F015 y F016)

**Feature Branch**: `021-roles`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "F015 — Roles: jugador, máster y administrador (cambia F006). Como administrador, quiero que cada cuenta tenga un rol (jugador, máster o administrador) para que cada uno vea y haga lo que le toca. Hoy solo existe el administrador, que invita cuentas. Qué puede hacer cada rol se decide al especificarla. F016 — Dudas solo para el administrador (cambia F001 y F009). Como usuario, no quiero ver el apartado de dudas, que es para el desarrollador; como mucho lo ve el rol de administrador (F015)."

## Clarifications

### Session 2026-12-25

Decididas por el agente:

- F015 y F016 van en un ciclo, como dice el orden de `docs/PRODUCTO.md`.
- El rol se elige al invitar y se cambia en «Invitaciones». Las invitaciones que ya existen, sin rol guardado, son de jugador.
- Desde la aplicación se asignan «jugador» y «máster». El administrador se sigue fijando en la configuración del servicio, como en
  F006: así nadie puede hacerse administrador desde la web ni quedarse sin ninguno por error.
- «Dudas» sale del menú y del índice del inicio a la vez, porque una prueba comprueba que coinciden (F022).
- Los datos de las dudas siguen siendo públicos, en la web y en el repositorio: ocultarlas es comodidad, no secreto.

Pendientes del usuario: FR-006 y FR-009.

## User Scenarios & Testing

### User Story 1 - Las dudas no estorban a los jugadores (Priority: P1)

Como jugador, no veo el apartado de dudas, que es para quien mantiene los datos.

**Independent Test**: abrir la aplicación sin sesión y comprobar que ni el menú ni el inicio llevan a «Dudas»; entrar como
administrador y comprobar que sí.

**Acceptance Scenarios**:

1. **Given** alguien sin sesión, jugador o máster, **Then** ni el menú, ni el inicio, ni las fichas enlazan a «Dudas».
2. **Given** alguien sin sesión, jugador o máster, **When** abre la dirección de «Dudas», **Then** ve que es solo para el administrador.
3. **Given** el administrador con sesión, **Then** ve «Dudas» en el menú y en el inicio, y la página funciona como antes.
4. **Given** el administrador, **When** cierra la sesión, **Then** «Dudas» desaparece sin recargar.

### User Story 2 - Dar un rol a cada cuenta (Priority: P1)

Como administrador, elijo si cada persona invitada es jugador o máster.

**Independent Test**: invitar un correo como máster, verlo en la lista con su rol, cambiarlo a jugador y ver el cambio al recargar.

**Acceptance Scenarios**:

1. **Given** «Invitaciones», **When** invito un correo, **Then** elijo su rol, con «Jugador» ya marcado.
2. **Given** una persona invitada, **When** cambio su rol, **Then** queda guardado y conserva su acceso y sus datos.
3. **Given** una invitación anterior a los roles, **Then** aparece como «Jugador».
4. **Given** un jugador o un máster, **When** pide al servicio cambiar un rol o ver las invitaciones, **Then** se le deniega.

### User Story 3 - Saber qué rol tengo (Priority: P2)

**Acceptance Scenarios**:

1. **Given** la sesión iniciada, **When** abro la página de mi cuenta, **Then** veo mi rol.
2. **Given** que el administrador cambia mi rol, **When** recargo la aplicación, **Then** veo el nuevo.

### Edge Cases

- Sin conexión: no se puede confirmar el rol, así que «Dudas» no se muestra hasta que el servicio responda.
- El correo del administrador también está invitado: manda la configuración y sigue siendo administrador.
- Rol desconocido en los datos guardados: se trata como jugador, el que menos permite.
- Volver a invitar un correo que ya estaba: cambia su rol y no duplica la invitación.

## Requirements

- **FR-001**: Cada cuenta DEBE tener un solo rol: jugador, máster o administrador.
- **FR-002**: El administrador DEBE poder elegir el rol al invitar y cambiarlo después, entre jugador y máster.
- **FR-003**: El servicio DEBE comprobar el rol en cada petición que dependa de él; no basta con ocultar botones.
- **FR-004**: Una invitación sin rol o con un rol desconocido DEBE contar como jugador.
- **FR-005**: La página de la cuenta DEBE mostrar el rol.
- **FR-006**: El máster DEBE poder [NEEDS CLARIFICATION: ¿qué hace un máster que no hace un jugador? Hoy no hay nada propio de él].
- **FR-007**: El menú, el inicio y las fichas NO DEBEN enlazar a «Dudas» salvo para el administrador con sesión.
- **FR-008**: La página «Dudas», abierta por su dirección sin ser administrador, DEBE decir que es solo para él y no mostrar la lista.
- **FR-009**: El aviso de duda dentro de la ficha de una habilidad, un conjunto, un estilo o un conjuro DEBE [NEEDS CLARIFICATION:
  ¿verse como ahora o solo el administrador?]. Las marcas «pendiente de verificar» se mantienen siempre (constitución I).
- **FR-010**: La política de privacidad DEBE decir que se guarda el rol y qué permite ver a otros, si algo.
- **FR-011**: Sin sesión, todo lo demás DEBE funcionar igual que antes (constitución V).
- **FR-012**: Sin desbordamiento a 390 y 820 px en los dos modos en las pantallas que cambian.

### Key Entities

- **Rol**: jugador, máster o administrador.
- **Invitación**: correo, fecha, quién invitó y, desde ahora, el rol.

## Success Criteria

- **SC-001**: Sin ser administrador, no hay ningún enlace a «Dudas» en la aplicación.
- **SC-002**: Cambiar el rol de una persona lleva menos de 30 s y no toca sus datos.
- **SC-003**: Todas las peticiones de administración hechas por un jugador o un máster se deniegan.
- **SC-004**: Nadie de los ya invitados pierde el acceso ni datos con el cambio.

## Assumptions

- Hay un solo administrador, el usuario; dar ese rol a otra persona sigue haciéndose en la configuración del servicio.
- No hacen falta recursos nuevos en Azure: el rol se guarda con la invitación.
