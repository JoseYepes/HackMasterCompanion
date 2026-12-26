# Implementation Plan: Retirar los dados 3D (F030)

**Branch**: `031-retirar-dados` | **Date**: 2026-12-26 | **Spec**: [spec.md](spec.md)

- `wwwroot/js/dice3d.js` (amplía `specs/004-dados-3d/contracts/dice3d-js.md`):
  - `retire(element)`: termina la tirada si la hay y vacía la mesa.
  - `shakeDetector()`: función pura que recibe aceleración y tiempo y dice si se ha agitado. Tres tirones de más de 12 m/s² en un segundo, cada uno en
    sentido contrario al anterior.
  - `watchShake(element, page)`: escucha `devicemotion` mientras exista la mesa y llama a `OnShaken`. Responde `on` si el
    sensor manda datos, `ask` si hay que pedir permiso (iPhone) o `none`. No se mira el navegador: Chrome también tiene `requestPermission`.
  - `askShakeOnClick(button, page)`: pide el permiso dentro del propio clic, como exige iPhone.
- `Components/DiceBoardView.razor` hace de puente y `Pages/Dice.razor` decide si hay dados que retirar.
- **Paquetes**: ninguno. **Datos guardados**: ninguno.

## Constitution Check

III: se amplía el módulo que ya existe. IV: pruebas antes. V: funciona sin conexión y con botón. I, II y VII: no aplican.

## Comprobación

bUnit para la página; Playwright para el módulo real con movimientos simulados; el usuario, en su teléfono.
