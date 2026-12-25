using AngleSharp.Dom;
using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Layout;
using HackMaster.Web.Pages;
using HackMaster.Web.Tests.Account;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

public class HomePageTests : BunitContext
{
    [Fact]
    public void Home_Shows_App_Name__F000()
    {
        // F013: el inicio lleva el botón «Instalar», que escucha a js/pwa.js.
        JSInterop.Setup<int>("hackmasterPwa.subscribe", _ => true).SetResult(1);

        var cut = Render<Home>();

        Assert.Equal("HackMaster Companion", cut.Find("h1").TextContent.Trim());
    }

    [Theory]
    [InlineData(AccountRole.Player)]
    [InlineData(AccountRole.Admin)]
    public void Home_Lists_Every_Menu_Section_With_A_Description__F022_FR001_FR002_FR003(AccountRole role)
    {
        // F016: «Dudas» solo está para el administrador, en los dos sitios a la vez.
        var sync = new FakeAccountSync { Role = role };
        sync.SignIn("Ana");
        Services.AddSingleton<IAccountSync>(sync);
        Services.AddSingleton(TestData.Create());
        Services.AddSingleton<BrowserStore>();
        Services.AddSingleton<PlayerSuites>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        static (string? Href, string Name) Entry(IElement link, string selector) =>
            (link.GetAttribute("href"), (selector.Length == 0 ? link : link.QuerySelector(selector)!).TextContent.Trim());

        var menu = Render<MainLayout>().FindAll(".site-nav a").Select(link => Entry(link, string.Empty)).ToList();
        var home = Render<Home>();
        var cards = home.FindAll(".sections a");

        Assert.NotEmpty(menu);
        Assert.Equal(role == AccountRole.Admin, menu.Any(entry => entry.Href == "dudas"));
        Assert.Equal(menu, cards.Select(card => Entry(card, ".section-name")));
        Assert.All(cards, card => Assert.False(string.IsNullOrWhiteSpace(card.QuerySelector(".section-description")?.TextContent)));
        Assert.All(new[] { "Habilidades", "conjuros", "dados", "fichas" }, word => Assert.Contains(word, home.Find("h1 + p").TextContent, StringComparison.Ordinal));
    }
}
