# Tareas: Política de privacidad (F014)

Bucle único. **Objetivo**: `/privacidad` y el enlace del pie, con pruebas en verde.
**Verificación**: `dotnet build -warnaserror`, `dotnet test --no-build`,
`dotnet format --verify-no-changes` y las pruebas de navegador con `HACKMASTER_E2E_URL`.
**Restricciones**: no se tocan Azure, Google Cloud, `wwwroot/appsettings.json`, `data/` ni las
pruebas existentes. **Límite**: 8 iteraciones.

- [x] T001 Prueba bUnit de la página: título, fecha, contenido obligatorio (dispositivo, Entra
  External ID, Cosmos DB en Europa occidental, invitación, «Mi cuenta», sin publicidad ni analítica,
  incidencias de GitHub) y ningún correo (`tests/HackMaster.Web.Tests/PrivacyPageTests.cs`). Verla fallar.
- [x] T002 Prueba bUnit del pie de `MainLayout` con el enlace «Privacidad». Verla fallar.
- [x] T003 Prueba de navegador: pulsar «Privacidad» en el pie desde otra pantalla (/habilidades) y ver la política, a
  390 y 820 px en los dos modos, sin desbordamiento (`E2E/PrivacyTests.cs`). Verla fallar.
- [x] T004 `Pages/Privacy.razor`, pie en `MainLayout.razor` y estilo en `app.css`.
- [x] T005 `pages.yml`: copiar `index.html` a `privacidad.html` para que `/privacidad` responda con
  código 200 (Google la comprueba; `404.html` responde 404).
- [x] T006 Verificación completa, `docs/ESTADO.md` y `docs/PRODUCTO.md`.
- [x] T007 Revisión independiente y aprobación del texto por el usuario antes de fusionar. Texto aprobado por el usuario el 2026-12-01.
