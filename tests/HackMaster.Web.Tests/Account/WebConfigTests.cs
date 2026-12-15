using System.Text.Json;

namespace HackMaster.Web.Tests.Account;

/// <summary>
/// Valores públicos de <c>wwwroot/appsettings.json</c> que activan el inicio de sesión (F006,
/// specs/010-cuentas-sincronizacion/quickstart.md, paso 7). Sin ellos la aplicación solo usa los
/// datos del dispositivo.
/// </summary>
public sealed class WebConfigTests
{
    private static JsonElement Settings()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "HackMaster.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = Path.Combine(dir.FullName, "src", "HackMaster.Web", "wwwroot", "appsettings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static string Value(string section, string name) =>
        Settings().GetProperty(section).GetProperty(name).GetString() ?? "";

    [Fact]
    public void Sign_In_Uses_The_External_Tenant_Without_Version_Suffix__F006_T040()
    {
        // Se deja sin «/v2.0», como en los ejemplos de Microsoft para External ID (MSAL lo admite
        // con y sin él). La API sí lo lleva en AUTH_AUTHORITY porque pide los metadatos ella misma.
        var authority = Value("Auth", "Authority");
        Assert.StartsWith("https://", authority);
        Assert.Contains(".ciamlogin.com/", authority);
        Assert.False(authority.TrimEnd('/').EndsWith("/v2.0", StringComparison.Ordinal));
    }

    [Fact]
    public void Web_Asks_For_The_Data_Scope_Of_The_Api__F006_T040()
    {
        Assert.True(Guid.TryParse(Value("Auth", "ClientId"), out _));
        Assert.Matches("^api://[0-9a-f-]{36}/data$", Value("Auth", "Scope"));
    }

    [Fact]
    public void Api_Address_Is_Absolute_Https__F006_T040()
    {
        Assert.True(Uri.TryCreate(Value("Api", "BaseUrl"), UriKind.Absolute, out var uri));
        Assert.Equal("https", uri.Scheme);
    }
}
