namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// Pantallas de la cuenta en el navegador con el inicio de sesión configurado en
/// <c>wwwroot/appsettings.json</c> (F006 FR-001, FR-016): la cabecera ofrece iniciar sesión y las
/// páginas nuevas no se desbordan a 390 ni a 820 px. El modo sin configurar (FR-012) lo comprueban
/// las pruebas bUnit de <c>Account/AccountPagesTests</c>.
/// </summary>
[Trait("Category", "E2E")]
public sealed class AccountTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [E2EFact]
    public async Task Header_Offers_Sign_In_Without_Session__F006_FR001()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);

        await BrowserFixture.GoToAsync(page, string.Empty);

        Assert.Equal("Iniciar sesión", (await page.Locator("[data-testid=sign-in]").InnerTextAsync()).Trim());
    }

    [E2EFact]
    public async Task Account_Pages_Do_Not_Overflow__F006_FR016()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");

            // «authentication/login» ya no se abre aquí: lleva a la página de Microsoft, fuera de la
            // aplicación. La página de sesión se comprueba con su mensaje de sesión cerrada.
            foreach (var uri in new[] { "cuenta", "invitaciones", "authentication/logout-succeeded" })
            {
                await BrowserFixture.GoToAsync(page, uri);
                await page.Locator("h1").First.WaitForAsync();
                var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
                Assert.True(widths[0] <= widths[1], $"/{uri} a {viewport.Width} px en modo {mode}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
            }
        }
    }
}
