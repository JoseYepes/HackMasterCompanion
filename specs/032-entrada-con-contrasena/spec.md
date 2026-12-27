# Feature Specification: Entrada con contraseña del grupo (F031)

**Feature Branch**: `032-entrada-con-contrasena`

**Created**: 2026-12-27

**Status**: Aprobada

**Input**: el usuario, 2026-12-27: durante un tiempo, cualquiera puede entrar escribiendo la contraseña del grupo; hay una pista para quien la pida, y dan
igual las mayúsculas y las minúsculas. Se suma a F029: pedir acceso sigue disponible.

## Clarifications

### Session 2026-12-27

- Q: ¿Sustituye al inicio de sesión? → A: No. Se entra con la cuenta de siempre y la contraseña se escribe una sola vez; a partir de ahí la cuenta está
  invitada. Sin cuenta no habría dónde guardar las fichas de cada uno (propuesto al usuario el 2026-12-26).
- Q: ¿Con qué rol? → A: Jugador, como en F029.
- Q: ¿Dónde están la contraseña y la pista? → A: En los ajustes de GitHub, que pone el usuario. El repositorio es público: no se escriben en él.

## User Scenarios & Testing

### User Story 1 - Entrar con la contraseña (Priority: P1)

1. **Given** una cuenta sin invitación, **When** escribo la contraseña, con cualquier mezcla de mayúsculas y minúsculas, **Then** entro como jugador.
2. **Given** que ya entré así, **When** vuelvo otro día o desde otro dispositivo, **Then** entro sin escribirla.
3. **Given** que no la recuerdo, **When** pulso la pista, **Then** la veo. Antes de pulsar no está a la vista.
4. **Given** una contraseña equivocada, **When** la envío, **Then** se dice y puedo probar otra vez o pedir acceso.

### User Story 2 - Control del administrador (Priority: P1)

1. **Given** alguien que entró con la contraseña, **When** abro «Invitaciones», **Then** está en la lista y se ve que entró así.
2. **Given** que le quito la invitación, **When** vuelve a escribir la contraseña, **Then** no entra; puede pedir acceso y puedo invitarle a mano.
3. **Given** que se acaba el periodo, **When** se quita la contraseña de los ajustes y se publica, **Then** desaparece de la pantalla y quien ya entró sigue dentro.

### Edge Cases

- Una solicitud rechazada (F029) no se salta con la contraseña.
- Con una solicitud pendiente, la contraseña sirve y la solicitud desaparece.
- Muchos intentos: se cortan durante una hora, también si se usan muchas cuentas.
- Espacios delante o detrás no cuentan.
- Se pierde la respuesta y se repite: no da error.
- Sin contraseña en los ajustes, o con una API anterior: la pantalla es la de F029.
- Hay contraseña pero no pista: no se ofrece la pista.

## Requirements

- **FR-001**: La contraseña DEBE comprobarla el servicio; ni la aplicación ni el repositorio la llevan.
- **FR-002**: La comparación NO DEBE distinguir mayúsculas de minúsculas ni contar los espacios de los extremos.
- **FR-003**: Acertar DEBE invitar el correo de la sesión, como jugador, y borrar su solicitud si la tenía.
- **FR-004**: DEBE haber como mucho 5 fallos por cuenta y hora y 100 entre todas.
- **FR-005**: Quien fue rechazado o a quien se le quitó la invitación NO DEBE poder entrar con la contraseña.
- **FR-006**: El administrador DEBE distinguir en «Invitaciones» a quien entró con la contraseña.
- **FR-007**: Quitar la contraseña de los ajustes DEBE bastar para cerrar esta entrada.
- **FR-008**: La política de privacidad DEBE contar qué se guarda.

## Success Criteria

- **SC-001**: Quien sabe la contraseña entra sin que el administrador haga nada.
- **SC-002**: Quien no la sabe no lee ni guarda ningún dato de la nube.
- **SC-003**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- Quien la sabe puede pasarla: es una puerta para un grupo de amigos, no una protección fuerte. Quien entra lee la crónica y cambia los documentos de la compañía.
- Los fallos se cuentan en la memoria del servicio, como el tope del buzón (F021): si se reinicia, se olvidan, y si Azure abre varias copias, cada una cuenta los suyos.
- Con el tope común agotado nadie puede usar la contraseña durante una hora; queda pedir acceso.
- La marca de FR-005 se pone al quitar una invitación desde F031: a quien se le quitó antes hay que invitarle y quitarle otra vez para que no pueda usar la contraseña.
- Con Google sigue haciendo falta publicar la aplicación en su consola.
