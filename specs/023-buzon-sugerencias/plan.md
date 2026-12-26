# Implementation Plan: Buzón de sugerencias (F021)

**Branch**: `023-buzon-sugerencias` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **Dominio**: `Suggestion`, con sus límites y `Problem()`, que usan la web y la API para comprobar lo mismo.
- **API**: `POST /api/suggestions`. Comprueba sesión, invitación, tamaño, que la captura sea JPEG y el límite por hora
  (`SuggestionLimiter`, en memoria). `SuggestionBox` sube la captura al repositorio (`capturas/<id>.jpg`) y crea la incidencia con
  la API REST de GitHub. `GET /api/me` dice si hay buzón, para no enseñar un formulario que no funciona.
- **Reintentos**: el identificador lo pone la web y no cambia al reintentar. Si la captura ya estaba (422), se sigue; si la
  sugerencia ya se envió, se responde que sí sin repetirla (mientras el servicio no se reinicie), y si sigue en marcha, 409. Al
  cambiar el texto, la captura o la casilla, el identificador es nuevo.
- **Límite conocido**: si GitHub crea la incidencia pero su respuesta se pierde, el reintento la repite. Mejor repetida que perdida.
- **Texto hostil**: va en un bloque literal más largo que cualquier serie de acentos graves del texto; pantalla y versión solo admiten
  letras, números y unos pocos signos.
- **Captura**: `InputFile` y `RequestImageFileAsync`, de Blazor: el navegador la reduce a 1600 px y la vuelve a codificar, lo
  que quita los datos ocultos. Sin paquetes ni JavaScript propios.
- **Clave**: *fine-grained token* de GitHub, solo de ese repositorio, con *Issues* y *Contents* en lectura y escritura. Va en un
  secreto de GitHub Actions y de ahí a los ajustes de Azure; nunca a la web (infra/README.md). Permisos comprobados en
  docs.github.com el 2026-12-26.
- **Web**: `/sugerencias`, con enlace en el pie de todas las páginas, que recuerda la pantalla.
- **Azure**: ningún recurso nuevo; tres ajustes más en las dos Static Web Apps.

## Constitution Check

III: sin paquetes nuevos. IV: pruebas con un GitHub falso y recorrido real de la imagen. V: sin sesión, todo lo demás funciona igual.
VII: sin coste. Privacidad: la pantalla y la política dicen qué se envía, adónde y quién lo lee.
