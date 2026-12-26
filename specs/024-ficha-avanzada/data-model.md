# Datos: F020

`Character.Advanced: AdvancedSheet?` — nulo si no hay nada escrito; entonces no se escribe en el JSON.

```json
"advanced": {
  "fields": { "identity.player": "Ana", "saves.spell.target": "15" },
  "lists": { "weapons": [ { "name": "Hacha", "speed": "7" } ] }
}
```

- `fields`: clave → texto. En las tablas, `tabla.fila.columna`. Una casilla marcada vale `x`.
- `lists`: clave → filas en su orden; cada fila, columna → texto.
- Al guardar se quitan los textos en blanco, las filas enteras en blanco y las listas vacías.
- Las claves que esta aplicación no conoce se conservan.
- Las claves no se cambian: si un campo cambia de nombre visible, su clave sigue igual.

Migración 3 → 4: sin apartados avanzados; lo demás, igual.

`SyncState.SheetsRead`: si ya se ha releído la nube con una versión que entiende el formato 4.
