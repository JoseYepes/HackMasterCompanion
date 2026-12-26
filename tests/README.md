# Pruebas

| Proyecto | Qué prueba | Herramienta |
|---|---|---|
| `HackMaster.Domain.Tests` | Reglas del dominio: normalización de texto, búsqueda y filtros | xUnit |
| `HackMaster.DataImport.Tests` | Importador de la hoja de cálculo (con libros creados en memoria) | xUnit |
| `HackMaster.Web.Tests` | Componentes y páginas, con datos de prueba (`TestData.cs`) | bUnit |
| `HackMaster.Web.Tests/E2E` | Flujos críticos en un navegador real, a 390 px y 820 px | Playwright |
| `HackMaster.Web.Tests/{Accounts,WebKit,Live,Published}` | Con cuenta, motor de Safari, dirección real y sitio publicado | Playwright |

Los valores de `TestData.cs` son inventados: solo sirven para las pruebas y no son datos del juego.

## Pruebas habituales

```
dotnet build -warnaserror
dotnet test --no-build
```

Las pruebas de navegador (`E2E`) aparecen como **omitidas** mientras no esté definida la variable
de entorno `HACKMASTER_E2E_URL`. Es lo esperado: así `dotnet test` funciona en cualquier equipo.

## Pruebas de navegador (Playwright)

Necesitan los datos reales en `data/` (por ejemplo, esperan 343 habilidades).

1. Construir y, solo la primera vez, instalar Chromium para Playwright (descarga unos 150 MB;
   ya instalado ocupa unos 700 MB en `%LOCALAPPDATA%\ms-playwright`):

   ```
   dotnet build tests/HackMaster.Web.Tests
   pwsh tests/HackMaster.Web.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
   ```

   En Windows sin PowerShell 7 se puede usar `powershell` en lugar de `pwsh`.

2. Arrancar la aplicación en otra terminal:

   ```
   dotnet run --project src/HackMaster.Web --launch-profile http
   ```

3. Indicar dónde está la aplicación y ejecutar solo las pruebas de navegador:

   ```
   $env:HACKMASTER_E2E_URL = "http://localhost:5238/"
   dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=E2E|Category=Timed"
   ```

   En bash: `HACKMASTER_E2E_URL=http://localhost:5238/ dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=E2E|Category=Timed"`.

En GitHub, el trabajo `e2e` de `.github/workflows/ci.yml` hace estos mismos pasos en cada pull request, a
la vez para cuatro grupos (`E2E`, `Timed`, `Accounts` y `WebKit`). Allí `tools/tests/run-category.sh` falla
también si alguna prueba se omite.

xUnit ejecuta varias clases a la vez. Las que miden tiempo llevan `[Collection(TimedTests.Name)]` y la categoría
`Timed`: van solas, para que otros navegadores no les quiten potencia.

Si una prueba falla en GitHub, su ejecución guarda durante 7 días un archivo `registro-…` con los pasos y
capturas de cada página: se descomprime y se abre en <https://trace.playwright.dev>. En local se graba
definiendo `HACKMASTER_TRACES` con una carpeta. Las comprobaciones esperan hasta 20 s
(`BrowserFixture.ExpectTimeout`); no añadas esperas sueltas más cortas.

Las pruebas comprueban, entre otras cosas, que ninguna pantalla se desborda en horizontal a 390 px
ni a 820 px (FR-026) y que la búsqueda, los filtros y el botón de volver atrás funcionan con los
datos reales.

Las pruebas de los dados 3D (`Dice3DTests`) dibujan con WebGL por software (SwiftShader), porque el
equipo de GitHub no tiene tarjeta gráfica; el navegador se abre con `--enable-unsafe-swiftshader`.
Si después de recompilar la aplicación falla la carga de `js/dice3d.js`, reinicia la aplicación.

Estilo de fantasía heroica (F007):

- `ThemeContrastTests` (sin navegador) lee `wwwroot/css/app.css` y comprueba que cada color de los
  dos modos se lee sobre su fondo (contraste de WCAG 2.1) y que ninguna regla usa colores sueltos.
- `ThemeTests` (navegador) comprueba que las letras son propias y no se pide nada a otros sitios,
  que el modo guardado se aplica antes de pintar, que se recuerda, que sin elección se sigue al
  dispositivo y que la mesa de dados cambia con el modo.
- `NoHorizontalOverflowTests` recorre las pantallas en modo normal y en modo noche.

Dados personalizables y sonido (F008):

- `DiceLookTests` (dominio) y `StoredDataTests`: aspecto de los dados, contraste de los números y
  historial versión 3.
