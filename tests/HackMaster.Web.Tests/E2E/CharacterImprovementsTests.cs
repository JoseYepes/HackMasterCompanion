using HackMaster.Domain;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Mejoras de la ficha en el navegador (F032): valores, armas, peso y añadir desde la consulta.</summary>
[Trait("Category", "E2E")]
public sealed class CharacterImprovementsTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static async Task CheckAsync(IPage page, string where, string shot)
    {
        if (Environment.GetEnvironmentVariable("HACKMASTER_E2E_SHOTS") is { Length: > 0 } folder)
        {
            await page.ScreenshotAsync(new() { Path = Path.Combine(folder, $"{shot}.png"), FullPage = true });
        }

        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"{where}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
    }

    /// <summary>Lo pidió un jugador: que «Quitar» no se confunda con los demás botones; equivocarse se arregla con «Deshacer».</summary>
    [E2EFact]
    public async Task Remove_Is_Red_With_A_Trash_Can_And_Can_Be_Undone__Buzon_2026_12_27()
    {
        foreach (var viewport in Viewports.All)
        {
            foreach (var mode in new[] { "light", "dark" })
            {
                var where = $"quitar a {viewport.Width} px, {mode}";
                var page = await browser.NewPageAsync(viewport);
                await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
                await BrowserFixture.GoToAsync(page, "fichas/nueva");
                await page.GetByTestId("character-skill-search").FillAsync("rastrear");
                await page.GetByTestId("character-skill-result").GetByText("Rastrear").First.ClickAsync();

                var remove = page.GetByRole(AriaRole.Button, new() { Name = "Quitar Rastrear", Exact = true });
                await Assertions.Expect(remove).ToHaveTextAsync("Quitar");
                var icon = await remove.Locator("svg").BoundingBoxAsync();
                Assert.True(icon is { Width: >= 12, Height: >= 12 }, $"{where}: la papelera no se ve.");
                var box = await remove.BoundingBoxAsync();
                Assert.True(box is { Width: >= 44, Height: >= 44 }, $"{where}: el botón es pequeño para el dedo.");

                // Rojo de verdad: mucho más rojo que verde o azul (el granate y el dorado de los demás botones no lo son).
                var color = await remove.EvaluateAsync<int[]>("button => getComputedStyle(button).color.match(/\\d+/g).slice(0, 3).map(Number)");
                Assert.True(color[0] >= 180 && color[0] - Math.Max(color[1], color[2]) >= 120, $"{where}: el color es {string.Join(", ", color)}.");
                await CheckAsync(page, where, $"quitar-{viewport.Width}-{mode}");

                await remove.ClickAsync();
                await Assertions.Expect(page.GetByTestId("character-skill")).ToHaveCountAsync(0);
                await Assertions.Expect(page.GetByTestId("character-skill-undo")).ToBeFocusedAsync();
                await page.GetByTestId("character-skill-undo").ClickAsync();
                await Assertions.Expect(remove).ToBeVisibleAsync();
                await page.CloseAsync();
            }
        }
    }

    /// <summary>Lo pidió el usuario: cada cosa quitada, con su «Deshacer», y el aviso se puede cerrar.</summary>
    [E2EFact]
    public async Task Each_Removed_Skill_Has_Its_Undo_And_The_Notice_Closes__Peticion_2027_01_01()
    {
        string[] names = ["Rastrear", "Botánica", "Agricultura", "Saltar", "Cocinar", "Alquimia"];
        foreach (var viewport in Viewports.All)
        {
            var page = await browser.NewPageAsync(viewport);
            await BrowserFixture.GoToAsync(page, "fichas/nueva");
            foreach (var name in names)
            {
                await page.GetByTestId("character-skill-search").FillAsync(name);
                await page.GetByRole(AriaRole.Button, new() { Name = $"Añadir {name}", Exact = true }).ClickAsync();
            }

            foreach (var name in names)
            {
                await page.GetByRole(AriaRole.Button, new() { Name = $"Quitar {name}", Exact = true }).ClickAsync();
                await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = $"Deshacer: devolver {name}", Exact = true })).ToBeFocusedAsync();
            }

            await Assertions.Expect(page.GetByTestId("character-skill-removed")).ToHaveCountAsync(names.Length);
            await CheckAsync(page, $"deshacer a {viewport.Width} px", $"deshacer-{viewport.Width}");

            // La lista del aviso se ha desplazado hasta la segunda: el foco vuelve a la más reciente, a la vista y sin mover la página.
            var old = page.GetByRole(AriaRole.Button, new() { Name = "Deshacer: devolver Botánica", Exact = true });
            await old.ScrollIntoViewIfNeededAsync();
            var scroll = await page.EvaluateAsync<double>("() => scrollY");
            await old.ClickAsync();
            await Assertions.Expect(page.GetByTestId("character-skill")).ToHaveCountAsync(1);
            await Assertions.Expect(page.GetByTestId("character-skill")).ToContainTextAsync("Botánica");
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Deshacer: devolver Alquimia", Exact = true })).ToBeFocusedAsync();
            Assert.True(
                await page.EvaluateAsync<bool>("() => { const list = document.querySelector('.skill-undo-list').getBoundingClientRect(), button = document.activeElement.getBoundingClientRect(); return button.top >= list.top && button.bottom <= list.bottom && button.bottom <= innerHeight; }"),
                $"deshacer a {viewport.Width} px: el botón con el foco no se ve.");
            Assert.InRange(await page.EvaluateAsync<double>("() => scrollY") - scroll, -60, 120);

            await page.GetByTestId("character-skill-undo-close").ClickAsync();
            await Assertions.Expect(page.GetByTestId("character-skill-removed")).ToHaveCountAsync(0);
            await Assertions.Expect(page.GetByTestId("character-skill")).ToHaveCountAsync(1);
            await Assertions.Expect(page.GetByTestId("character-skills-title")).ToBeFocusedAsync();
            await page.CloseAsync();
        }
    }

    [E2EFact]
    public async Task A_Full_Sheet_Shows_Its_Values_And_Weight_And_Takes_Skills_Without_Overflow__F032_SC002()
    {
        foreach (var viewport in Viewports.All)
        {
            var page = await browser.NewPageAsync(viewport);
            await BrowserFixture.GoToAsync(page, "fichas/nueva");
            await page.GetByTestId("character-name").FillAsync("Grimbold");
            await page.GetByTestId("character-level").FillAsync("3");
            await page.GetByTestId("character-honor").FillAsync("40");
            await Assertions.Expect(page.GetByTestId("character-honor-die")).ToHaveValueAsync("d6+1");
            foreach (var ability in Enum.GetValues<Ability>())
            {
                await page.GetByTestId($"character-ability-{ability}").FillAsync("19");
            }

            await page.GetByTestId("character-ability-FUE").FillAsync("10");
            await page.GetByTestId("character-temporary-FUE").FillAsync("8");
            await Assertions.Expect(page.GetByTestId("character-effect-abilities.str.carried")).ToHaveValueAsync("30 lb");
            await page.GetByTestId("character-effect-abilities.str.damage").FillAsync("+2");
            await page.GetByTestId("sheet-add-weapons").ClickAsync();
            await page.GetByTestId("sheet-weapons-0-name").FillAsync("Hacha");
            await page.GetByTestId("sheet-weapons-0-weight").FillAsync("7,5");
            await page.GetByTestId("sheet-add-ranged").ClickAsync();
            await page.GetByTestId("sheet-ranged-0-name").FillAsync("Ballesta");
            await page.GetByTestId("sheet-add-gear").ClickAsync();
            await page.GetByTestId("sheet-gear-0-item").FillAsync("Cuerda");
            await page.GetByTestId("sheet-gear-0-weight").FillAsync("20");
            await Assertions.Expect(page.GetByTestId("character-overload")).ToContainTextAsync("Estorbo ligero");
            await page.GetByTestId("character-skill-search").FillAsync("rastrear");
            await page.GetByTestId("character-skill-result").GetByText("Rastrear").First.ClickAsync();
            await page.GetByTestId("character-skill-mastery").FillAsync("40");
            await page.GetByTestId("character-skill-modifier").FillAsync("10");
            await page.GetByTestId("character-skill-check").ClickAsync();
            await Assertions.Expect(page.GetByTestId("character-skill-check-result")).ToContainTextAsync("contra 40 % + 10 = 50 %");
            await CheckAsync(page, $"ficha a {viewport.Width} px", $"ficha-{viewport.Width}");
            await page.GetByTestId("character-save").ClickAsync();
            await page.GetByTestId("character-row").WaitForAsync();

            await BrowserFixture.GoToAsync(page, "habilidades/botanica");
            await page.GetByTestId("add-to-character").ClickAsync();
            await Assertions.Expect(page.GetByTestId("add-to-character-status")).ToContainTextAsync("se ha añadido");
            await CheckAsync(page, $"habilidad a {viewport.Width} px", $"habilidad-{viewport.Width}");
            await page.GetByTestId("add-to-character-status").GetByRole(AriaRole.Link).ClickAsync();

            await Assertions.Expect(page.GetByTestId("character-skill")).ToHaveCountAsync(2);
            await Assertions.Expect(page.GetByTestId("sheet-weapons-0-name")).ToHaveValueAsync("Hacha");

            // Salir con cambios: la pregunta deja guardarlos (FR-012).
            await page.GetByTestId("character-notes").FillAsync("Escritas al salir");
            await page.Locator(".back-link a").ClickAsync();
            await Assertions.Expect(page.GetByTestId("leave-save")).ToBeFocusedAsync();
            await CheckAsync(page, $"pregunta a {viewport.Width} px", $"salir-{viewport.Width}");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.GetByTestId("leave-dialog")).ToHaveCountAsync(0);
            await page.GoBackAsync();
            await page.GetByTestId("leave-save").ClickAsync();
            await Assertions.Expect(page.GetByTestId("character-notes")).ToHaveCountAsync(0);
            await BrowserFixture.GoToAsync(page, "fichas");
            await page.GetByTestId("character-row").GetByRole(AriaRole.Link).First.ClickAsync();
            await Assertions.Expect(page.GetByTestId("character-notes")).ToHaveValueAsync("Escritas al salir");
            await page.CloseAsync();
        }
    }
}
