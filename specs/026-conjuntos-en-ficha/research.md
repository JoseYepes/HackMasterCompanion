# Research: Conjuntos en la ficha (F011)

## Reglas: HackJournal 4.05, p. 10 («Suite Success», leído en imagen)

- Hasta cinco habilidades. PC: suma − 1 (a veces − 2 o sin rebaja). Precio: suma + 10 %. Dificultad: la mayor + 5.
- Una sola característica relevante (la más frecuente) y un solo dado de maestría. El artículo no dice cómo sigue el conjunto después de
  aprenderlo; lo decidió el usuario: una sola línea.
- Comprar un conjunto es la única forma de tener una habilidad sin sus requisitos. El Máster decide qué conjuntos son válidos.

## Diferencias con lo que hay

1. **Dado**: el artículo redondea la media «al dado más cercano». La hoja y F002 redondean a la baja, y el usuario lo mantiene
   después de conocer el artículo (2026-12-26). El artículo puede explicar los tres dados «con + 1» de la hoja (Zoólogo, Escribano y Hechicero).
2. **Comerciante/trueque**: el artículo da INT+SAB; la hoja, FUE+SAB. Pendiente del usuario.

## Decisiones

- **Una lista**: el conjunto es un `CharacterSkill` con un campo `Suite`. Así impresión, recuento, fichas compartidas y fusiones lo tratan como
  una habilidad más. Descartado: una lista aparte, que duplicaba mejoras, tiradas y pantallas.
- **Copia en la ficha**: el máster y otros dispositivos no tienen los conjuntos propios del jugador; con la copia no hacen falta.
- **Formato 5 de las fichas**: la API ya rechaza la subida de un formato anterior (F020). Al resolver un conflicto con una ficha de formato 4 se
  conservan los conjuntos de la otra, como se hizo con lo avanzado.
- **Coste para magos y gnomo titán** : el artículo no habla de ello. Coste fijo para todos (decisión del usuario).
