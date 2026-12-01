using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// La política de privacidad se abre desde el pie de cualquier pantalla, sin sesión, y no se
/// desborda a 390 ni a 820 px en ninguno de los dos modos (F014 FR-002, FR-006).
/// </summary>
[Trait("Category", "E2E")]
public sealed class PrivacyTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [E2EFact]
    public async Task Footer_Link_From_Another_Screen_Opens_The_Policy_Without_Overflow__FR002_FR006()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            var where = $"{viewport.Width} px en modo {mode}";
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");

            await BrowserFixture.GoToAsync(page, "habilidades");
            await page.Locator("footer.site-footer [data-testid=privacy-link]").ClickAsync();

            await page.Locator("h1", new() { HasText = "Política de privacidad" }).WaitForAsync();
            Assert.EndsWith("/privacidad", new Uri(page.Url).AbsolutePath, StringComparison.Ordinal);
            Assert.Equal(mode, await page.EvaluateAsync<string?>("() => document.documentElement.dataset.theme"));
            var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            Assert.True(widths[0] <= widths[1], $"/privacidad a {where}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");

            await page.CloseAsync();
        }
    }

    [E2EFact]
    public async Task Privacy_Policy_Opens_Directly_By_Its_Address__FR001()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);

        await BrowserFixture.GoToAsync(page, "privacidad");

        await page.Locator("h1", new() { HasText = "Política de privacidad" }).WaitForAsync();
        await page.CloseAsync();
    }
}
