# Implementation Plan: «Magia» (F023)

**Branch**: `020-magia` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

- **Dominio**: `SpellClass.Druid`, con nombre «Druida» y dirección `druida`. `spells.json` no cambia de versión: solo hay un valor nuevo.
- **Importador**: acepta «Druida» en «Conjuros» y «Dudas», con niveles de 1 a 7.
- **Web**: `Grimoire`, `SpellDetail` y `GrimoireRules` pasan a `/magia…`. Una página, `GrimoireRedirect`, atiende `/grimorio…` y
  sustituye la dirección en el historial, así el botón atrás no vuelve a ella. Los nombres de las clases de código no cambian.
- **Lista**: una segunda línea con alcance, componentes y libro. Texto simple y no un componente por dato, porque hay más de 900 filas.
- **Datos**: tanda 1, nivel 1. La hoja se amplía fuera del repositorio, con copia de seguridad previa, y se importa.

**Constitution Check**: I, resúmenes propios y dudas anotadas. IV, pruebas antes del código. V, datos generados por el importador. Sin
dependencias nuevas.
