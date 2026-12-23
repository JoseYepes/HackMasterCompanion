# Implementation Plan: Entorno de pruebas separado del de los usuarios (F028)

**Branch**: `013-entorno-pruebas` | **Date**: 2026-12-23 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/013-entorno-pruebas/spec.md`

## Summary

`main` sigue publicando lo que ven los usuarios y no cambia de dirección. Una rama nueva, `develop`,
publica con su propio flujo en una segunda Static Web App gratuita, que aloja la web y la API de
pruebas, con una base de datos propia dentro de la cuenta gratuita de Cosmos DB. La web de pruebas se
publica con el entorno de Blazor `Pruebas`, que elige su configuración y muestra una marca.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (LTS), Bicep, GitHub Actions

**Primary Dependencies**: las ya fijadas; ninguna nueva

**Storage**: Cosmos DB, base `hackmaster-pruebas` (400 RU/s) junto a `hackmaster` (de 1000 a 600)

**Testing**: xUnit (Bicep y flujos), bUnit (marca), Playwright (desbordamiento con la marca)

**Target Platform**: Azure Static Web Apps Free (pruebas) y GitHub Pages (usuarios)

**Project Type**: aplicación web (PWA Blazor WebAssembly) con API sin servidor

**Performance Goals**: de la fusión en `develop` a verlo publicado, menos de 45 minutos

**Constraints**: 0 €; 1000 RU/s en total; repositorio público; datos y dirección de los usuarios
intactos

**Scale/Scope**: un entorno de pruebas y una o dos personas probando

## Constitution Check

| Principio | Cumple | Nota |
|---|---|---|
| I. Contenido sin inventar | N/A | Sin contenido de juego. |
| II. Prioridad de fuentes | N/A | Sin datos de juego. |
| III. Dominio puro, arquitectura mínima | Sí | Nada en `Domain`; sin proyectos ni capas nuevas. |
| IV. Test primero | Sí | Pruebas de Bicep, flujos y marca antes que el cambio. |
| V. Local primero | Sí | La aplicación sigue funcionando sin cuenta ni conexión en los dos entornos. |
| VI. Entrega verificable | Sí | Se mantienen pull request, revisión y prohibición de subir a `main`. |
| VII. Coste y seguridad | Condicionado | Todo gratuito (research R1 y R2). **Nada se crea ni se cambia en Azure sin la aprobación del usuario.** |

## Project Structure

### Documentation (this feature)

```text
specs/013-entorno-pruebas/
├── plan.md, research.md, quickstart.md
├── contracts/entornos.md
└── tasks.md   # /speckit-tasks
```

No hay `data-model.md`: los documentos y sus esquemas no cambian.

### Source Code (repository root)

```text
infra/main.bicep                       # hackmaster: 1000 → 600 RU/s
infra/pruebas.bicep                    # nuevo: base y Static Web App de pruebas
infra/pruebas/staticwebapp.config.json # nuevo
infra/README.md
.github/workflows/ci.yml               # también develop; compila pruebas.bicep
.github/workflows/pruebas.yml          # nuevo
tools/pages/prepare-pruebas.sh         # nuevo: nombre, título y dirección de la API
src/HackMaster.Web/Layout/             # marca «Entorno de pruebas»
src/HackMaster.Web/wwwroot/appsettings.Pruebas.json
tests/HackMaster.Api.Tests/InfraTests.cs
tests/HackMaster.Web.Tests/
CLAUDE.md, docs/ESTADO.md, tests/README.md
```

**Structure Decision**: se amplían los proyectos actuales. El Bicep de pruebas va aparte para que
desplegar `develop` no pueda cambiar los recursos de los usuarios.

## Complexity Tracking

Sin violaciones que justificar.
