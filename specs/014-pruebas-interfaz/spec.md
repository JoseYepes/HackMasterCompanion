# Feature Specification: Pruebas de interfaz automáticas (F017)

**Feature Branch**: `014-pruebas-interfaz`

**Created**: 2026-12-23

**Status**: Terminada (2026-12-24)

**Input**: User description: "F017 — Pruebas de interfaz automáticas (cambia F000). Como desarrollador, quiero automatizar las pruebas de extremo a extremo con Playwright u otra tecnología recomendada. Ya hay pruebas de Playwright en la CI; al especificarla se decide qué falta (por ejemplo, los recorridos con cuenta e inicio de sesión que hoy se comprueban a mano)."

## Situación de partida

Hay unas 60 pruebas de navegador que cubren, sin sesión, habilidades, conjuntos, dados, fichas,
grimorio, modos de pantalla, privacidad y uso sin conexión, a 390 y 820 px. Falta:

- **Con sesión**: solo se prueba que sale «Iniciar sesión» y que las pantallas no se desbordan. La
  sincronización se prueba por partes, con un servicio simulado o sin navegador; el recorrido completo
  se comprobó a mano al cerrar F006.
- **Lo publicado**: tras publicar, F028 comprueba que pruebas responde y con la versión nueva, pero no
  que se pueda usar; de la aplicación de los usuarios no se comprueba nada (pendiente de F014).
- **iPhone**: todo se prueba con el motor de Chrome; ninguna prueba usa el de Safari.
- **Fiabilidad**: varias pruebas han fallado por lentitud del arranque, no por un error, y una de ellas
  paró un despliegue el 2026-12-23. Al fallar no queda ninguna captura para saber qué pasó.

## Clarifications

### Session 2026-12-23

- Q: ¿Con qué inicio de sesión entran las pruebas? → A: uno de prueba, dentro de la verificación. Entrar
  con Google y Microsoft se mira a mano solo cuando cambie el inicio de sesión.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Recorridos con cuenta sin probar a mano (Priority: P1)

Como desarrollador, quiero que cada cambio compruebe solo los recorridos con sesión, para no repetir a
mano las comprobaciones de F006 cada vez que se toquen cuentas o datos.

**Why this priority**: son los recorridos más delicados y los únicos importantes que siguen siendo
manuales. F015 (roles) y F024 (mi grimorio) los van a cambiar.

**Independent Test**: estropear a propósito la sincronización o la separación entre cuentas y ver que
la verificación del cambio falla.

**Acceptance Scenarios**:

1. **Given** una cuenta invitada, **When** creo una ficha en un dispositivo y abro la aplicación en
   otro con la misma cuenta, **Then** la ficha aparece.
2. **Given** la sesión iniciada y sin conexión, **When** cambio una ficha y vuelve la conexión, **Then**
   el cambio llega al otro dispositivo.
3. **Given** dos cuentas en el mismo dispositivo, **When** cierro una sesión y abro la otra, **Then**
   ninguna ve los datos de la otra.
4. **Given** una cuenta no invitada, **When** inicia sesión, **Then** ve el aviso y la aplicación sigue
   funcionando con los datos del dispositivo.
5. **Given** datos en el dispositivo y una primera sesión, **When** acepto subirlos o los dejo aparte,
   **Then** ocurre lo elegido y no se pierde nada.
6. **Given** la cuenta de administración, **When** invito y quito una cuenta, **Then** esa cuenta gana y
   pierde el acceso.
7. **Given** una cuenta con datos, **When** los descargo y borro la cuenta, **Then** el archivo los
   contiene y la cuenta queda vacía.

---

### User Story 2 - Saber que lo publicado funciona (Priority: P1)

Como desarrollador, quiero que tras cada publicación se abra la aplicación de verdad y se compruebe lo
esencial, para enterarme antes que los usuarios.

**Why this priority**: lo que se prueba antes de publicar no es exactamente lo que se sirve.

**Independent Test**: publicar en pruebas y ver el resultado de la comprobación sobre su dirección real.

**Acceptance Scenarios**:

1. **Given** una publicación terminada, en pruebas o para los usuarios, **When** se ejecuta la
   comprobación, **Then** se abre la dirección real y se comprueban la búsqueda de una habilidad, una
   dirección interna, una tirada, la política de privacidad y que el servicio de cuentas responde.
