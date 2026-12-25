using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Páginas de «Magia» (F009, F023). Los conjuros son de prueba, no del manual.</summary>
public class GrimoirePagesTests : BunitContext
{
    private static Spell Spell(string name, SpellClass spellClass, int level, string school, params string[] pending) => new()
    {
        Slug = TextNormalizer.ToSlug(name),
        Name = name,
        SearchName = TextNormalizer.Normalize(name),
        Class = spellClass,
        Level = level,
        Schools = [school],
        Reversible = name is "Agrandar" or "Bendecir",
        Reverse = name == "Agrandar" ? "Reducir" : null,
        Range = pending.Contains("range") ? null : "5 yardas por nivel",
        Components = "V, S, M",
        Duration = "5 asaltos por nivel",
        CastingTime = "1 segmento",
        AreaOfEffect = "Una criatura u objeto",
        SavingThrow = "Niega",
        Books = [new BookRef("MJ", "175")],
        Summary = $"Resumen de prueba de {name}.",
        Pending = pending,
    };

    private static GrimoireData Data() => new(
        [
            Spell("Agrandar", SpellClass.Mage, 1, "Alteración"),
            Spell("Proyectil mágico", SpellClass.Mage, 1, "Evocación", "range"),
            Spell("Bola de fuego", SpellClass.Mage, 3, "Evocación"),
            Spell("Bendecir", SpellClass.Cleric, 1, "Todas"),
            Spell("Zarza de prueba", SpellClass.Druid, 1, "Alteración"),
        ],
        [new GrimoireRule("Libros de conjuros", "Resumen de prueba de la regla.", [new BookRef("MJ", "123")])]);

    public GrimoirePagesTests() => Services.AddSingleton(Data());

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<Grimoire> Open(string uri)
    {
        Navigation.NavigateTo(uri);
        return Render<Grimoire>();
    }

    private static IEnumerable<string> Names(IRenderedComponent<Grimoire> cut) =>
        cut.FindAll("[data-testid=spell-row] .spell-name").Select(name => name.TextContent.Trim());

