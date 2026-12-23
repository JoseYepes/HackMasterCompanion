using System.Text.Json;
using HackMaster.Web.Tests.E2E;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.Published;

/// <summary>
/// La publicación de pruebas y la de los usuarios se distinguen (F028,
/// specs/013-entorno-pruebas/contracts/entornos.md). La de pruebas se prepara con
/// <c>tools/pages/prepare-pruebas.sh</c> y su carpeta va en <c>HACKMASTER_PUBLISHED_PRUEBAS_DIR</c>.
/// </summary>
[Trait("Category", "Published")]
public sealed class TestEnvironmentTests(PublishedBrowserFixture fixture) : IClassFixture<PublishedBrowserFixture>
{
    private const string PruebasDir = "HACKMASTER_PUBLISHED_PRUEBAS_DIR";
    private const string UsersApi = "wonderful-desert-05f0bee0f";

    [PublishedFact(PruebasDir)]
    public async Task Test_Site_Shows_The_Notice_Everywhere_Without_Overflow__F028_FR007()
    {
        var browser = await fixture.BrowserAsync();
        using var site = new PublishedSite(PruebasDir);
        foreach (var viewport in Viewports.All)
        {
            foreach (var mode in new[] { "light", "dark" })
            {
                var page = await PublishedSite.NewPageAsync(browser, viewport);
                await page.AddInitScriptAsync($"localStorage.setItem('hackmaster.theme', JSON.stringify({{ schemaVersion: 1, mode: '{mode}' }}))");
                foreach (var path in new[] { "", "habilidades", "conjuntos", "estilos", "grimorio", "dudas", "dados", "fichas", "privacidad", "cuenta", "invitaciones", "conjuntos/nuevo", "fichas/nueva", "grimorio/reglas" })
                {
                    await page.GotoAsync(new Uri(site.AppUri, path).ToString());
                    await page.Locator("h1").First.WaitForAsync();
                    Assert.True(await page.Locator("[data-testid=test-environment]").IsVisibleAsync(), $"/{path}: falta la marca.");
                    var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
                    Assert.True(widths[0] <= widths[1], $"/{path} a {viewport.Width} px ({mode}): el contenido mide {widths[0]} px.");
                }

                await page.Context.CloseAsync();
            }
        }
    }

    [PublishedFact(PruebasDir)]
    public async Task Test_Site_Works_Offline_With_Its_Own_Files__F028_US1()
    {
        // Si la preparación cambiara archivos después de calcular sus resúmenes, el trabajador no se instalaría.
        var browser = await fixture.BrowserAsync();
        using var site = new PublishedSite(PruebasDir);
        var page = await PublishedSite.NewPageAsync(browser, Viewports.All.First());
        await page.GotoAsync(site.AppUri.ToString());
        await page.Locator("h1").First.WaitForAsync();
        var ready = await page.EvaluateAsync<bool>(
            "() => Promise.race([navigator.serviceWorker.ready.then(() => true), new Promise(resolve => setTimeout(() => resolve(false), 60000))])");
        Assert.True(ready, "El trabajador de servicio no llegó a activarse en 60 s.");

        await page.Context.SetOfflineAsync(true);
        await page.GotoAsync(new Uri(site.AppUri, "habilidades").ToString());

        await page.Locator("[data-testid=skill-row]").First.WaitForAsync();
        Assert.True(await page.Locator("[data-testid=test-environment]").IsVisibleAsync());
    }

    [PublishedFact(PruebasDir)]
    public void Test_Site_Has_Its_Own_Name_And_Never_Calls_The_Users_Api__F028_FR006_FR007()
    {
        var dir = Environment.GetEnvironmentVariable(PruebasDir)!;
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "manifest.webmanifest")));
        Assert.Equal("HackMaster Pruebas", manifest.RootElement.GetProperty("name").GetString());
        Assert.Equal("HM Pruebas", manifest.RootElement.GetProperty("short_name").GetString());
        Assert.Contains("<title>HackMaster Pruebas</title>", File.ReadAllText(Path.Combine(dir, "index.html")));

        using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "appsettings.Pruebas.json")));
        var api = settings.RootElement.GetProperty("Api").GetProperty("BaseUrl").GetString();
        Assert.StartsWith("https://", api);
        Assert.DoesNotContain(UsersApi, api);
    }

    [PublishedFact]
    public async Task Users_Site_Has_No_Trace_Of_The_Test_Environment__F028_FR007_FR012()
    {
        var browser = await fixture.BrowserAsync();
        using var site = new PublishedSite();
        var page = await PublishedSite.NewPageAsync(browser, Viewports.All.First());
        await page.GotoAsync(site.AppUri.ToString());
        await page.Locator("h1").First.WaitForAsync();

        Assert.Equal(0, await page.Locator("[data-testid=test-environment]").CountAsync());
        var dir = Environment.GetEnvironmentVariable(PublishedFactAttribute.DirVariable)!;
        Assert.False(File.Exists(Path.Combine(dir, "appsettings.Pruebas.json")));
        Assert.Contains(UsersApi, File.ReadAllText(Path.Combine(dir, "appsettings.json")));
    }
}
