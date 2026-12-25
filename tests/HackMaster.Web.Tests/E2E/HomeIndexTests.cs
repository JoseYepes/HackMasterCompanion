using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Desde el índice del inicio se llega a todas las pestañas, sin desbordamiento (F022).</summary>
[Trait("Category", "E2E")]
public sealed class HomeIndexTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [E2EFact]
    public async Task Every_Section_Opens_From_The_Home_Index__F022_FR002_FR004()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
            await BrowserFixture.GoToAsync(page, string.Empty);
            Assert.Equal(mode, await page.EvaluateAsync<string?>("() => document.documentElement.dataset.theme"));
            var cards = page.Locator("[data-testid=home-section]");
            var count = await cards.CountAsync();
            Assert.True(count > 0, "El inicio no tiene índice.");
            var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            Assert.True(widths[0] <= widths[1], $"Inicio a {viewport.Width} px ({mode}): el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");

            for (var i = 0; i < count; i++)
            {
                var name = (await cards.Nth(i).Locator(".section-name").InnerTextAsync()).Trim();

                // La primera, con el teclado. En las demás se toca la frase, no el nombre: toda la tarjeta es el enlace.
                if (i == 0)
                {
                    await cards.Nth(i).PressAsync("Enter");
                }
                else
                {
                    await cards.Nth(i).Locator(".section-description").ClickAsync();
                }

                await Assertions.Expect(page.Locator("h1")).ToContainTextAsync(name);
                await page.Locator(".site-name").ClickAsync();
                await cards.First.WaitForAsync();
            }

            await page.CloseAsync();
        }
    }
}
