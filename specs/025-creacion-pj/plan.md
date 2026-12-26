# Implementation Plan: Creación de PJ (F010)

**Branch**: `025-creacion-pj` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md) | **Datos**: [data-model.md](data-model.md) |
**Reglas y tablas**: [research.md](research.md)

- **Datos del juego**: `data/creation.json`, generado por `DataImport personajes <Hackpersonajes.xlsx> data/` con las pestañas Razas,
  Clases, Talentos y Dudas. Sigue el modelo de `conjuros` (F009): no toca los demás archivos y escribe `docs/dudas-personajes.md`.
  La hoja vive fuera del repositorio (`HACKMASTER_CHARACTERS_EXCEL`).
- **Dominio**:
  - `CharacterCreation`: solo lo que decide el jugador (tiradas, sacrificios, raza, clases, apuntes de PC, compras).
  - `CreationRules`: función pura que, con esos datos y los del juego, da características, cuenta de PC, Honor, avisos y opciones.
    Nada calculado se guarda, así que cambiar un paso anterior recalcula todo (US2.6).
  - `CreationRules.Finish`: crea la `Character` normal. La ficha no cambia de formato: talentos, peculiaridades y resumen de los PC van a
    los campos que ya tiene la avanzada si existen, y si no a las notas.
  - Se reutilizan `SkillRules` (maestría, tope de 125 %), `HonorDie` y `IRandom`.
- **Guardado**: clave propia en IndexedDB, con versión (V). Es del dispositivo: no se sincroniza (FR-009) y no sale como ficha (FR-008).
  Al cambiar de cuenta se separa como los demás datos locales.
- **Web**: `/fichas/crear`, una página con un componente por paso y la cuenta de PC siempre visible y plegable en el móvil. Entrada desde
  «Fichas». Guarda en cada cambio.
- **Azure**: nada.

## Pasos

1. Características: tirar o escribir. 2. Ajustes: 2 por 1 y sacrificio por PC. 3. Raza y sexo. 4. Trasfondo (apuntes de PC y de Honor).
5. Clase. 6. Peculiaridades y defectos. 7. Puntos fraccionales. 8. Honor inicial. 9. Habilidades y talentos. 10. Resumen, oro y terminar.

Los sacrificios se miran contra los mínimos de raza y clase cuando ya se conocen: si dejan de cumplirse, sale un aviso en su paso.

## Constitution Check

I: cada dato con libro y página; lo dudoso, a la pestaña de dudas. II: manuales extendidos y erratas por delante del MJ, registrado. III: sin
paquetes ni capas; cálculo puro y azar por `IRandom`. IV: una prueba por regla, antes del código. V: sin conexión, con versión. VII: sin
recursos nuevos. No se copia texto de los libros.

## Riesgos

- Las guías de clase son escaneos sin texto: se leen en imagen y lo ilegible queda «pendiente de verificar». Van en la última fase, para que
  el asistente funcione antes con el MJ.
- SC-001 necesita un personaje del grupo hecho en papel, que tiene que dar el usuario.

## Comprobación

`dotnet build -warnaserror`, `dotnet test --no-build`, `dotnet format --verify-no-changes` y las pruebas de navegador de `tests/README.md`.
