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

    /// <summary>Hace creer a la página que está en un teléfono.</summary>
    private const string Touch = """
        const matchMedia = window.matchMedia.bind(window);
        window.matchMedia = query => query === '(pointer: coarse)' ? { matches: true } : matchMedia(query);
        """;

    /// <summary>Un iPhone: el sensor calla hasta que se da permiso.</summary>
    private const string IPhone = Touch + """

        window.asked = 0;
        window.granted = false;
        window.addEventListener('devicemotion', event => { if (!window.granted) event.stopImmediatePropagation(); }, true);
        const Motion = window.DeviceMotionEvent ?? (window.DeviceMotionEvent = class extends Event {});
        Motion.requestPermission = async () => {
          window.asked++;
          window.active = navigator.userActivation.isActive;
          window.granted = window.answer !== 'denied';
          return window.granted ? 'granted' : 'denied';
        };
        """;

    private async Task<IPage> RolledAsync(string? script = Touch)
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        if (script is not null)
        {
            await page.AddInitScriptAsync(script);
        }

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
        var page = await RolledAsync(IPhone);
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToBeVisibleAsync();
        await page.EvaluateAsync(Move, Shake);
        Assert.Equal((0, 3), (await page.EvaluateAsync<int>("window.asked"), await page.EvaluateAsync<int>(OnTable)));

        await page.Locator("[data-testid=dice-shake-ask]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
        Assert.True(await page.EvaluateAsync<bool>("window.asked === 1 && window.active"));
        await page.EvaluateAsync(Move, Shake);

        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
    }

    [E2EFact]
    public async Task On_IPhone_Without_Permission_Only_The_Button_Is_Left__F030_FR004()
    {
        var page = await RolledAsync(IPhone + "\nwindow.answer = 'denied';");
        await page.Locator("[data-testid=dice-shake-ask]").ClickAsync();

        await Assertions.Expect(page.Locator("[data-testid=dice-shake-denied]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
        await page.Locator("[data-testid=dice-retire]").ClickAsync();
        await Assertions.Expect(page.Locator(".dice-table-actions")).ToHaveCountAsync(0);
        Assert.Equal("dice-board", await page.EvaluateAsync<string>("document.activeElement.dataset.testid"));
    }

    [E2EFact]
    public async Task A_Computer_Does_Not_Listen_Even_With_A_Sensor__F030_EdgeCases()
    {
        var page = await RolledAsync(script: null);
        await page.EvaluateAsync(Move, Shake);
        await page.WaitForTimeoutAsync(300);

        Assert.Equal(3, await page.EvaluateAsync<int>(OnTable));
        await Assertions.Expect(page.Locator(".dice-table-actions")).Not.ToContainTextAsync("agitar");
    }

    [E2EFact]
    public async Task Shaking_While_The_Dice_Roll_Does_Not_Take_Them_Away__F030_EdgeCases()
    {
        var page = await RolledAsync();
        await page.Locator("[data-testid=dice-retire]").ClickAsync();
        // Un teléfono que no deja de moverse, desde antes de tirar hasta justo después de pararse los dados.
        await page.EvaluateAsync("() => { let x = 20; window.shaking = setInterval(() => window.dispatchEvent(Object.assign(new Event('devicemotion'), { acceleration: { x: x = -x, y: 0, z: 0 } })), 60); }");
        await RollAsync(page);
        await page.EvaluateAsync("clearInterval(window.shaking)");
        await page.WaitForTimeoutAsync(300);

        Assert.Equal(3, await page.EvaluateAsync<int>(OnTable));
    }

    [E2EFact]
    public async Task Without_Gyroscope_The_Shake_Also_Counts_And_The_Sensor_Is_Released__F030_US1_2_FR005()
    {
        var page = await RolledAsync(Touch + """

            window.listening = 0;
            const [add, remove] = [window.addEventListener, window.removeEventListener];
            window.addEventListener = function (type, ...rest) { if (type === 'devicemotion') window.listening++; return add.call(this, type, ...rest); };
            window.removeEventListener = function (type, ...rest) { if (type === 'devicemotion') window.listening--; return remove.call(this, type, ...rest); };
            """);
        Assert.Equal(1, await page.EvaluateAsync<int>("window.listening"));

        // Con la gravedad incluida: primero quieto y luego agitado.
        await page.EvaluateAsync("""
            async () => {
              for (const x of [0, 0, 0, 25, -25, 25, -25, 25]) {
                window.dispatchEvent(Object.assign(new Event('devicemotion'), { acceleration: null, accelerationIncludingGravity: { x, y: 0, z: 9.8 } }));
                await new Promise(resolve => setTimeout(resolve, 60));
              }
            }
            """);
        await Assertions.Expect(page.Locator("[data-testid=dice-retire]")).ToHaveCountAsync(0);

        await page.Locator("[data-testid=dice3d-toggle]").UncheckAsync();
        await Assertions.Expect(page.Locator("[data-testid=dice-board]")).ToHaveCountAsync(0);
        Assert.Equal(0, await page.EvaluateAsync<int>("window.listening"));
    }

    [E2EFact]
    public async Task A_Phone_That_Sends_Data_Is_Never_Asked__F030_FR004()
    {
        // Como Chrome en Android: manda datos sin pedir nada, aunque exista requestPermission.
        var page = await RolledAsync(Touch + "\nsetInterval(() => window.dispatchEvent(Object.assign(new Event('devicemotion'), { acceleration: { x: 0.1, y: 0, z: 0 } })), 50);");

        await Assertions.Expect(page.Locator(".dice-table-actions")).ToContainTextAsync("También puedes agitar");
        await Assertions.Expect(page.Locator("[data-testid=dice-shake-ask]")).ToHaveCountAsync(0);
    }
}
