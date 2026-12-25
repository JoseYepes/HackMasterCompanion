# Implementation Plan: Pantalla principal con el índice de las pestañas (F022)

**Branch**: `018-indice-inicio` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

- **Cambio**: la lista de `Pages/Home.razor` pasa a tarjetas (`.section-card`), un enlace cada una con nombre y frase; una columna
  en móvil y dos desde 820 px.
- **Menú e índice iguales**: una prueba bUnit compara los dos, así que cambiar uno sin el otro la hace fallar.
- **Pruebas**: bUnit y Playwright (entrar en cada pestaña desde el índice, a 390 y 820 px en los dos modos).

**Constitution Check**: IV, pruebas antes del código. Sin dependencias, datos ni arquitectura nuevos.
