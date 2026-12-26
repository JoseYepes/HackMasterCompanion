using System.Text.Json;
using HackMaster.Api.Tests;
using HackMaster.Domain;
using HackMaster.Web.Tests.Accounts;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// La crónica en un navegador real (F025): la imagen se reduce, el Excel se sube tal cual y nada se desborda. La API se
/// simula; con la de verdad está en AccountJourneyTests.
/// </summary>
[Trait("Category", "E2E")]
public sealed class ChronicleTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static readonly byte[] Xlsx = [0x50, 0x4B, 0x03, 0x04, 1, 2, 3];
    private static readonly string LongName = new('t', 100);

    private sealed record Sent(int SchemaVersion, ChronicleEntry Entry);

    [E2EFact]
    public async Task An_Entry_Is_Written_And_Nothing_Overflows__F025_US2_FR006_SC004()
    {
        var device = await TestDevice.OpenAsync(browser, new TestTokens(), null, nameof(An_Entry_Is_Written_And_Nothing_Overflows__F025_US2_FR006_SC004));
        var page = device.Page;
        var files = new Dictionary<string, ChronicleUpload>();
        ChronicleEntry? entry = null;
        await page.Context.RouteAsync(url => new Uri(url).AbsolutePath.StartsWith("/api/", StringComparison.Ordinal), async route =>
        {
            var path = new Uri(route.Request.Url).AbsolutePath;
            var id = path[(path.LastIndexOf('/') + 1)..];
            if (route.Request.Method == "PUT" && path.StartsWith("/api/chronicle-files/", StringComparison.Ordinal))
            {
                files[id] = JsonSerializer.Deserialize<ChronicleUpload>(route.Request.PostData!, JsonSerializerOptions.Web)!;
            }
            else if (route.Request.Method == "PUT" && path.StartsWith("/api/chronicle/", StringComparison.Ordinal))
            {
                entry = JsonSerializer.Deserialize<Sent>(route.Request.PostData!, JsonSerializerOptions.Web)!.Entry;
            }

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = route.Request.Method == "GET" || path.StartsWith("/api/chronicle/", StringComparison.Ordinal) ? 200 : 204,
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
                    "/api/chronicle" => entry is null ? "[]" : JsonSerializer.Serialize(new[] { new { id = entry.Id, author = "Ana", mine = true, createdAt = DateTimeOffset.UtcNow, etag = "e1", schemaVersion = 1, payload = entry.Write() } }),
                    _ => files.TryGetValue(id, out var file) && route.Request.Method == "GET" ? JsonSerializer.Serialize(file, JsonSerializerOptions.Web) : "",
                },
            });
        });
        await BrowserFixture.GoToAsync(page, "");
        await device.SignInAsync(TestAccount.New("Ana"));
        await Assertions.Expect(page.Locator("[data-testid=account-name]")).ToContainTextAsync("Ana");
        await page.Locator(".site-nav a[href=cronica]").ClickAsync();
        await page.Locator("[data-testid=chronicle-new]").ClickAsync();
        await page.Locator("[data-testid=chronicle-title]").FillAsync(new string('L', ChronicleEntry.MaxTitleLength));
        await page.Locator("[data-testid=chronicle-world]").FillAsync(new string('M', ChronicleEntry.MaxWorldDateLength));
        await page.Locator("[data-testid=chronicle-text]").FillAsync(new string('x', 300) + "\nSalimos al amanecer.");
        await page.Locator("[data-testid=chronicle-files]").SetInputFilesAsync(
        [
            new FilePayload { Name = LongName + ".png", MimeType = "image/png", Buffer = await WideImageAsync(page) },
            new FilePayload { Name = LongName + ".xlsx", MimeType = "", Buffer = Xlsx },
        ]);
        await Assertions.Expect(page.Locator("[data-testid=chronicle-file]")).ToHaveCountAsync(2);
        await NoOverflowAsync(page, "editor");

        await page.Locator("[data-testid=chronicle-save]").ClickAsync();
        await page.Locator("[data-testid=chronicle-entry] summary").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=chronicle-image]")).ToBeVisibleAsync();
        Assert.Equal(1600, await page.Locator("[data-testid=chronicle-image]").EvaluateAsync<int>("async image => { await image.decode(); return image.naturalWidth; }"));
        await NoOverflowAsync(page, "lista");

        Assert.Null(entry!.Problem());
        Assert.All(files.Values, file => Assert.Null(file.Problem()));
        Assert.Equal(Xlsx, files[entry.Files[1].Id].Content);
        var download = await page.RunAndWaitForDownloadAsync(() => page.Locator("[data-testid=chronicle-download]").ClickAsync());
        Assert.Equal(LongName + ".xlsx", download.SuggestedFilename);
        Assert.Equal(Xlsx, await File.ReadAllBytesAsync(await download.PathAsync()));
        Assert.Empty(device.Blocked);
    }

    private static async Task<byte[]> WideImageAsync(IPage page) => Convert.FromBase64String(await page.EvaluateAsync<string>(
        """
        () => {
          const canvas = document.createElement('canvas');
          canvas.width = 3200; canvas.height = 1000;
          const context = canvas.getContext('2d');
          context.fillStyle = '#7a1f1f'; context.fillRect(0, 0, 3200, 1000);
          return canvas.toDataURL('image/png').split(',')[1];
        }
        """));

    private static async Task NoOverflowAsync(IPage page, string where)
    {
        foreach (var viewport in Viewports.All)
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            foreach (var mode in new[] { "light", "dark" })
            {
                var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
                Assert.True(widths[0] <= widths[1], $"{where} a {viewport.Width} px mide {widths[0]} px.");
                if (Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder)
                {
                    await page.ScreenshotAsync(new() { FullPage = true, Path = Path.Combine(folder, $"cronica-{where}-{viewport.Width}-{mode}.png") });
                }

                await page.Locator("header button[aria-label^='Cambiar a modo']").ClickAsync();
            }
        }
    }
}
