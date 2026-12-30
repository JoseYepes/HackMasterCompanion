# PRODUCTO — HackMaster Companion

> Entrada para `/speckit-specify` (parte A: qué y por qué) y `/speckit-plan` (parte B: guía técnica). No sustituye a las specs que genere Spec Kit: son su materia prima.

# Parte A — Qué y por qué

## A1. Contexto
Grupo privado de **HackMaster 4.ª edición** (castellano). Existen una web estática (`HackMasterWeb`) y un Excel (`Hackhabilidades_completo.xlsx`) con 343 habilidades, 36 conjuntos de habilidades, 23 conjuntos oficiales, 5 estilos de combate, una pestaña de descripciones (resúmenes propios) y una de dudas. Se quiere evolucionar a una **aplicación web instalable (PWA)** utilizable en móvil, con fichas de personaje y tirador de dados 3D.

## A2. Usuarios
Jugadores y director de juego, sobre todo en móvil, también tablet y PC, a veces **sin conexión** en la mesa. Castellano. Abrir en menos de 3 s en un móvil medio tras la primera carga.

## A3. Fuera de alcance por ahora
Tiendas de aplicaciones; automatizar todo el sistema de reglas; multijugador en tiempo real.

## A4. Funcionalidades, en orden (cada una = una `/speckit-specify`)

### F000 — Base del proyecto
Como mantenedor, quiero una base que compile, pase tests en CI y se publique, para trabajar con seguridad.
**Aceptación:** compila sin avisos (`dotnet build -warnaserror`); el test de ejemplo pasa en CI; la página vacía se publica en GitHub Pages con la ruta base correcta.

### F001 — Datos y consulta de habilidades
Como jugador, quiero buscar y filtrar habilidades, ver su ficha, descripciones, conjuntos y dudas.
**Aceptación:** 343 habilidades y 36 conjuntos cargados; búsqueda insensible a acentos y mayúsculas; filtros por tipo, libro, clase, precio y dificultad; sin desbordamiento horizontal a 390 px y 820 px; el importador falla si un requisito no resuelve a una habilidad.

### F002 — Creador de conjuntos y tirador 2D
Como jugador, quiero crear conjuntos con las reglas de HJ 4.05 y lanzar fórmulas de dados.
**Aceptación:** el cálculo coincide con los 36 conjuntos del Excel; el parser (`2d6+3`, varios grupos) rechaza entradas inválidas con mensajes claros; historial persistente.

### F003 — Dados 3D
Como jugador, quiero ver los dados rodar con física.
**Aceptación:** existe modo "sin 3D" de respaldo; el resultado mostrado coincide con el dominio en 1 000 tiradas de prueba; ≥ 30 fps en móvil medio (comprobación manual documentada).

### F007 — Estilo de fantasía heroica (se hace antes de F004)
Como jugador, quiero que la aplicación tenga un aspecto de fantasía heroica, con un modo noche para la mesa de juego.
**Aceptación:** estilo «pergamino y tinta» (fondo de pergamino, granate, dorado y letras de inscripción) y modo noche «taberna» (madera oscura y ámbar), elegidos por el usuario el 2026-11-18 sobre tres maquetas; contraste legible en los dos modos; sin desbordamiento horizontal a 390 px y 820 px; funciona sin conexión. Numerada F007 para no renumerar las demás.