    [Fact]
    public void The_Grimoire_Lists_Every_Spell_With_Class_Level_And_School__FR001()
    {
        var cut = Open("magia");

        Assert.Equal(["Agrandar", "Bendecir", "Bola de fuego", "Proyectil mágico", "Zarza de prueba"], Names(cut));
        Assert.Contains("5 conjuros", cut.Find("[data-testid=spell-count]").TextContent, StringComparison.Ordinal);
        var bendecir = cut.FindAll("[data-testid=spell-row]")[1];
        Assert.Contains("Clérigo, nivel 1", bendecir.TextContent, StringComparison.Ordinal);
        Assert.Contains("Todas", bendecir.TextContent, StringComparison.Ordinal);
        Assert.Equal("magia/clerigo/bendecir", bendecir.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void Searching_Ignores_Accents_And_Capitals__FR002()
    {
        var cut = Open("magia");

        cut.Find("[data-testid=spell-search]").Input("MAGICO");

        cut.WaitForAssertion(() => Assert.Equal(["Proyectil mágico"], Names(cut)));
    }

    [Fact]
    public void Filters_Are_Read_From_The_Address__FR003()
    {
        var cut = Open("magia?clase=mago&nivel=1&escuela=Evocación");

        Assert.Equal(["Proyectil mágico"], Names(cut));
        Assert.Equal("mago", cut.Find("[data-testid=spell-class]").GetAttribute("value"));
    }

    [Fact]
    public void Choosing_A_Filter_Puts_It_In_The_Address__FR003()
    {
        var cut = Open("magia");

        cut.Find("[data-testid=spell-class]").Change("clerigo");

        Assert.Equal(["Bendecir"], Names(cut));
        Assert.EndsWith("magia?clase=clerigo", Navigation.Uri, StringComparison.Ordinal);
        cut.Find("[data-testid=spell-level]").Change("1");
        Assert.EndsWith("magia?clase=clerigo&nivel=1", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_Row_Shows_Range_Components_And_Book_But_No_Text__F023_FR003()
    {
        var cut = Open("magia");

        var row = cut.FindAll("[data-testid=spell-row]")[0];
        Assert.Equal("Alcance: 5 yardas por nivel", row.QuerySelector(".spell-range")!.TextContent.Trim());
        Assert.Equal("Componentes: V, S, M", row.QuerySelector(".spell-components")!.TextContent.Trim());
        Assert.Equal("MJ 175", row.QuerySelector(".spell-book")!.TextContent.Trim());
        Assert.DoesNotContain("Resumen de prueba", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Pending_Range_Is_Marked_In_The_List__F023_FR003()
    {
        var cut = Open("magia?q=proyectil");

        Assert.NotEmpty(cut.FindAll("[data-testid=spell-row] .spell-range .pending-mark"));
        Assert.Empty(cut.FindAll("[data-testid=spell-row] .spell-components .pending-mark"));
    }

    [Fact]
    public void Druid_Is_A_Class_Of_Its_Own__F023_FR002()
    {
        var cut = Open("magia");

        Assert.Equal(["Todas", "Mago", "Clérigo", "Druida"], cut.FindAll("[data-testid=spell-class] option").Select(option => option.TextContent.Trim()));
        cut.Find("[data-testid=spell-class]").Change("druida");

        Assert.Equal(["Zarza de prueba"], Names(cut));
        Assert.Contains("Druida, nivel 1", cut.Find("[data-testid=spell-row]").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("grimorio", "magia")]
    [InlineData("grimorio?clase=mago&nivel=1&escuela=Evocaci%C3%B3n", "magia?clase=mago&nivel=1&escuela=Evocaci%C3%B3n")]
    [InlineData("grimorio/mago/agrandar", "magia/mago/agrandar")]
    [InlineData("Grimorio/reglas", "magia/reglas")]
    public void Old_Addresses_Lead_To_The_New_Ones__F023_FR004(string old, string expected)
    {
        Navigation.NavigateTo(old);

        Render<GrimoireRedirect>();

        Assert.Equal(expected, Navigation.ToBaseRelativePath(Navigation.Uri));
        Assert.True(((Bunit.TestDoubles.BunitNavigationManager)Navigation).History.First().Options.ReplaceHistoryEntry);
    }

    [Fact]
    public void Without_Matches_It_Says_So__FR001()
    {
        var cut = Open("magia?nivel=9");

        Assert.Contains("Ningún conjuro", cut.Find("[data-testid=spell-none]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_Spells_Loaded_It_Says_They_Arrive_In_Batches__Spec()
    {
        Services.AddSingleton(new GrimoireData([], []));
        Navigation.NavigateTo("magia");

        var cut = Render<Grimoire>();

        Assert.Contains("aún no", cut.Find("[data-testid=spell-none]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Spell_Shows_All_Its_Data_Summary_And_Book__FR004()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        string Field(string name) => cut.Find($"[data-testid=spell-field-{name}]").TextContent.Trim();
        Assert.Equal("Agrandar", cut.Find("h1").TextContent.Trim());
        Assert.Equal("Mago, nivel 1", cut.Find("[data-testid=spell-class-level]").TextContent.Trim());
        Assert.Equal("Alteración", Field("schools"));
        Assert.Equal("Sí (Reducir)", Field("reverse"));
        Assert.Equal("5 yardas por nivel", Field("range"));
        Assert.Equal("V, S, M", Field("components"));
        Assert.Equal("5 asaltos por nivel", Field("duration"));
        Assert.Equal("1 segmento", Field("castingTime"));
        Assert.Equal("Una criatura u objeto", Field("areaOfEffect"));
        Assert.Equal("Niega", Field("savingThrow"));
        Assert.Equal("MJ 175", Field("books"));
        Assert.Contains("Resumen de prueba de Agrandar.", cut.Find("[data-testid=spell-summary]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Reversible_Spell_Without_A_Name_For_Its_Reverse_Says_Just_Yes__Review()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "clerigo").Add(page => page.Slug, "bendecir"));

        Assert.Equal("Sí", cut.Find("[data-testid=spell-field-reverse]").TextContent.Trim());
    }

    [Fact]
    public void A_Spell_That_Is_Not_Reversible_Has_No_Reversible_Row__Review()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "bola-de-fuego"));

        Assert.Empty(cut.FindAll("[data-testid=spell-field-reverse]"));
    }

    [Fact]
    public void A_Pending_Reverse_And_A_Missing_Summary_Are_Marked__Review()
    {
        Services.AddSingleton(new GrimoireData([Spell("Dudoso", SpellClass.Mage, 1, "Alteración", "reverse") with { Summary = null }], []));

        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "dudoso"));

        Assert.NotEmpty(cut.FindAll("[data-testid=spell-field-reverse] .pending-mark"));
        Assert.NotEmpty(cut.FindAll("[data-testid=spell-summary] .pending-mark"));
    }

    [Fact]
    public void A_Spell_Without_Description_Shows_The_Summary_Marked_As_Author_Summary__FR010()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        var section = cut.Find("[data-testid=spell-text]");
        Assert.Equal("Resumen del autor", section.QuerySelector("h2")!.TextContent.Trim());
        Assert.Contains("Resumen de prueba de Agrandar.", cut.Find("[data-testid=spell-summary]").TextContent, StringComparison.Ordinal);
        Assert.Contains("Resumen del autor, no el texto del manual", cut.Find("[data-testid=spell-text-source]").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=spell-description]"));
    }

    [Fact]
    public void A_Spell_With_A_Document_Description_Shows_It_Instead_Of_The_Summary__FR010()
    {
        const string description = "Primera línea de prueba con *cursiva* y **negrita**.\n| Nivel | Efecto |\n| :--- | :--- |\n| 1-3 | Pequeño |\n- Agua\n- Aire\nÚltima línea.";
        Services.AddSingleton(new GrimoireData([Spell("Agrandar", SpellClass.Mage, 1, "Alteración") with { Description = description }], []));

        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        var section = cut.Find("[data-testid=spell-text]");
        Assert.Equal("Descripción", section.QuerySelector("h2")!.TextContent.Trim());
        var text = cut.Find("[data-testid=spell-description]");
        Assert.Equal(["Primera línea de prueba con cursiva y negrita.", "Última línea."], text.QuerySelectorAll(":scope > p").Select(paragraph => paragraph.TextContent.Trim()));
        Assert.Equal("cursiva", text.QuerySelector("em")!.TextContent);
        Assert.Equal("negrita", text.QuerySelector("strong")!.TextContent);
        Assert.Equal(["Nivel", "Efecto"], text.QuerySelectorAll("th").Select(cell => cell.TextContent.Trim()));
        Assert.Equal(["1-3", "Pequeño"], text.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));
        Assert.Equal(["Agua", "Aire"], text.QuerySelectorAll("li").Select(item => item.TextContent.Trim()));
        // F027: sin nota de origen (antes FR-010 la pedía).
        Assert.Empty(cut.FindAll("[data-testid=spell-text-source]"));
        Assert.DoesNotContain("documento del usuario", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Resumen de prueba de Agrandar.", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=spell-summary]"));
    }

    [Fact]
    public void A_Table_Without_Header_Has_No_Header_Row_And_Several_Tables_Are_Numbered__Review_FR010()
    {
        Services.AddSingleton(new GrimoireData([Spell("Agrandar", SpellClass.Mage, 1, "Alteración") with { Description = "| :--- | :--- |\n| clérigo | +1 |\n\n| A | B |\n| --- | --- |\n| 1 | 2 |" }], []));

        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        var regions = cut.FindAll("[data-testid=spell-description] .table-scroll");
        Assert.Equal(["Tabla 1 de Agrandar", "Tabla 2 de Agrandar"], regions.Select(region => region.GetAttribute("aria-label")));
        Assert.Empty(regions[0].QuerySelectorAll("thead"));
        Assert.Equal(["clérigo", "+1"], regions[0].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()));
        Assert.Single(regions[1].QuerySelectorAll("thead"));
    }

    [Fact]
    public void A_Description_With_Markup_Shows_It_As_Text__FR010()
    {
        Services.AddSingleton(new GrimoireData([Spell("Agrandar", SpellClass.Mage, 1, "Alteración") with { Description = "<script>alert(1)</script> *<b>x</b>*" }], []));

        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        Assert.Empty(cut.FindAll("[data-testid=spell-description] script"));
        Assert.Empty(cut.FindAll("[data-testid=spell-description] b"));
        Assert.Contains("<script>", cut.Find("[data-testid=spell-description]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Spell_With_Doubts_Warns_And_Links_To_The_Doubts_Page__FR009()
    {
        Services.AddSingleton<HackMaster.Web.Account.IAccountSync>(Account.FakeAccountSync.Admin());
        Services.AddSingleton(new GrimoireData(
            [Spell("Agrandar", SpellClass.Mage, 1, "Alteración")],
            [],
            [new SpellDoubt { Id = "conjuro-2", Subject = "Agrandar", Class = SpellClass.Mage, Slug = "agrandar", Question = "Prueba: ¿qué escuela?" }]));

        var withDoubt = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));
        var notice = withDoubt.Find("[data-testid=spell-doubts-notice]");

        Assert.Contains("Prueba: ¿qué escuela?", notice.TextContent, StringComparison.Ordinal);
        Assert.Equal("dudas", notice.QuerySelector("a")?.GetAttribute("href"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(""", "doubts": null""")]
    [InlineData(""", "doubts": [null]""")]
    public void Spell_Data_Without_Doubts_Still_Loads__FR009_Constitucion_V(string doubts)
    {
        var data = GrimoireData.FromJson("""{ "schemaVersion": 1, "rules": [], "spells": [] """ + doubts + " }");

        Assert.Null(data.LoadError);
        Assert.Empty(data.Doubts);
    }

    [Fact]
    public void Spell_Data_With_Repeated_Doubts_Is_Reported__FR009_Constitucion_V()
    {
        var data = GrimoireData.FromJson("""
            { "schemaVersion": 1, "rules": [], "spells": [], "doubts": [
              { "id": "conjuro-2", "subject": "General", "question": "Una." },
              { "id": "conjuro-2", "subject": "General", "question": "Otra." } ] }
            """);

        Assert.Contains("duda repetida", data.LoadError, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Spell_Without_Doubts_Has_No_Notice__FR009()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar"));

        Assert.Empty(cut.FindAll("[data-testid=spell-doubts-notice]"));
    }

    [Fact]
    public void The_Class_In_The_Address_Ignores_Capitals__Review()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "Mago").Add(page => page.Slug, "agrandar"));

        Assert.Equal("Agrandar", cut.Find("h1").TextContent.Trim());
    }

    [Fact]
    public void Spell_Data_Of_Another_Version_Or_With_Repeated_Spells_Is_Reported__Review()
    {
        var newer = GrimoireData.FromJson("""{ "schemaVersion": 99, "spells": [], "rules": [] }""");
        var repeated = GrimoireData.FromJson("""
            { "schemaVersion": 1, "rules": [], "spells": [
              { "slug": "luz", "name": "Luz", "searchName": "luz", "class": "Mage", "level": 1, "books": [] },
              { "slug": "luz", "name": "Luz", "searchName": "luz", "class": "Mage", "level": 1, "books": [] } ] }
            """);

        Assert.Contains("versión", newer.LoadError, StringComparison.Ordinal);
        Assert.Contains("repetido", repeated.LoadError, StringComparison.Ordinal);
        Assert.Empty(repeated.Spells);
    }

    [Fact]
    public void A_Pending_Field_Is_Marked__FR004_Constitucion_I()
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, "mago").Add(page => page.Slug, "proyectil-magico"));

        Assert.NotEmpty(cut.FindAll("[data-testid=spell-field-range] .pending-mark"));
    }

    [Theory]
    [InlineData("mago", "no-existe")]
    [InlineData("bardo", "agrandar")]
    [InlineData("druida", "agrandar")]
    [InlineData("clerigo", "agrandar")]
    public void An_Unknown_Spell_Shows_Not_Found__FR004(string spellClass, string slug)
    {
        var cut = Render<SpellDetail>(parameters => parameters.Add(page => page.Class, spellClass).Add(page => page.Slug, slug));

        Assert.Contains("Página no encontrada", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Rules_Page_Lists_The_Grimoire_Rules_With_Their_Source__FR005()
    {
        var cut = Render<GrimoireRules>();

        var rule = cut.Find("[data-testid=grimoire-rule]");
        Assert.Contains("Libros de conjuros", rule.TextContent, StringComparison.Ordinal);
        Assert.Contains("Resumen de prueba de la regla.", rule.TextContent, StringComparison.Ordinal);
        Assert.Contains("MJ 123", rule.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Embedded_Spells_Load_Without_Errors__FR006()
    {
        var data = GrimoireData.LoadEmbedded();

        Assert.Null(data.LoadError);
        Assert.True(data.Spells.Count >= 87, $"Solo hay {data.Spells.Count} conjuros incrustados.");
        Assert.True(data.Rules.Count >= 7, $"Solo hay {data.Rules.Count} reglas incrustadas.");
    }
}
