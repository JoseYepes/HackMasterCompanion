using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>«Mi grimorio» en un navegador real, con los conjuros de verdad: se guarda, se asigna y nada se desborda (F024).</summary>
[Trait("Category", "E2E")]
public sealed class BookTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const string Mage =
        """{"schemaVersion":3,"characters":[{"id":"c1","name":"Elminster","level":3,"abilities":{"INT":{"score":9}},"skills":[],"createdAt":"2026-12-26T10:00:00Z","updatedAt":"2026-12-26T10:00:00Z"}]}""";

    private static async Task AssertNoOverflowAsync(IPage page, string where)
    {
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"{where}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
    }

    [E2EFact]
    public async Task A_Book_Is_Made_Assigned_And_Kept_Without_Overflow__F024_SC001_FR010()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            var size = $"{viewport.Width} px en modo {mode}";
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
            await BrowserFixture.GoToAsync(page, "magia");
            await page.EvaluateAsync("async json => (await import('./js/characters.js')).set('hackmaster.characters', json)", Mage);
            await page.Locator("[data-testid=grimoire-books-link]").ClickAsync();
            await page.Locator("[data-testid=books-empty]").WaitForAsync();
            await page.Locator("[data-testid=book-new]").ClickAsync();
            await page.Locator("[data-testid=book-name]").FillAsync("Tomo de tapas rojas con un nombre bien largo");

            // Tres conjuros de verdad: uno de nivel 1, uno de nivel 9 y un truco.
            foreach (var level in new[] { "1", "9", "0" })
            {
                await page.Locator("[data-testid=book-search-level]").SelectOptionAsync(level);
                await page.Locator("[data-testid=book-result] button:enabled").First.ClickAsync();
            }

            await Assertions.Expect(page.Locator("[data-testid=book-spell]")).ToHaveCountAsync(3);
            foreach (var button in await page.Locator("[data-testid=book-spell-roll]").AllAsync())
            {
                await button.ClickAsync();
            }

            await Assertions.Expect(page.Locator("[data-testid=book-space]")).Not.ToContainTextAsync("sin páginas");
            await page.Locator("[data-testid=book-character]").SelectOptionAsync("c1");
            await Assertions.Expect(page.Locator("[data-testid=book-warning]")).ToContainTextAsync("MJ 18");

            await page.Locator("[data-testid=making-toggle]").CheckAsync();
            await Assertions.Expect(page.Locator("[data-testid=making-result]")).ToContainTextAsync("700 po");
            foreach (var summary in await page.Locator("details.skill-more summary").AllAsync())
            {
                await summary.ClickAsync();
            }

            await page.Locator("[data-testid=making-feature-metal-lock]").CheckAsync();
            await page.Locator("[data-testid=making-cover]").SelectOptionAsync("Special");
            await page.Locator("[data-testid=making-lock-cost]").FillAsync("100");
            await AssertNoOverflowAsync(page, $"editor de un libro a {size}");
            if (Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder)
            {
                await page.ScreenshotAsync(new() { FullPage = true, Path = Path.Combine(folder, $"libro-{viewport.Width}-{mode}.png") });
            }

            await page.Locator("[data-testid=book-save]").ClickAsync();
            await page.Locator("[data-testid=book-row]").WaitForAsync();
            await page.ReloadAsync();
            await Assertions.Expect(page.Locator("[data-testid=book-row]")).ToContainTextAsync("Elminster");
            await AssertNoOverflowAsync(page, $"/magia/mi-grimorio a {size}");

            await BrowserFixture.GoToAsync(page, "fichas/c1");
            await page.Locator("[data-testid=character-books] a").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid=book-spell]")).ToHaveCountAsync(3);
            await Assertions.Expect(page.Locator("[data-testid=making-lock-cost]")).ToHaveValueAsync("100");
            await page.Context.CloseAsync();
        }
    }
}
