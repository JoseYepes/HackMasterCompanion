using System.Text.RegularExpressions;
using HackMaster.Domain;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>Ficha avanzada en el navegador: escribir, conservar, llevar en un archivo e imprimir (F020).</summary>
[Trait("Category", "E2E")]
public sealed partial class AdvancedSheetTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Un texto con una palabra larguísima, para que se vea si algo se corta o se desborda.</summary>
    private const string LongText = "Hacha bendita de Supercalifragilisticoexpialidoso-de-las-Montañas-Interminables";

    [GeneratedRegex(@"/MediaBox\s*\[\s*0\s+0\s+(?<w>[\d.]+)\s+(?<h>[\d.]+)\s*\]")]
    private static partial Regex MediaBox();

    /// <summary>Una ficha con todos los campos escritos y más filas de las que trae el papel.</summary>
    private static Character Full()
    {
        var sheet = AdvancedSheet.Empty;
        foreach (var field in SheetLayout.FieldKeys)
        {
            sheet = sheet.With(field, "15");
        }

        sheet = sheet.With("notes.list", LongText).With("identity.titles", LongText);
        foreach (var list in SheetLayout.Lists)
        {
            sheet = sheet.WithRows(list.Key, [.. Enumerable.Range(0, list.BlankRows + 2).Select(_ => list.Columns.ToDictionary(column => column.Key, column => column.Weight > 2 ? LongText : "15"))]);
        }

        return new Character { Id = "completa", Name = "Grimbold", Race = "Enano", Class = "Guerrero", Notes = LongText, Advanced = sheet, CreatedAt = At, UpdatedAt = At };
    }

    private static async Task ImportAsync(IPage page, Character character)
    {
        await BrowserFixture.GoToAsync(page, "fichas");
        await page.Locator("[data-testid=character-import]").SetInputFilesAsync(new FilePayload
        {
            Name = "ficha.hackmaster.json",
            MimeType = "application/json",
            Buffer = System.Text.Encoding.UTF8.GetBytes(StoredData.WriteCharacterFile(character)),
        });
        await page.Locator("[data-testid=character-import-done]").WaitForAsync();
    }

    private static Task OpenAsync(IPage page, string section) => page.Locator($"[data-testid=sheet-section-{section}] h2 button").ClickAsync();

    [E2EFact]
    public async Task What_Is_Written_Is_Still_There_After_Reloading_And_Travels_In_The_File__F020_US1_SC002()
    {
        var page = await browser.NewPageAsync(Viewports.Phone);
        await ImportAsync(page, Full() with { Advanced = null });
        await page.Locator("[data-testid=character-row] a").First.ClickAsync();
        await page.Locator("[data-testid=character-advanced]").ClickAsync();
        await page.Locator("[data-testid='sheet-identity.player']").FillAsync("Ana");
        await OpenAsync(page, "combat");
        await page.Locator("[data-testid=sheet-add-weapons]").ClickAsync();
        await page.Locator("[data-testid='sheet-weapons-0-name']").FillAsync("Hacha");
        await page.Locator("[data-testid=sheet-save]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=sheet-saved]")).ToContainTextAsync("guardada");

        await page.ReloadAsync();
        await Assertions.Expect(page.Locator("[data-testid='sheet-identity.player']")).ToHaveValueAsync("Ana");
        await OpenAsync(page, "combat");
        await Assertions.Expect(page.Locator("[data-testid='sheet-weapons-0-name']")).ToHaveValueAsync("Hacha");

        await BrowserFixture.GoToAsync(page, "fichas/completa");
        var download = await page.RunAndWaitForDownloadAsync(() => page.Locator("[data-testid=character-export]").ClickAsync());
        var exported = StoredData.ReadCharacterFile(await File.ReadAllTextAsync(await download.PathAsync())).Value!.Character;
        Assert.Equal("Ana", exported.Advanced!.Get("identity.player"));
        Assert.Equal("Hacha", Assert.Single(exported.Advanced.Rows("weapons"))["name"]);
    }

    [E2EFact]
    public async Task The_Advanced_Sheet_Does_Not_Overflow_With_Everything_Open__F020_FR007()
    {
        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            var page = await browser.NewPageAsync(viewport);
            await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"" + mode + "\"}')");
            await ImportAsync(page, Full());

            await BrowserFixture.GoToAsync(page, "fichas/completa/avanzada");
            await page.Locator("[data-testid=sheet-section-main]").WaitForAsync();
            foreach (var section in SheetLayout.Sections.Skip(1))
            {
                await OpenAsync(page, section.Id);
            }

            await page.Locator("[data-testid=sheet-add-followers]").WaitForAsync();
            await AssertNoOverflowAsync(page, $"avanzada a {viewport.Width} px en modo {mode}");

            await BrowserFixture.GoToAsync(page, "fichas/completa/imprimir");
            await page.Locator("[data-testid=print-all]").ClickAsync();
            await AssertNoOverflowAsync(page, $"imprimir a {viewport.Width} px en modo {mode}");
            await page.CloseAsync();
        }
    }

    private static async Task AssertNoOverflowAsync(IPage page, string where)
    {
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(widths[0] <= widths[1], $"{where}: el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
    }

    [E2EFact]
    public async Task On_Paper_It_Is_A4_Legible_Black_On_White_And_Nothing_Is_Cut__F020_US2_SC003()
    {
        // 186 mm: el ancho de un A4 sin los márgenes.
        var page = await browser.NewPageAsync(new ViewportSize { Width = 703, Height = 1000 });
        await page.AddInitScriptAsync("localStorage.setItem('hackmaster.theme', '{\"schemaVersion\":1,\"mode\":\"dark\"}')");
        await ImportAsync(page, Full());
        await BrowserFixture.GoToAsync(page, "fichas/completa/imprimir");
        await page.Locator("[data-section=followers]").WaitForAsync();

        await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });

        await Assertions.Expect(page.Locator(".site-header")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".site-footer")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("[data-testid=print-now]")).ToBeHiddenAsync();
        var problems = await page.EvaluateAsync<string[]>("""
            () => {
              const problems = new Set();
              const right = document.documentElement.clientWidth + 1;
              for (const element of document.querySelectorAll('.sheet-print *')) {
                const name = element.className || element.localName;
                const style = getComputedStyle(element);
                if (element.textContent.trim() && parseFloat(style.fontSize) < 8 * 96 / 72) problems.add(`${name}: letra de ${style.fontSize}`);
                if (element.getBoundingClientRect().right > right || element.scrollWidth > element.clientWidth + 1 && style.display !== 'inline') problems.add(`${name}: se sale`);
                if (element.matches('.print-value') && element.getBoundingClientRect().width < 45) problems.add(`${element.parentElement.textContent.trim()}: sin hueco para escribir`);
                if (style.color !== 'rgb(0, 0, 0)') problems.add(`${name}: color ${style.color}`);
              }
              return [...problems];
            }
            """);
        Assert.True(problems.Length == 0, string.Join("; ", problems));

        if (BrowserFixture.UsesWebKit)
        {
            return;
        }

        var pdf = System.Text.Encoding.Latin1.GetString(await page.PdfAsync(new PagePdfOptions { PreferCSSPageSize = true, Path = Environment.GetEnvironmentVariable("HACKMASTER_PDF") }));
        var sizes = MediaBox().Matches(pdf);
        // Una hoja por MediaBox: las filas de más siguen en otra página.
        Assert.True(sizes.Count > 10, $"Solo hay {sizes.Count} páginas.");
        Assert.All(sizes, size => Assert.Equal((595, 842), (
            (int)Math.Round(double.Parse(size.Groups["w"].Value, System.Globalization.CultureInfo.InvariantCulture)),
            (int)Math.Round(double.Parse(size.Groups["h"].Value, System.Globalization.CultureInfo.InvariantCulture)))));
    }
}
