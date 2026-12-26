# Feature Specification: Crónica de las aventuras (F025)

**Feature Branch**: `028-cronica`

**Created**: 2026-12-26

**Status**: Aprobada

**Input**: F025 de `docs/PRODUCTO.md`: una pestaña donde anotar la cronología de nuestras aventuras, con imágenes y hojas de Excel del tesoro.

## Clarifications

### Session 2026-12-26

- Q: ¿Quién la escribe y quién la ve? → A: Una sola crónica para el grupo: la ven todas las cuentas invitadas; cada una añade entradas y cambia o
  borra solo las suyas; el administrador puede borrar cualquiera. Escribir pide sesión y conexión. Sin nada nuevo en Azure.
- Q: ¿Las hojas de Excel del tesoro? → A: Se adjuntan y se descargan tal cual; no se ven dentro. Alrededor de 1 MB por archivo.
- Q: ¿Cómo se ordenan? → A: Por la fecha de la sesión de juego; la del mundo es opcional y se escribe a mano.

## User Scenarios & Testing

### User Story 1 - Leer y escribir la crónica (Priority: P1)

Como jugador, quiero anotar qué pasó en cada sesión y leer lo que anotan los demás.

1. **Given** una cuenta invitada, **When** añado una entrada con fecha, título y texto, **Then** la ven todas las cuentas, con mi nombre.
2. **Given** varias entradas, **When** abro la crónica, **Then** salen de la sesión más reciente a la más antigua, y puedo darle la vuelta.
3. **Given** una entrada mía, **When** la cambio o la borro, **Then** cambia para todos. En las de otros no salen esos botones.
4. **Given** que soy el administrador, **When** miro una entrada de otro, **Then** puedo borrarla, pero no cambiarla.
5. **Given** que no he entrado o no estoy invitado, **When** abro la crónica, **Then** se explica qué hace falta y no se ve ninguna entrada.

### User Story 2 - Imágenes y tesoro (Priority: P2)

Como jugador, quiero adjuntar mapas, dibujos y la hoja del tesoro.

1. **Given** una entrada mía, **When** le añado imágenes, **Then** se reducen, pierden sus datos ocultos y se ven al abrir la entrada.
2. **Given** un Excel, **When** lo adjunto, **Then** los demás lo descargan idéntico y con su nombre.
3. **Given** un archivo de otro tipo o demasiado grande, **When** lo elijo, **Then** se explica y lo demás no se pierde.

### Edge Cases

- Sin conexión: se leen los textos de la última vez, con aviso; no se puede escribir ni abrir adjuntos.
- Falla al guardar: lo escrito sigue en pantalla y se puede reintentar sin duplicar. Al salir sin guardar, se avisa.
- La misma entrada cambiada en dos dispositivos: el segundo guardado no pisa al primero; se avisa.
- Quien borra su cuenta borra también sus entradas y sus adjuntos. Si solo se le quita la invitación, se quedan.

## Requirements

- **FR-001**: La crónica DEBE ser una, común a las cuentas invitadas; el servicio DEBE comprobar en cada petición la sesión y la invitación.
- **FR-002**: Una entrada lleva fecha de juego y título (obligatorios), fecha del mundo, texto y adjuntos.
- **FR-003**: Solo quien la escribió DEBE poder cambiarla; solo esa persona y el administrador, borrarla. Lo comprueba el servicio.
- **FR-004**: Las entradas DEBEN salir por fecha de juego; las del mismo día, por orden de creación.
- **FR-005**: Cada entrada DEBE decir quién la escribió, sin enseñar nunca un correo.
- **FR-006**: Hasta 10 adjuntos por entrada, de 1 MB como mucho: imágenes (reducidas en el dispositivo) y Excel (`.xlsx` y `.xls`). El servicio DEBE
  comprobar tamaño, tipo y contenido.
- **FR-007**: Un cambio basado en una versión anterior DEBE rechazarse sin pisar la guardada.
- **FR-008**: «Descargar mis datos» DEBE incluir mis entradas y «Borrar mi cuenta» DEBE borrarlas con sus adjuntos. La política de privacidad DEBE
  contarlo.
- **FR-009**: La sección DEBE estar en el menú y en el inicio.

## Success Criteria

- **SC-001**: Lo que escribe una cuenta lo ve otra al abrir la crónica.
- **SC-002**: Ninguna cuenta puede cambiar una entrada ajena, tampoco sin pasar por la aplicación.
- **SC-003**: Un Excel descargado es idéntico, byte a byte, al adjuntado.
- **SC-004**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- La crónica no guarda el tesoro del grupo como datos: eso es de F026.
- Fuera: comentarios, buscar, imprimir y varias campañas.
