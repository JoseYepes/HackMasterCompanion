# Implementation Plan: Mejoras de la ficha de personaje (F032)

**Branch**: `033-mejoras-ficha` | **Date**: 2026-12-28 | **Spec**: [spec.md](spec.md)

## Dominio

- `AbilityTables.cs`: tablas 1A a 1G. Da los valores con las mismas claves que la ficha avanzada (`abilities.str.hit`…), así los nombres salen de `SheetLayout`.
- `HonorDieTable.cs`: tabla 5C entera; `CreationRules.InitialHonorDie` pasa a usarla.
- `CarriedLoad.cs`: suma y estorbo (tabla 9Y).
- `Character`: `EffectiveAbilities` (con los temporales) y `CurrentHonorDie` (el elegido o el de la tabla).
- `SkillRules.Check`: el modificador va al valor. El historial guarda la tirada como `1d100`.

## Datos guardados

**Sin formato nuevo.** Los temporales son campos de `AdvancedSheet` (`current.FUE` y `current.FUE.fraction`…; los
`temporary.FUE` de la primera versión, que sumaban y solo llegaron a la web de pruebas, ya no se leen) y las columnas nuevas (`place` y `carried` en armas, `carried` en equipo),
casillas de sus filas. Desde el formato 4 una aplicación conserva las claves que no conoce, así que sincronizar con una sin actualizar no pierde nada (FR-010).
Un Dado de Honor vacío significa «automático».

Al guardar, cada editor mezcla lo suyo con lo guardado (`Character.Merge`): cada dato que no tocó se queda como esté guardado. Si las dos partes
cambiaron la misma lista, se mezcla fila a fila; en la duda se repite una fila antes que perderla. Un dispositivo recién actualizado que solo tenga armas,
equipo o temporales no da por conocida la ficha avanzada de la nube: la completa (`LocalDocs`).

## Web

- `SheetInputField` y `SheetListEditor` salen de `SheetSectionEditor` para usarlos en las dos fichas.
- `AutoField`: un campo con valor automático. Guarda solo lo cambiado a mano, y al borrarlo o escribir lo mismo deja de guardarlo. Lo ya guardado no se quita solo,
  aunque coincida con la tabla: podría ser casualidad.
- `LeaveGuard`: pregunta al salir, con un `<dialog>` modal (`js/dialog.js`); lo usan las dos fichas.
- `CharacterBasics` (grupos y características), `CharacterGear` (armas, equipo y peso), `CharacterSkillList`, `AddToCharacter`.
- Al imprimir y en la avanzada, un ajuste sin escribir enseña el calculado; lo escrito a mano se respeta.
- **Paquetes**: ninguno.

## Tablas y dudas

- La tabla 1A lleva las erratas de la p. 16 y la 1B las de la p. 17; el MJ en castellano ya las trae.
- Tabla 5C, Honor 10: no está en ninguna fila (la primera es «<10» y la siguiente, de 11 a 15). Va con la 15, como al crear el personaje.
- Tabla 5C, Honor 55, niveles 9 a 20: está impreso «d0+1»; se toma como d10+1.
- Tabla 1G: de 26 a 30 se enseña lo mismo que de 22 a 25.
- Un peso transportado escrito a mano en la ficha avanzada manda sobre la tabla 1A también para el estorbo.
- Estas interpretaciones son del agente. `docs/dudas.md` se genera del Excel y no se edita a mano, así que se apuntan aquí y en `docs/ESTADO.md`.
- Tabla 5C, Honor 50: el nivel 5 da d8+1 y el 6, d8. Se copia tal cual.
- Tabla 1E: los conjuros de bonificación y las inmunidades son acumulativos (MJ p. 20) y se enseñan ya sumados.

## Constitution Check

I y II: tablas con libro y página, sin textos del manual. III: dominio puro. IV: **no se cumplió del todo**: en el dominio se escribió el código antes que sus pruebas; las hay de
cada regla, y la revisión independiente comprueba las tablas contra el manual. V: sin conexión y sin formato nuevo. VI: una rama, un pull request.
VII: no aplica.

## Comprobación

xUnit para tablas y reglas; bUnit para las páginas; Playwright a 390 y 820 px.
