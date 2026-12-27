# Implementation Plan: Entrada con contraseña del grupo (F031)

**Branch**: `032-entrada-con-contrasena` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

- **API**: `AccessPassword.cs` (comparación y tope de fallos) y `DataApi.Password.cs`. **Azure**: nada nuevo; dos ajustes. **Paquetes**: ninguno.
- **Web**: `AccountSync` (`PasswordHint`, `EnterWithPasswordAsync`), `AccountNotices`, `Invitations` y `Privacy`.
- **Ajustes**: secretos `ACCESS_PASSWORD` y `ACCESS_HINT` de GitHub, los mismos para pruebas y usuarios. Sin contraseña no se envía ninguno.

| Ruta | Quién | Qué hace | Errores |
|---|---|---|---|
| `GET me` | sin invitación | el 403 lleva además `passwordHint`: nulo si no hay contraseña o fue rechazado; vacío si no hay pista | |
| `POST access-password` `{ "password" }` | sin invitación | invita como jugador; ya invitado, responde igual | 400 `invalid-json`, 403 `wrong-password`, `rejected` o `removed`, 404 `password-closed`, 429 `too-many` |
| `GET invitations` | administrador | cada una lleva `byPassword` | |

## Decisiones

- **Quitar una invitación deja una marca** en la partición `_requests`: la huella SHA-256 del correo, no el correo. Invitar a mano o aceptar una solicitud la borra.
- **Se comparan huellas en tiempo constante**, tras quitar espacios y pasar a mayúsculas.
- **Un fallo se apunta antes de comparar** y se borra al acertar: muchos intentos a la vez no se saltan el tope.
- **Tras invitar se vuelven a mirar la marca y la solicitud**: si el administrador quitó o rechazó a la cuenta mientras tanto, se deshace.
- **Quien agota los intentos puede pedir acceso** (F029).

## Constitution Check

III: sin capas nuevas. IV: pruebas antes. V: sin cuenta todo sigue igual. VII: sin recursos nuevos ni secretos en el repositorio. I y II: no aplican.
