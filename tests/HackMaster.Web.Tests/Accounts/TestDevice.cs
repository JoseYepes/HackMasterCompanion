using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Web;
using HackMaster.Api;
using HackMaster.Api.Tests;
using HackMaster.Domain.Sync;
using HackMaster.Web.Tests.E2E;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.Accounts;

/// <summary>Cuenta inventada con la que se entra en las pruebas.</summary>
public sealed record TestAccount(string Oid, string Email, string Name)
{
    /// <summary>Una cuenta nueva, para que las pruebas no compartan datos.</summary>
    public static TestAccount New(string name)
    {
        var oid = Guid.NewGuid().ToString();
        return new(oid, $"{oid}@pruebas.example", name);
    }
}

/// <summary>
/// Un dispositivo: un navegador con su propio almacenamiento, en el que Entra está simulado y la API es
/// <see cref="DataApi"/>, el código real (F017, specs/014-pruebas-interfaz/research.md R1 y R2). La
/// aplicación se prueba tal cual, con su configuración real; toda petición a otro sitio que no esté
/// simulada se corta y se apunta en <see cref="Blocked"/>.
/// </summary>
public sealed class TestDevice
{
    private static readonly Uri Authority = new(Setting("Auth", "Authority"));
    private static readonly Uri ApiAddress = new(Setting("Api", "BaseUrl"));

    private readonly TestTokens _tokens;
    private readonly DataApi? _api;
    private readonly ConcurrentDictionary<string, (TestAccount Account, string Nonce)> _codes = new();
    private volatile bool _offline;

    private TestDevice(IPage page, TestTokens tokens, DataApi? api)
    {
        Page = page;
        _tokens = tokens;
        _api = api;
    }

    public IPage Page { get; }

    /// <summary>Cuenta que «elige» la persona en la próxima pantalla de Entra.</summary>
    public TestAccount? Account { get; set; }

    /// <summary>Peticiones a sitios de fuera que se han cortado: siempre tiene que quedar vacía.</summary>
    public ConcurrentQueue<string> Blocked { get; } = new();

    public static async Task<TestDevice> OpenAsync(BrowserFixture browser, TestTokens tokens, DataApi? api, string test)
    {
        if (!BrowserFixture.BaseUri.IsLoopback)
        {
            throw new InvalidOperationException($"Los recorridos con cuenta solo se prueban en local, no en {BrowserFixture.BaseUri}.");
        }

        var device = new TestDevice(await browser.NewPageAsync(Viewports.Phone, test), tokens, api);
        await device.Page.Context.RouteAsync("**/*", device.HandleAsync);
        return device;
    }

    /// <summary>Entra con la cuenta desde el botón de la cabecera.</summary>
    public async Task SignInAsync(TestAccount account)
    {
        Account = account;
        await Page.Locator("[data-testid=sign-in]").ClickAsync();
    }

    /// <summary>
    /// Cierra la sesión y espera a que termine: el botón «Iniciar sesión» sale antes de ir a Entra y volver.
    /// </summary>
    public async Task SignOutAsync()
    {
        await Page.Locator("[data-testid=sign-out]").ClickAsync();
        await SignedOutAsync();
        await BrowserFixture.GoToAsync(Page, "");
        await Assertions.Expect(Page.Locator("[data-testid=sign-in]")).ToBeVisibleAsync();
    }

    public Task SignedOutAsync() => Assertions.Expect(Page.Locator("main")).ToContainTextAsync("Has cerrado la sesión");

    /// <summary>Corta o devuelve la conexión. Las respuestas simuladas no pasan por la red, así que se cortan aparte.</summary>
    public async Task SetOfflineAsync(bool offline)
    {
        _offline = offline;
        await Page.Context.SetOfflineAsync(offline);
    }

