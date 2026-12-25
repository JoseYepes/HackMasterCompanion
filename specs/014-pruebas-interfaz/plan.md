# Implementation Plan: Pruebas de interfaz automáticas (F017)

**Branch**: `014-pruebas-interfaz` | **Date**: 2026-12-23 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/014-pruebas-interfaz/spec.md`

## Summary

Se amplían las pruebas de Playwright: recorridos con cuenta (Entra simulado en el navegador y la lógica
real de la API contra el emulador), comprobación de la dirección publicada, registro de pasos al fallar,
una espera común y los recorridos esenciales en WebKit. La aplicación no cambia.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (LTS)

**Primary Dependencies**: las ya fijadas (Playwright, xUnit); ningún paquete nuevo. `Web.Tests` pasa a
referenciar `HackMaster.Api`.

**Storage**: emulador de Cosmos DB, solo en pruebas

**Testing**: es el objeto de la funcionalidad

**Target Platform**: Chromium y WebKit en la CI; las webs publicadas

**Project Type**: pruebas de una aplicación web

**Performance Goals**: verificación completa en menos de 15 minutos (SC-002), con trabajos en paralelo

**Constraints**: 0 €, sin secretos, sin cambios en la aplicación publicada

**Scale/Scope**: siete recorridos con cuenta, cinco comprobaciones de lo publicado y cuatro en WebKit

## Constitution Check

| Principio | Cumple | Nota |
|---|---|---|
| I y II. Contenido y fuentes | N/A | Sin datos de juego nuevos. |
| III. Arquitectura mínima | Sí | Sin proyectos nuevos; todo en `Web.Tests`. |
| IV. Test primero | Sí | La función ya existe: se estropea a propósito y se ve qué recorridos fallan (research R6). |
| V. Local primero | Sí | La aplicación no cambia. |
| VI. Entrega verificable | Sí | Refuerza la verificación; ninguna prueba se quita ni se debilita. |
| VII. Coste y seguridad | Sí | Sin recursos nuevos ni secretos. |

## Project Structure

```text
tests/HackMaster.Web.Tests/E2E/BrowserFixture.cs   # espera común y registro de pasos
tests/HackMaster.Web.Tests/Accounts/               # nuevo: Entra simulado, puente a DataApi, recorridos
tests/HackMaster.Web.Tests/WebKit/                 # nuevo
tests/HackMaster.Web.Tests/Live/                   # nuevo
.github/workflows/live.yml                         # nuevo: comprobar lo publicado
.github/workflows/{ci,pruebas,pages,azure}.yml
tools/tests/run-category.sh                        # nuevo: falla si se omiten pruebas en la CI
tests/README.md
```

**Structure Decision**: una carpeta por categoría dentro del proyecto de pruebas actual.

## Complexity Tracking

Sin violaciones que justificar.
