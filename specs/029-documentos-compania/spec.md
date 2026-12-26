# Feature Specification: Documentos de la compañía (F026)

**Feature Branch**: `029-documentos-compania`

**Created**: 2026-12-26

**Status**: Aprobada

**Input**: F026 de `docs/PRODUCTO.md`: una pestaña con los documentos de la compañía que describe el Manual del Jugador (MJ 142-143).

## Clarifications

### Session 2026-12-26

- Q: ¿Qué documentos, de los once del MJ? → A: Cuatro: carta del grupo, contrato de división del botín, manual de procedimiento y testamento.
- Q: ¿Quién los escribe? → A: Todo el grupo, como la crónica: los ven y los cambian todas las cuentas invitadas. Se ve quién hizo el último cambio y,
  si dos lo cambian a la vez, se avisa en vez de borrar lo del otro.
- Q: ¿Cómo se rellenan? → A: Por apartados con texto, según el MJ; el reparto del botín, en una tabla.
- Q: ¿Quién lee el testamento? → A: Se guarda con la ficha y se ve como ella: su jugador, y el máster si la comparte.
- Q: ¿El tesoro del grupo? → A: Una tabla compartida: objeto, cantidad, valor en po y quién lo lleva. La cambia todo el grupo y se imprime.

## User Scenarios & Testing

### User Story 1 - Documentos del grupo (Priority: P1)

Como jugador, quiero escribir con mis compañeros la carta, el contrato y el manual, y consultarlos en la mesa.

1. **Given** una cuenta invitada, **When** abro «Compañía», **Then** veo los tres documentos y el tesoro, con lo escrito, o que están en blanco.
2. **Given** un documento, **When** lo cambio y lo guardo, **Then** lo ven todas las cuentas, con quién lo cambió y cuándo.
3. **Given** que otra persona lo ha guardado mientras yo lo cambiaba, **When** guardo, **Then** se avisa, no se pisa lo suyo y lo mío sigue en pantalla.
4. **Given** que no he entrado o no estoy invitado, **When** abro «Compañía», **Then** se explica qué hace falta y no se ve nada.

### User Story 2 - Tesoro del grupo (Priority: P1)

Como jugador, quiero una lista común del tesoro para saber qué hay y quién lo lleva.

1. **Given** la tabla del tesoro, **When** añado, cambio o quito filas y guardo, **Then** la ven igual todas las cuentas.

### User Story 3 - Testamento (Priority: P2)

Como jugador, quiero dejar escrito quién hereda y cómo se entierra a mi personaje.

1. **Given** una ficha, **When** abro su ficha avanzada, **Then** hay un apartado «Última voluntad y testamento» que se guarda con ella.
2. **Given** una ficha compartida con el máster, **When** la abre, **Then** ve también el testamento.

### User Story 4 - Imprimir (Priority: P2)

1. **Given** cualquiera de los documentos o el tesoro, **When** pulso «Imprimir», **Then** sale en A4 con lo escrito, y con huecos lo que falta y las firmas.
2. **Given** una ficha, **When** la imprimo por apartados, **Then** el testamento es uno de ellos; en la hoja básica sale en su recuadro.

### Edge Cases

- Sin conexión: se lee y se imprime la última copia, con aviso; no se puede cambiar.
- Falla al guardar: lo escrito sigue en pantalla y se puede reintentar. Al salir sin guardar, se avisa.
- Quien borra su cuenta deja los documentos, que son del grupo, pero su nombre desaparece de ellos.
- Una aplicación sin actualizar no borra el testamento de una ficha: conserva los apartados que no conoce.
- Un documento escrito por una versión más nueva: se dice que no se puede leer y no se deja cambiar.

## Requirements

- **FR-001**: Los documentos y el tesoro DEBEN ser comunes a las cuentas invitadas; el servicio DEBE comprobar en cada petición la sesión y la invitación.
- **FR-002**: Los apartados DEBEN salir del MJ (pp. 142, 143 y 146; ver [campos.md](campos.md)). La aplicación no copia el texto del manual ni rellena nada por su cuenta.
- **FR-003**: Cada documento DEBE decir quién lo cambió por última vez y cuándo, sin enseñar nunca un correo.
- **FR-004**: Un cambio basado en una versión anterior DEBE rechazarse sin pisar la guardada. Cada documento se guarda por separado.
- **FR-005**: El testamento DEBE ser un apartado más de la ficha avanzada, con sus mismas reglas para guardar, compartir, exportar e imprimir.
- **FR-006**: Todo DEBE poder imprimirse en A4 desde el navegador, con diseño propio.
- **FR-007**: El servicio DEBE limitar el tamaño de cada documento.
- **FR-008**: «Borrar mi cuenta» DEBE quitar el nombre de quien la borra como autor del último cambio; lo escrito dentro es del grupo y se queda. La política de privacidad DEBE contarlo.
- **FR-009**: La sección DEBE estar en el menú y en el inicio.

## Success Criteria

- **SC-001**: Lo que guarda una cuenta lo ve otra al abrir la sección.
- **SC-002**: De dos cambios a la vez, ninguno se pierde sin aviso.
- **SC-003**: Sin sesión o sin invitación no se obtiene ningún documento, tampoco sin pasar por la aplicación.
- **SC-004**: Sin desbordamiento horizontal a 390 y 820 px.

## Assumptions

- Un solo grupo por instalación, como en la crónica. No hay historial de versiones.
- No se cobran las tasas del MJ (d100 po por documento) ni se calculan partes: la aplicación guarda lo que se escribe.
- Fuera: los otros siete documentos del MJ, sumar el valor del tesoro y repartirlo.
