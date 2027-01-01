# Estado del proyecto

> Nota de traspaso entre sesiones. Recoge lo que no está en la constitución, en `PRODUCTO.md` ni en
> las specs: decisiones tomadas de palabra, hallazgos y lo que queda por decidir. Actualízala al
> terminar cada sesión.

Última actualización: 2026-12-30

## Pendiente

Lista única de lo que queda, revisada con el usuario el 2026-12-23. Las funcionalidades publicadas
tienen todas sus tareas cerradas, salvo las pospuestas que se citan aquí. Lo que salga nuevo se
añade a esta lista, no solo al historial de «Dónde estamos».

**Cómo se sigue**: abrir la sesión en la carpeta `HackMasterApp`; si se abre en la de arriba, los comandos `/speckit-…` no
aparecen. El plan, las tareas y el análisis van antes del código (en F021 se escribieron después).

**Funcionalidades sin empezar**: ninguna de la lista de `docs/PRODUCTO.md`.

**Mejoras propuestas, sin empezar** (lista pedida por el usuario el 2026-12-30; falta que elija):
- Del buzón: explicar «Puntos», que sigue en «Mejoras y datos» de cada habilidad («Maestría escrita» ya no sale: ahora es «Valor (%)»); añadir el tesoro
  desde un Excel o CSV; guardar fichas en PDF. El botón de quitar habilidad o conjunto, en rojo y con papelera, está hecho como primer ejercicio de ODD
  (sin confirmación, porque hay «Deshacer»); falta entregarlo a los usuarios. Al probarlo, el usuario pidió (2027-01-01) que cada cosa quitada tenga su
  propio «Deshacer», en cualquier orden, y que el aviso se pueda cerrar; si se había vuelto a añadir, la que sale también se puede devolver.
- Registro de errores, sin datos personales, para poder investigar el «error inesperado» de más abajo. Antes, mirar el coste y cambiar la política de
  privacidad, que dice que no hay analítica ni seguimiento.
- Dudas de reglas por revisar por el usuario: 47 de personajes, 80 de conjuros y 9 de habilidades (`docs/dudas*.md`).

**ODD (Organic Driven Development)**: el usuario quiere aprenderlo. El proceso depende del tamaño y el riesgo: lo pequeño, sin documentos; lo grande, con uno
solo (`odd/tasks/<nombre>.md`). Fuente: https://github.com/Gentleman-Programming/gentle-ai/blob/main/docs/usage.md. Propuesto por el agente, sin decidir:
practicar con el botón de eliminar (pequeño) y con el tesoro desde Excel (grande), sin instalar nada, y seguir con Spec Kit para cuentas, permisos y datos
guardados. Las normas del proyecto no han cambiado.

