# Implementation Plan: Mi grimorio (F024)

**Branch**: `022-mi-grimorio` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **Dominio**: `SpellBook` (libro, conjuros y fabricación opcional), `BookRules` (páginas, tope, Inteligencia y avisos) y `BookMaking`
  (tablas 7J a 7L y cálculo). Sin dependencias; el azar llega por `IRandom`.
- **Tablas en el código**, no en `data/`: son reglas que se calculan, como las de `SkillRules`, no contenido de la hoja.
- **Tope mezclado**: en partes enteras (truco 4, nivel 1–3 6, nivel 4–6 9, nivel 7–9 18) sobre 144, o 36 en el de viaje. Sin decimales.
- **Guardado**: `hackmaster.books` en IndexedDB, versión 1, con `PlayerBooks`, igual que las fichas. Un libro cuya ficha no está se
  muestra sin asignar; no se reescribe, porque la ficha puede no haber llegado aún de la cuenta.
- **Cuenta**: tipo nuevo `book`. La API valida los tipos con `SyncKinds`, así que lo admite al desplegarse, y la descarga y el
  borrado ya abarcan todos los tipos. Una aplicación sin actualizar se salta lo que no conoce sin borrarlo; por eso, al actualizarse,
  relee la nube una vez (`BooksRead`) y de lo ya conocido no toca nada, como con la marca de compartir de F015.
- **Web**: `/magia/mi-grimorio` (lista), `/magia/mi-grimorio/nuevo` y `/magia/mi-grimorio/{id}` (editor con guardado explícito y aviso
  al salir). La fabricación va en su componente, `BookMakingForm`. La ficha enlaza a sus libros con `CharacterBooks`.
- **Azure**: nada nuevo.

## Constitution Check

I: reglas con libro y página, resúmenes propios, lo dudoso a la lista. III: sin paquetes ni capas nuevas. IV: pruebas antes. V: funciona
sin conexión y con versión de formato. VII: sin recursos nuevos. Privacidad: la política nombra los libros.