### F008 — Dados personalizables y sonido (después de F007, antes de F004)
Como jugador, quiero elegir el color, el material y los bordes de mis dados 3D, y oír cómo ruedan, para que se parezcan a dados de verdad (calidad y ambiente parecidos a los de Baldur's Gate 3, sin copiar sus diseños).
**Aceptación:** color del dado y de los números; bordes redondeados; varios materiales o texturas; sonido de choques que depende de la fuerza del golpe, con botón para silenciarlo; texturas y sonidos de licencia libre e incluidos en la aplicación (descarga con permiso del usuario); opción de calidad más baja para móviles lentos. Pedida por el usuario el 2026-11-18.

### F004 — Fichas de PJ
Como jugador, quiero crear, editar, duplicar, borrar, exportar e importar fichas.
**Aceptación:** exportar e importar deja la ficha idéntica; migración de esquema v1→v2 con test; funciona sin conexión.

### F005 — Fichas con reglas
Como jugador, quiero que la ficha calcule la maestría de mis habilidades y me deje tirarlas.
**Aceptación:** un test por regla, con casos de los manuales referenciados por libro y página en el nombre del test. Cambiada por el usuario el 2026-11-20: los PC (puntos de construcción) solo sirven al crear el personaje y van en la futura creación de PJ (F010), no en la ficha.

### F013 — Aplicación instalable y sin conexión (antes de F010, F011 y F012)
Como jugador, quiero instalar la aplicación en el móvil o el ordenador y usarla en la mesa aunque no haya conexión, como piden A1 y A2.
**Aceptación:** se puede instalar desde el navegador y se abre como una aplicación propia, con su nombre e icono; tras la primera visita con conexión, todo lo que no necesita la cuenta funciona sin conexión, incluso al recargar o abrir una dirección interna; el inicio de sesión y la sincronización (F006) no se guardan para usarlos sin conexión; las versiones nuevas llegan sin tener que borrar nada; funciona con la ruta base de GitHub Pages; sin desbordamiento a 390 px y 820 px. Hallazgo de F007; numerada F013 y ordenada por el usuario el 2026-11-26.

### F011 — Conjuntos y muchas habilidades en la ficha
Como jugador, quiero añadir a la ficha conjuntos de habilidades como si fueran una habilidad más (ese es el objetivo de un conjunto) y manejar con comodidad fichas con muchas habilidades. Pedida por el usuario el 2026-11-20; se especificará más adelante.
**Hecha (2026-12-26)**: un conjunto es una línea más, con una sola maestría, y se despliega para tirar cada habilidad (decisión del usuario); filtro y orden con más de 8 habilidades; al crear un PJ también se compran conjuntos. Un conjunto cuesta lo mismo a todas las clases y razas (decisión del usuario).

### F012 — Descargar la ficha en PDF
Como jugador, quiero descargar mi ficha en las hojas de PJ que ya usamos: la hoja básica («HackMaster - Hoja De Personaje») y el «Player Character Record Book 3.0» en castellano, en PDF. Pedida por el usuario el 2026-11-20.
**Hecha (2026-12-26)**, sin biblioteca de PDF: se imprime o se guarda en PDF desde el navegador, con diseño propio. El libro de registro es la ficha avanzada (F020); la hoja básica es una segunda forma de imprimir, de dos caras (decisión del usuario).

### F010 — Creación de PJ
Como jugador, quiero una función o pestaña que me guíe al crear un personaje, con sus Puntos de Construcción (raza, clase, defectos y peculiaridades, características sacrificadas, repeticiones de tiradas y lo que sobra en oro o puntos fraccionales; MJ p. 75 y 80) y las compras iniciales de habilidades. Propuesta por el usuario el 2026-11-20; se especificará más adelante.
**Hecha (2026-12-26)**: diez pasos con la cuenta de PC a la vista; razas, clases y talentos del MJ y razas y clases de los libros de clase (CG, GrG, SSG, ZG y PFG). El trasfondo, las peculiaridades y los kits se tiran con el libro y se apuntan (decisión del usuario).

### F006 — Backend y cuentas en Azure
Como jugador, quiero tener mi propia cuenta e iniciar sesión para ver mis datos en cualquier dispositivo: fichas, historial de tiradas, configuración de los dados (F008), conjuntos propios y modo de pantalla.
**Aceptación:** lo creado o cambiado en un dispositivo aparece en otro con la misma cuenta; dos personas en el mismo dispositivo ven cada una sus datos; sin sesión, la aplicación sigue funcionando con los datos del dispositivo, como hasta ahora; tests de integración; despliegue repetible por CI; solo servicios gratuitos, con alerta de presupuesto. Ampliada por el usuario el 2026-11-18 (antes solo hablaba de fichas); se mantiene el orden F008 → F004 → F005 → F006.
**Hecha (2026-12-23)**: API en https://wonderful-desert-05f0bee0f.6.azurestaticapps.net/ (funciones gestionadas de Azure Static Web Apps Free, datos en Cosmos DB gratuito); inicio de sesión con Entra External ID; solo entran las cuentas que invita el administrador.

### F014 — Política de privacidad
Como jugador (y para publicar el inicio de sesión con Google), quiero leer sin sesión qué datos guarda la aplicación, dónde y cómo descargarlos o borrarlos.
**Aceptación:** página pública `/privacidad` en castellano con enlace en el pie de todas las pantallas; el texto solo describe lo que hace la aplicación (F006); contacto por las incidencias de GitHub, sin correos personales; fecha de última actualización; sin desbordamiento a 390 px y 820 px; texto aprobado por el usuario. Pedida el 2026-12-01 porque Google exige la URL para publicar el cliente OAuth.

### F009 — Grimorio (después de F005)
Como jugador, quiero buscar y filtrar los conjuros de clérigo y de mago, ver su ficha y consultar las reglas de los grimorios y de la transcripción de conjuros, igual que consulto las habilidades.
**Aceptación:** pestaña «Grimorio» con los conjuros de clérigo y de mago; búsqueda insensible a acentos y mayúsculas y filtros (clase, nivel y los que se decidan al especificarla); ficha de cada conjuro con libro y página; reglas de grimorios y de transcripción resumidas con su fuente; sin desbordamiento a 390 px y 820 px. **Fuentes** (pedidas por el usuario): Manual del Jugador en castellano y en inglés (para cotejar erratas), los manuales de erratas y la guía de magos (*Spellslinger's Guide to Wurld Domination*, SSG); las discrepancias van a `docs/dudas.md` (constitución II). Cómo llegan los datos a la aplicación (pestaña nueva en la hoja u otra vía) se decide al especificarla. Pedida por el usuario el 2026-11-19; numerada F009 para no renumerar las demás.

### Ideas del usuario del 2026-12-23
Pedidas por el usuario el 2026-12-23. Unas son funcionalidades nuevas y otras cambian funcionalidades ya hechas; cada una se especifica en su ciclo (`/speckit-specify`), y si cambia una funcionalidad hecha se actualiza primero su `spec.md`. Las que sean pequeñas pueden juntarse en un ciclo si el usuario lo decide.

**Orden** (el usuario, 2026-12-23: «primero las pruebas para que se puedan ir probando, luego las más cortas para quitarlas cuanto antes»; el detalle lo propuso el agente y se puede cambiar): F028 y F017 primero; después las cortas, F027, F019, F022, F018 y F023; después las grandes, F015 (y con ella F016, que depende de los roles), F024, F021, F020, F010, F011, F012, F025 y F026.

#### F028 — Entorno de pruebas separado del de los usuarios (cambia F000 y F006)
Como desarrollador, quiero separar la rama de desarrollo de la rama que ven los usuarios, para probar y hacer cambios en un entorno propio antes de entregarlos. Hoy todo lo que se fusiona en `main` se publica al momento en la web y en la API. Al especificarla se decide cómo (por ejemplo, una rama de desarrollo con su propia web y API de prueba) y se comprueba que el entorno de prueba sigue siendo gratuito (CLAUDE.md, Azure). Cambia las reglas de ramas de `CLAUDE.md`, que necesitan el visto bueno del usuario.
**Hecha (2026-12-24)**: `develop` se publica en https://proud-mushroom-02c25910f.4.azurestaticapps.net/ con API y datos propios; `main` es lo que ven los usuarios y solo cambia con una entrega aprobada.

#### F015 — Roles: jugador, máster y administrador (cambia F006)
Como administrador, quiero que cada cuenta tenga un rol (jugador, máster o administrador) para que cada uno vea y haga lo que le toca. Hoy solo existe el administrador, que invita cuentas. Qué puede hacer cada rol se decide al especificarla.

#### F016 — Dudas solo para el administrador (cambia F001 y F009)
Como usuario, no quiero ver el apartado de dudas, que es para el desarrollador; como mucho lo ve el rol de administrador (F015).

#### F017 — Pruebas de interfaz automáticas (cambia F000)
Como desarrollador, quiero automatizar las pruebas de extremo a extremo con Playwright u otra tecnología recomendada. Ya hay pruebas de Playwright en la CI; al especificarla se decide qué falta (por ejemplo, los recorridos con cuenta e inicio de sesión que hoy se comprueban a mano).
**Hecha (2026-12-24)**: recorridos con cuenta con un inicio de sesión de prueba, lo esencial con el motor de Safari y comprobación de la dirección real tras cada publicación.

#### F018 — Icono de yelmo (cambia F013 y F007)
Como jugador, quiero que el icono de la aplicación sea un yelmo parecido al del logotipo de HackMaster, o algo similar, en lugar de un dado. Sin copiar el logotipo oficial (marca registrada): un diseño propio inspirado en él.
**Hecha (2026-12-25)**: yelmo cerrado con visera y cruz, en la aplicación instalada y en la pestaña del navegador.

#### F019 — Conjuntos de habilidades con los estilos de combate dentro (cambia F002)
Como jugador, quiero que la pestaña «Conjuntos» se llame «Conjuntos de habilidades» y que los estilos de combate estén dentro de ella, no en una pestaña aparte.
**Hecha (2026-12-25)**: los estilos son el último apartado de la página (decisión del usuario); la búsqueda los encuentra y `/estilos` sigue funcionando.

#### F020 — Ficha avanzada como la de papel (amplía F004 y F012)
Como jugador, quiero un tipo de ficha avanzada que se parezca a la ficha original de papel pero editable, donde rellene cada campo, y que se pueda descargar en un archivo imprimible. Sin copiar la ficha oficial tal cual: el diseño se decide al especificarla.
**Hecha (2026-12-26)**: los apartados del libro de registro en una página plegable, con impresión en A4 desde el navegador (decisiones del usuario). El libro de conjuros sale de «Mi grimorio»; la compañía, el tesoro del grupo y el testamento quedan para F026.

#### F021 — Buzón de sugerencias
Como usuario, quiero escribir sugerencias de mejora y adjuntar una captura, y que lleguen a un destino fácil de leer para el agente, para automatizar la mejora continua. Al especificarla se decide el destino (por ejemplo, las incidencias de GitHub) y cómo proteger los datos de quien escribe, porque el repositorio es público.
**Hecha (2026-12-26)**: llegan a un repositorio privado de GitHub (decisión del usuario); comprobada con dos envíos reales.

#### F022 — Pantalla principal con el índice de las pestañas (cambia F000)
Como jugador, quiero que la pantalla principal muestre un índice con el resto de pestañas (dados, fichas…), para llegar a cada una desde ahí.
**Hecha (2026-12-25)**: tarjetas con las mismas pestañas que el menú y una frase cada una; una prueba comprueba que coinciden.

#### F023 — «Grimorio» pasa a «Magia» (cambia F009)
Como jugador, quiero que la pestaña «Grimorio» se llame «Magia»; que el filtro de clase separe mago, clérigo y druida; y que la lista de conjuros muestre más datos sin desplegar (alcance, componentes V, S y M, libro y página), pero no la descripción.
**Hecha (2026-12-25)**: la lista muestra alcance, componentes, libro y página; están los 111 conjuros de druida del MJ; `/grimorio` sigue funcionando.

#### F024 — Mi grimorio: libro de conjuros propio
Como jugador, quiero armar mi propio libro de conjuros siguiendo las reglas de la guía de magos (*Spellslinger's Guide to Wurld Domination*, SSG), con enlace a las reglas de libros de conjuros y de transcripción, guardarlo y asignarlo a mi PJ. Va como subsección de «Magia» (F023).
**Hecha (2026-12-26)**: incluye fabricar el libro (decisión del usuario); los límites avisan y citan la fuente, pero no impiden guardar.

#### F025 — Crónica de las aventuras
Como jugador, quiero una pestaña donde anotar la cronología de nuestras aventuras, con imágenes y hojas de Excel del tesoro.

**Hecha (2026-12-26)**: una sola crónica para las cuentas invitadas, ordenada por la fecha de cada sesión; el Excel se adjunta y se descarga tal cual (decisiones del usuario).

#### F026 — Documentos de la compañía
Como jugador, quiero una pestaña con los documentos de la compañía que describe el Manual del Jugador (contrato de la compañía, procedimientos, testamento…). Qué documentos y con qué campos se toma del MJ al especificarla (constitución I).
**Hecha (2026-12-26)**: carta del grupo, contrato del botín, manual de procedimiento y tesoro común, que cambia todo el grupo; el testamento va con la ficha (decisiones del usuario).

#### F027 — Quitar la nota de origen de las descripciones (cambia F009)
Como jugador, no quiero ver la nota «Descripción del documento del usuario, con el texto del Manual del Jugador.» en los conjuros (ni en las habilidades futuras); solo queda la nota de los resúmenes del autor. Al especificarla se comprueba que no choca con la excepción 1.1.0 del principio I de la constitución.
**Hecha (2026-12-24)**: la ficha del conjuro muestra solo la descripción; no hizo falta enmendar la constitución.

### Ideas del usuario del 2026-12-26

#### F029 — Solicitudes de acceso (cambia F006)
Como jugador nuevo, quiero pedir acceso al entrar con mi cuenta, y como administrador, recibir un aviso y aceptarlo con un toque, sin tener que escribir correos.
**Hecha (2026-12-26)**: aviso en la aplicación y en GitHub, sin clave de grupo (decisiones del usuario).

#### F030 — Retirar los dados al agitar el teléfono (cambia F003)
Como jugador, quiero agitar el teléfono, o pulsar un botón, para quitar los dados 3D de la mesa.
**Hecha (2026-12-26)**: botón y gesto; en iPhone, con permiso para el sensor.

### Ideas del usuario del 2026-12-27

#### F032 — Mejoras de la ficha de personaje (cambia F004, F005, F011 y F020)
Pedidas por el usuario el 2026-12-28. El valor de cada habilidad se escribe y la habilidad se quita sin desplegar nada; el modificador de la prueba cambia
el valor, no la tirada. Junto a cada característica salen los valores de sus tablas (MJ pp. 16 a 21) y un modificador temporal. El Dado de Honor sale del
nivel y el Honor (tabla 5C) y se puede cambiar a mano. Armas y equipo en filas con peso, localización y «Lo llevo encima», las mismas en las dos fichas, con
aviso de estorbo (MJ p. 121). Las habilidades y los conjuntos se añaden a una ficha desde su página.

#### F031 — Entrada con contraseña del grupo (cambia F006 y F029)
Como administrador, quiero que durante un tiempo cualquiera que sepa la contraseña del grupo entre con su cuenta sin que yo le acepte, con una pista para quien no la recuerde.
La contraseña y la pista se ponen en los ajustes de GitHub, no aquí: el repositorio es público.

## A5. Dudas abiertas
Desde F001 la lista viva está en la pestaña "Dudas" de la hoja y se publica en `docs/dudas.md` (generado por `DataImport`); estas son las dudas de partida, ya trasladadas a la hoja.

1. Justa, Maniobra Ka-Bob y Desenfunde veloz (KODT 64, p. 38): sin texto fuente.
2. Requisitos de los conjuntos granjero, mercader y noble (HJ 2): sin fuente ("?").
3. Cerrajería: la tabla de GrG (3 PC; FUE/DES/SAB) y el texto (DES; 1-2 PC) discrepan; se usó la tabla.
4. Pellizcar: texto del MJ pendiente de verificar.
5. Estilos de artes marciales: descripciones genéricas; falta la tabla 5D del CG.

---

# Parte B — Guía técnica (para `/speckit-plan`)

## B1. Stack
.NET LTS, C#, Blazor WebAssembly PWA. Dados 3D con `@3d-dice/dice-box` o three.js + cannon-es vía JS interop tras `IDiceRenderer`. xUnit (dominio), bUnit (componentes), Playwright (interfaz). IndexedDB para fichas (Blazored.LocalStorage no basta). GitHub Pages (ruta base `/<repo>/`).

## B2. Estructura
```
/src/HackMaster.Domain     reglas puras, sin dependencias externas
/src/HackMaster.Web        Blazor WASM PWA, interop JS, almacenamiento local
/tests/HackMaster.Domain.Tests
/tests/HackMaster.Web.Tests
/tools/DataImport          Excel → JSON validado
/data                      JSON generado (versionado)
/docs                      PRODUCTO.md, dudas.md, adr/
/specs                     (Spec Kit) una carpeta por funcionalidad
/.specify                  (Spec Kit) constitución, plantillas, scripts
/.claude/skills            (Spec Kit con Claude Code) comandos /speckit-…
```

## B3. Modelo de datos (borrador; refinar en `data-model.md`)
**Skill:** Name, Type, Cost (PC = puntos de construcción), Abilities (FUE/DES/CON/INT/SAB/CAR), MasteryDie (d4…d20, `Auto`, `NA`), Prerequisites, Price (po, sin separador de miles), Difficulty (%), Book (acrónimo + página; `MJ` = Manual del Jugador en castellano), Classes, Description (resumen propio), ManualText (local, no se publica).
**SkillSuite:** nombre y componentes; valores calculados. Máx. 5 habilidades incluyendo requisitos; PC = suma − 1; precio = `ROUND(suma × 1,1; 0)`; dificultad = máx + 5; característica = la más frecuente; dado = media redondeada a la baja al dado existente (`MAX(4, media)` sobre {4, 6, 8, 10, 12, 20}), `*` si no aplica; clases = intersección.
**Character:** nombre, raza, clase, nivel, alineamiento, 6 características, PG, Honor, `CharacterSkill` (habilidad, nivel de maestría, puntos), equipo, notas, `SchemaVersion`.
**DiceRoll:** fórmula (`NdM±K`; `kh/kl`, explosión y ventaja/desventaja después), resultados, total, marca de tiempo, semilla opcional.

## B4. Itinerario Azure (AI-200 / Azure AI Cloud Developer)
| Tema AI-200 | Aplicación | Funcionalidad |
|---|---|---|
| Hosting y contenedores | API en Container Apps o App Service (nivel gratuito) | F006 |
| APIs sin servidor | Azure Functions para endpoints pequeños | F006 |
| Datos | Azure SQL Database serverless y/o Cosmos DB (niveles gratuitos) | F006 |
| Mensajería y eventos | Service Bus / Event Grid solo con caso real; si no, ejercicio aparte (sandbox de Microsoft Learn) | F006+ |
| IA con datos | PostgreSQL + `pgvector` para búsqueda semántica sobre descripciones propias | opcional |
| Seguridad y observabilidad | Identidad gestionada, Application Insights con muestreo bajo | F006 |

Las condiciones de los niveles gratuitos cambian: verificar en la documentación oficial antes de cada despliegue.