- `DiceLookPanelTests` (bUnit): el panel «Aspecto de los dados» con el módulo 3D simulado.
- `E2E/DiceLookTests`: materiales, efectos al penetrar, aura, sonidos programados (el módulo los
  apunta en `heardSounds`, así que no hace falta oírlos) y calidad baja.
- `SoundFilesTests`: las grabaciones de `wwwroot/sounds/` que usa el módulo existen, están en su README
  con licencia CC0, ninguna sobra y pesan menos de 400 KB.
- `E2E/Dice3DTests`: las 1 000 tiradas comprueban además que la malla redondeada apoya en los
  mismos planos que el poliedro con el que rueda.

Fichas de PJ (F004):

- `CharacterTests` y `CharacterStorageTests` (dominio): qué impide guardar una ficha, la copia,
  exportar e importar idéntica y la migración del formato de la versión 1 a la 2.
- `PlayerCharactersTests` y `CharacterPagesTests` (bUnit): guardar, releer antes de escribir,
  duplicar, borrar, exportar e importar, con IndexedDB simulado.
- `E2E/CharacterTests`: con IndexedDB real, la ficha sigue al recargar; exportar, borrar e importar
  da el mismo archivo sin pedir nada a otros sitios; la copia es independiente; sin desbordamiento a
  390 y 820 px en los dos modos.

Fichas con reglas (F005):

- `HonorDieTests` y `SkillRulesTests` (dominio): dados de la Tabla 5C, maestría (ejemplo de Corte a
  la yugular del MJ p. 100, media a la baja, tope de 125 %), niveles y prueba de habilidad, con la
  página del MJ en el nombre de cada prueba.
- `CharacterStorageTests`: formato de fichas versión 3 (Dado de Honor y mejoras) y migraciones.
- `CharacterPagesTests` (bUnit): Dado de Honor, maestría calculada, mejoras tiradas y apuntadas,
  maestría escrita de F004 y prueba de habilidad guardada en el historial.
- `E2E/CharacterTests`: el flujo completo en el navegador, hasta ver la tirada en `/dados`.

Ficha avanzada (F020):

- `AdvancedSheetTests`, `CharacterStorageTests`, `LocalDocsTests` y `SyncMergeTests` (dominio): la definición de los apartados,
  el formato de fichas versión 4 y que una aplicación sin actualizar no borre lo avanzado al sincronizar.
- `AdvancedSheetPagesTests` (bUnit): escribir, filas, aviso al salir, qué apartados se imprimen y que en papel sale todo lo escrito.
- `E2E/AdvancedSheetTests`: recargar y exportar, desbordamiento con todo abierto y el papel: A4, negro sobre blanco, letra de
  8 pt o más, huecos para escribir y nada cortado. Con `HACKMASTER_PDF` guarda el PDF en esa ruta para mirarlo.
- Hoja básica (F012): `BasicSheetTests` (bUnit), cada dato en su hueco y las filas de más; en `E2E/AdvancedSheetTests`, dos páginas A4
  con una ficha vacía y con una llena.

Magia (F009 y F023, antes «Grimorio»):

- `SpellQueryTests` (dominio): búsqueda sin acentos ni mayúsculas y filtros de clase, nivel y escuela.
- `SpellImportTests` (importador): la hoja `Hackconjuros.xlsx`, campos pendientes con «?», errores y
  la orden `DataImport conjuros`.
- `CreationImportTests` (importador): la hoja `Hackpersonajes.xlsx` (razas, clases, talentos y dudas) y la orden `DataImport personajes`.
- `CreationDataTests`, `CreationAbilityTests`, `CreationChoiceTests`, `CreationPointsTests` y `CreationFinishTests` (dominio): datos y reglas
  para crear un personaje (F010). `CharacterCreatorTests` y `E2E/CreatorTests`: el asistente, en bUnit y en el navegador.
- `GrimoirePagesTests` (bUnit) y `E2E/GrimoireTests`: lista, filtros en la dirección, direcciones antiguas de `/grimorio`,
  ficha, reglas y desbordamiento.

Aplicación instalable y sin conexión (F013):

- `PwaFilesTests` (sin navegador): la descripción de la aplicación (`manifest.webmanifest`), sus iconos
  de 192 y 512 px y el de la pestaña (el yelmo de F018, entero dentro de lo que Android no recorta), los enlaces de `index.html` y que el trabajador de servicio de desarrollo no guarda
  nada.
- `PwaComponentsTests` (bUnit): botón «Instalar», notas de iPhone y Android, aviso «Hay una versión nueva» e
  «Iniciar sesión» sin conexión, con `js/pwa.js` simulado.
