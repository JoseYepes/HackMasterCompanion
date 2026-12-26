# Implementation Plan: Hoja básica (F012)

**Branch**: `027-hoja-basica` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- **Web**: `Components/BasicSheetView.razor`, con las dos caras, lee `Character` y `AdvancedSheet`; `Pages/SheetPrint.razor` deja elegir la hoja;
  estilos en `app.css`. **Dominio, API, datos, paquetes y Azure**: nada.
- **Por qué un componente y no otro `SheetLayout`**: la hoja corta junta campos de varios apartados en tablas compactas; describirla con los
  bloques de la avanzada ocuparía más de dos páginas.

## De dónde sale cada campo

| Hoja básica | Ficha |
|---|---|
| Datos y familia | comunes; `identity.player`, `sex`, `age`, `height`, `weight`, `hair`, `eyes`, `deity`, `handedness`; `family.clan.name`, `homeland`, `socialClass`, `birthDate`, `birthOrder`, `siblings`; historia familiar = `family.background`; rasgos = `talents.quirks` |
| Características, Honor, fama | comunes, `abilities.*`, `honor.temporary` |
| Movimiento y salvaciones | `movement.*`, `saves.*`; correr ×3, ×4 y ×5, hueco |
| Armadura y PG | `armor.*` y `shield.*` (con los PG de cada CA junto a las casillas), lista `adjustedAc`, `hp.current`, `hp.dice`, `hp.conAdjustment`; defensas y heridas, hueco |
| Combate | listas `weapons` y `ranged`; ajuste por armadura del enemigo, hueco |
| Talentos y habilidades | `talents.*`; habilidades y conjuntos con su maestría |
| Equipo y suministros | equipo común, listas `gear` y `storedItems` (con su ubicación), `supplies.*`; pienso, hueco |
| Experiencia y tesoro | `experience.*`, listas de monedas, `treasure.*` |
| Miscelánea | notas, `notes.*`, listas `magicItems` y de conjuros |
| Enemistades | `family.feuds`, `family.enemies` |
| Allegados | listas `henchmen` y `animals`: PG actuales y máximos; rasgos o habilidades en «Aptitudes»; «TS» y notas en «Historia» |
| Hueco siempre | señor/patrón, apariencia, melé, máster, filiación, revisión, testamento |

## Constitution Check

I y II: sin reglas ni textos de manual; solo nombres de campo. III: sin capas ni dependencias. IV: pruebas antes. V: sin conexión. VII: sin recursos.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes`, pruebas de navegador (PDF de dos páginas; 390 y 820 px).
