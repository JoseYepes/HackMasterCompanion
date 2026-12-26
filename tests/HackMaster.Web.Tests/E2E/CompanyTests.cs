using System.Text.Json;
using HackMaster.Api.Tests;
using HackMaster.Domain;
using HackMaster.Web.Tests.Accounts;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Los documentos de la compañía en un navegador real (F026). La API se simula; con la de verdad está en AccountJourneyTests.</summary>
[Trait("Category", "E2E")]
public sealed class CompanyTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private sealed record Sent(int SchemaVersion, AdvancedSheet Content);

    [E2EFact]
    public async Task Documents_Are_Written_And_Printed_Without_Overflow__F026_US1_US4_SC004()
    {
        var device = await TestDevice.OpenAsync(browser, new TestTokens(), null, nameof(Documents_Are_Written_And_Printed_Without_Overflow__F026_US1_US4_SC004));
        var page = device.Page;
        var saved = new Dictionary<string, AdvancedSheet>();
        await page.Context.RouteAsync(url => new Uri(url).AbsolutePath.StartsWith("/api/", StringComparison.Ordinal), async route =>
        {
            var path = new Uri(route.Request.Url).AbsolutePath;
            if (route.Request.Method == "PUT")
            {
                saved[path[(path.LastIndexOf('/') + 1)..]] = JsonSerializer.Deserialize<Sent>(route.Request.PostData!, JsonSerializerOptions.Web)!.Content;
            }

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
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
                    "/api/company" => JsonSerializer.Serialize(saved.Select(item => new { id = item.Key, author = new string('A', 80), updatedAt = DateTimeOffset.UtcNow, etag = "e1", schemaVersion = 1, payload = new CompanyDocument(item.Key, item.Value).Write() })),
                    _ => "",
                },
            });
        });
        await BrowserFixture.GoToAsync(page, "");
        await device.SignInAsync(TestAccount.New("Ana"));
        await Assertions.Expect(page.Locator("[data-testid=account-name]")).ToContainTextAsync("Ana");

        foreach (var document in CompanyLayout.Documents)
        {
            await page.Locator(".site-nav a[href=compania]").ClickAsync();
            var section = page.Locator($"[data-testid=company-{document.Id}]");
            await section.Locator("summary").ClickAsync();
            await section.Locator($"[data-testid=company-edit-{document.Id}]").ClickAsync();
            var form = page.Locator(".company-form");
            await form.WaitForAsync();
            foreach (var add in await form.Locator("[data-testid^=sheet-add-]").AllAsync())
            {
                await add.ClickAsync();
            }

            await Assertions.Expect(form.Locator(".sheet-rows > li")).ToHaveCountAsync(document.Blocks.OfType<SheetList>().Count());

            foreach (var input in await form.Locator("input, textarea").AllAsync())
            {
                await input.FillAsync(new string('x', 60));
            }

            await NoOverflowAsync(page, document.Id + "-editor");
            await page.Locator("[data-testid=company-save]").ClickAsync();
            await section.Locator("summary").ClickAsync();
            await Assertions.Expect(section.Locator(".print-block").First).ToBeVisibleAsync();
            await NoOverflowAsync(page, document.Id + "-lista");

            await section.Locator($"[data-testid=company-print-{document.Id}]").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid=company-print]")).ToBeVisibleAsync();
            await NoOverflowAsync(page, document.Id + "-imprimir");
            await page.EmulateMediaAsync(new() { Media = Media.Print });
            await Assertions.Expect(page.Locator("[data-testid=company-print]")).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".site-header")).ToBeHiddenAsync();
            await Assertions.Expect(page.Locator("[data-testid=company-print-now]")).ToBeHiddenAsync();
            if (Shots is { } folder)
            {
                await page.PdfAsync(new() { Path = Path.Combine(folder, $"compania-{document.Id}.pdf"), Format = "A4", PreferCSSPageSize = true });
            }

            await page.EmulateMediaAsync(new() { Media = Media.Screen });
        }

        Assert.Equal(CompanyLayout.Documents.Count, saved.Count);
        Assert.Empty(device.Blocked);
    }

    private static string? Shots => Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder ? folder : null;

    private static async Task NoOverflowAsync(IPage page, string where)
    {
        foreach (var viewport in Viewports.All)
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            Assert.True(widths[0] <= widths[1], $"{where} a {viewport.Width} px mide {widths[0]} px.");
            if (Shots is { } folder)
            {
                await page.ScreenshotAsync(new() { FullPage = true, Path = Path.Combine(folder, $"compania-{where}-{viewport.Width}.png") });
            }
        }
    }
}
