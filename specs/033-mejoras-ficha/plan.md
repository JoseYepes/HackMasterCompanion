# Implementation Plan: Mejoras de la ficha de personaje (F032)

**Branch**: `033-mejoras-ficha` | **Date**: 2026-12-28 | **Spec**: [spec.md](spec.md)

## Dominio

- `AbilityTables.cs`: tablas 1A a 1G. Da los valores con las mismas claves que la ficha avanzada (`abilities.str.hit`…), así los nombres salen de `SheetLayout`.
- `HonorDieTable.cs`: tabla 5C entera; `CreationRules.InitialHonorDie` pasa a usarla.
- `CarriedLoad.cs`: suma y estorbo (tabla 9Y).
- `Character`: `EffectiveAbilities` (con los temporales) y `CurrentHonorDie` (el elegido o el de la tabla).
- `SkillRules.Check`: el modificador va al valor. El historial guarda la tirada como `1d100`.

## Datos guardados

**Sin formato nuevo.** Los temporales son campos de `AdvancedSheet` (`temporary.FUE`…) y las columnas nuevas (`place` y `carried` en armas, `carried` en equipo),
casillas de sus filas. Desde el formato 4 una aplicación conserva las claves que no conoce, así que sincronizar con una sin actualizar no pierde nada (FR-010).
Un Dado de Honor vacío significa «automático».

La ficha normal cambia ahora una parte de `Advanced`. Al guardar, cada editor compara esa parte con la que abrió: si no la tocó, deja la guardada.

## Web

- `SheetInputField` y `SheetListEditor` salen de `SheetSectionEditor` para usarlos en las dos fichas.
- `CharacterBasics` (grupos y características), `CharacterGear` (armas, equipo y peso), `CharacterSkillList`, `AddToCharacter`.
- Al imprimir y en la avanzada, un ajuste sin escribir enseña el calculado; lo escrito a mano se respeta.
- **Paquetes**: ninguno.

## Tablas y dudas

- La tabla 1A lleva las erratas de la p. 16 y la 1B las de la p. 17; el MJ en castellano ya las trae.
- Tabla 5C, Honor 50: el nivel 5 da d8+1 y el 6, d8. Se copia tal cual.
- Tabla 1E: los conjuros de bonificación y las inmunidades son acumulativos (MJ p. 20) y se enseñan ya sumados.

## Constitution Check

I y II: tablas con libro y página, sin textos del manual. III: dominio puro. IV: **no se cumplió del todo**: en el dominio se escribió el código antes que sus pruebas; las hay de
cada regla, y la revisión independiente comprueba las tablas contra el manual. V: sin conexión y sin formato nuevo. VI: una rama, un pull request.
VII: no aplica.

## Comprobación

xUnit para tablas y reglas; bUnit para las páginas; Playwright a 390 y 820 px.
