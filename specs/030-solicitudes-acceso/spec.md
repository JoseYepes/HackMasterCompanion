# Feature Specification: Solicitudes de acceso (F029)

**Feature Branch**: `030-solicitudes-acceso`

**Created**: 2026-12-26

**Status**: Aprobada

**Input**: el usuario, 2026-12-26: «no pueden registrarse y que me llegue un aviso para darles acceso?». Cambia FR-003 de F006: además de invitar por
correo, el administrador puede aceptar a quien lo pide.

## Clarifications

### Session 2026-12-26

- Q: ¿Se registran solos, con una clave del grupo, o piden acceso? → A: Piden acceso y el administrador los acepta. Sin clave.
- Q: ¿Cómo llega el aviso? → A: En la aplicación, con el número de solicitudes junto a la cuenta; y por GitHub, con una nota en el repositorio privado
  del buzón (F021), sin el correo del jugador.
- Q: ¿Con qué rol entran? → A: Jugador; el administrador lo cambia después si hace falta (F015).

## User Scenarios & Testing

### User Story 1 - Pedir acceso (Priority: P1)

Como jugador nuevo, quiero pedir acceso al entrar con mi cuenta, sin tener que mandar mi correo a nadie.

1. **Given** una cuenta sin invitación, **When** entro, **Then** veo que aún no tengo acceso, qué verá el administrador (nombre y correo) y «Pedir acceso».
2. **Given** que lo he pedido, **When** vuelvo a abrir la aplicación, **Then** veo que está pendiente, y puedo comprobarlo otra vez o retirar la solicitud.
3. **Given** que me han aceptado, **When** abro la aplicación o pulso «Comprobar ahora», **Then** entro como jugador; si la tenía abierta de antes, me
   avisa y entro con un botón.
4. **Given** que me han rechazado, **When** entro, **Then** lo veo y no puedo volver a pedirlo con esa cuenta.

### User Story 2 - Aceptar o rechazar (Priority: P1)

Como administrador, quiero ver quién pide acceso y decidir con un toque.

1. **Given** solicitudes pendientes, **When** abro la aplicación, **Then** veo cuántas hay junto a mi cuenta, con un enlace a «Invitaciones».
2. **Given** «Invitaciones», **When** acepto una, **Then** esa persona queda invitada como jugadora y la solicitud desaparece.
3. **Given** «Invitaciones», **When** rechazo una, **Then** desaparece y esa cuenta no puede repetirla; puedo invitar su correo a mano si cambio de idea.

### User Story 3 - Aviso por GitHub (Priority: P2)

1. **Given** el buzón configurado, **When** alguien pide acceso, **Then** se crea una nota en el repositorio privado, sin nombre, correo ni identificador.

### Edge Cases

- Pedirlo dos veces no crea dos solicitudes ni dos avisos.
- GitHub no responde: la solicitud queda guardada igual.
- Muchas solicitudes de extraños: hay un tope de pendientes y otro de avisos por hora.
- Se invita como máster a alguien con una solicitud y después se acepta: sigue siendo máster.
- Se invita a mano un correo que tenía una solicitud: la solicitud desaparece.
- Una API anterior, que no conoce las solicitudes: se ve el aviso de siempre, sin botón.
- Sin conexión: se dice que no se ha podido y se puede reintentar.

## Requirements

- **FR-001**: Solo quien ha iniciado sesión y no está invitado DEBE poder pedir acceso; con ello no obtiene ningún dato.
- **FR-002**: Solo el administrador DEBE ver, aceptar o rechazar solicitudes; lo comprueba el servicio.
- **FR-003**: Aceptar DEBE invitar el correo con el que se pidió, como jugador.
- **FR-004**: Rechazar DEBE borrar el nombre y el correo; queda solo el identificador de la cuenta, para que no se repita.
- **FR-005**: Quien lo pidió DEBE poder retirar la solicitud, y entonces no queda nada de ella.
- **FR-006**: El aviso de GitHub NO DEBE llevar datos de quien lo pide.
- **FR-007**: DEBE haber como mucho 50 solicitudes pendientes y 5 avisos de GitHub por hora.
- **FR-008**: La política de privacidad DEBE contar qué se guarda al pedir acceso, quién lo ve y cuándo se borra.

## Success Criteria

- **SC-001**: De pedir acceso a entrar, el administrador solo pulsa «Aceptar»: no escribe nada.
- **SC-002**: Una cuenta sin aceptar no lee ni guarda ningún dato de la nube, tampoco sin pasar por la aplicación.
- **SC-003**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- Que GitHub avise al administrador depende de sus ajustes de GitHub: la nota sale con su propia cuenta.
- El número de solicitudes se mira al abrir la aplicación, no en continuo.
- Para entrar con Google sigue haciendo falta publicar la aplicación en la consola de Google (lo hace el usuario).
- Fuera: avisos en el móvil con la aplicación cerrada y correo al jugador cuando se le acepta.