2. **Given** que algo falla, **When** termina la publicación, **Then** queda marcada como fallida.
3. **Given** la aplicación de los usuarios, **When** se comprueba, **Then** no se inicia sesión ni se
   escribe ningún dato en la nube.

---

### User Story 3 - Fallos que se entienden y no engañan (Priority: P2)

Como desarrollador, quiero que un fallo signifique que algo está roto y que traiga lo necesario para
entenderlo.

**Why this priority**: una prueba que falla a veces hace perder tiempo y enseña a ignorar los fallos.

**Independent Test**: hacer fallar una prueba a propósito y ver la captura y los pasos.

**Acceptance Scenarios**:

1. **Given** una prueba de navegador que falla en la verificación, **When** abro su resultado, **Then**
   encuentro la captura de la pantalla y el registro de los pasos.
2. **Given** un arranque lento pero correcto, **When** se ejecutan las pruebas, **Then** no fallan.
3. **Given** un fallo real, **When** se ejecutan las pruebas, **Then** no se repiten hasta que pasen.

---

### User Story 4 - También en el motor de Safari (Priority: P3)

Como jugador con iPhone, quiero que los recorridos esenciales se prueben con el motor de mi navegador.

**Why this priority**: la aplicación tiene instrucciones propias para iPhone y nadie la prueba en él.

**Independent Test**: ejecutar los recorridos esenciales con el motor de Safari a 390 px.

**Acceptance Scenarios**:

1. **Given** el motor de Safari a 390 px, **When** busco una habilidad, tiro dados en 2D, guardo una
   ficha y recargo, **Then** todo funciona y nada se desborda.

### Edge Cases

- Dos ejecuciones a la vez no comparten cuentas ni datos.
- Si el servicio de cuentas de las pruebas no arranca, la verificación falla con un mensaje claro; no se
  omite en silencio.
- Los registros y capturas son públicos: no contienen contraseñas, claves ni datos personales.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Cada cambio propuesto DEBE comprobar en un navegador real los siete recorridos de la
  historia 1, con el servicio de cuentas real del proyecto y una base de datos de prueba.
- **FR-002**: El inicio de sesión de las pruebas DEBE hacerse con un servicio de inicio de sesión de prueba, que
  arranca la propia verificación, con cuentas inventadas y sin contraseñas ni servicios externos.
- **FR-003**: Nada de lo que permita entrar con cuentas de prueba DEBE existir en la aplicación
  publicada ni en su servicio de cuentas.
- **FR-004**: Tras cada publicación DEBE comprobarse la dirección real como describe la historia 2; en la
  de los usuarios, sin sesión y sin escribir en la nube.
- **FR-005**: Al fallar una prueba de navegador, DEBEN guardarse la captura y el registro de pasos.
- **FR-006**: Las esperas DEBEN depender de que la aplicación esté lista, no de un tiempo corto. NO DEBEN
  repetirse automáticamente las pruebas fallidas para darlas por buenas.
- **FR-007**: Los recorridos esenciales sin sesión DEBEN probarse también con el motor de Safari.
- **FR-008**: NO DEBE quitarse ni debilitarse ninguna prueba actual.
- **FR-009**: Todo DEBE poder ejecutarse en el ordenador del desarrollador, con sus pasos en la
  documentación de pruebas.
- **FR-010**: DEBE ser gratuito y no guardar secretos en el repositorio.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Los siete recorridos con cuenta se comprueban en el 100 % de los cambios propuestos.
- **SC-002**: La verificación completa de un cambio dura menos de 15 minutos.
- **SC-003**: 20 ejecuciones seguidas del mismo código dan el mismo resultado.
- **SC-004**: El 100 % de las publicaciones se comprueba en su dirección real en menos de 5 minutos.
- **SC-005**: Las comprobaciones a mano de F006 se reducen a una: entrar una vez con Google y con
  Microsoft cuando cambie el inicio de sesión.

## Assumptions

- Se mantiene la herramienta actual de pruebas de navegador; ya funciona y cambiarla no aporta nada.
- El aspecto y la fluidez de los dados en un móvil real se siguen mirando a mano.
- No se comparan imágenes píxel a píxel: F018 a F023 van a cambiar el aspecto a menudo.
- Depende de F028: la comprobación tras publicar usa el entorno de pruebas y sus reglas de ramas.
