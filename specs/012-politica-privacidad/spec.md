# Especificación: Política de privacidad (F014)

**Rama**: `012-politica-privacidad` · **Creada**: 2026-12-01 · **Estado**: ciclo corto de Spec Kit
(spec, plan y tareas en este archivo y en `tasks.md`).

**Entrada**: Google exige, para publicar el cliente OAuth de la pantalla de consentimiento (hoy en
modo «Prueba»), una URL de página principal y otra de política de privacidad. La aplicación no tiene
página de privacidad.

## Historia de usuario (P1)

Como jugador (o como revisor de Google), quiero leer en la aplicación, sin iniciar sesión, qué datos
guarda, dónde y cómo descargarlos o borrarlos.

**Prueba independiente**: abrir la aplicación sin sesión, pulsar «Privacidad» en el pie y leer la
política; abrir directamente `/privacidad` también funciona.

**Escenarios**:

1. **Dado** cualquier pantalla, **cuando** pulso «Privacidad» en el pie, **entonces** veo la
   política con su fecha de última actualización.
2. **Dada** la dirección `https://joseyepes.github.io/HackMasterCompanion/privacidad`, **cuando** la
   abro sin sesión, **entonces** veo la política (sin pasar por el inicio de sesión).

## Requisitos

- **FR-001**: Página pública en `/privacidad`, en castellano, sin sesión.
- **FR-002**: Enlace «Privacidad» visible en un pie común a todas las pantallas.
- **FR-003**: El texto describe solo lo que hace la aplicación, comprobado en el código y en
  `specs/010-cuentas-sincronizacion/` (F006): datos del dispositivo sin sesión; con sesión, Entra
  External ID, qué se guarda en Cosmos DB (Norte de Europa, Irlanda) y dónde funciona la API (Este
  de Estados Unidos 2), acceso por invitación, descargar y
  borrar en «Mi cuenta», qué no borra ese botón, copias de seguridad; sin publicidad ni analítica.
- **FR-004**: Contacto por las incidencias del repositorio de GitHub; ningún correo personal.
- **FR-005**: Fecha de última actualización visible.
- **FR-006**: Sin desbordamiento horizontal a 390 y 820 px, en los dos modos.

## Criterios de éxito

- **SC-001**: Prueba bUnit del contenido obligatorio y del enlace del pie.
- **SC-002**: Prueba de navegador: el enlace del pie lleva a la política, a 390 y 820 px en los dos
  modos, sin desbordamiento.
- **SC-003**: El usuario aprueba el texto antes de fusionar (es quien responde de él).

## Plan (corto)

- Página Razor estática `Pages/Privacy.razor` (sin servicios ni JS), con la fecha en una constante
  `Privacy.LastUpdated` para que la prueba la lea.
- Pie `<footer class="site-footer">` en `MainLayout.razor`, fuera de `<main>`, con estilo en
  `app.css` usando solo las variables de color de los dos modos (F007).
- Sin paquetes nuevos ni cambios de arquitectura (constitución III). No se toca Azure, Google Cloud
  ni `wwwroot/appsettings.json`.
- GitHub Pages sirve las rutas profundas con `404.html` (F000), que carga la aplicación pero
  responde con código 404, y Google comprueba la dirección. `pages.yml` copia `index.html` a
  `privacidad.html`, que GitHub Pages sirve en `/privacidad` con código 200 (T005).
- Revisión independiente: el texto dice también lo que no es obvio en el código (Entra crea la
  cuenta de acceso aunque no haya invitación; las marcas de borrado; la sesión en `sessionStorage`;
  qué no borra «Borrar mi cuenta» y que otro dispositivo con sesión abierta puede volver a subir
  datos; lo que puede ver el administrador).

## Fuera de alcance

- Condiciones de uso, avisos de cookies (la aplicación no usa cookies propias) y traducciones.
