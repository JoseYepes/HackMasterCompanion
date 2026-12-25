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

Decidido por el usuario (2026-12-25): el máster ve las fichas que los jugadores compartan con él, sin poder cambiarlas (FR-006).

Decididas por el agente, a partir de esa respuesta:

- Se comparte ficha a ficha, desde la propia ficha y con la sesión iniciada; por defecto, ninguna se comparte. La ven todas las
  cuentas con rol de máster y el administrador: la aplicación es para una mesa y elegir máster obligaría a enseñar a cada
  jugador la lista de cuentas.
- El máster ve el nombre de la cuenta de quien comparte, no su correo.
- El aviso de duda de las fichas lo ve solo el administrador (FR-009): es lo que se le recomendó al usuario, que aún no ha contestado;
  se cambia quitando una etiqueta.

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

### User Story 4 - El máster ve las fichas que le comparten (Priority: P1)

Como jugador, comparto una ficha con el máster; como máster, la consulto sin poder cambiarla.

**Independent Test**: con una cuenta de jugador, compartir una ficha de dos; con una de máster, ver solo esa; dejar de compartirla
y comprobar que desaparece.

**Acceptance Scenarios**:

1. **Given** una ficha mía y la sesión iniciada, **When** marco «Compartir con el máster» y guardo, **Then** el máster la ve con mi nombre.
2. **Given** una ficha sin compartir, **Then** el máster no la ve ni puede pedirla al servicio.
3. **Given** una ficha compartida, **When** la cambio, **Then** el máster ve el cambio al volver a abrir la página.
4. **Given** una ficha compartida, **When** dejo de compartirla, la borro o borro mi cuenta, **Then** el máster deja de verla.
5. **Given** un jugador, **When** pide al servicio las fichas compartidas, **Then** se le deniega.
6. **Given** el máster con una ficha compartida abierta, **Then** no hay forma de cambiarla ni de borrarla.

### Edge Cases

- Duplicar o importar una ficha compartida: la nueva no se comparte hasta que lo elija su dueño.
- Compartir sin conexión: se guarda en el dispositivo y el máster la ve cuando se sincroniza.
- Quitar la invitación a un jugador: sus fichas compartidas siguen en la nube, como el resto de sus datos, y el máster las sigue viendo.
- Una ficha compartida que no se puede leer: se dice cuál es de quién y las demás se ven igual.
- Sin conexión: no se puede confirmar el rol, así que «Dudas» no se muestra hasta que el servicio responda. Al recuperar la conexión se
  comprueba sin recargar, y mientras tanto la aplicación dice que el rol está sin comprobar.
- Si dejo de compartir sin conexión y después cambio la ficha en otro dispositivo, gana el cambio más reciente (regla de
  F006): la ficha puede seguir compartida.
- Si cambio una ficha compartida en una aplicación sin actualizar, deja de compartirse.
- El correo del administrador también está invitado: manda la configuración y sigue siendo administrador.
- Rol desconocido en los datos guardados: se trata como jugador, el que menos permite.
- Volver a invitar un correo que ya estaba: cambia su rol y no duplica la invitación.

## Requirements

- **FR-001**: Cada cuenta DEBE tener un solo rol: jugador, máster o administrador.
- **FR-002**: El administrador DEBE poder elegir el rol al invitar y cambiarlo después, entre jugador y máster.
- **FR-003**: El servicio DEBE comprobar el rol en cada petición que dependa de él; no basta con ocultar botones.
- **FR-004**: Una invitación sin rol o con un rol desconocido DEBE contar como jugador.
- **FR-005**: La página de la cuenta DEBE mostrar el rol.
- **FR-006**: El máster y el administrador DEBEN poder ver, sin cambiarlas, las fichas que sus dueños compartan, y ninguna otra.
- **FR-007**: El menú, el inicio y las fichas NO DEBEN enlazar a «Dudas» salvo para el administrador con sesión.
- **FR-008**: La página «Dudas», abierta por su dirección sin ser administrador, DEBE decir que es solo para él y no mostrar la lista.
- **FR-009**: El aviso de duda dentro de la ficha de una habilidad, un conjunto, un estilo o un conjuro DEBE verlo solo el
  administrador. Las marcas «pendiente de verificar» se mantienen para todos (constitución I).
- **FR-010**: La política de privacidad DEBE decir que se guarda el rol y qué permite ver a otros, si algo.
- **FR-011**: Sin sesión, todo lo demás DEBE funcionar igual que antes (constitución V).
- **FR-013**: Una ficha DEBE compartirse solo si su dueño lo elige, y él DEBE poder dejar de compartirla.
- **FR-014**: Una copia o una ficha importada NO DEBE quedar compartida.
- **FR-012**: Sin desbordamiento a 390 y 820 px en los dos modos en las pantallas que cambian.

### Key Entities

- **Rol**: jugador, máster o administrador.
- **Ficha compartida**: una ficha de otra cuenta, con el nombre de su dueño y la fecha del último cambio; solo se lee.
- **Invitación**: correo, fecha, quién invitó y, desde ahora, el rol.

## Success Criteria

- **SC-001**: Sin ser administrador, no hay ningún enlace a «Dudas» en la aplicación.
- **SC-002**: Cambiar el rol de una persona lleva menos de 30 s y no toca sus datos.
- **SC-003**: Todas las peticiones de administración hechas por un jugador o un máster se deniegan.
- **SC-004**: Nadie de los ya invitados pierde el acceso ni datos con el cambio.
- **SC-005**: Un máster ve todas las fichas compartidas y ninguna sin compartir.

## Assumptions

- Hay un solo administrador, el usuario; dar ese rol a otra persona sigue haciéndose en la configuración del servicio.
- No hacen falta recursos nuevos en Azure: el rol se guarda con la invitación.
