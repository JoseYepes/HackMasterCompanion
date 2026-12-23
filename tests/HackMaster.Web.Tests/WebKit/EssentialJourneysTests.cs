using System.Text.RegularExpressions;
using HackMaster.Web.Tests.E2E;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.WebKit;

/// <summary>Prueba con el motor de Safari; se omite si <c>HACKMASTER_BROWSER</c> no es <c>webkit</c>.</summary>
public sealed class WebKitFactAttribute : FactAttribute
{
    public WebKitFactAttribute()
    {
        if (!BrowserFixture.UsesWebKit || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(E2EFactAttribute.UrlVariable)))
        {
            Skip = $"Motor de Safari: define {E2EFactAttribute.UrlVariable} y {BrowserFixture.BrowserVariable}=webkit (ver tests/README.md).";
        }
    }
}

/// <summary>
/// Recorridos esenciales con el motor del iPhone (F017, historia 4): buscar, guardar un conjunto, guardar
/// una ficha y tirar dados. Sin 3D ni sonido, que en este motor de pruebas no son como en el teléfono.
/// </summary>
[Trait("Category", "WebKit")]
public sealed class EssentialJourneysTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static async Task NoOverflowAsync(IPage page)
    {
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"{page.Url}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
    }

    [WebKitFact]
    public async Task Search_Finds_A_Skill_And_Opens_It__F017_US4()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "habilidades");

        await page.Locator("[data-testid=search-input]").FillAsync("botanica");
        var first = page.Locator("[data-testid=skill-row]").First;
        await Assertions.Expect(first.Locator(".skill-name")).ToContainTextAsync("Botánica");
        await NoOverflowAsync(page);
        await first.Locator("a").ClickAsync();

        await Assertions.Expect(page.Locator("h1")).ToContainTextAsync("Botánica");
        await NoOverflowAsync(page);
    }

    [WebKitFact]
    public async Task A_Saved_Character_Is_Still_There_After_Reloading__F017_US4()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "fichas/nueva");
        await page.Locator("[data-testid=character-name]").FillAsync("Grimbold");
        await NoOverflowAsync(page);
        await page.Locator("[data-testid=character-save]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=character-row]")).ToContainTextAsync("Grimbold");
        await NoOverflowAsync(page);

        await page.ReloadAsync();

        await Assertions.Expect(page.Locator("[data-testid=character-row]")).ToContainTextAsync("Grimbold");
        await NoOverflowAsync(page);
    }

    [WebKitFact]
    public async Task A_Saved_Suite_Is_Still_There_After_Reloading__F017_US4()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "conjuntos/nuevo");
        foreach (var skill in new[] { "alquimia", "herbalismo" })
        {
            await page.Locator("[data-testid=suite-search]").FillAsync(skill);
            await page.Locator("[data-testid=suite-result] button").First.ClickAsync();
        }

        await page.Locator("[data-testid=suite-name]").FillAsync("Fallo a propósito");
        await NoOverflowAsync(page);
        await page.Locator("[data-testid=suite-save]").ClickAsync();
        await page.WaitForURLAsync(new Regex("/conjuntos/prueba-safari$"));

        await page.ReloadAsync();

        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Prueba Safari");
        await NoOverflowAsync(page);
    }

    [WebKitFact]
    public async Task A_Roll_Stays_In_The_History_After_Reloading__F017_US4()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "dados");
        await page.Locator("[data-testid=dice-formula]").FillAsync("2d6+3");
        await page.Locator("[data-testid=dice-formula]").PressAsync("Enter");
        await Assertions.Expect(page.Locator("[data-testid=dice-total]")).ToHaveTextAsync(new Regex(@"^\s*\d+\s*$"));
        await NoOverflowAsync(page);

        await page.ReloadAsync();

        await Assertions.Expect(page.Locator("[data-testid=history-row]").First).ToContainTextAsync("2d6+3");
        await NoOverflowAsync(page);
    }
}
