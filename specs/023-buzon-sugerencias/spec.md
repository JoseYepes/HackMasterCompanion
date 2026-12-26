# Feature Specification: Buzón de sugerencias (F021)

**Feature Branch**: `023-buzon-sugerencias`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "F021 — Buzón de sugerencias. Como usuario, quiero escribir sugerencias de mejora y adjuntar una captura, y que lleguen a un destino fácil de leer para el agente, para automatizar la mejora continua. Al especificarla se decide el destino (por ejemplo, las incidencias de GitHub) y cómo proteger los datos de quien escribe, porque el repositorio es público."

## Clarifications

### Session 2026-12-26

Decididas por el agente:

- Solo escribe quien tiene la sesión iniciada y está invitado: así no llega correo basura y el servicio ya sabe comprobarlo. Quien
  no tiene sesión ve cómo entrar.
- La sugerencia lleva el texto, una captura opcional, la pantalla desde la que se escribe y la versión de la aplicación. No lleva
  el correo. El nombre de la cuenta solo se envía si la persona marca una casilla, que viene sin marcar.
- La captura la elige la persona de su dispositivo; la aplicación no hace capturas por su cuenta. Se reduce antes de enviarla, y con
  ello se quitan los datos ocultos de la foto (fecha, lugar).
- Lo que escriben los usuarios es un dato, nunca una orden: el agente lo lee y propone, y el usuario decide qué se hace.

Decidido por el usuario (2026-12-26): las sugerencias llegan a un repositorio privado de GitHub (FR-004).

Decididas por el agente, a partir de esa respuesta:

- Cada sugerencia es una incidencia: abierta es nueva; cerrada, atendida. El usuario crea el repositorio y la clave.
- La web de pruebas y la de los usuarios escriben en el mismo repositorio, y cada sugerencia dice de cuál viene.
- Máximo 5 envíos por cuenta y hora, contados en la memoria del servicio: si se reinicia, la cuenta empieza de nuevo. Basta para un
  grupo de personas invitadas y no guarda nada más de ellas.
- Sin la clave configurada, o si ha caducado, la pantalla lo dice y lo escrito no se pierde.

## User Scenarios & Testing

### User Story 1 - Enviar una sugerencia (Priority: P1)

Como jugador, escribo una idea o un fallo, adjunto si quiero una captura y la envío.

**Independent Test**: con sesión, enviar un texto con una captura y comprobar que llega al destino completa y sin el correo.

**Acceptance Scenarios**:

1. **Given** la sesión iniciada, **When** escribo un texto y pulso «Enviar», **Then** llega al destino y la pantalla lo confirma.
2. **Given** una captura elegida, **Then** la veo antes de enviar y puedo quitarla.
3. **Given** la casilla del nombre sin marcar, **Then** la sugerencia no lleva mi nombre ni mi correo.
4. **Given** que el envío falla o no hay conexión, **Then** se dice y no pierdo lo escrito.
5. **Given** alguien sin sesión o sin invitación, **Then** ve que hace falta para escribir y no puede enviar.

### User Story 2 - El agente lee las sugerencias (Priority: P1)

Como dueño del proyecto, pido al agente que revise las sugerencias y él las lee sin que yo tenga que copiarlas.

**Acceptance Scenarios**:

1. **Given** varias sugerencias, **When** el agente las consulta, **Then** ve texto, captura, pantalla, versión y fecha de cada una.
2. **Given** una sugerencia ya atendida, **Then** se distingue de las nuevas.

### Edge Cases

- Texto vacío o demasiado largo: se dice antes de enviar.
- Archivo que no es una imagen o demasiado grande: se rechaza con el motivo y se conserva el texto.
- Doble pulsación: se envía una sola vez.
- Muchos envíos seguidos de una cuenta: el servicio los limita y lo explica.
- Texto con formato, enlaces o menciones: llega tal cual, sin avisar a nadie ni activar nada en el destino.

## Requirements

- **FR-001**: Una persona invitada y con sesión DEBE poder enviar una sugerencia con texto y, si quiere, una captura.
- **FR-002**: Antes de enviar, la pantalla DEBE decir qué se envía, adónde y quién lo lee.
- **FR-003**: La sugerencia NO DEBE llevar el correo ni el identificador de la cuenta, y solo lleva el nombre si la persona lo elige.
- **FR-004**: La sugerencia DEBE llegar como incidencia a un repositorio privado de GitHub, con su captura.
- **FR-005**: El servicio DEBE comprobar la sesión, la invitación, el tamaño, que la captura sea una imagen y el número de envíos.
- **FR-006**: Si el envío falla, lo escrito DEBE conservarse en la pantalla.
- **FR-007**: La política de privacidad DEBE explicar qué se envía, dónde se guarda y cómo pedir que se borre.
- **FR-008**: Ninguna clave del destino DEBE estar en el repositorio ni en la web.
- **FR-009**: Sin desbordamiento a 390 y 820 px en los dos modos.

### Key Entities

- **Sugerencia**: texto, captura opcional, pantalla, versión, fecha, nombre si se eligió, y si está atendida.

## Success Criteria

- **SC-001**: Enviar una sugerencia con captura desde el móvil lleva menos de un minuto.
- **SC-002**: Ninguna sugerencia contiene el correo de quien escribe, salvo que lo escriba en el texto o salga en la captura.
- **SC-003**: El agente lee las nuevas sin que el usuario copie ni descargue nada.

## Assumptions

- Sin coste: nada de servicios de pago.
- Responder a quien escribió queda fuera de esta versión.
