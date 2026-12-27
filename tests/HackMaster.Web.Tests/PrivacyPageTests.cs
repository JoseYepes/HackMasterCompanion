using System.Text.RegularExpressions;
using Bunit;
using HackMaster.Web.Layout;
using HackMaster.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Política de privacidad pública y enlace del pie (F014, specs/012-politica-privacidad).</summary>
public partial class PrivacyPageTests : BunitContext
{
    public PrivacyPageTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private string PageText() => Regex.Replace(Render<Privacy>().Find("article").TextContent, @"\s+", " ");

    [Fact]
    public void Page_Has_Title_And_Last_Updated_Date__FR005()
    {
        var cut = Render<Privacy>();

        Assert.Equal("Política de privacidad", cut.Find("h1").TextContent.Trim());
        var date = cut.Find("[data-testid=privacy-updated] time");
        Assert.Equal(Privacy.LastUpdated.ToString("yyyy-MM-dd"), date.GetAttribute("datetime"));
        Assert.Contains("27 de diciembre de 2026", date.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    // Sin sesión: solo en el dispositivo.
    [InlineData("solo en este dispositivo")]
    // Con sesión (F006): proveedor, dónde y qué se guarda, acceso por invitación.
    [InlineData("Microsoft Entra External ID")]
    [InlineData("Google")]
    [InlineData("Azure Cosmos DB")]
    [InlineData("Centro de Suecia (Suecia)")]
    [InlineData("Este de Estados Unidos 2")]
    [InlineData("invitación")]
    [InlineData("historial de tiradas")]
    [InlineData("modo de pantalla")]
    // Derechos: descargar y borrar desde «Mi cuenta».
    [InlineData("Mi cuenta")]
    [InlineData("Descargar mis datos")]
    [InlineData("Borrar mi cuenta")]
    [InlineData("publicidad")]
    [InlineData("analítica")]
    // Revisión: lo que no es obvio y debe decirse tal cual.
    [InlineData("Si inicias sesión sin invitación")]
    [InlineData("tu cuenta de acceso sí queda creada en Microsoft Entra")]
    [InlineData("Tu correo no se guarda con tus datos")]
    [InlineData("marca de borrado")]
    [InlineData("sessionStorage")]
    [InlineData("la guarda 48 horas")]
    [InlineData("no quita tu invitación ni tu cuenta de acceso en Microsoft Entra")]
    [InlineData("Si tienes la sesión abierta en otro dispositivo, no vuelve a subir tus fichas")]
    [InlineData("técnicamente puede ver la base de datos")]
    [InlineData("no se sube nada sin que lo aceptes")]
    // F015: el rol y lo que ve el máster.
    [InlineData("tu rol")]
    [InlineData("solo si marcas «Compartir con el máster»")]
    [InlineData("el nombre de tu cuenta")]
    [InlineData("Puedes dejar de compartirla cuando quieras")]
    // F029: qué se guarda al pedir acceso y cuándo se borra.
    [InlineData("Si pulsas «Pedir acceso», se guardan en la nube el identificador de tu cuenta, tu nombre, tu correo y la fecha")]
    [InlineData("se borran tu nombre, tu correo y la fecha, y queda el identificador, con la fecha del rechazo")]
    [InlineData("puedes retirarla, y se borra entera")]
    [InlineData("solo dice que alguien ha pedido acceso")]
    // F031: qué queda al entrar con la contraseña y al quitar la invitación.
    [InlineData("tu correo pasa a la lista de invitaciones, con la nota de que entraste así")]
    [InlineData("queda una huella que no lo muestra")]
    [InlineData("o que entren con la contraseña del grupo")]
    [InlineData("o al entrar con la contraseña del grupo")]
    // F030: el sensor de movimiento.
    [InlineData("solo se usa para retirar los dados 3D al agitarlo: no se guarda ni se envía nada")]
    // F025: la crónica la ve todo el grupo.
    [InlineData("todas las cuentas invitadas ven tus entradas")]
    [InlineData("tus entradas de la crónica con sus adjuntos")]
    // F026: los documentos son del grupo y no se van con la cuenta.
    [InlineData("todas las cuentas invitadas los ven y los cambian")]
    [InlineData("se quita tu nombre como última persona que los cambió, pero no lo que haya escrito dentro")]
    public void Page_Explains_What_The_App_Really_Does__FR003(string expected) =>
        Assert.Contains(expected, PageText(), StringComparison.Ordinal);

    [Fact]
    public void Contact_Is_The_GitHub_Issues_Of_The_Repository_And_No_Email__FR004()
    {
        var cut = Render<Privacy>();

        Assert.Contains(cut.FindAll("a"), a => a.GetAttribute("href") == Privacy.IssuesUrl);
        Assert.Equal("https://github.com/JoseYepes/HackMasterCompanion/issues", Privacy.IssuesUrl);
        Assert.DoesNotMatch(EmailPattern(), cut.Markup);
        Assert.DoesNotContain("mailto:", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Every_Screen_Has_A_Privacy_Link_In_The_Footer__FR002()
    {
        Services.AddSingleton(TestData.Create());
        Services.AddSingleton<BrowserStore>();
        JSInterop.Setup<string>("hackmasterTheme.current").SetResult("light");

        var cut = Render<MainLayout>();

        var link = cut.Find("footer.site-footer a[data-testid=privacy-link]");
        Assert.Equal("privacidad", link.GetAttribute("href"));
        Assert.Equal("Privacidad", link.TextContent.Trim());
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailPattern();
}
