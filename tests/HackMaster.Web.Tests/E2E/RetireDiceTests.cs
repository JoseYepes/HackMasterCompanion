using System.Text.Json;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Retirar los dados 3D con el botón y al agitar, con el módulo real y movimientos simulados (F030).</summary>
public sealed class RetireDiceTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const string OnTable = "async () => (await import('./js/dice3d.js')).shownDice(document.querySelector('[data-testid=dice-board]')).length";

    /// <summary>Manda vaivenes de lado a lado, como el sensor de un teléfono: [aceleración en m/s², milisegundos].</summary>
    private const string Move = """
        async moves => {
          for (const [x, wait] of moves) {
            const event = new Event('devicemotion');
            Object.assign(event, { acceleration: { x, y: 0, z: 0 } });
            window.dispatchEvent(event);
            await new Promise(resolve => setTimeout(resolve, wait));
          }
        }
        """;

    private static readonly int[][] Shake = [[20, 60], [-20, 60], [20, 60], [-20, 60]];

    private async Task<IPage> RolledAsync()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "dados");
        await page.Locator("[data-testid=dice3d-toggle]").CheckAsync();
        await RollAsync(page);
        return page;
    }

    private static async Task RollAsync(IPage page)
    {
        await Assertions.Expect(page.Locator("[data-testid=dice3d-toggle]")).ToHaveAttributeAsync("data-ready", "true");
        await page.Locator("[data-testid=dice-formula]").FillAsync("3d6");
        await page.Locator("[data-testid=dice-roll]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToBeVisibleAsync();
        Assert.Equal(3, await page.EvaluateAsync<int>(OnTable));
    }

    [E2EFact]
    public async Task The_Button_And_The_Shake_Empty_The_Table_And_Keep_The_Result__F030_US1_1_US1_2_FR003()
    {
        var page = await RolledAsync();
        var total = await page.Locator("[data-testid=dice-total]").TextContentAsync();
        foreach (var viewport in Viewports.All)
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= document.documentElement.clientWidth"));
        }

        await page.Locator("[data-testid=dice-retire]").ClickAsync();

        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToHaveCountAsync(0);
        Assert.Equal(0, await page.EvaluateAsync<int>(OnTable));
        Assert.Equal(total, await page.Locator("[data-testid=dice-total]").TextContentAsync());

        await RollAsync(page);
        await page.EvaluateAsync(Move, Shake);

        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToHaveCountAsync(0);
        Assert.Equal(0, await page.EvaluateAsync<int>(OnTable));
        await Assertions.Expect(page.Locator("[data-testid=history-row]")).ToHaveCountAsync(2);
    }

    [E2EFact]
    public async Task Only_A_Real_Shake_Counts__F030_SC001_EdgeCases()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await BrowserFixture.GoToAsync(page, "dados");

        // Cada caso: muestras [x, y, z, milisegundos] y si es una sacudida.
        var results = await page.EvaluateAsync<string>("""
            async () => {
              const { shakeDetector } = await import('./js/dice3d.js');
              const shaken = samples => { const feed = shakeDetector(); return samples.map(([x, y, z, at]) => feed({ x, y, z }, at)).filter(Boolean).length; };
              const wave = (size, period, seconds) => Array.from({ length: seconds * 60 }, (_, i) => [size * Math.sin(i / 60 * 2 * Math.PI / period), 0, 0, i * 1000 / 60]);
              return JSON.stringify({
                shake: shaken(wave(22, 0.3, 1)) > 0,
                walk: shaken(wave(6, 0.5, 5)) > 0,
                knock: shaken([[0, 0, 30, 0], [0, 0, -18, 16], [0, 0, 3, 32]]) > 0,
                apart: shaken([[20, 0, 0, 0], [-20, 0, 0, 1500], [20, 0, 0, 3000]]) > 0,
                push: shaken(Array.from({ length: 60 }, (_, i) => [20, 0, 0, i * 16])) > 0,
                once: shaken(wave(22, 0.3, 0.9)) === 1,
                empty: shaken([[null, null, null, 0]]) > 0,
              });
            }
            """);

        var cases = JsonDocument.Parse(results).RootElement;
        Assert.True(cases.GetProperty("shake").GetBoolean(), results);
        Assert.True(cases.GetProperty("once").GetBoolean(), results);
        foreach (var name in new[] { "walk", "knock", "apart", "push", "empty" })
        {
            Assert.False(cases.GetProperty(name).GetBoolean(), name + ": " + results);
        }
    }

    [E2EFact]
    public async Task On_IPhone_The_Permission_Is_Asked_Only_When_Pressing_The_Button__F030_US1_3_FR004()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await page.AddInitScriptAsync("""
            window.asked = 0;
            const Motion = window.DeviceMotionEvent ?? (window.DeviceMotionEvent = class extends Event {});
            // Un teléfono cuyo sensor calla hasta que se da permiso.
            const matchMedia = window.matchMedia.bind(window);
            window.matchMedia = query => query === '(pointer: coarse)' ? { matches: true } : matchMedia(query);
            Motion.requestPermission = async () => { window.asked++; window.active = navigator.userActivation.isActive; return 'granted'; };
            """);
        await BrowserFixture.GoToAsync(page, "dados");
        await page.Locator("[data-testid=dice3d-toggle]").CheckAsync();
        await RollAsync(page);
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToBeVisibleAsync();
        Assert.Equal((0, 3), (await page.EvaluateAsync<int>("window.asked"), await page.EvaluateAsync<int>(OnTable)));

        await page.Locator("[data-testid=dice-shake-ask]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
        Assert.True(await page.EvaluateAsync<bool>("window.asked === 1 && window.active"));
        await page.EvaluateAsync(Move, Shake);

        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
    }

    [E2EFact]
    public async Task A_Phone_That_Sends_Data_Is_Never_Asked__F030_FR004()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        // Como Chrome en Android: manda datos sin pedir nada, aunque exista requestPermission.
        await page.AddInitScriptAsync("""
            const matchMedia = window.matchMedia.bind(window);
            window.matchMedia = query => query === '(pointer: coarse)' ? { matches: true } : matchMedia(query);
            setInterval(() => window.dispatchEvent(Object.assign(new Event('devicemotion'), { acceleration: { x: 0.1, y: 0, z: 0 } })), 50);
            """);
        await BrowserFixture.GoToAsync(page, "dados");
        await page.Locator("[data-testid=dice3d-toggle]").CheckAsync();
        await RollAsync(page);

        await Assertions.Expect(page.Locator(".dice-table-actions")).ToContainTextAsync("También puedes agitar");
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
    }
}
