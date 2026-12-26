using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Crear un personaje paso a paso en un navegador real (F010): se hace entero, se deja a medias y nada se desborda.</summary>
[Trait("Category", "E2E")]
public sealed class CreatorTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static ILocator By(IPage page, string testId) => page.Locator($"[data-testid='{testId}']");

    private static async Task CheckAsync(IPage page, int step, string size)
    {
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"paso {step} a {size}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
        if (Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder)
        {
            await page.ScreenshotAsync(new() { FullPage = true, Path = Path.Combine(folder, $"crear-{step:00}-{size.Replace(' ', '-')}.png") });
        }
    }

    /// <summary>Espera a que la clase elegida, y ninguna otra, sea la guardada en el navegador.</summary>
    private static async Task SavedAsync(IPage page, string slug)
    {
        for (var tries = 0; tries < 100; tries++)
        {
            if (await page.EvaluateAsync<string?>("async () => { const text = await (await import('./js/characters.js')).get('hackmaster.creation'); return JSON.parse(text ?? '{}').creation?.classes?.join('+') ?? null; }") == slug)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"No se ha guardado la clase {slug}.");
    }

    private static async Task NextAsync(IPage page, string title)
    {
        await By(page, "creation-next").ClickAsync();
        await Assertions.Expect(By(page, "creation-title")).ToHaveTextAsync(title);
    }

    [E2EFact]
    public async Task A_Character_Is_Created_Leaving_It_Half_Way__F010_SC002_SC003()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            var size = $"{viewport.Width} px {mode}";
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
            await BrowserFixture.GoToAsync(page, "fichas");
            await By(page, "character-create").ClickAsync();

            // Escritas y no tiradas, para que el resultado sea siempre el mismo.
            foreach (var ability in new[] { "FUE", "INT", "SAB", "DES", "CON", "ASP", "CAR" })
            {
                await By(page, $"roll-{ability}").FillAsync("13");
                await By(page, $"fraction-{ability}").FillAsync("50");
            }

            await CheckAsync(page, 1, size);
            await NextAsync(page, "Ajustar las características");
            await By(page, "sacrifice-ASP-plus").ClickAsync();
            await Assertions.Expect(By(page, "adjusted-ASP")).ToHaveTextAsync("12/50");
            await Assertions.Expect(By(page, "points-ledger")).ToContainTextAsync("previstos por el Honor");
            await CheckAsync(page, 2, size);

            await NextAsync(page, "Raza y sexo");
            await By(page, "sex-female").CheckAsync();
            await By(page, "race-humano").CheckAsync();
            await By(page, "race-unavailable").Locator("summary").ClickAsync();
            await CheckAsync(page, 3, size);

            await NextAsync(page, "Trasfondo");
            await By(page, "entry-text").FillAsync("Familia de comerciantes con un nombre bastante largo");
            await By(page, "entry-points").FillAsync("1");
            await page.Keyboard.PressAsync("Tab");
            await page.Keyboard.PressAsync("Tab");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(By(page, "entry")).ToHaveCountAsync(1);
            await CheckAsync(page, 4, size);

            await NextAsync(page, "Clase");
            await By(page, "class-search").FillAsync("zelote");
            await Assertions.Expect(By(page, "class-others")).ToBeVisibleAsync();
            await CheckAsync(page, 5, size);
            await By(page, "class-search").FillAsync("");
            await By(page, "class-guerrero").CheckAsync();

            // Con las flechas se entra en un grupo abierto y se sale de él sin que se pliegue.
            await By(page, "class-others").Locator("summary").PressAsync("Enter");
            await By(page, "class-others").Locator("input").First.FocusAsync();
            await page.Keyboard.PressAsync("ArrowDown");
            await page.Keyboard.PressAsync("ArrowUp");
            await Assertions.Expect(By(page, "class-others").Locator("input").First).ToBeCheckedAsync();
            await page.Keyboard.PressAsync("ArrowUp");
            await Assertions.Expect(By(page, "class-others").Locator("input").First).ToBeVisibleAsync();
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(By(page, "class-others").Locator("input").First).ToBeCheckedAsync();
            await By(page, "class-guerrero").CheckAsync();
            await CheckAsync(page, 5, size);

            // Se deja a medias: al volver sigue en el mismo paso y con la misma cuenta. Antes se espera a que el último
            // cambio esté guardado: recargar en el mismo instante de elegir puede ir por delante del guardado.
            await SavedAsync(page, "guerrero");
            var points = await By(page, "points-left").TextContentAsync();
            await page.ReloadAsync();
            await Assertions.Expect(By(page, "creation-title")).ToHaveTextAsync("Clase");
            await Assertions.Expect(By(page, "points-left")).ToHaveTextAsync(points!);

            await NextAsync(page, "Peculiaridades y defectos");
            await By(page, "quirks-rolled").CheckAsync();
            await CheckAsync(page, 6, size);
            await By(page, "quirks-chosen").CheckAsync();
            await NextAsync(page, "Puntos fraccionales");
            await By(page, "fraction-points-FUE-plus").ClickAsync();
            await Assertions.Expect(By(page, "final-FUE")).ToHaveTextAsync("13/75");
            await CheckAsync(page, 7, size);
            await NextAsync(page, "Honor inicial");
            await Assertions.Expect(By(page, "creation-honor")).Not.ToBeEmptyAsync();
            await CheckAsync(page, 8, size);

            await NextAsync(page, "Habilidades y talentos");
            await By(page, "creation-skill-search").FillAsync("colocar trampas");
            await By(page, "creation-skill-result").Locator("button:enabled").First.ClickAsync();
            await By(page, "creation-skill-roll").ClickAsync();
            await Assertions.Expect(By(page, "creation-skill-mastery")).ToContainTextAsync("%");
            await By(page, "creation-talents").Locator("summary").ClickAsync();
            await By(page, "points-ledger").Locator("summary").ClickAsync();
            await CheckAsync(page, 9, size);

            await NextAsync(page, "Resumen");
            await By(page, "creation-name").FillAsync("Grimbold");
            await Assertions.Expect(By(page, "creation-finish")).ToBeEnabledAsync();
            await CheckAsync(page, 10, size);
            await By(page, "creation-finish").ClickAsync();
            await page.WaitForURLAsync(url => !url.EndsWith("/crear", StringComparison.Ordinal));
            await BrowserFixture.GoToAsync(page, "fichas");
            await Assertions.Expect(By(page, "character-row")).ToContainTextAsync("Grimbold");
            await Assertions.Expect(By(page, "character-create")).ToHaveTextAsync("Crear paso a paso");
        }
    }
}
