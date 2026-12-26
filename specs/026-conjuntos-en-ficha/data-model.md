# Modelo de datos: Conjuntos en la ficha (F011)

- **CharacterSkill** (formato 5): añade `suite`, que no se escribe si es una habilidad. Identidad: tipo + `slug`.
- **SheetSuite**: `kind` (`Suite` u `OfficialSuite`), `own` (propio del jugador), `abilities`, `masteryDie`, `cost`, `classes` y `components`
  (`kind`, `slug`, `name`: habilidades finales, o conjuntos sin componentes).
- **CreationSkill**: añade el mismo `suite`, también opcional. El formato de la creación no cambia: es del dispositivo y el campo es opcional.
- **Migración 4 → 5**: nada que cambiar; ninguna ficha tenía conjuntos.

Se calcula, no se guarda: maestría, mejor maestría de cada habilidad, filtro y orden.
