# Tasks: Mejoras de la ficha de personaje (F032)

- [X] T001 [US2] Pruebas y código de `AbilityTables` (FR-004)
- [X] T002 [US2] Pruebas y código de `HonorDieTable`, `CurrentHonorDie` y `EffectiveAbilities` (FR-003, FR-005)
- [X] T003 [US3] Pruebas y código de `CarriedLoad` y de las columnas nuevas (FR-006, FR-007)
- [X] T004 [US1] Pruebas y código de `SkillRules.Check` con el modificador al valor (FR-002)
- [X] T005 [US1] `CharacterSkillList`: valor, «Quitar» y deshacer (FR-001)
- [X] T006 [US2] `CharacterBasics`: grupos, valores y temporales (FR-004, FR-005, FR-009)
- [X] T007 [US3] `SheetListEditor`, `CharacterGear` y guardado sin pisarse (FR-006, FR-007, FR-010)
- [X] T008 [US1] `AddToCharacter` en habilidades y conjuntos (FR-008)
- [X] T009 Impresión, ficha avanzada y fichas compartidas con los valores calculados
- [X] T010 Playwright a 390 y 820 px (SC-002)
- [X] T011 `docs/PRODUCTO.md` y `docs/ESTADO.md`; revisión independiente; pull request a `develop`

## Phase 2: Convergence

- [X] T012 Probar que los valores calculados, el Dado de Honor y el peso salen al imprimir (las dos hojas) y en las fichas compartidas per FR-004, FR-007 (partial)
- [X] T013 Probar que la localización y «Lo llevo encima» salen al imprimir la ficha avanzada per US3/AC1 (partial)

## Phase 3: Convergence (revisión independiente)

- [X] T014 Mezclar también los datos comunes, las habilidades y las filas cuando cambian las dos fichas a la vez per FR-010 (partial)
- [X] T015 Deshacer todas las habilidades quitadas, una a una, sin olvidar los números mal escritos de las demás per FR-001 (partial)
- [X] T016 No mezclar dos elementos en «Añadir a la ficha» al cambiar de página mientras guarda per FR-008 (partial)
- [X] T017 No perder la ficha avanzada de la nube si lo primero que se guarda tras actualizar es de la ficha normal per FR-010 (partial)
- [X] T018 Decir qué no se ha sumado (sin peso, ilegible, «1.500»), también al imprimir, y usar el peso transportado escrito a mano per FR-007 (partial)
- [X] T019 Notas de las tablas (INT 1 a 7, CAR 1, ilusiones), avisos accesibles y una prueba de la tabla 5C entera per FR-003, FR-004 (partial)

## Phase 4: Cambios pedidos por el usuario tras probarla (2026-12-28)

- [X] T020 [test] Reglas: la temporal sustituye, ASP sigue a CAR, lo repetido no cuenta como escrito a mano, y sincronización (FR-005, FR-010, FR-011)
- [X] T021 Dominio: `Character.EffectiveAbilities`, `WithoutRepeatedValues`, `AdvancedSheet.HasOnlyBasicPart`
- [X] T022 [test] Páginas: campos automáticos, salir guardando y añadir pulsando el nombre (FR-011 a FR-013)
- [X] T023 `AutoField` en el Dado de Honor, las características, las habilidades y la ficha avanzada
- [X] T024 `LeaveGuard` en las dos fichas
- [X] T025 Aspecto de la hoja original y orden de las secciones (FR-014), a 390 y 820 px
- [X] T026 Revisión independiente, pull request, CI y web de pruebas
- [X] T027 Hallazgos de la revisión: no quitar lo escrito a mano por una coincidencia ni pisar la otra ficha (FR-010, FR-011), no quedarse bloqueado al salir (FR-012) y enseñar siempre todos los campos (FR-014)
