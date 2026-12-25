# Implementation Plan: Conjuntos de habilidades con los estilos de combate dentro (F019)

**Branch**: `017-estilos-en-conjuntos` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

- **Página**: `Pages/Suites.razor` atiende `/conjuntos` y `/estilos` y añade el apartado de estilos. Sin redirección: la dirección
  antigua funciona igual con y sin conexión. `Pages/Styles.razor` desaparece; su lista pasa a `Components/StyleList.razor`.
- **Entrar por `/estilos`**: cuando los conjuntos del dispositivo ya están leídos (antes, la lista crecería y movería el apartado),
  el foco pasa al título del apartado, y con él la pantalla. Es lo mismo que hace `FocusOnNavigate` con el `h1`.
- **Misma página, dos direcciones**: Blazor no la vuelve a crear al pasar de una a otra; se vuelve a leer la dirección con
  `LocationChanged` (revisión independiente: tras buscar, atrás dejaba los estilos vacíos).
- **Menú**: una sola entrada, marcada también en `/estilos` y en las fichas de estilo (`Layout/SuitesNavLink.cs`, sobre `NavLink`).
- **Pruebas**: bUnit (nombres, apartado, búsqueda, foco) y Playwright (`/estilos` deja el apartado a la vista a 390 y 820 px).
  `List_Has_No_Search_Box__FR024` se sustituye: el requisito de F001 cambia y ahora la búsqueda encuentra los estilos.

**Constitution Check**: IV, pruebas antes del código. Sin dependencias, datos ni arquitectura nuevos.
