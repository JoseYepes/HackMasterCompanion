using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// Los estilos de combate están al final de «Conjuntos de habilidades» (F019): la dirección antigua y la
/// vuelta desde una ficha dejan ese apartado a la vista, sin desbordamiento.
/// </summary>
[Trait("Category", "E2E")]
public sealed class StylesInSuitesTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [E2EFact]
    public async Task Styles_Address_And_Way_Back_Show_The_Styles_Section__F019_FR006_FR007()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
            var title = page.Locator("[data-testid=combat-styles] h2");

            await BrowserFixture.GoToAsync(page, "estilos");
            await Assertions.Expect(title).ToBeInViewportAsync();
            Assert.Equal(5, await page.Locator("[data-testid=style-row]").CountAsync());
            await AssertNoOverflowAsync(page, $"/estilos a {viewport.Width} px ({mode})");

            // Ficha de un estilo y vuelta: los conjuntos ya están leídos, sin la espera de la primera vez.
            await page.Locator("[data-testid=style-row] a").First.ClickAsync();
            await page.Locator(".back a").ClickAsync();
            await Assertions.Expect(title).ToBeInViewportAsync();
            await Assertions.Expect(title).ToBeFocusedAsync();

            // Desde el menú se entra por arriba.
            await page.Locator(".site-nav a[href=conjuntos]").ClickAsync();
            await Assertions.Expect(page.Locator("h1")).ToBeInViewportAsync();
            await Assertions.Expect(title).Not.ToBeInViewportAsync();

            // Atrás después de una búsqueda: los estilos vuelven a estar todos y a la vista (revisión independiente).
            await page.Locator("[data-testid=search-input]").FillAsync("herbal");
            await Assertions.Expect(page.Locator("[data-testid=style-row]")).ToHaveCountAsync(0);
            await page.GoBackAsync();
            await Assertions.Expect(page.Locator("[data-testid=style-row]")).ToHaveCountAsync(5);
            await Assertions.Expect(title).ToBeInViewportAsync();

            // Abierta por su dirección, la página empieza por arriba.
            await BrowserFixture.GoToAsync(page, "conjuntos");
            await page.Locator("[data-testid=style-row]").First.WaitForAsync();
            await Assertions.Expect(page.Locator("h1")).ToBeFocusedAsync();
            await page.WaitForTimeoutAsync(300);
            await Assertions.Expect(title).Not.ToBeFocusedAsync();
            await Assertions.Expect(title).Not.ToBeInViewportAsync();
            await page.CloseAsync();
        }
    }

    private static async Task AssertNoOverflowAsync(IPage page, string where)
    {
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"{where}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
    }
}