- `Published/OfflineTests` (`Category=Published`): el **sitio publicado** con su ruta base, servido por
  un servidor de prueba incluido en las pruebas (como GitHub Pages, con `404.html`). Comprueba, sin
  conexión, todas las pantallas a 390 y 820 px; qué guarda el trabajador de servicio (nada de
  `authentication/` ni de otros sitios); que Chromium no ve errores de instalabilidad; y que una versión
  nueva muestra el aviso y «Actualizar» la carga sin perder lo guardado. Se omite sin
  `HACKMASTER_PUBLISHED_DIR`:

  ```
  dotnet publish src/HackMaster.Web -c Release -o publish
  bash tools/pages/apply-base-path.sh publish/wwwroot /HackMasterCompanion/
  $env:HACKMASTER_PUBLISHED_DIR = "$PWD/publish/wwwroot"
  dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=Published"
  ```

  En GitHub lo hace el trabajo `published` de `.github/workflows/ci.yml`.

Entorno de pruebas (F028):

- `InfraTests` (API): RU/s de los dos entornos, que `pruebas.bicep` no toca los recursos de los usuarios
  y que cada flujo publica solo desde su rama.
- `TestEnvironmentNoticeTests` (bUnit): la marca «Entorno de pruebas».
- `Published/TestEnvironmentTests` (`Category=Published`): la web de pruebas publicada, con su marca, su
  nombre y su API, y la de los usuarios sin rastro de ella. Las de pruebas se omiten sin
  `HACKMASTER_PUBLISHED_PRUEBAS_DIR`. `prepare-pruebas.sh` cambia archivos de `src/`: úsalo en una copia
  del repositorio.

  ```
  bash tools/pages/prepare-pruebas.sh https://pruebas.example/
  dotnet publish src/HackMaster.Web -c Release -o publish-pruebas -p:WasmApplicationEnvironmentName=Pruebas
  bash tools/pages/apply-base-path.sh publish-pruebas/wwwroot /HackMasterCompanion/
  ```

  En GitHub lo hace el trabajo `published-pruebas`.

Pruebas de interfaz automáticas (F017):

- `Accounts/AccountJourneyTests` (`Category=Accounts`): los recorridos con cuenta a 390 px. `TestDevice`
  simula Entra dentro del navegador, con cuentas inventadas, y pasa las peticiones de la API a `DataApi`, el
  código real, contra el emulador de Cosmos DB. Todo lo que no esté simulado se corta y hace fallar la prueba,
  así que nunca llegan a Entra ni a los datos de los usuarios. Necesitan la aplicación en marcha,
  `HACKMASTER_E2E_URL` y `COSMOS_EMULATOR_ENDPOINT` (más abajo, en F006).
- `WebKit/EssentialJourneysTests` (`Category=WebKit`): lo esencial con el motor de Safari. Necesita instalar
  ese navegador (`playwright.ps1 install webkit`) y `HACKMASTER_BROWSER=webkit`.
- `Live/LiveSiteTests` (`Category=Live`): lo esencial de una dirección ya publicada. Solo lee: no inicia sesión
  ni guarda nada. `live.yml` las ejecuta después de cada publicación; a mano:

  ```
  $env:HACKMASTER_LIVE_URL = "https://joseyepes.github.io/HackMasterCompanion/"
  dotnet test tests/HackMaster.Web.Tests --no-build --filter "Category=Live"
  ```

**Qué se sigue mirando a mano:** entrar de verdad con Google y con Microsoft, solo cuando cambie el inicio de
sesión, y la instalación, el sonido y los dados 3D en un teléfono real.

Cuentas y sincronización (F006):

- `Sync/*Tests` (dominio): claves por cuenta, cola de cambios pendientes y reglas de fusión (gana el
  cambio más reciente; en empate, la nube).
- `ChronicleTests` (F025), en tres sitios: límites y tipos de archivo (dominio), permisos y adjuntos (API, casi todas con el emulador)
  y escribir una entrada sin desbordamiento (`E2E`, con la API simulada). El recorrido con dos cuentas está en `AccountJourneyTests`.
- `CompanyTests` (F026): apartados y límites (dominio), permisos y cambios a la vez (API, con el emulador) y escribir e imprimir los cuatro
  documentos sin desbordamiento (`E2E`, con la API simulada). El recorrido con dos cuentas está en `AccountJourneyTests`.
- `HackMaster.Api.Tests`: validación del token con una clave de prueba, CORS y, contra el emulador de
  Cosmos DB, datos, aislamiento entre cuentas, invitaciones, exportar y borrar. Las pruebas del
  emulador se saltan si no está. Para ejecutarlas:

  ```
  docker run -d --name hm-cosmos -p 8081:8081 mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-preview
  $env:COSMOS_EMULATOR_ENDPOINT = "http://localhost:8081"
  dotnet test tests/HackMaster.Api.Tests
  ```