**F032 (mejoras de la ficha), entregada (#91, #92 y #93)** (pedidas por el usuario el 2026-12-28; `specs/033-mejoras-ficha/`): los diez puntos de su encargo. Decidido
por él: el modificador de una prueba cambia el valor de la habilidad (+10 ayuda), aunque el MJ p. 356 lo sume a la tirada; la localización es texto libre con la
casilla «Lo llevo encima»; las dos fichas comparten las listas de armas y equipo; el Dado de Honor es automático y se puede cambiar. Decidido por el agente:
las puntuaciones temporales cambian también las habilidades y el peso, y la de CAR mueve ASP; las filas de equipo de antes no suman hasta marcarlas; las monedas
no se suman. Las fichas no cambian de formato. Dudas de la tabla 5C, resueltas por el agente: Honor 10
va con la fila 15; el «d0+1» de la fila 55 es d10+1; Honor 50 baja de d8+1 (nivel 5) a d8 (nivel 6), como está impreso. Guardar una ficha ya no pisa lo que
cambió la otra. Las tablas se repasaron enteras contra el manual. En el dominio, el código se
escribió antes que las pruebas. Tras probarla, el usuario pidió (2026-12-28) que se parezca a la hoja original, con los
valores a la derecha de cada característica; que la puntuación temporal sustituya a la original; que lo automático se pueda cambiar y solo se note por el color;
poder guardar al salir; y añadir habilidades pulsando su nombre. Los modificadores temporales de la primera versión, que sumaban, ya no se leen: solo llegaron
a la web de pruebas. Entrega aprobada por él el 2026-12-30.

**Borrar la cuenta y guardar mientras llegan datos, arreglado y entregado (#88 y #89)** (pedido por el usuario el 2026-12-27): cada
cuenta tiene un número al azar que cambia al borrarla (partición `_generations`; nada nuevo en Azure). Un dispositivo con el número viejo no puede subir
nada, avisa y deja cerrar la sesión o volver a usar la cuenta. Una aplicación sin actualizar no manda el número y sigue como antes. «Cuenta borrada» se ve al
volver de cerrar la sesión. Lo que se guarda mientras llega otra versión de la nube se resuelve como un conflicto, no se tapa.

**F031 (entrada con contraseña del grupo), entregada (#86 y #87) y probada por el usuario en la web de pruebas**: quien entra sin invitación escribe la contraseña una vez y queda
invitado como jugador; pedir acceso (F029) sigue ahí. Es temporal, por decisión del usuario: se cierra borrando el secreto `ACCESS_PASSWORD` y
volviendo a desplegar los dos servicios (`infra/README.md`). La contraseña no se escribe nunca en el repositorio. A quien se le quita la invitación no
puede volver con ella; queda una huella de su correo en `_requests` (no la tiene quien fue quitado antes de F031). Nada nuevo en Azure, solo dos ajustes.

**F029 (solicitudes de acceso), entregada (#83 y #85)**: quien entra sin invitación pulsa «Pedir acceso» y el administrador lo acepta o lo rechaza en
«Invitaciones», sin escribir nada (decisión del usuario, en vez de una clave del grupo). Aviso en la aplicación, con un número junto a su cuenta, y en
GitHub, con una nota sin datos en `hackmaster-sugerencias`. Partición propia (`_requests`); nada nuevo en Azure. Falta que el usuario active en
GitHub los avisos de su propia actividad, porque la nota sale con su cuenta, y que probemos juntos si le llega el correo.

**F030 (retirar los dados 3D), entregada (#84 y #85)**: botón «Retirar dados» y gesto de agitar. En iPhone hay que dar permiso al sensor cada vez que se
abre la aplicación. La fuerza del gesto (`JOLT` en `dice3d.js`) solo se ha probado con movimientos simulados: falta que el usuario lo pruebe en su teléfono.

**F026 (documentos de la compañía), entregada (#79 y #80)**: `/compania`, con la carta del grupo, el contrato del botín, el manual de procedimiento y
el tesoro común (decisiones del usuario: los cuatro documentos básicos de los once del MJ 142-143; los cambia todo el grupo; por apartados; el tesoro, en una
tabla). El testamento es un apartado más de la ficha avanzada y se ve como ella. Si dos cambian lo mismo a la vez, el segundo recibe un aviso y no se
pisa nada. Partición propia (`_company`) en la base de datos que ya había; nada nuevo en Azure. No hay historial de versiones. Contrastada con su especificación (`/speckit-converge`): salió un caso, el aviso de
que «alguien» lo ha cambiado cuando se perdió la respuesta de un guardado propio; arreglado en #81 y entregado en #82. Falta que el usuario la
pruebe con su cuenta y lea el apartado nuevo de la política de privacidad.

**F025 (crónica de las aventuras), entregada (#75 y #76)**: `/cronica`, una sola para todas las cuentas
invitadas (decisión del usuario); cada una cambia y borra lo suyo y el administrador puede borrar cualquiera. Lleva imágenes reducidas y Excel de
hasta 1 MB, que se descargan tal cual. Por fecha de juego. Se guarda en la base de datos que ya había, en una partición propia (`_chronicle`); nada nuevo
en Azure. Los textos se leen sin conexión. La política de privacidad tiene un apartado nuevo: pendiente de que el usuario lo lea. Límite conocido: los adjuntos de una entrada que no llega a guardarse se quedan en la base
de datos hasta que se guarde o se borre la cuenta (`specs/028-cronica/plan.md`). Falta que el usuario la pruebe con su cuenta.

**F012 (hoja básica para imprimir), entregada (#74 y #76)**: en «Imprimir» se elige entre los apartados
de la ficha avanzada y una hoja básica de dos caras A4, con los apartados de la «Hoja de pejota» y diseño propio (decisión del usuario; sin
bibliotecas nuevas). Lo que la aplicación no guarda sale con hueco; si hay más armas, equipo o habilidades de los que caben, sigue en otra página.

**F011 (conjuntos y muchas habilidades en la ficha), entregada (#73 y #76)**: un conjunto es una línea más de la ficha, con una sola
maestría; se despliega para tirar cada habilidad, siempre con la mejor que tenga el personaje (decisión del usuario). La ficha guarda una copia
del conjunto: los propios no cambian en ella aunque se cambien o se borren. Con más de 8 habilidades salen un filtro y el orden. Al crear un PJ se
compran conjuntos y, con permiso del máster, habilidades de otra clase o sin su requisito (decisión del usuario). Las fichas pasan al formato 5.
Decidido por el usuario el 2026-12-26: «compararse» era «comprarse» (hecho); un conjunto cuesta lo mismo a todas las clases y razas; su dado es la
media a la baja al dado que exista, aunque el HJ 4.05 p. 10 diga al más cercano. Pendiente de él: comerciante/trueque (el HJ 4.05 p. 10 da INT+SAB
y la hoja FUE+SAB; se corrige en la hoja).

**F010 (creación de PJ), entregada (#72 y #76)**: `/fichas/crear`, con lo hecho a medias guardado solo en el dispositivo. Decidido
por el usuario: guía con cálculos (trasfondo, peculiaridades y defectos se tiran con el libro); MJ y libros de clase; talentos solo del MJ;
tablas en un Excel nuevo, `Hackpersonajes.xlsx`, junto a `Hackconjuros.xlsx` (23 razas, 131 clases, 73 talentos; variable
`HACKMASTER_CHARACTERS_EXCEL`). Falta:
1. que el usuario revise las 47 dudas de `docs/dudas-personajes.md` (se corrigen en la hoja). Las principales: las erratas oficiales mandan sobre
   el MJ y el Honor inicial se redondea al más cercano (su guía, hacia abajo);
2. un personaje del grupo hecho en papel para comprobar las cuentas (SC-001, T018);
3. en la hoja de personajes, pestaña «Dudas», dar por resuelta «Dados de maestría y de Honor»: penetran siempre, también al subir una
   habilidad en la ficha (guía del combatiente, pp. 99-100; el usuario, 2026-12-26).

**F020 (ficha avanzada), entregada (#70 y #71)**: decidido por el usuario: sigue el libro de registro 3.0; se imprime desde el
navegador en A4; no se repite lo que ya está en otra parte (el libro de conjuros sale de «Mi grimorio»; compañía, tesoro del grupo y
testamento quedan para F026); el retrato es un hueco en papel. Las fichas pasan al formato 4: la API rechaza una ficha en un formato
anterior al que ya tiene (`older-version`), para que una aplicación sin actualizar no borre lo avanzado.

**F021 (buzón de sugerencias), entregada (#69 y #71) y configurada el 2026-12-26**: las sugerencias van al repositorio privado
`hackmaster-sugerencias`. **La clave caduca el 2027-12-26**: antes, el usuario crea otra (pasos en infra/README.md; no se escribe en el chat), cambia
el secreto `SUGGESTIONS_TOKEN` y se vuelven a publicar las dos webs, porque la clave solo llega al publicar. Comprobado por el usuario el
2026-12-26 desde la web de los usuarios, sin captura y con ella: llegan completas y sin su correo.

**Falta probar con cuenta**: el usuario aún no ha dicho que haya probado con la suya F015 y F016 (roles, fichas compartidas y dudas solo para
el administrador, #67), F024 (Mi grimorio, #68) y F020. Tampoco ha confirmado que los avisos de duda de las fichas los vea solo el
administrador (recomendación del agente).

**Última entrega a los usuarios**: 2026-12-30 (#93), con F032; comprobada sin sesión en la web de los usuarios. Las anteriores: 2026-12-27 (#89), con los arreglos de la cuenta, (#87), con F031, y (#85), con F029 y F030; 2026-12-26 (#82), con el arreglo del aviso falso de cambio en la compañía (#81); comprobada sin sesión;
el mismo día, #80, con F026, lo guardado mientras se conecta y los dados de mejora que penetran (#78); comprobada sin
sesión en la web de los usuarios; #76, con F010, F011, F012 y F025, y #71, con F015, F016, F024,
F021 y F020, y el 2026-12-25 (#66), con F027, F019, F022, F018 y F023 («Magia» y los 111 conjuros de druida
del MJ). La hoja `Hackconjuros.xlsx` tiene copia de antes (`Hackconjuros.copia-2026-12-25.xlsx`).

**Del usuario:**
- Volver a mirar el coste de Azure el 2026-12-25 o después: el entorno de pruebas se creó la tarde del 23 y
  los costes tardan en aparecer (el 24 eran 0,00 €).
- Sin prisa: instalar la web de pruebas en un móvil e invitar en ella a otra cuenta (F028, T015).
- Pulsar «Publicar app» en la consola de Google (sigue en modo «Prueba») y rellenar sus URL; hasta
  entonces solo entran con Google los usuarios de prueba.
- Revisar con la fuente los 23 conjuntos oficiales, que no tienen componentes en el Excel (puede
  ser un error al pasarlos del manual).
- F002, T028: añadir a la pestaña «Dudas» de la hoja las dos dudas de
  `specs/003-creador-conjuntos-dados/research.md` §1.
- Dos correcciones en la hoja de habilidades: en la tabla de Actor, borrar «C86=» del principio de
  la fórmula de PC de «Imitar voces» (fila 85, columna C), y en Mantenimiento decidir qué hacer con
  el dado «*» de sus 3 habilidades. Al corregirlas, quitar sus excepciones (`actor` y
  `mantenimiento`) de `SuiteRulesMatchSheetTests` (la prueba falla si sobran).
- F001, T035 y T068: pospuestas por el usuario (ver F001 en «Dónde estamos»).
- F000, T021: no se comprobó en GitHub que una prueba rota deja el CI en rojo (se vio en local).

**Mejoras menores de código o de Azure:**
- En un equipo muy lento una tirada 3D puede pasar algo de los 4 s de F003 (hallazgo de F017, research R7).
- El historial de los dados no se refresca solo al llegar datos de la cuenta.
- Un fallo sin explicar, visto una vez en el navegador del usuario a la vuelta del inicio de sesión
  («Se ha producido un error inesperado»); no se ha repetido.
- En el análisis de costes de Azure salen dos grupos de recursos, `hackmaster` y `hackmaster-rg`;
  aclarar por qué y si sobra uno (no cuesta nada).
- Por confirmar: los rangos de las características y de su fracción quedaban pendientes de
  verificar con el MJ en F005 (F004 en «Dónde estamos»); no consta que se cerrara.
- Hallazgos menores sin corregir que constan en el historial:
  - F003: girar el móvil durante una tirada puede dejar un dado fuera de cámara, y la simulación
    ocupa el hilo principal;
  - F007: las pestañas abiertas no se avisan del cambio de modo;
  - F013: la nota de iPhone no se puede cerrar; el aviso «sin conexión» de la cabecera no se ha
    visto a 390 px; en Android, con la aplicación abierta en segundo plano, la versión nueva tarda
    en entrar hasta pulsar «Actualizar» o cerrarla;
  - F002: si una reimportación añade un conjunto con el mismo slug que uno del jugador, los dos
    comparten dirección sin aviso;
  - F001: latentes con los datos actuales (un emoji en un resumen, `DataWriter` no atómico, una
    dificultad de 100 %, «Competencia …» mal escrita) y la prueba de desbordamiento no visita
    nombres muy largos ni conjuntos oficiales.

## Dónde estamos

- **F017 (Pruebas de interfaz automáticas): terminada (2026-12-24).** Decidido por el usuario: las pruebas
  con cuenta usan un inicio de sesión de prueba, no una cuenta real de Entra. Se simula en el navegador y
  la API es la real, contra el emulador de Cosmos DB. Además: comprobación de la dirección real tras cada
  publicación (incluye el código 200 de `/privacidad`), registro de pasos al fallar, espera común de 20 s y
  lo esencial con el motor de Safari. Entrar de verdad con Google y Microsoft se sigue mirando a mano,
  solo cuando cambie el inicio de sesión. Las repeticiones descubrieron que la medida de los
  dados 3D dependía de las pruebas que se ejecutaban a la vez: las que miden tiempo van ahora solas (research R7).
- **F028 (Entorno de pruebas): terminada (2026-12-24).** `develop` se publica en
  https://proud-mushroom-02c25910f.4.azurestaticapps.net/, con su propia API y sus propios datos; `main` es
  lo que ven los usuarios. Decidido por el usuario: las dos ramas, la copia de web, API y datos, que él
  aprueba cada entrega a los usuarios y los cambios de Azure (base de los usuarios de 1000 a 600 RU/s, base
  de pruebas con 400 y una segunda Static Web App gratuita). El usuario añadió la dirección en Entra, entró
  con su cuenta y dio por buena la prueba; el coste de diciembre seguía en 0,00 € el día 24. No se ha
  probado a instalarla en un móvil real.

- **F006 (Cuentas y datos en la nube): terminada y publicada (2026-12-23).** Todas las tareas de
  `specs/010-cuentas-sincronizacion/` cerradas. API en
  https://wonderful-desert-05f0bee0f.6.azurestaticapps.net/ (token en `X-HackMaster-Token`, plan B
  de research.md R2). El usuario pasó las cinco comprobaciones a mano: la ficha llega al otro
  dispositivo, un cambio sin conexión llega al volver la red, otra cuenta (su Gmail, invitada) no ve
  sus fichas, una cuenta sin invitar ve el aviso y la aplicación sigue funcionando, y el coste de
  diciembre hasta el día 23 es 0,00 € con el presupuesto creado. Lo que queda está en
  «Pendiente», arriba.
- **F000 (Base del proyecto): terminada.** 28 de 28 tareas cerradas (`specs/001-base-proyecto/`).
  Pull requests #1, #2 y #3 fusionados. Sitio publicado en
  https://joseyepes.github.io/HackMasterCompanion/
- **F001 (Datos y consulta de habilidades): terminada y publicada.** Pull request #5 fusionado el
  2026-11-17; CI en verde, incluidas las 8 pruebas de navegador. Sitio publicado comprobado a
  tamaño de móvil (T071). Hechas 69 de 71 tareas. **Pospuestas por el usuario** (no bloquean):
  T035 (paso 3 de `quickstart.md`: buscar con `git grep` una frase del texto de manual) y T068
  (cotejar a mano unas filas con el Excel; un programa ya comparó 30 habilidades y 10 conjuntos al
  azar sin diferencias).
- **F002 (Creador de conjuntos y tirador 2D): terminada y publicada.** Pull request #6 fusionado el
  2026-11-18; CI en verde con las 10 pruebas de navegador; sitio publicado comprobado (T032).
  Queda T028 (dudas en la hoja, del usuario).
- **F003 (Dados 3D): terminada y publicada.** Pull request #7 fusionado el 2026-11-18 (a88806b);
  CI en verde, incluidas las pruebas de navegador del 3D con WebGL por software. Sitio publicado
  comprobado (T021): 7 tipos de dado con las caras del detalle, 3,7 s. T018: el usuario lo probó en
  su Samsung Galaxy (modelo desconocido) y «se ven muy bien»; fotogramas no medidos
  (`specs/004-dados-3d/research.md` §8). Todas las tareas cerradas.
- **F007 (Estilo de fantasía heroica): terminada y publicada.** Pull request #8 fusionado el
  2026-11-18 (9482acb); CI en verde; sitio publicado comprobado en los dos modos; el usuario lo
  probó en su móvil y «va muy bien» (T020). Se hizo antes de F004 por decisión del usuario. Rama
  `005-estilo-fantasia`, `specs/005-estilo-fantasia/`. Elegido sobre tres maquetas: «A con modo
  noche B» (pergamino y tinta; noche de taberna). Aclarado: mismas letras en los dos modos; un solo
  botón ☀/☾ que la primera vez sigue al dispositivo; mesa de dados de cuero granate (normal) y
  madera (noche). Letras Cinzel y EB Garamond (Fontsource 5.3.0, OFL) descargadas con permiso del
  usuario y comprobadas por SHA-256. **Hallazgo**: la aplicación aún no es instalable ni funciona
  sin conexión (no hay trabajador de servicio); SC-004 de F007 se ajustó a «sin peticiones
  externas». **Implementado (2026-11-18)**: T001–T017 hechas. Letras en `wwwroot/fonts/` (no en
  `lib/`, que vigila la prueba de F003 de no descargar el 3D); colores solo en variables de dos
  modos; script en el `<head>` de `index.html` que aplica el modo antes de pintar; botón
  `ThemeToggle`; mesa de cuero o madera solo con CSS. En el análisis se descartó la clase
  `ThemePreference` (nadie la usaría; constitución III). Al verlo en el móvil se cambió la letra de
  los nombres de habilidades, conjuntos y estilos a Garamond: en Cinzel (todo mayúsculas) los
  nombres largos se partían mal. Descarga inicial +3,7 %. Las pruebas de navegador nuevas no se
  vieron fallar antes de implementar (sí las unitarias y las de bUnit). **Revisión independiente
  (T018)**: corregido que el foco no se veía en la barra (granate sobre granate; ahora dorado), que
  los dados extra rojos casi desaparecían sobre el cuero (ahora dorados; la prueba lee los colores
  de `dice3d.js`), que el botón podía romper la página sin el script del modo, y ampliada la
  prueba de colores sueltos a todas las funciones y nombres de color de CSS. **Sin corregir**
  (menor): las pestañas no se avisan del cambio de modo; las demás lo toman al recargar.
  Pruebas: 556 unitarias y 27 de navegador.
- **F013 (Aplicación instalable y sin conexión)**: antes «pendiente sin funcionalidad asignada»
  (hallazgo de F007; lo piden `PRODUCTO.md` A1 y A2). Numerada F013 y puesta antes de F010, F011 y
  F012 por el usuario el 2026-11-26. Rama `011-instalable-sin-conexion`,
  `specs/011-instalable-sin-conexion/`. **Aclarado con el usuario**: aviso «Hay una versión nueva» con
  botón «Actualizar» (sin pulsarlo, la versión nueva entra al cerrar y volver a abrir); botón
  «Instalar» propio en el inicio y nota de iPhone («Compartir → Añadir a pantalla de inicio»); la
  copia sin conexión guarda todo, también los dados 3D y los sonidos (unos 15 MB en el dispositivo,
  unos 5 MB de descarga comprimida, en segundo plano); icono propio dibujado con código (d20 dorado
  sobre granate, `tools/Icons/New-AppIcons.ps1`). **Implementado (2026-11-26)**, sin paquetes nuevos:
  trabajador de servicio de la plantilla de Blazor (`ServiceWorkerAssetsManifest`) con la ruta base
  sacada del ámbito, solo GET del propio sitio (la API de F006 y Entra, de otro origen, no pasan por
  él) y una copia por versión; `js/pwa.js` registra el trabajador cuando la aplicación ya se ve,
  avisa de versiones nuevas y guarda el aviso de instalar; componentes `UpdateNotice` (en la barra) e
  `InstallPrompt` (en el inicio); «Iniciar sesión» sin conexión avisa en lugar de ir a una página de
  error. La reescritura de la ruta base pasó de `pages.yml` a `tools/pages/apply-base-path.sh`, que
  además recalcula el resumen de `index.html` (si no, el trabajador rechazaría la copia). **Pruebas**:
  archivos de la PWA (xUnit), avisos (bUnit) y 5 de navegador contra el **sitio publicado** con su
  ruta base, sin conexión, en un servidor de prueba propio (`HttpListener`); trabajo nuevo de CI
  `published`. Las 5 se vieron fallar con la versión de `main` y pasar con esta. Lo que se descarga
  antes de verse la aplicación crece un 0,04 % (`pwa.js`, 1,6 KB comprimido). **Revisión
  independiente**: sin hallazgos graves; corregido, con prueba: la vuelta del inicio de sesión traía de
  la red el `index.html` de una versión nueva bajo el trabajador viejo y mezclaba versiones (ahora
  `authentication/…` carga la aplicación guardada y nada de la sesión se guarda; se cambió FR-005); el
  registro tras `load` competía con la descarga de Blazor; una suscripción se quedaba viva si el
  componente se quitaba pronto; «Actualizar» sin versión esperando no hacía nada (ahora recarga); el
  puerto del servidor de prueba podía estar ocupado; dos esperas de las pruebas de navegador no
  esperaban (una promesa cuenta como «cierto» al instante). **Sin corregir** (menor): la nota de
  iPhone no se puede cerrar; el aviso «sin conexión» de la cabecera no se ha visto a 390 px (en el
  sitio de prueba no hay cuenta configurada); en Android, si la aplicación instalada se queda abierta
  en segundo plano, la versión nueva tarda en entrar hasta que se pulsa «Actualizar» o se cierra.
  **Hecha (2026-12-23)**: el usuario confirma que sus pruebas en el móvil fueron bien (T016).
  **Nota para Android (2026-12-20)**: el usuario no vio «Instalar» en su móvil. La web publicada es
  instalable (comprobado con Chromium), pero el navegador no siempre lanza el aviso del que depende el
  botón. Ahora, en Android y sin ese aviso, el inicio explica cómo instalar desde el menú (FR-010).
  Además, «Instalar» tiene ya el aspecto de los demás botones principales (salía gris). Límite conocido: con
  la aplicación ya instalada, la nota puede salir al abrir la web en el navegador.

- **F008 (Dados personalizables y sonido)**, pedida por el usuario el 2026-11-18. Rama
  `006-dados-personalizables`, `specs/006-dados-personalizables/`. Aclarado con el usuario sobre un
  prototipo 3D: 11 materiales (los 8 del prototipo más madera, piedra y cristal), un aspecto para
  todos los dados, aura en los dados extra, sonido activado al empezar, efecto al penetrar
  («explotar») con explosión por defecto, fuego, sangre o ninguno. **Implementado (2026-11-18)**:
  aristas redondeadas sin cambiar la física (las caras quedan en los planos del poliedro);
  materiales, texturas y sonidos generados con código, sin descargas; panel «Aspecto de los
  dados» con vista previa; historial versión 3 con el aspecto; `BoardDie.Parent` para lanzar el
  efecto en el dado que penetró; toda la preparación de la tirada cuenta para los 4 s. Sin 3D la
  descarga crece un 0,25 % (SC-005 se ajustó de «no crece» a «menos de un 1 %»). Las pruebas de
  navegador se vieron fallar antes de implementar, salvo la de calidad baja (se hizo con los
  materiales). **Sin comprobar a ojo**: los efectos en movimiento (el panel del navegador no deja
  capturarlos); los verá el usuario. **Revisión independiente (T021)**, con prueba para cada
  corrección: el panel podía deshacer un instante la elección mientras la página guardaba (y
  perderla al pulsar rápido); un golpe sonaba varias veces (una por esquina y dos por choque entre
  dados); los sonidos seguían al cortar la tirada (ahora cada tirada tiene su salida de audio, que se
  apaga, con compresor); un d100 que penetra daba dos efectos; la vista previa podía quedar viva si
  se cerraba el panel mientras cargaba; el audio se activaba aunque el sonido estuviera apagado;
  el aura no destacaba en dados dorados (ahora es azul en esos); los números reflejaban el
  entorno con calidad baja; la caché de texturas no tenía tope; `shownEffects` dice ahora si el
  efecto llegó a verse. La animación máxima baja de 3,6 a 3,3 s: con lo que hace la página antes y
  después, una tirada llegó a 4,007 s. Fusionada (pull request #10). **Sonido grabado (2026-11-19)**:
  el usuario la probó en su móvil y dijo que los sonidos eran «demasiado cutres». Con su permiso se
  descargaron grabaciones CC0 (Kenney: Impact Sounds y Casino Audio; OpenGameArt: explosión,
  fuego y sangre), 38 archivos y 326 KB en `wwwroot/sounds/` con su README de licencias. Cada
  material tiene sus golpes (research §3) y solo se descargan al tirar con sonido. **Sin comprobar
  de oído**: Claude no puede escuchar; lo comprueba el usuario (T027). Ojo: los de piedra
  (`impactMining`) duran casi 1 s; si suenan largos, cambiarlos. **Revisión independiente**, con prueba para cada
  corrección: la tirada esperaba hasta 0,8 s a la descarga (podía pasar de 4 s; ahora no espera); con
  calidad baja la penetración no sonaba; lo que fallaba al descargar no se volvía a pedir; los últimos
  golpes se cortaban de golpe al acabar. Queda por comprobar en el móvil del usuario: si su navegador
  decodifica `.ogg` (los iPhone antiguos no). El usuario dijo que «no es del todo realista»: los dados giraban poco
  (el d4, 0,9 vueltas de campana; ahora entre 2,4 y 3,2, saliendo rodando) y el sonido apenas cambiaba con
  la fuerza (ahora el volumen varía unas 25 veces, los golpes flojos suenan apagados y el compresor
  ya no los iguala); research §3 y §3 bis. Pull request #11 fusionado el 2026-11-19 con la CI en
  verde. **Hecha (2026-12-23)**: el usuario confirma que sus pruebas en el móvil fueron bien (T023 y T027).
- **Forma de trabajar (2026-11-19)**: el usuario pidió más autonomía: el agente decide dentro de
  cada fase o tarea y le pregunta solo al terminarla. Siguen necesitando su permiso las descargas,
  las dependencias nuevas, ampliar el alcance, cambiar `CLAUDE.md` y crear recursos en Azure.
- **F004 (Fichas de PJ)**, empezada el 2026-11-19. Rama `007-fichas-pj`, `specs/007-fichas-pj/`.
  Aclaraciones decididas por el agente (el usuario puede cambiarlas): siete características (las
  seis de `PRODUCTO.md` B3 más Aspecto, que ya usaba la aplicación); raza, clase y alineamiento en
  texto libre (no hay listas en los datos y no se inventan); la versión 1 del formato es la del
  borrador B3 y la 2 añade Aspecto; «sin conexión» se comprueba como en F007 (ninguna petición fuera
  del sitio; el trabajador de servicio sigue pendiente); al importar una ficha que ya existe se
  pregunta si sustituirla o añadirla como copia. Guardado en IndexedDB con un módulo propio
  (`wwwroot/js/characters.js`), sin paquetes, como pide B1. **Implementado**: T001–T015; páginas
  `/fichas` y `/fichas/{id}`. Pruebas del dominio y de las páginas vistas fallar antes del código
  (las del servicio `PlayerCharacters` se compilaron junto con él). La migración 1 → 2 apenas hace
  nada: una característica que falta ya se lee vacía; la prueba que obliga al paso de migración es
  la de valores `null`. Los rangos de las características y de su fracción quedan pendientes de
  verificar con el MJ en F005. Ojo: en una pasada completa con las pruebas de navegador a la vez
  fallaron dos pruebas bUnit de los dados 3D que dependen del tiempo
  (`The_History_Does_Not_Show_The_Result_Before_The_Dice_Stop__FR005` y
  `Turning_3D_Off_And_On_Before_The_First_Load_Ends_Still_Starts_The_New_Board__FR011`); solas y
  sin navegador pasan siempre (5 de 5). **Revisión independiente (T017)**, con prueba para cada
  corrección:
  - con dos pestañas, importar podía sustituir sin preguntar una ficha que la otra acababa de
    añadir; ahora se relee lo guardado al abrir cada página, al leer el archivo y al escribir, e
    importar sin elegir «Sustituir» nunca sustituye;
  - guardar una ficha borrada en otra pestaña la resucitaba; ahora se avisa;
  - un doble clic en «Guardar» podía crear dos fichas; el identificador se crea al abrir la ficha
    nueva y los botones se desactivan mientras guardan;
  - «Exportar» y «Duplicar» usaban lo guardado y no lo que se ve; ahora exporta lo de la pantalla y
    duplicar guarda antes;
  - si el navegador no dejaba leer IndexedDB parecía «no hay fichas»; ahora se avisa de que no se
    pudieron leer y no se escribe nada;
  - `characters.js` vuelve a abrir la base si el navegador cierra la conexión;
  - un número no entero (1.5) se perdía sin aviso; ahora impide guardar con un mensaje;
  - habilidades repetidas en un archivo se cambiaban o quitaban a la vez; ahora van por posición;
  - los mensajes al importar hablan del archivo, no de «los datos guardados»; un fallo al exportar
    se avisa;
  - botones y campos de cada habilidad dicen de cuál son (lector de pantalla); el foco va al aviso de
    borrar y al de importar (a «Añadirla como copia», la opción segura);
  - características en columnas más anchas.
  Las pruebas nuevas de la revisión se escribieron antes de corregir, pero las del servicio solo se
  vieron fallar al compilar (cambiaba su interfaz). Pruebas: 297 de dominio, 253 bUnit, 143 del
  importador y 52 de navegador, en verde. Pull request #12 fusionado el 2026-11-19 con la CI en
  verde (T018). **Hecha (2026-12-23)**: el usuario confirma que sus pruebas en el móvil fueron bien (T019).
- **F005 cambiada (2026-11-20)**: el usuario aclaró que los PC solo sirven al crear el personaje; salen
  de F005 y van a una futura creación de PJ (F010, sin orden). F005 queda en maestría calculada y
  tiradas de habilidad desde la ficha. La publicación tras fusionar el #12 falló por una prueba de
  navegador (la aplicación tardó más de 5 s en arrancar tras recargar en la CI); se relanzó y la
  prueba ahora espera a que la aplicación pinte.
- **F005 implementada (2026-11-20)**, rama `008-fichas-reglas`. Reglas leídas en el MJ del usuario (PDF
  local): maestría = característica (media a la baja si son varias) + mejoras (dado de maestría + Dado
  de Honor), tope 125 % (p. 100–101 y 307); niveles (p. 100); prueba d100 con 01–05 y 98–00
  automáticos (Glosario, p. 356). El Dado de Honor lo elige el jugador (Tabla 5C, p. 85, sin copiar).
  La maestría de F004 queda como «maestría escrita» y manda hasta que se borre. Formato de fichas
  versión 3. `RollHistoryUpdate` sale de `Dice.razor` para guardar también las pruebas de habilidad.
  Decidido el 2026-11-20: la fracción de la característica no cuenta para la maestría (lo confirmó el
  usuario); las casillas «1» de la Tabla 5C (igual en el PHB, p. 85) son un Dado de Honor fijo de 1
  (interpretación del agente). Para leer páginas del PDF como imagen se usa un script local con
  el motor PDF de Windows (sin instalar nada). **Revisión independiente (T011)**, con prueba para
  cada corrección: un modificador enorme rompía la página (ahora de −1000 a 1000, con aviso); uno no
  válido se convertía en 0 sin avisar (ahora bloquea «Tirar»); el resultado dice siempre el
  modificador y una ayuda explica que se suma a la tirada (positivo, más difícil; MJ p. 356); las
  mejoras tiradas se perdían al salir sin guardar (ahora se pregunta antes de salir con cambios);
  con maestría escrita las mejoras no contaban sin decirlo (ahora se desactivan con aviso) y la
  escrita no tenía tope (ahora 125 %); una mejora nula en un archivo rompía el editor (ahora el
  archivo se rechaza); los resultados de una ficha seguían al abrir otra; doble toque en «Tirar»;
  límites 06 y 97 probados; región viva para el resultado. Los dados de maestría «5», «3» y
  «2» de algunas habilidades ya están como dudas: hasta resolverlas, sus mejoras se apuntan a mano.
  Pull request #13 fusionado el 2026-11-20 y publicado. **Hecha (2026-12-23)**: el usuario confirma que sus pruebas en el móvil fueron bien (T013).
- **F009 (Grimorio)**, pedida por el usuario el 2026-11-19: conjuros de clérigo y de mago y reglas de
  grimorios y transcripción, desde el MJ en castellano y en inglés, las erratas y la SSG. Va después
  de F005; el agente la colocó antes de F006 (el usuario solo dijo «después de F005»). Rama
  `009-grimorio`, `specs/009-grimorio/`. El usuario pidió (2026-11-20) que el agente lea los
  conjuros del manual y los cargue él, por tandas publicables; si no se pueden copiar las
  descripciones, el usuario dará un documento con las suyas. Mientras, cada conjuro lleva un resumen
  propio del agente. **Cómo se hace**: los manuales están en PDF en la carpeta del usuario (ver
  memoria); `pdftotext` (mingw64) saca el texto con OCR sucio, así que cada conjuro se coteja con la
  imagen de su página, renderizada con un script local que usa el motor PDF de Windows. Los datos y
  resúmenes van a una hoja nueva, `Hackconjuros.xlsx`, junto a la de habilidades (no se toca la del
  usuario), creada con un programa de un solo uso en el scratchpad (ClosedXML de la caché local,
  sin descargas); `DataImport conjuros` la convierte en `data/spells.json`. **Tanda 1 (2026-11-20)**:
  67 conjuros de mago de nivel 1 (MJ p. 175–187) y 20 de clérigo de nivel 1 (p. 253–256),
  comprobados contra la lista alfabética del Apéndice A, y 7 reglas (libros de conjuros, memorizar,
  cómo se consiguen, probabilidad de aprender, límites por Inteligencia, transcribir con escribir,
  conjuros de clérigo). Erratas oficiales y en castellano revisadas: nada que cambie la tanda. Los
  de clérigo también tienen escuela en el MJ («a efectos de referencia»), así que se filtra por
  escuela en las dos clases. Cuatro tiempos de lanzamiento salen sin unidad en el MJ («1»: alterar
  fuegos normales, hacer amigos, reflexión de la mirada y saltar) y se dejan como están (pendiente
  de cotejar con el PHB en inglés). Las escuelas compuestas del MJ («Encantamiento/Hechizo»,
  «Ilusión/Fantasma», «Conjuración/Convocación», p. 124) cuentan como una; las parejas sin
  escuela compuesta (Alteración/Ilusión de armadura fantasma, Alteración – Evocación de orbe
  cromático) se toman como dos escuelas (interpretación del agente). Ceremonia sale como
  «Invocación», tal cual. **Revisión independiente** (tanda 1): cotejó 59 conjuros y las 7 reglas
  con las páginas sin encontrar errores de datos; se corrigió el «Sí (sin nombre propio)» de hacer
  amigos de clérigo (ahora `reversible` aparte del nombre), las escuelas compuestas partidas, el
  dato «reversible» pendiente que no se veía, la versión del formato sin comprobar al cargar, la
  clase de la dirección con mayúsculas, tres matices de resumen (armadura, piedra mágica, luz de
  clérigo) y pruebas más estrictas. **Falta**: revisión independiente, pull
  request y las tandas siguientes (nivel 2 en adelante, trucos y SSG). Tanda 1 fusionada (pull
  request #14) el 2026-11-20; desde entonces el agente fusiona solo, con la revisión hecha y la CI en
  verde (lo pidió el usuario). **Tanda 2 (2026-11-20)**: 61 conjuros de mago de nivel 2 (MJ p. 187–198)
  y 23 de clérigo (p. 257–260), 171 en total. Las erratas en inglés cambian cuatro: rigor mortis
  (afecta a todo lo que tenga cuerpo y músculos), rito menor (vale mientras el cuerpo no esté muy
  descompuesto, no solo una hora), puño atronador GpC (la llama se apaga, no se aniquila) y reparar
  (arregla daño de pifias, sin devolver puntos de golpe a la armadura); se citan las dos fuentes.
  Nombres distintos entre la lista del Apéndice A y la cabecera (nube de bruma/nube brumosa, aura
  de silencio/zona de silencio): se usa la cabecera. Reversibles sin nombre (luz continua): «Sí». **Revisión de la tanda 2**: cotejó los 84 contra las
  páginas sin errores de cabecera; se corrigieron seis matices de resumen. **Pendiente (T016)**: las
  dudas de conjuros aún no llegan a `docs/dudas.md` (constitución II); hace falta una pestaña
  «Dudas» en la hoja de conjuros y que el importador la lleve a la lista de dudas. Tanda 2 fusionada
  (pull request #15) y publicada. **Tanda 3 (2026-11-20)**: nivel 3, 54 de mago (MJ p. 198–207) y 25
  de clérigo (p. 260–264), 250 en total. Errata aplicada a paralización (alcance 10' por nivel y área
  de 20' × 20', según las erratas en castellano y en inglés). Decisiones: fuerza espectral aparece
  dos veces en el MJ (p. 201 y 203) y se carga una vez; el sermón motivador de clérigo remite a un
  conjuro de mago «del mismo nombre» que en el MJ es discurso motivador (M4), y se resume con ese
  texto; los conjuros de clérigo que remiten a uno de mago llevan su propia cabecera y un resumen
  breve. Estas dudas irán a la pestaña «Dudas» de T016. **Revisión de la tanda 3**: sin conjuros de
  más ni de menos; se corrigieron la escuela de viento fantasma, el área de fuerza espectral (la de
  la p. 201), el inverso sin nombre de luz continua de clérigo («Sí») y cuatro matices de resumen.
  Tanda 3 fusionada (pull request #16) y publicada. **Tanda 4 (2026-11-20)**: nivel 4, 57 de mago
  (MJ p. 207–218) y 18 de clérigo (p. 264–267), 325 en total. Decisiones: el alcance de enervación
  dice «10 asaltos por nivel» en el MJ y se deja así, señalado en el resumen; bajar las aguas y toque
  de muerte de clérigo remiten a conjuros de mago de nivel 6 y 5, y se resumen con ese texto.
  Revisión de la tanda 4: sin errores de cabecera; seis matices de resumen corregidos. Fusionada
  (pull request #18). **Tanda 5 (2026-11-23)**: nivel 5, 47 de mago (MJ p. 218–226) y 18 de clérigo
  (p. 268–271), 390 en total. Errata aplicada: visión falsa es también de ilusión/fantasma (erratas
  en inglés, PHB p. 222). Decisión: donde la cabecera del MJ pone solo un número como tiempo de
  lanzamiento («5», «8»), se entiende «segmentos», como en el resto de conjuros de ese nivel.
  Revisión de la tanda 5: sin conjuros de más ni de menos ni errores de cabecera; siete matices de
  resumen corregidos. Fusionada (pull request #19). **Tanda 6 (2026-11-23)**: nivel 6, 48 de mago
  (MJ p. 226–236) y 13 de clérigo (p. 271–273), 451 en total. Decisiones: conjuro de muerte tiene en
  blanco en el MJ los componentes y el tiempo de lanzamiento, que quedan pendientes de verificar; en
  panacea se añade, según las aclaraciones de las erratas en inglés, que solo quita rasgos y
  defectos adquiridos tras crear el personaje; la «esfera» que traen algunas cabeceras de clérigo
  (prohibición: Protección) no se recoge aparte, como en las tandas anteriores. Revisión de la tanda
  6: sin conjuros de más ni de menos ni errores de cabecera; seis matices de resumen corregidos.
  Pendiente para la lista de dudas (T016): la errata inglesa de reanimación menor (PHB p. 262)
  sobre qué rasgos y defectos quita panacea. Fusionada (pull request #20). **Tanda 7 (2026-11-23)**:
  nivel 7, 33 de mago (MJ p. 236–243) y 14 de clérigo (p. 273–276); con ella están todos los
  conjuros de clérigo. 498 en total. Errata aplicada: rangos de la tabla de cabrear deidad (erratas
  en castellano, p. 236). Revisión de la tanda 7: sin errores de cabecera; ocho matices de resumen
  corregidos. Fusionada (pull request #21). **Tanda 8 (2026-11-23)**: niveles 8 y 9 de mago, 25 y 25
  (MJ p. 243–252); con ella están todos los conjuros con nivel. 548 en total. Decisiones: llamas
  demoníacas no trae escuela en el MJ y queda pendiente de verificar; bola de fuego: invierno nuclear
  se carga con la nota del MJ de que se retiró en la cuarta edición. Revisión de la tanda 8: un error
  de cabecera (alcance de llamas demoníacas) y siete matices de resumen corregidos. Fusionada (pull
  request #22). **Trucos (2026-11-23)**: los 109 trucos de mago (nivel 0, MJ p. 165–175) y una regla
  nueva, «Trucos», con la introducción de la p. 165; 657 conjuros y 8 reglas en total. Criterios: el
  alcance es 1' y los componentes V, S por la regla general salvo que la cabecera o el texto digan
  otra cosa; la duración y la salvación se toman de la cabecera o, si no la tiene, de un dato
  explícito del texto, y si no, quedan en blanco; el resumen empieza por la categoría del truco.
  El truco «atar» coincide en nombre con el conjuro de mago de nivel 2 y se carga como «Atar
  (truco)». Para la lista de dudas (T016): la lista del Apéndice A (p. 159) nombra un truco
  «presente» que no tiene descripción, y no incluye «marchitar», que sí la tiene. **T016
  (2026-11-23)**: dudas de los conjuros (FR-009, añadido a la spec). `Hackconjuros.xlsx` tiene una
  pestaña «Dudas» opcional (conjuro, clase, fuente, duda, decisión provisional); `DataImport
  conjuros` las guarda en `spells.json` y genera `docs/dudas-conjuros.md` (falla si una duda nombra
  un conjuro que no existe). La página Dudas las muestra en su sección «Conjuros» con enlace a cada
  ficha, y la ficha del conjuro avisa. `docs/dudas.md` remite al nuevo listado. Van cargadas las 24
  dudas de las tandas 2 a 8 y de los trucos. Se hizo aparte del modelo de dudas de habilidades
  (`SpellDoubt`, sin tocar `ElementKind`) para no mezclar las dos importaciones. **SSG, tanda 1
  (2026-11-24)**: el PDF de la Spellslinger's Guide es un escaneo sin texto; con permiso del usuario
  se instaló Tesseract (OCR, fuera del repositorio) y se leyó el Apéndice A (SSG p. 89–127): 235
  conjuros de mago, todos nuevos. Esta tanda carga los niveles 1 a 3 (31, 33 y 29; 750 conjuros en
  total). Las cabeceras salen del OCR; la tipografía dibuja el «1» como una «I», error que se
  corrige solo, y las cabeceras dudosas se cotejaron con recortes de la imagen de la página. Nombres
  traducidos por el agente con el original inglés entre paréntesis (como las habilidades de libros
  en inglés); las versiones de mago de conjuros de clérigo del MJ (piedra mágica, quitar el miedo,
  resistir el frío, resistir el fuego, detectar hechizo, encontrar trampas) llevan el nombre del
  MJ. «Exterminate» se traduce «exterminar plagas» para no confundirlo con el truco. Las dos
  decisiones van a la pestaña «Dudas». La etiqueta del libro ([Vengeance], [Wild]) se cuenta en el
  resumen («Conjuro de venganza», «Magia salvaje»). Revisión de la tanda 1: sin errores de cabecera;
  cuatro resúmenes y varios matices corregidos. Fusionada (pull request #25). **SSG, tanda 2
  (2026-11-24)**: niveles 4 a 9 (28, 27, 22, 25, 18 y 22), con lo que acaba T014: 235 conjuros de la
  SSG y 892 en total. El OCR juntó las cabeceras de «Wizard's Oracle» y «Zombie Double» (p. 126),
  separadas a mano y cotejadas con la imagen. Versiones de mago con nombre del MJ: detectar
  mentiras, detectar segundas, encontrar el camino, dañar (Harm, la inversa de panacea), y las de
  druida caparazón antianimal y muro de espinas (Apéndice D del MJ). Dos revisiones independientes en
  paralelo (niveles 4–6 y 7–9): sin errores de cabecera; doce resúmenes corregidos (daños que
  faltaban, la salvación de robar encantamiento, la ola de muerte) y matices. El Apéndice C de la
  SSG pone buscar teletransportador en el nivel 9; se sigue la cabecera del Apéndice A (nivel 8).
  Queda de F009 solo T015 (opcional).
- **F009, T015: descripciones del documento del usuario (2026-12-01)**, rama
  `015-descripciones-conjuros`. El usuario dio un documento (Markdown y PDF, fuera del repositorio)
  con las descripciones de los conjuros de mago y los trucos. Se cotejó con el MJ y **es el texto del
  manual** (copia del OCR, con erratas corregidas). Se le explicó que el repositorio y la web son
  públicos, que el texto tiene derechos de autor y que lo que se sube queda en el historial; también
  la opción de guardarlo hasta tener la base de datos con inicio de sesión de F006. **Decidió
  publicarlo ya, en abierto** («es una editorial extranjera con poca presencia en España y es solo
  para mi mesa de juego»). Por eso la constitución pasa a 1.1.0, con una excepción al principio I
  acotada a ese documento (FR-010).
  - **Hoja**: columna N de «Conjuros», «Descripción (documento del usuario)», con el Markdown del
    documento. Hay copia de la hoja anterior junto a ella, con la fecha 2026-12-01. El importador la
    lee si tiene esa cabecera; si la columna N tiene otra, falla.
  - **Ficha**: título «Descripción» y la nota de que viene del documento del usuario (quitada en F027, 2026-12-24). Sin descripción,
    título «Resumen del autor» con el resumen de siempre. El texto se muestra como texto, sin HTML:
    líneas, listas con guion, tablas con barras (con desplazamiento propio en el móvil) y cursivas o
    negritas con asteriscos (`SpellDescription` en el dominio).
  - **Resultado**: 522 conjuros con descripción (todos de mago del MJ: trucos y niveles 1 a 9) y 370
    con «Resumen del autor»: 131 de clérigo, 235 de mago de la SSG y 4 de mago del MJ.
  - **Dudas nuevas** (pestaña «Dudas», 35 en total): el documento junta el principio de
    confinamiento con el final de conjuro de muerte (MJ p. 227–228) y le faltan conjurar animales y
    conjuro activado por el calor; esos cuatro siguen con el resumen del autor. Cinco nombres del
    documento distintos del MJ, emparejados por nivel y página: primar (prime), bola de fuego
    salarina (saltarina), nube de puños aporeantes (aporreantes), virotes ácido de Munz (virote) y
    muerte aferrante de Fawilgar (Fawlgar). Fuerza espectral viene dos veces, como en el MJ; se usa
    la de la p. 201, como la cabecera. Dos cabeceras repetidas y vacías del documento (protección
    contra proyectiles normales, sugestión de masas) no cuentan: la segunda trae el texto.
  - **Cómo se emparejó**: con un programa de un solo uso fuera del repositorio, por nivel y nombre
    sin acentos ni mayúsculas («2-Delusión», «Atar (truco)»). Se buscaron descripciones cortadas o con
    cabeceras de otro conjuro dentro y no salió ninguna más.
  - `data/spells.json` pasa de unos 0,76 MB a unos 1,36 MB (va incrustado en la aplicación).
  - **Si el usuario cambia de opinión**: basta vaciar la columna N y volver a importar. El texto
    seguiría en el historial de git.
- **F006, cuentas y datos en la nube (2026-11-24)**: rama `010-cuentas-sincronizacion`, spec en
  `specs/010-cuentas-sincronizacion/`. El usuario decidió:
  - se entra con cuenta de Microsoft o de Google;
  - solo pueden entrar las personas que invite el administrador;
  - aprobó las dependencias nuevas: MSAL, Azure Functions, Cosmos DB e IdentityModel.

  Plan, con las condiciones gratuitas comprobadas ese día en la documentación oficial:
  - inicio de sesión con Entra External ID (50000 personas activas al mes gratis);
  - API en funciones gestionadas de Static Web Apps Free;
  - datos en Cosmos DB con el nivel gratuito (1000 RU/s y 25 GB);
  - la interfaz sigue en GitHub Pages, para no perder los datos del dispositivo al cambiar de origen.

  Hecho el código entero:
  - dominio `Sync/` (fusión por documento; gana el más reciente y, en empate, la nube);
  - proyecto `HackMaster.Api` con tests de integración contra el emulador de Cosmos DB en Docker;
  - claves del dispositivo por cuenta (el modo de pantalla sigue siendo del dispositivo);
  - `AccountSync`, con cola de pendientes, conflictos y primera sesión;
  - pantallas «Mi cuenta» e «Invitaciones»;
  - Bicep en `infra/` y `azure.yml`, que no hace nada hasta que exista la cuenta de Azure.

  Sin la configuración de `wwwroot/appsettings.json` la aplicación es la de siempre.

  **Falta, con el usuario** (hecho el 2026-12-23; ver «Dónde estamos»):
  - T004: probar en una Static Web App real que pasan el token y CORS (`Authorization` no pasa;
    ahora va en `X-HackMaster-Token`);
  - T040: la preparación única de quickstart.md, con el presupuesto primero;
  - T041: la comprobación a mano.

  **Preparación (T040), 2026-11-29 a 2026-12-14**: el usuario hizo en el portal el inquilino
  externo, los registros «HackMaster API», «HackMaster Web» y «HackMaster MSA», el cliente de Google
  y el flujo `registro-inicio` con correo, Google y cuenta Microsoft. A petición del usuario, Claude
  hizo en el navegador integrado el registro «HackMaster GitHub» en el directorio «jose luis», con
  la credencial federada y el rol Colaborador, y puso las variables del repositorio. El usuario puso
  el secreto `BUDGET_EMAIL`. **Hallazgos**:
  - GitHub usa ya el sujeto OIDC con identificadores fijos (`repo:JoseYepes@44163932/…`).
  - El 2026-12-10 salieron dos avisos de seguridad de .NET que rompían la compilación con
    `-warnaserror`; se actualizó a 10.0.16 (PR #31).
  - `westeurope` no acepta clientes nuevos, y es la única región europea con API gestionada en
    Static Web Apps. **Decidió el usuario (2026-12-14)**: datos en Europa. Cosmos DB va a
    `northeurope` (Irlanda) y la API a `eastus2`; se cambió la política de privacidad.
  - El despliegue creó la Static Web App `hackmaster-api` en `eastus2`, pero Cosmos DB falló en
    `northeurope` por falta de capacidad («high demand»). Con permiso del usuario, Claude borró la
    cuenta rota, que ocupaba el nivel gratuito. Los datos pasan a `swedencentral` (Suecia), también
    en la UE, y se volvió a cambiar la política de privacidad.

  - Con Cosmos DB ya creado en `swedencentral`, la subida de la API seguía fallando con «Failed to
    deploy the Azure Functions», sin más detalle. Con una API mínima de diagnóstico
    (`tools/ApiMinima` y el flujo manual `prueba-api-minima.yml`, PR #34 a #36) se descartó nuestro
    código, la versión de .NET (falla con 9 y con 10) y la forma de subirla (falla precompilada y
    compilada por Azure). Al quitar a mano los ajustes de la Static Web App, la API mínima se
    desplegó y respondió. Causa probable: el ajuste `ADMIN_ACCOUNT_IDS` vacío. Ahora no se envía
    mientras esté vacío (PR #37), y el despliegue real terminó bien: la API está en
    `https://wonderful-desert-05f0bee0f.6.azurestaticapps.net`. Después se borraron la API mínima
    y su flujo, que ya no hacían falta.
  - `src/HackMaster.Web/wwwroot/appsettings.json` ya tiene la autoridad (sin `/v2.0`, como en los
    ejemplos de Microsoft), el cliente de «HackMaster Web», el ámbito `data` y la dirección de la
    API. En Entra se comprobó que «HackMaster Web» tiene las redirecciones de Pages y `localhost`,
    y el permiso `data` concedido, y que «Hackmaster Api» (así se llama en Entra) emite tokens de
    la versión 2 con la notificación `email`. Falta el paso 8 de quickstart.md (entrar y poner el
    identificador en `ADMIN_ACCOUNT_IDS`) y la comprobación a mano (hechos; ver «Dónde estamos»).
  - Al entrar por primera vez (2026-12-15), el inicio de sesión funcionó pero `api/me` respondía
    401 con un token válido (emisor, audiencia, `scp` y `email` correctos). La Static Web App
    sustituye la cabecera `Authorization` antes de llegar a la función; es lo que debía comprobar
    T004. El token va ahora en la cabecera propia `X-HackMaster-Token`.
  - Paso 13 hecho (2026-12-20): `ADMIN_ACCOUNT_IDS` guardado y desplegado; el usuario entra como
    administrador y ve «Invitaciones». Un despliegue de la API falló tres veces seguidas con
    «Failed to deploy the Azure Functions» y salió bien al reintentarlo sin cambios: si vuelve a
    pasar, reintentar antes de buscar la causa.
  - Comprobación a mano (2026-12-22): la ficha cambiada sin conexión en el móvil llegó a la cuenta
    y al ordenador, pero las listas de fichas y conjuntos no se actualizaban al terminar de
    conectar; solo se veían al volver a entrar en la página. Ahora se vuelven a leer cuando cambia
    la sesión o llegan datos (`AccountDataRefresh`). Los editores no se refrescan solos, para no
    pisar lo que se está escribiendo. El historial de los dados tampoco: queda pendiente.
  - El cambio hecho en el móvil sin conexión llegó a la cuenta (comprobación 2, hecha con el wifi
    apagado), pero el ordenador con la web abierta no lo veía sin recargar: los cambios solo se
    traían al abrir. Con el visto bueno del usuario se amplió FR-006 (aclaración del 2026-12-22,
    T043): también al volver a la pestaña o a la aplicación y al recuperar la conexión, como mucho
    una vez cada 10 s. Comprobado en local con la cuenta real.
  - En la web publicada el límite de 10 s no actuaba: la API real solo adelanta `serverTime`
    cuando hay datos nuevos, y el cliente miraba `LastSync` para saber si la lectura había ido bien.
    La API falsa de los tests adelantaba siempre la hora y lo ocultaba; ahora se comporta como la
    real, y el cliente cuenta las lecturas correctas.
  - Al cerrar sesión la web se quedaba en «Terminando de cerrar sesión…» (2026-12-23): MSAL, al
    salir sin cuenta indicada, vacía el almacenamiento de la sesión y se lleva el estado que
    `RemoteAuthenticatorView` busca a la vuelta. La sesión ya está cerrada en ese punto, así que la
    vuelta (`logout-callback`) lleva directamente a `authentication/logged-out`.
  - Las invitaciones se hacen una a una por correo; la API las mira en cada conexión, así que basta
    con recargar tras invitar. La comprobación 3 se hizo el mismo día con su cuenta de Gmail, invitada.

  En Azure ya existen el presupuesto, el grupo `hackmaster-rg` (en `westeurope`, solo metadatos),
  Cosmos DB y la Static Web App.
- **F014 (Política de privacidad), 2026-12-01**: rama `012-politica-privacidad`, ciclo corto en
  `specs/012-politica-privacidad/`. Motivo: Google exige URL de página principal y de privacidad para
  sacar de «Prueba» el cliente OAuth que usa Entra External ID. Página `/privacidad` y pie común con
  el enlace «Privacidad». El texto se comprobó en el código de F006: el correo no se guarda con los
  datos, solo en `invitations` (lo escribe el administrador); «Borrar mi cuenta» borra `userdata`
  pero no la invitación ni la cuenta de Entra; la copia de seguridad de Cosmos es diaria y dura 48 h;
  las fichas van en IndexedDB y lo demás en `localStorage`; sin cookies propias ni peticiones a otros
  sitios. **Hallazgo**: las direcciones internas de GitHub Pages se sirven con `404.html` y código
  404; `pages.yml` copia ahora `index.html` a `privacidad.html` para que `/privacidad` responda 200
  (choca, fácil de resolver, con el cambio de `pages.yml` de F013, PR #28). Si cambia lo que se guarda
  o dónde (por ejemplo, otro proveedor de inicio de sesión), hay que cambiar el texto y su fecha
  (`Privacy.LastUpdated`). Los proveedores (Google, Microsoft, correo) se tomaron de la preparación
  de Entra que hace el usuario; el código no los fija. **Revisión independiente**: corregido el
  texto (Entra crea la cuenta de acceso aunque no haya invitación; marcas de borrado; sesión en
  `sessionStorage`; lo que puede ver el administrador; el correo como nombre si falta el nombre),
  pruebas reforzadas con frases clave y pie con objetivo táctil de 24 px. **Hallazgo de F006 sin
  corregir** (fuera de alcance, para una tarea aparte): «Borrar mi cuenta» borra los documentos sin
  dejar marcas, así que otro dispositivo con la sesión abierta vuelve a crearlos al cambiar algo
  (`ResolveConflictAsync`), y entre el `DELETE` y el cierre de sesión el reintento de 30 s puede
  subir pendientes. La política lo avisa. Tampoco hay prueba del código 200 de `/privacidad`; cuando
  se fusione F013 (PR #28) puede ir en sus pruebas del sitio publicado. **Texto aprobado por el usuario el 2026-12-01**; fusionada en el PR #29.
- **Ideas nuevas del usuario (2026-11-20)**, apuntadas sin orden en `PRODUCTO.md`: F011, conjuntos de
  habilidades en la ficha como una habilidad más y manejar fichas con muchas habilidades (dijo que
  «deberían poder compararse»; era «comprarse», aclarado el 2026-12-26); F012, descargar la ficha en sus
  hojas de PJ en PDF (la básica y el Record Book 3.0 en castellano, en `Hojas de Pejota`), que
  necesitará una biblioteca de PDF.
- **Orden acordado (2026-11-18)**: F008 → F004 → F005 → F006. Los números son identificadores, no
  el orden: F007 y F008 se añadieron después y tomaron el siguiente número libre para no renumerar
  las demás. **F006 ampliada** a petición del usuario: cuentas propias para guardar en la nube
  fichas, historial de tiradas, configuración de dados, conjuntos y modo de pantalla; sin sesión,
  todo sigue funcionando en el dispositivo.
- Historia de F003: rama `004-dados-3d`, spec en `specs/004-dados-3d/`.
  Aclarado con el usuario: d100 como dos d10; como mucho 20 dados en pantalla; los dados 3D
  empiezan desactivados. Plan (2026-11-18): three.js 0.187.0 + cannon-es 0.20.0 copiadas en
  `wwwroot/lib/`, módulo propio `dice3d.js` que fuerza la cara del dominio, sin `IDiceRenderer`
  (constitución III). El usuario aprobó las dos dependencias (opción A, frente a hacer la física en
  C# o renunciar al 3D) y añadió la **bandeja de dados** (US4: cada clic suma un dado a la fórmula).
- **Implementación de F003 (2026-11-18)**: fases 1 a 5 y la bandeja hechas; 1 000 tiradas simuladas
  con la cara correcta y el dado plano; 17 pruebas de navegador; descarga inicial sin 3D +0,35 %.
  **Revisión independiente (T019)**: corregido que el historial mostraba el total antes de pararse
  los dados; que apagar el 3D mientras cargaba lo dejaba muerto hasta recargar; dados que acababan
  inclinados (8,5 %; ahora se asientan); la simulación cuenta para los 4 s; contexto WebGL liberado;
  «1 2» en la bandeja; versiones separadas de los formatos guardados (conjuntos 1, historial 2) para
  que una versión anterior abierta en otra pestaña no rechace los conjuntos; pruebas reforzadas.
  **Sin corregir** (menores): girar el móvil durante una tirada puede dejar algún dado fuera de
  cámara; la simulación ocupa el hilo principal (unos 0,6 s con 20 d20 en el ordenador).
  **Pendiente**: fotogramas por segundo en el móvil del usuario (T018), con la web publicada.
- Historia de F002: rama `003-creador-conjuntos-dados`,
  `specs/003-creador-conjuntos-dados/spec.md` escrita el 2026-11-18. Resuelto con el usuario: los
  dados que penetran son una opción que el jugador activa (regla del MJ, «Daño de penetración»), y
  el dado de maestría de un conjunto es la media redondeada a la baja a un dado real; un conjunto
  tiene entre 2 y 5 habilidades (según recuerda el usuario del HJ 4.05). **Tareas del usuario**:
  añadir a la pestaña "Dudas" de la hoja dos dudas: el dado de Zoólogo, Escribano y Hechicero,
  que no siguen esa regla, y Forjador de armaduras y Trovador, que tienen 6 habilidades (T028). Aclarado después (`/speckit-clarify`): los conjuntos del jugador van en la misma
  lista que los 36, sin distinguirse, y sus clases permitidas se calculan solas.
- **Plan de F002 (2026-11-18)**, detalle en `research.md`: analizador de fórmulas propio;
  `IRandom` con `Random.Shared`; `localStorage` por `IJSRuntime` sin paquetes (IndexedDB sigue en
  F004); los valores de los conjuntos del jugador se calculan al mostrarlos; una prueba recalcula
  los 36 conjuntos de `data/`. Siguiente paso: `/speckit-tasks`.
- **Calculador de conjuntos (2026-11-18)**: recalcula los 36 conjuntos de la hoja; coinciden salvo
  excepciones con nombre (`SuiteRulesMatchSheetTests`). Cerrajero coincide con la regla aunque su
  dado esté escrito a mano. **Tareas del usuario en la hoja**: (1) en la tabla de Actor, borrar
  «C86=» del principio de la fórmula de PC de «Imitar voces» (fila 85, columna C), que hoy vale 0;
  (2) Mantenimiento: sus 3 habilidades tienen dado «*» y la regla no da dado; dejarlo como en el
  manual o borrarlo. Al corregirlas, quitar sus excepciones de la prueba (falla si sobran).
- **Implementación de F002 (2026-11-18)**: fases 1 a 5 hechas y probadas en el navegador a
  390 px (tirador con penetración, historial, creador; Alquimista rehecho da 16 PC, 1403 po, 15 %
  y d8). 10 pruebas de navegador en verde. SC-004 medido: unos 3 s tirar y 4 s crear y guardar un
  conjunto, sin contar lo que tarda una persona.
- **Revisión independiente de F002 (T030, 2026-11-18)**: corregido:
  - la página de dados podía guardar antes de cargar el historial;
  - dos pestañas se borraban lo guardado: ahora se relee antes de escribir;
  - un conjunto oficial (sin clases en los datos) daba «Todas»: ahora queda pendiente;
  - no se avisaba si los conjuntos guardados no se podían leer;
  - reutilizar el nombre de un conjunto borrado podía cerrar un ciclo;
  - espacios y mensajes del analizador; `?f=` no válido sin error; azar real sin prueba; datos
    guardados con nulos.
  **Sin corregir** (menores): si una reimportación añade a la hoja un conjunto con el mismo slug
  que uno del jugador, los dos comparten dirección sin aviso.
- **Nota**: en esta sesión la app no encontraba los comandos `/speckit-…` como skills; se
  siguieron sus instrucciones leyendo `.claude/skills/*/SKILL.md`. El HJ 4.05 que tiene el usuario está escaneado: las reglas se toman de las fórmulas
  de la hoja (PC = suma − 1; precio = suma × 1,1 redondeado; dificultad = mayor + 5).
- **Decisiones del plan de F001** (detalle en `research.md`): ClosedXML para leer la hoja; JSON en
  `data/` incrustado en la aplicación; modelo y búsqueda en `Domain`; proyecto de pruebas nuevo
  `tests/HackMaster.DataImport.Tests`; Playwright dentro de `Web.Tests`; CSS propio sin librería.
- **Implementación de F001**: fases 1 a 3 hechas (T001 a T029): modelo y normalización en
  `Domain`, importador completo en `tools/DataImport`. La fase 4 (primera importación real) espera a que el
  usuario corrija el Excel, decidido el 2026-11-17: mientras, se avanza con las pantallas.
- **Fase 5 hecha (T036 a T047, 2026-11-17)**: búsqueda y filtros en `Domain` (`SkillQuery`,
  `SkillFacets`), carga de datos (`GameData`), página `/habilidades` con la consulta en la
  dirección, navegación y CSS propio. Probado con datos de prueba (`tests/HackMaster.Web.Tests/
  TestData.cs`, valores inventados solo para las pruebas); en el navegador, la página sin datos no
  desborda a 390 ni a 820 px.
- **Fase 6 hecha (T048 a T053, 2026-11-17)**: ficha `/habilidades/{slug}` con todos los campos,
  marca de pendiente junto al valor original, requisitos enlazados (`PrerequisiteView`), conjuntos
  que la incluyen y aviso de dudas (`DoubtNotice`); un `slug` inexistente muestra "Página no
  encontrada". Sin datos reales aún no se ha visto en el navegador: queda para cuando se importe
  el Excel.
- **Fase 7 hecha (T054 a T058, 2026-11-17)**: `/conjuntos` (conjuntos de habilidades y oficiales
  por separado, búsqueda por nombre en la dirección), fichas `/conjuntos/{slug}` y
  `/conjuntos/oficiales/{slug}` (dos páginas que comparten `SuiteView`) con componentes enlazados,
  `/estilos` y `/estilos/{slug}`.
- **Fase 8 hecha (T059 y T060, 2026-11-17)**: `/dudas` separa las dudas de la hoja de las
  detectadas al importar; cada una enlaza con su ficha y las generales salen como "General" sin
  enlace. T061 espera a la primera importación real (T033). 239 pruebas en verde. Siguiente:
  fase 9 (Playwright, CI y entrega), que necesita los datos reales para varias tareas.
- **Fase 9 empezada (2026-11-17)**: Playwright incorporado a `Web.Tests` (T062) con las pruebas de
  desbordamiento y de flujo de habilidades escritas (T063, T064) pero **sin ejecutar**: necesitan
  los datos reales y Chromium (unos 150 MB, pendiente de que el usuario autorice la descarga).
  Instrucciones en `tests/README.md` (T065). El trabajo de CI para estas pruebas (T066) se añade
  cuando haya datos, porque antes fallaría. `CLAUDE.md` retocado con permiso del usuario
  (T030 cerrada): quitada la frase "El importador llega con F001" y Playwright remite a
  `tests/README.md`.
- **Botones en el móvil**: la pregunta con botones del final de cada turno solo se ve en la app de
  escritorio; desde el móvil (control remoto activado el 2026-11-17) el usuario responde por texto.
- **Ensayo del importador con la hoja real (2026-11-17, sin escribir en el repositorio)**: lee las
  cuatro pestañas y falla con 15 errores, todos de datos: 11 requisitos de "Habilidades" (filas
  48, 49, 50, 117, 173, 215, 262 ×2, 278, 282, 293), 2 de "Conjuntos de habilidades" (fila 245) y
  2 dudas (filas 2 "Justa" y 3 "granjero / mercader / noble") que no coinciden con ningún
  nombre. Repetir el comando del README da la lista exacta. El 2026-11-17 se entregó al usuario
  la corrección propuesta para cada fila (T031); quedan a su criterio "Religión" (filas 278 y 293:
  ¿general o específica?) y "Trabajar la madera (Carpintería)" (fila 282).
- **Dudas generales (decidido el 2026-11-17)**: una fila con "General" en la columna A de la
  pestaña "Dudas" registra una duda sin elemento concreto; se muestra sin enlace. Sirve para la
  duda de `PRODUCTO.md` sobre los estilos de artes marciales.
- **Corrección del Excel (T032), 2026-11-17**: a petición del usuario, el agente hizo los 12
  cambios mecánicos (nombres exactos en requisitos, errata "Coserser", conjunto de primeros
  auxilios, "Justa (Jousting)", la duda de granjero / mercader / noble dividida en tres filas y las
  cuatro dudas de `PRODUCTO.md` A5, incluida la "General" de los estilos de artes marciales). Antes
  guardó una copia de seguridad junto al original (`Hackhabilidades_completo.copia-2026-11-17.xlsx`).
  Después el usuario pidió resolver con el Manual del Jugador los tres requisitos que quedaban:
  - Filas 278 ("Religión (Especifica)") y 293 ("Saber divino"): "Religión" pasa a
    `Religión (general)`. En el MJ la ficha de la habilidad general se titula "Religión" (p. 315)
    y la tabla la llama "Religión (general)"; la específica amplía la general.
  - Fila 282 ("Reparación de escudos de madera", MJ 331): "Trabajar la madera (Carpintería)" pasa a
    `Carpintería`, la habilidad del MJ (p. 322) para trabajar la madera. **Interpretación del
    agente**: el usuario puede revisarla.
- **Fallo del importador corregido (2026-11-17)**: la hoja guarda el dado de maestría como número
  con el formato `\dGeneral` (se ve "d6") y ClosedXML lo leía como fecha, lo que dejaba 337 dados
  "pendientes de verificar". Ahora se lee el número.
- **Excel recalculado (2026-11-17)**: guardar con ClosedXML borró los resultados de las fórmulas
  (no las fórmulas). Al recalcular con LibreOffice se vio que los resultados del original ya
  estaban desactualizados (495 distintos: costes, precios y dificultades de conjuntos, dados,
  libros de los componentes). El usuario aceptó la versión recalculada. Lección: **no guardar el
  Excel con ClosedXML**; si hay que editarlo, recalcular y guardar con LibreOffice y comparar.
  También se quitó la «R» del coste de Birlar: en el MJ significa «restringida a algunas clases»,
  y eso ya está en «Clases permitidas».
- **Avisos revisados con el usuario (T033, 2026-11-17)**: el importador acepta ahora «ASP»
  (Aspecto) como característica y «NA» como «no aplica» (sin marca de pendiente). Los 41 avisos que
  quedan se aceptan tal cual: 8 dados inexistentes («5», «3», «2»), 4 requisitos sin verificar y 6
  campos de granjero / mercader / noble (dudas ya registradas) y los 23 conjuntos oficiales sin
  componentes.
- **Primera importación real (2026-11-17)**: `data/*.json` y `docs/dudas.md` generados (343
  habilidades, 36 conjuntos, 23 oficiales, 5 estilos; 9 dudas de la hoja y 41 detectadas; unos 4 s).
  Ningún archivo contiene `manualText`.
- **Bloque de comprobaciones (2026-11-17)**: `DataIntegrityTests` lee `data/` y `docs/dudas.md`
  (T034, T061; se comprobó que fallan con datos estropeados). Datos: 501 KB; importación: 2,4 s y
  repetible (T035, falta el paso 3 de `quickstart.md` con el usuario). Búsqueda: 169-231 ms con
  los datos reales (T067).
- **Pruebas de navegador (2026-11-17)**: con permiso del usuario se instaló Chromium para
  Playwright (unos 700 MB en disco). Las 6 pruebas `E2E` pasan con los datos reales en unos 24 s
  (T063, T064). Se añadió el trabajo `e2e` al CI (T066), que arranca la aplicación con `dotnet run`;
  no se ha visto aún en GitHub.
- **Revisión independiente (T069, 2026-11-17)**: sin restos de texto de manual, rutas personales ni
  versiones sin fijar. Corregido: un nombre desconocido seguido de "50%+" pasaba la importación
  como condición (ahora solo "… al 51%+" lo es); la comparación de direcciones en Habilidades y
  Conjuntos fallaba con tildes o espacios (no se pudo reproducir un efecto visible; quedan dos
  pruebas de navegador de vigilancia). Se renombraron 5 pruebas que citaban mal la regla.
  **Hallazgos menores sin corregir** (latentes con los datos actuales): un emoji en un resumen haría
  fallar el fragmento de la búsqueda (`SkillQuery`); `DataWriter` no es atómico si falla a mitad de
  la copia; una dificultad de 100 % en la hoja se leería como 1 %; la prueba de desbordamiento no
  visita nombres muy largos ni conjuntos oficiales; "Competencia …" mal escrita pasaría como
  condición.
- **Pendiente del usuario para más adelante**: los 23 conjuntos oficiales no tienen componentes en
  el Excel; el usuario cree que puede ser un error suyo al pasarlos del manual. Revisarlos con la
  fuente.
- El Excel es la única fuente de dudas; `docs/dudas.md` se genera. Cada fila de "Dudas" nombra un
  solo elemento con su nombre exacto, o dice "General".
- **`/speckit-analyze` pasado el 2026-11-16**: 9 hallazgos (2 altos), todos corregidos en los
  documentos. El más relevante: "Cartógrafo" existe como conjunto de habilidades y como conjunto
  oficial, así que los nombres son únicos por tipo y los oficiales tienen dirección propia
  (`/conjuntos/oficiales/{slug}`).

## Decisiones tomadas el 2026-11-16

- **Constitución v1.0.0 aprobada.** El principio I pasó de prohibir el texto literal de manuales a
  "Contenido sin inventar". La prohibición de texto literal se eliminó de todo el proyecto por
  decisión del usuario.
- **`ManualText` sigue siendo local**: no se versiona ni se publica. El repositorio y la web son
  públicos; van la aplicación, los datos estructurados y los resúmenes propios. Los manuales y el
  Excel se quedan en el equipo del usuario.
- **Pasajes de manuales**: el usuario los aportará más adelante en un documento aparte. Mostrar
  texto literal dentro de la aplicación sin publicarlo exigiría cargarlo desde un archivo local;
  es una funcionalidad a decidir, no está en ninguna spec.
- **.NET 10 (LTS)**, solución `HackMaster.slnx`, ruta base `/HackMasterCompanion/`.
- **IndexedDB**: la librería se decide en F004 con un ADR.
- **PWA y Playwright aplazados** (justificación en `specs/001-base-proyecto/plan.md`). Playwright
  debería entrar en F001, cuando haya interfaz; la PWA, como tarde en F004.
- **Sin Bootstrap**: se retiró el de la plantilla. Hay un CSS mínimo propio. Si se quiere una
  librería de estilos, se decide en F001.
- **Commit inicial en `main`**: excepción única a "siempre pull request".

## Alcance acordado para F001

- Entran las 343 habilidades, los 36 conjuntos de habilidades, **los 23 conjuntos oficiales y los
  5 estilos de combate** (estos últimos, decidido el 2026-11-16 al escribir la spec).
- Los datos pueden cambiar en el futuro: el importador debe poder regenerarlos desde el Excel.

## El Excel fuente

- Archivo: `Hackhabilidades_completo.xlsx`, fuera del repositorio. Su ruta está en la variable de
  entorno `HACKMASTER_EXCEL` del equipo del usuario (ya definida).
- Estructura observada el 2026-11-16 (solo cabeceras y recuentos):
  - `Habilidades`: 343 filas más cabecera. Columnas: habilidad, tipo, PC, característica relevante,
    dado de maestría, requisito, precio, dificultad, libro, clases permitidas.
  - `Conjuntos de habilidades`: 179 filas **sin fila de cabecera**; la primera fila ya es un dato.
  - `Dudas`: 3 dudas más cabecera. `PRODUCTO.md` (A5) lista 5: hay dos que no están en el Excel.
  - `Descripciones`: 343 filas más cabecera, con el resumen propio y el texto del manual
    (`ManualText`, que no debe salir del equipo).
- Los 23 conjuntos oficiales y los 5 estilos de combate están en la pestaña
  `Conjuntos de habilidades`, como bloques al final de los 36 conjuntos (cada bloque con su propia
  fila de título y de cabecera); no hay pestañas separadas.
- Anomalías observadas que el importador debe tratar (detalle en la spec de F001): 47 requisitos
  compuestos o condicionales ("A o B", "Sabiduría 14+"…); dados de maestría "5", "3" y "2";
  grafías mezcladas ("d8"/"8", "250 po", dificultad "0.1" por 10 %); el conjunto "Jinete" sin
  coste, precio ni dificultad; dos conjuntos que incluyen otro conjunto como componente; los
  conjuntos oficiales no detallan componentes.
- Existe un `Hackhabilidades.xlsx` antiguo (2025, unas 259 habilidades). No usarlo.

## Cómo se trabajó y qué conviene saber

- Los scripts de Spec Kit instalados son de PowerShell (`.specify/scripts/powershell/`). En F000
  no se pudieron ejecutar y las plantillas se rellenaron a mano tras comprobar que eran las
  originales. En una sesión local en Windows deben ejecutarse con normalidad.
- El CI (`.github/workflows/ci.yml`) construye, prueba, comprueba formato y hace una publicación de
  prueba. `pages.yml` lo reutiliza y publica desde `main`. Las acciones están fijadas por SHA.
- El usuario no es desarrollador profesional: conviene explicar los términos (merge, CI, variable
  de entorno) y dar los pasos de uno en uno.
