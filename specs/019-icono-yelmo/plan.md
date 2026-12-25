# Implementation Plan: Icono de yelmo (F018)

**Branch**: `019-icono-yelmo` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

- **Dibujo**: `tools/Icons/New-AppIcons.ps1` (System.Drawing, sin descargas) pasa del dado al yelmo A: placas doradas `#c9a24a` y
  `#b08a38`, cruz `#f0c75e`, visera `#2a0d0b` y fondo granate `#5a1f1b`.
- **Archivos**: `icon-yelmo-192.png` e `icon-yelmo-512.png`, con el yelmo dentro del círculo central del 80 %; `favicon.png`, a 64 px y con el
  yelmo más grande, porque la pestaña no recorta. Los de la aplicación cambian de nombre: Chrome no vuelve a descargar
  los iconos de una aplicación instalada si el manifiesto cita los mismos (revisión independiente).
- **Pruebas**: `PwaFilesTests` lee los píxeles (`PngPixels`, sin paquetes): visera en los tres y nada fuera del círculo.

**Constitution Check**: IV, pruebas antes del código. Sin dependencias, datos ni arquitectura nuevos. Diseño propio, no el logotipo oficial.
