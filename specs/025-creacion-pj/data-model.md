# Modelo de datos: Creación de PJ (F010)

## Datos del juego (`data/creation.json`)

- **Race**: `slug`, `name`, `group` (la columna de las tablas 2A y 2C: un elfo gris es «Elfo»), `limits` (por característica: mínimo y máximo
  masculino y femenino, o nada), `adjustments` (por característica), `points`, `classes` (clases permitidas, con nivel máximo o sin límite),
  `combinations` (listas de clases), `talents`, `books`, `pending`.
- **CharacterClass**: `slug`, `name`, `group` (guerreros, magos, clérigos, ladrones), `minimums`, `maximums` (bárbaro: SAB 16), `points`,
  `hitDie`, `alignments`, `books`, `pending`.
- **Talent**: `slug`, `name`, `cost`, `races` (o todas), `summary` propio, `books`, `pending`.
- **CreationDoubt**: `subject`, `source`, `question`, `decision`.

## Creación en curso (IndexedDB, versión 1)

- `rolls`: puntuación (3–18) y fraccional (1–100) de cada característica.
- `trades`: de qué característica salen 2 puntos y a cuál va 1. `sacrifices`: puntos cambiados por PC en cada una. `lowered`: puntos bajados
  a propósito por el máximo de la raza.
- `sex`, `raceSlug`, `classSlugs`, `overrides` (requisitos que el máster permite saltarse).
- `entries`: apuntes a mano (`step`, `text`, `points`, `honor`): trasfondo, repeticiones, kits, escuelas.
- `quirks`: `mode` (elegidos o tirados), `declared` (0–9) y lista (`name`, `major`, `points`).
- `fractions`: PC gastados en cada característica.
- `skills`: `slug` y una tirada (`mastery`, `honor`) por cada vez que se paga. `talents`: `slug`, o nombre y coste a mano.
- `step`, `name`, `updatedAt`.

## Se calcula, no se guarda

- **Puntuación**: tirada − cambios − sacrificios − bajadas + cambios recibidos + raza + ajuste del Aspecto por Carisma + fraccionales que pasan de 100.
- **PC**: raza + mayor de las clases + 2 × sacrificios + peculiaridades + Honor (tabla 1H) + apuntes − fraccionales − habilidades − talentos.
- **Coste de una habilidad**: el suyo; magos salvo el de batalla, el doble si es de combate y la mitad si es académica; gnomo titán, la mitad si
  es de combate. El redondeo de las mitades no viene en el manual: hacia arriba, como duda provisional.
- **Honor inicial**: media redondeada + ajuste por Carisma + apuntes de Honor.
