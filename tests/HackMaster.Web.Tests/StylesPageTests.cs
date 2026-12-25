using System.Reflection;
using Bunit;
using HackMaster.Web.Layout;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

public class StylesPageTests : BunitContext
{
    public StylesPageTests()
    {
        Services.AddSingleton(TestData.Create());
        Services.AddSingleton<BrowserStore>();
        Services.AddSingleton<PlayerSuites>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Suites> RenderList(string relativeUri = "conjuntos")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(relativeUri);
        return Render<Suites>();
    }

    [Fact]
    public void List_Shows_Each_Style_With_Abilities_Die_Price_Difficulty_And_Book__FR024()
    {
        var cut = RenderList();

        var row = Assert.Single(cut.FindAll("[data-testid=style-row]"));
        Assert.Equal("Estilo del Yunque", row.QuerySelector(".style-name")?.TextContent.Trim());
        Assert.Equal("estilos/estilo-del-yunque", row.QuerySelector("a")?.GetAttribute("href"));
        Assert.Contains("FUE, CON", row.TextContent);
        Assert.Contains("d10", row.TextContent);
        Assert.Contains("800", row.TextContent);
        Assert.Contains("30 %", row.TextContent);
        Assert.Contains("CG 70", row.TextContent);
    }

    [Fact]
    public void Styles_Are_The_Last_Section_Of_The_Suites_Page__F019_FR001_FR003_FR004()
    {
        var cut = RenderList();

        Assert.Equal("Conjuntos de habilidades", cut.Find("h1").TextContent.Trim());
        Assert.Equal(
            ["Conjuntos personalizados (3)", "Conjuntos oficiales (1)", "Estilos de combate (1)"],
            cut.FindAll("section h2").Select(title => title.TextContent.Trim()));
    }

    [Theory]
    [InlineData("YUNQUE", 1)]
    [InlineData("herbal", 0)]
    public void Search_By_Name_Also_Filters_The_Styles__F019_FR005(string text, int expected)
    {
        var cut = RenderList();

        cut.Find("[data-testid=search-input]").Input(text);

        Assert.Equal(expected, cut.FindAll("[data-testid=style-row]").Count);
        Assert.Equal(expected == 0, cut.Find("[data-testid=combat-styles]").TextContent.Contains("Ningún estilo coincide", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("estilos")]
    [InlineData("estilos/")]
    [InlineData("Estilos")]
    public void The_Old_Address_Opens_The_Page_At_The_Styles__F019_FR006(string address)
    {
        Assert.Contains(typeof(Suites).GetCustomAttributes<RouteAttribute>(), route => route.Template == "/estilos");

        var cut = RenderList(address);

        cut.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
    }

    [Fact]
    public void Coming_Back_To_The_Styles_After_A_Search_Shows_Them_Again__F019_FR006()
    {
        // La misma página atiende las dos direcciones y Blazor no la vuelve a crear (revisión independiente).
        var cut = RenderList();
        cut.Find("[data-testid=search-input]").Input("herbal");
        Assert.Empty(cut.FindAll("[data-testid=style-row]"));

        cut.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("estilos"));

        cut.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
        Assert.Single(cut.FindAll("[data-testid=style-row]"));
        Assert.Equal(string.Empty, cut.Find("[data-testid=search-input]").GetAttribute("value"));
    }

    [Theory]
    [InlineData("conjuntos", true)]
    [InlineData("conjuntos/herbalista", true)]
    [InlineData("estilos", true)]
    [InlineData("Estilos/", true)]
    [InlineData("estilos/estilo-del-yunque", true)]
    [InlineData("dados", false)]
    public void The_Menu_Has_One_Entry_For_Suites_And_Styles__F019_FR001_FR002(string address, bool active)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        var cut = Render<MainLayout>();

        var entry = Assert.Single(cut.FindAll(".site-nav a"), link => link.GetAttribute("href") is "conjuntos" or "estilos");
        Assert.Equal("Conjuntos de habilidades", entry.TextContent.Trim());
        Assert.Equal("conjuntos", entry.GetAttribute("href"));
        Assert.Equal(active, entry.ClassList.Contains("active"));
        Assert.Equal(active ? "page" : null, entry.GetAttribute("aria-current"));
    }

    [Fact]
    public void Home_Has_One_Entry_For_Suites_And_Styles__F019_FR001_FR002()
    {
        var cut = Render<Home>();

        var entry = Assert.Single(cut.FindAll("[data-testid=home-section]"), link => link.GetAttribute("href") is "conjuntos" or "estilos");
        Assert.Equal("Conjuntos de habilidades", entry.QuerySelector(".section-name")?.TextContent.Trim());
        Assert.Contains("estilos de combate", entry.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Detail_Shows_Values_And_Linked_Prerequisite__FR024()
    {
        var cut = Render<StyleDetail>(parameters => parameters.Add(page => page.Slug, "estilo-del-yunque"));

        Assert.Equal("Estilo del Yunque", cut.Find("h1").TextContent.Trim());
        Assert.Contains("d10", cut.Find(".fields").TextContent);
        Assert.Contains("800", cut.Find(".fields").TextContent);
        Assert.Equal("habilidades/lucha", cut.Find(".fields .prerequisite a").GetAttribute("href"));
    }

    [Fact]
    public void Unknown_Slug_Shows_The_Not_Found_Page__FR024()
    {
        var cut = Render<StyleDetail>(parameters => parameters.Add(page => page.Slug, "no-existe"));

        Assert.Equal("Página no encontrada", cut.Find("h1").TextContent.Trim());
    }
}
