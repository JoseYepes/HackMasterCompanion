# Implementation Plan: Conjuntos y muchas habilidades en la ficha (F011)

**Branch**: `026-conjuntos-en-ficha` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md) | [research.md](research.md) | [data-model.md](data-model.md)

- **Dominio**: `SheetSuite` y `SheetSuites` (crear la copia, aplanar componentes, mejor maestría); `CharacterSkill.Suite`; formato 5 en `StoredData`;
  `LocalDocs` conserva los conjuntos al fusionar con un formato anterior; `CreationRules` cuenta, avisa y termina con conjuntos.
- **Web**: `SheetSkills` resuelve cada línea con los datos vigentes o con la copia. La fila de una habilidad pasa a un componente propio
  (`CharacterSkillRow`) con su estado, y la lista a `CharacterSkillList` (buscar, filtrar, ordenar). Cambian la impresión, la ficha avanzada, las
  fichas compartidas y el paso de compras.
- **API**: sin código nuevo; toma la versión de `SyncKinds`. **Azure, paquetes y `data/`**: nada.

## Constitution Check

I y II: reglas con fuente; discrepancias en research.md y avisadas al usuario. III: sin capas ni dependencias; cálculo en `Domain`. IV: pruebas antes.
V: sin conexión; formato con migración probada. VI: comandos abajo. VII: sin recursos.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`, y las pruebas de navegador a 390 y 820 px.
