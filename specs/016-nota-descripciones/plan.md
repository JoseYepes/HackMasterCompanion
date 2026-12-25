# Implementation Plan: Quitar la nota de origen de las descripciones (F027)

**Branch**: `016-nota-descripciones` | **Date**: 2026-12-24 | **Spec**: [spec.md](spec.md)

- **Cambio**: quitar un párrafo de `src/HackMaster.Web/Pages/SpellDetail.razor` (rama con descripción). La nota del resumen no se toca.
- **Prueba (bUnit)**: `A_Spell_With_A_Document_Description_Shows_It_Instead_Of_The_Summary__FR010` exigía la nota; pasa a exigir
  que no esté, porque cambia el requisito. La del resumen ya comprueba la suya y no cambia.
- **Documentos**: F009, FR-010, se actualiza primero.

**Constitution Check**: I, sin enmienda (ver spec); IV, prueba en rojo antes del cambio. Sin dependencias, datos ni arquitectura nuevos.
