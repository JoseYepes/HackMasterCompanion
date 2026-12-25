using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using HackMaster.Domain.Sync;
using HackMaster.Web.Tests.E2E;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.Live;

/// <summary>Prueba contra una dirección ya publicada; se omite sin <c>HACKMASTER_LIVE_URL</c>.</summary>
public sealed class LiveFactAttribute : FactAttribute
{
    public const string UrlVariable = "HACKMASTER_LIVE_URL";

    public LiveFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(UrlVariable)))
        {
            Skip = $"Comprobación de lo publicado: define {UrlVariable} (ver tests/README.md).";
        }
    }
}

/// <summary>
/// Lo esencial de la dirección real después de publicar (F017, historia 2). Solo lee: no inicia sesión
/// ni guarda nada en la nube, porque también se ejecuta en la web de los usuarios (FR-004).
/// </summary>
[Trait("Category", "Live")]
public sealed class LiveSiteTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static Uri Site(string path = "") =>
        new(new Uri(Environment.GetEnvironmentVariable(LiveFactAttribute.UrlVariable)!.TrimEnd('/') + "/"), path);

    private async Task<IPage> OpenAsync(string path, string test)
    {
        var page = await browser.NewPageAsync(Viewports.Phone, test);
        await page.GotoAsync(Site(path).ToString());
        await page.Locator("h1").First.WaitForAsync();
        return page;
    }

    [LiveFact]
    public async Task Search_Finds_A_Skill_And_Opens_It__F017_US2_1()
    {
        var page = await OpenAsync("habilidades", "busqueda");

        await page.Locator("[data-testid=search-input]").FillAsync("botanica");
        var first = page.Locator("[data-testid=skill-row]").First;
        await Assertions.Expect(first.Locator(".skill-name")).ToContainTextAsync("Botánica");
        await first.Locator("a").ClickAsync();

        await Assertions.Expect(page.Locator("h1")).ToContainTextAsync("Botánica");
    }

    [LiveFact]
    public async Task An_Inner_Address_Opens_Directly__F017_US2_1()
    {
        var page = await OpenAsync("grimorio", "direccion-interna");

        await Assertions.Expect(page.Locator("h1")).ToContainTextAsync("Grimorio");
    }

    [LiveFact]
    public async Task Dice_Can_Be_Rolled__F017_US2_1()
    {
        var page = await OpenAsync("dados", "tirada");

        await page.Locator("[data-testid=dice-formula]").FillAsync("2d6+3");
        await page.Locator("[data-testid=dice-formula]").PressAsync("Enter");

        await Assertions.Expect(page.Locator("[data-testid=dice-total]")).ToHaveTextAsync(new Regex(@"^\s*\d+\s*$"));
    }

    [LiveFact]
    public async Task Privacy_Policy_Answers_200__F017_US2_2_F014()
    {
        // Google la comprueba: tiene que responder 200, no la página 404 que también carga la aplicación.
        using var response = await Http.GetAsync(Site("privacidad"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await OpenAsync("privacidad", "privacidad");
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Política de privacidad");
    }

    [LiveFact]
    public async Task The_Api_Rejects_Requests_Without_A_Session__F017_US2_3()
    {
        var api = await ApiAddressAsync();
        var page = await OpenAsync("", "api");

        // Desde la propia página y con la cabecera del token, para comprobar también CORS.
        var status = await page.EvaluateAsync<int>(
            "async ([url, header]) => (await fetch(url, { headers: { [header]: 'no-valido' } })).status",
            new[] { new Uri(api, "/api/me").ToString(), ApiHeaders.Token });

        Assert.Equal(401, status);
    }

    // La web de pruebas añade appsettings.Pruebas.json; en la de los usuarios no existe.
    private static async Task<Uri> ApiAddressAsync()
    {
        foreach (var file in new[] { "appsettings.Pruebas.json", "appsettings.json" })
        {
            using var response = await Http.GetAsync(Site(file));
            if (response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                using var settings = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return new Uri(settings.RootElement.GetProperty("Api").GetProperty("BaseUrl").GetString()!);
            }
        }

        throw new InvalidOperationException("La web publicada no tiene configuración.");
    }
}