    private static string Setting(string section, string name)
    {
        using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "pwa", "appsettings.json")));
        return settings.RootElement.GetProperty(section).GetProperty(name).GetString()!;
    }

    private async Task HandleAsync(IRoute route)
    {
        var url = new Uri(route.Request.Url);
        if (url.Host == BrowserFixture.BaseUri.Host && url.Port == BrowserFixture.BaseUri.Port)
        {
            await route.ContinueAsync();
        }
        else if (_offline)
        {
            await route.AbortAsync("internetdisconnected");
        }
        else if (url.Host == Authority.Host)
        {
            await SignInServiceAsync(route, url);
        }
        else if (url.Host == ApiAddress.Host && _api is not null)
        {
            await ApiAsync(route, url, _api);
        }
        else
        {
            Blocked.Enqueue($"{route.Request.Method} {url}");
            await route.AbortAsync();
        }
    }

    // Lo mínimo de un proveedor OIDC con código y PKCE, que es lo que usa MSAL.
    private async Task SignInServiceAsync(IRoute route, Uri url)
    {
        var root = Authority.ToString().TrimEnd('/');
        var tenant = Authority.AbsolutePath.Trim('/');
        var query = HttpUtility.ParseQueryString(url.Query);
        if (route.Request.Method == "OPTIONS")
        {
            await FulfillAsync(route, 204);
        }
        else if (url.AbsolutePath.EndsWith("/.well-known/openid-configuration", StringComparison.Ordinal))
        {
            await FulfillAsync(route, 200, JsonSerializer.Serialize(new
            {
                issuer = root + "/v2.0",
                authorization_endpoint = root + "/oauth2/v2.0/authorize",
                token_endpoint = root + "/oauth2/v2.0/token",
                jwks_uri = root + "/discovery/v2.0/keys",
                end_session_endpoint = root + "/oauth2/v2.0/logout",
            }));
        }
        else if (url.AbsolutePath.EndsWith("/authorize", StringComparison.Ordinal))
        {
            var account = Account ?? throw new InvalidOperationException("Falta elegir la cuenta de la prueba.");
            var code = Guid.NewGuid().ToString("N");
            _codes[code] = (account, query["nonce"] ?? "");
            await RedirectAsync(route, $"{query["redirect_uri"]}#code={code}&state={Uri.EscapeDataString(query["state"] ?? "")}&client_info={ClientInfo(account, tenant)}");
        }
        else if (url.AbsolutePath.EndsWith("/token", StringComparison.Ordinal))
        {
            var form = HttpUtility.ParseQueryString(route.Request.PostData ?? "");
            if (form["code"] is not { } code || !_codes.TryRemove(code, out var login))
            {
                await FulfillAsync(route, 400, """{"error":"invalid_grant"}""");
                return;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var idToken = Base64Url("""{"alg":"none","typ":"JWT"}""") + "." + Base64Url(JsonSerializer.Serialize(new
            {
                aud = Setting("Auth", "ClientId"),
                iss = root + "/v2.0",
                iat = now,
                nbf = now,
                exp = now + 3600,
                nonce = login.Nonce,
                oid = login.Account.Oid,
                sub = login.Account.Oid,
                tid = tenant,
                name = login.Account.Name,
                ver = "2.0",
            })) + ".sin-firma";
            await FulfillAsync(route, 200, JsonSerializer.Serialize(new
            {
                token_type = "Bearer",
                scope = "openid profile offline_access " + Setting("Auth", "Scope"),
                expires_in = 3600,
                ext_expires_in = 3600,
                access_token = _tokens.Create(login.Account.Oid, login.Account.Email, login.Account.Name),
                refresh_token = "sin-uso",
                id_token = idToken,
                client_info = ClientInfo(login.Account, tenant),
            }));
        }
        else if (url.AbsolutePath.EndsWith("/logout", StringComparison.Ordinal))
        {
            await RedirectAsync(route, query["post_logout_redirect_uri"]!);
        }
        else
        {
            Blocked.Enqueue($"{route.Request.Method} {url}");
            await route.AbortAsync();
        }
    }

    // Las mismas rutas que Functions/HttpFunctions.cs, hacia el mismo DataApi.
    private static async Task ApiAsync(IRoute route, Uri url, DataApi api)
    {
        var request = route.Request;
        if (request.Method == "OPTIONS")
        {
            await FulfillAsync(route, 204);
            return;
        }

        var token = await request.HeaderValueAsync(ApiHeaders.Token);
        var path = url.AbsolutePath["/api/".Length..].Split('/', 2);
        var id = path.Length > 1 ? Uri.UnescapeDataString(path[1]) : "";
        var result = (request.Method, path[0], path.Length) switch
        {
            ("GET", "me", 1) => await api.MeAsync(token),
            ("GET", "data", 1) => await api.GetDataAsync(token, long.TryParse(HttpUtility.ParseQueryString(url.Query)["since"], out var since) ? since : null),
            ("PUT", "data", 2) => await api.PutAsync(token, id, await request.HeaderValueAsync("If-Match"), await request.HeaderValueAsync("If-None-Match"), request.PostData, await request.HeaderValueAsync(ApiHeaders.Generation)),
            ("GET", "export", 1) => await api.ExportAsync(token),
            ("DELETE", "account", 1) => await api.DeleteAccountAsync(token),
            ("GET", "invitations", 1) => await api.ListInvitationsAsync(token),
            ("PUT", "invitations", 2) => await api.InviteAsync(token, id, HttpUtility.ParseQueryString(url.Query)["role"]),
            ("POST", "access-request", 1) => await api.RequestAccessAsync(token),
            ("DELETE", "access-request", 1) => await api.WithdrawAccessAsync(token),
            ("POST", "access-password", 1) => await api.EnterWithPasswordAsync(token, request.PostData),
            ("GET", "access-requests", 1) => await api.ListAccessRequestsAsync(token),
            ("PUT", "access-requests", 2) => await api.AcceptAccessAsync(token, id),
            ("DELETE", "access-requests", 2) => await api.RejectAccessAsync(token, id),
            ("GET", "shared-characters", 1) => await api.SharedCharactersAsync(token),
            ("POST", "suggestions", 1) => await api.SuggestAsync(token, request.PostData),
            ("GET", "chronicle", 1) => await api.ListChronicleAsync(token),
            ("PUT", "chronicle", 2) => await api.PutChronicleAsync(token, id, await request.HeaderValueAsync("If-Match"), await request.HeaderValueAsync("If-None-Match"), request.PostData),
            ("DELETE", "chronicle", 2) => await api.DeleteChronicleAsync(token, id),
            ("PUT", "chronicle-files", 2) => await api.PutChronicleFileAsync(token, id, request.PostData),
            ("GET", "chronicle-files", 2) => await api.GetChronicleFileAsync(token, id),
            ("GET", "company", 1) => await api.ListCompanyAsync(token),
            ("PUT", "company", 2) => await api.PutCompanyAsync(token, id, await request.HeaderValueAsync("If-Match"), await request.HeaderValueAsync("If-None-Match"), request.PostData),
            ("DELETE", "invitations", 2) => await api.UninviteAsync(token, id),
            _ => new ApiResult(404),
        };
        await FulfillAsync(route, result.Status, result.Json);
    }

    private static Task FulfillAsync(IRoute route, int status, string? json = null) => route.FulfillAsync(new RouteFulfillOptions
    {
        Status = status,
        ContentType = "application/json; charset=utf-8",
        Headers = new Dictionary<string, string>
        {
            ["Access-Control-Allow-Origin"] = BrowserFixture.BaseUri.GetLeftPart(UriPartial.Authority),
            ["Access-Control-Allow-Methods"] = "GET, PUT, POST, DELETE, OPTIONS",
            ["Access-Control-Allow-Headers"] = "*, " + ApiHeaders.Token + ", " + ApiHeaders.Generation + ", Content-Type, If-Match, If-None-Match",
        },
        Body = json ?? "",
    });

    private static Task RedirectAsync(IRoute route, string target) => route.FulfillAsync(new RouteFulfillOptions
    {
        Status = 200,
        ContentType = "text/html; charset=utf-8",
        Body = $"<script>location.replace({JsonSerializer.Serialize(target)})</script>",
    });

    private static string ClientInfo(TestAccount account, string tenant) =>
        Base64Url(JsonSerializer.Serialize(new { uid = account.Oid, utid = tenant }));

    private static string Base64Url(string text) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(text)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
