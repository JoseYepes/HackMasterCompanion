using System.Text.Json;
using HackMaster.Api.Tests;
using HackMaster.Domain;
using HackMaster.Web.Tests.Accounts;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// Buzón de sugerencias en un navegador real (F021): la captura se reduce y pierde sus datos ocultos, un archivo
/// que no es una imagen se explica y nada se desborda. La API se simula; con la de verdad está en AccountJourneyTests.
/// </summary>
[Trait("Category", "E2E")]
public sealed class SuggestionTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const string Hidden = "lugar-secreto";

    /// <summary>Una captura PNG más ancha de lo que se envía, con un texto oculto añadido al final del archivo.</summary>
    private static async Task<byte[]> ScreenshotAsync(IPage page)
    {
        var data = await page.EvaluateAsync<string>(
            """
            () => {
              const canvas = document.createElement('canvas');
              canvas.width = 3200; canvas.height = 1000;
              const context = canvas.getContext('2d');
              context.fillStyle = '#7a1f1f'; context.fillRect(0, 0, 3200, 1000);
              return canvas.toDataURL('image/png').split(',')[1];
            }
            """);
        return [.. Convert.FromBase64String(data), .. System.Text.Encoding.ASCII.GetBytes(Hidden)];
    }

    [E2EFact]
    public async Task The_Image_Is_Reduced_And_Nothing_Overflows__F021_US1_FR009()
    {
        var device = await TestDevice.OpenAsync(browser, new TestTokens(), null, nameof(The_Image_Is_Reduced_And_Nothing_Overflows__F021_US1_FR009));
        var page = device.Page;
        Suggestion? sent = null;
        await page.Context.RouteAsync(url => new Uri(url).AbsolutePath.StartsWith("/api/", StringComparison.Ordinal), async route =>
        {
            var path = new Uri(route.Request.Url).AbsolutePath;
            if (path == "/api/suggestions" && route.Request.Method == "POST")
            {
                sent = JsonSerializer.Deserialize<Suggestion>(route.Request.PostData!, JsonSerializerOptions.Web);
            }

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = route.Request.Method == "GET" ? 200 : 204,
                ContentType = "application/json",
                Headers = new Dictionary<string, string>
                {
                    ["Access-Control-Allow-Origin"] = BrowserFixture.BaseUri.GetLeftPart(UriPartial.Authority),
                    ["Access-Control-Allow-Methods"] = "GET, PUT, POST, DELETE, OPTIONS",
                    ["Access-Control-Allow-Headers"] = "*, " + HackMaster.Domain.Sync.ApiHeaders.Token + ", Content-Type, If-Match, If-None-Match",
                },
                Body = path switch
                {
                    "/api/me" => """{"name":"Ana","role":"player","suggestions":true}""",
                    "/api/data" => """{"items":[],"serverTime":1}""",
                    _ => "",
                },
            });
        });
        await BrowserFixture.GoToAsync(page, "");
        await device.SignInAsync(TestAccount.New("Ana"));
        await Assertions.Expect(page.Locator("[data-testid=account-name]")).ToContainTextAsync("Ana");
        await page.Locator(".site-nav a[href=dados]").ClickAsync();
        await page.Locator("[data-testid=suggestion-link]").ClickAsync();
        await page.Locator("[data-testid=suggestion-text]").FillAsync("Falta un dado");

        var input = page.Locator("[data-testid=suggestion-image]");
        await input.SetInputFilesAsync(new FilePayload { Name = "nota.txt", MimeType = "text/plain", Buffer = [1, 2, 3] });
        await Assertions.Expect(page.Locator("[data-testid=suggestion-problem]")).ToContainTextAsync("no es una imagen");
        await input.SetInputFilesAsync(new FilePayload { Name = "captura.png", MimeType = "image/png", Buffer = await ScreenshotAsync(page) });
        await Assertions.Expect(page.Locator("[data-testid=suggestion-preview]")).ToBeVisibleAsync();
        Assert.Equal(1600, await page.Locator("[data-testid=suggestion-preview]").EvaluateAsync<int>("async image => { await image.decode(); return image.naturalWidth; }"));

        foreach (var viewport in Viewports.All)
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            foreach (var mode in new[] { "light", "dark" })
            {
                var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
                Assert.True(widths[0] <= widths[1], $"/sugerencias a {viewport.Width} px mide {widths[0]} px.");
                if (Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder)
                {
                    await page.ScreenshotAsync(new() { FullPage = true, Path = Path.Combine(folder, $"sugerencia-{viewport.Width}-{mode}.png") });
                }

                // Alterna el modo sin salir de la página, para no perder lo escrito.
                await page.Locator("header button[aria-label^='Cambiar a modo']").ClickAsync();
            }
        }

        await page.Locator("[data-testid=suggestion-send]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=suggestion-sent]")).ToBeVisibleAsync();

        Assert.NotNull(sent);
        Assert.Null(sent.Problem());
        Assert.Equal(("Falta un dado", "dados", false), (sent.Text, sent.Screen, sent.WithName));
        Assert.NotEqual("desconocida", sent.Version);
        Assert.DoesNotContain(Hidden, System.Text.Encoding.Latin1.GetString(sent.Image!), StringComparison.Ordinal);
        Assert.Empty(device.Blocked);
    }
}
