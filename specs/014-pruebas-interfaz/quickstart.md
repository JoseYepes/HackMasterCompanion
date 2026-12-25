# Guía de comprobación: F017

1. Con la aplicación en marcha y el emulador (`tests/README.md`):

   ```
   dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=Accounts"
   HACKMASTER_BROWSER=webkit dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=WebKit"
   ```

2. Estropear a propósito el aislamiento (usar la misma cuenta para todos en `DataApi`) y ver que
   `Accounts` falla; deshacerlo (historia 1).
3. Contra la web de pruebas:
   `HACKMASTER_LIVE_URL=<dirección> dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=Live"`.
4. Hacer fallar una prueba en una rama y descargar su registro desde la CI (historia 3).
5. Lanzar 20 veces la verificación del mismo código, o 20 veces cada grupo, sin diferencias (SC-003).
