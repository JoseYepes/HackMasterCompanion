# Decisiones técnicas: F020

## R1. Un diccionario de textos con una definición única, no un tipo por apartado
**Decisión**: guardar `clave → texto` y listas de filas `columna → texto`; los nombres y el orden están en `SheetLayout`.
**Por qué**: son más de 300 campos que la aplicación no calcula (FR-002). Con un tipo por apartado habría que escribir cada campo cuatro
veces (modelo, editor, impresión y vista del máster) y sería fácil olvidar uno.
**Descartado**: propiedades con tipo. Si algún día un campo se calcula, pasa a tener la suya con su migración.

## R2. Formato 4 de las fichas, no un campo suelto
**Decisión**: subir la versión. **Por qué**: una aplicación anterior leería la ficha sin lo avanzado y al guardarla lo borraría. Con el
formato 4 no la puede leer y la deja como está.
**Lo que faltaba**: al chocar un cambio suyo con la nube, la aplicación anterior reintenta y gana el más reciente. Por eso la API
responde 400 si el documento guardado es de un formato más nuevo: la anterior avisa y deja el cambio en ese dispositivo.

## R3. Recuperar lo avanzado al actualizar
La aplicación anterior apunta que ya ha visto documentos que no pudo leer. La nueva relee todo una vez. En una ficha ya conocida del
formato 4, si la del dispositivo no tiene nada avanzado, se queda lo más reciente de las dos con lo avanzado de la nube. Un cambio
pendiente de un formato anterior pasa al actual, también con lo avanzado de la nube.

## R4. Impresión del navegador
`window.print()` y `@page { size: A4 }`, sin biblioteca (decisión del usuario). El nombre del PDF lo toma el navegador del título.

## R5. Apartados abiertos con botón
Un botón con `aria-expanded` en vez de `<details>`: la aplicación sabe cuál está abierto y no dibuja los demás. Los textos se apuntan en
cada tecla (`input`), como los comunes: al salir de la casilla (`change`) se perdía sin aviso lo último escrito (revisión).
