using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HackMaster.Web.Tests.Account;

/// <summary>
/// API de cuentas falsa en memoria (contracts/api.md), para probar la sincronización sin red. Se
/// puede dejar sin conexión (<see cref="Offline"/>) o caída (<see cref="Down"/>).
/// </summary>
public sealed class FakeApi : HttpMessageHandler
{
    private int _etag;

    public Dictionary<string, JsonObject> Docs { get; } = new(StringComparer.Ordinal);

    public List<HttpRequestMessage> Requests { get; } = [];

    public List<string?> Bodies { get; } = [];

    /// <summary>Como una API anterior a F024: rechaza los libros con un 400.</summary>
    public bool RejectsBooks { get; set; }

    public bool Offline { get; set; }

    public bool Down { get; set; }

    public bool Invited { get; set; } = true;

    /// <summary>Cómo dice la API que va la solicitud (F029); nulo, como una API anterior.</summary>
    public string? AccessRequest { get; set; }

    /// <summary>Lo que se responde al pedir acceso, retirarlo, aceptar o rechazar.</summary>
    public HttpStatusCode AccessAnswer { get; set; } = HttpStatusCode.NoContent;

    public JsonArray AccessRequests { get; } = [];

    /// <summary>Pista de la contraseña del grupo (F031); nulo, sin contraseña o como una API anterior.</summary>
    public string? PasswordHint { get; set; }

    /// <summary>Lo que se responde a la contraseña; con 204 la cuenta queda invitada.</summary>
    public (HttpStatusCode Status, string? Error) PasswordAnswer { get; set; } = (HttpStatusCode.NoContent, null);

    public bool IsAdmin { get; set; }

    /// <summary>Rol que dice la API; nulo, como una API anterior a los roles (F015).</summary>
    public string? Role { get; set; }

    /// <summary>Si dice que tiene buzón de sugerencias; nulo, como una API anterior a F021.</summary>
    public bool? Suggestions { get; set; }

    /// <summary>Lo que responde al recibir una sugerencia.</summary>
    public (int Status, string? Error) SuggestionAnswer { get; set; } = (204, null);

    public long ServerTime { get; set; } = 1000;

    public string? LastAuthorization { get; private set; }

    /// <summary>Cabecera con el token que manda la aplicación (<see cref="HackMaster.Domain.Sync.ApiHeaders.Token"/>).</summary>
    public string? LastToken { get; private set; }

    /// <summary>Copia actual de la cuenta; nulo, como una API anterior.</summary>
    public string? Generation { get; set; } = "g1";

    /// <summary>Borra la cuenta como lo haría otro dispositivo.</summary>
    public void DeleteElsewhere()
    {
        Docs.Clear();
        Generation = "g2";
    }

    /// <summary>Se ejecuta mientras se responde a una lectura de datos, para simular algo que pasa a la vez.</summary>
    public Action? DuringPull { get; set; }

    /// <summary>Se ejecuta mientras se pregunta por la cuenta, es decir, con la cabecera en «Conectando…».</summary>
    public Func<Task>? DuringMe { get; set; }

    public HttpClient Client() => new(this) { BaseAddress = new Uri("https://api.pruebas.example/") };

    public string NextETag() => $"e{++_etag}";

    /// <summary>Guarda un documento como si viniera de otro dispositivo.</summary>
    public void Seed(string id, string kind, int schemaVersion, DateTimeOffset updatedAt, string? payload, bool deleted = false)
    {
        Docs[id] = new JsonObject
        {
            ["id"] = id,
            ["kind"] = kind,
            ["schemaVersion"] = schemaVersion,
            ["updatedAt"] = updatedAt.ToString("O"),
            ["deleted"] = deleted,
            ["payload"] = payload,
            ["etag"] = NextETag(),
            ["ts"] = ++ServerTime,
        };
    }

    /// <summary>La crónica del grupo (F025).</summary>
    public JsonArray Chronicle { get; } = [];

    /// <summary>Lo que se responde al guardar, borrar o subir algo a la crónica.</summary>
    public HttpStatusCode ChronicleAnswer { get; set; } = HttpStatusCode.OK;

    /// <summary>Los documentos de la compañía (F026).</summary>
    public JsonArray Company { get; } = [];

    public HttpStatusCode CompanyAnswer { get; set; } = HttpStatusCode.OK;

    public IEnumerable<HttpRequestMessage> Puts => Requests.Where(r => r.Method == HttpMethod.Put && r.RequestUri!.AbsolutePath.StartsWith("/api/data/", StringComparison.Ordinal));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Bodies.Add(body);
        if (DuringMe is { } during && request.RequestUri!.AbsolutePath == "/api/me")
        {
            DuringMe = null;
            await during();
        }

        LastAuthorization = request.Headers.Authorization?.ToString();
        LastToken = request.Headers.TryGetValues(HackMaster.Domain.Sync.ApiHeaders.Token, out var token) ? token.Single() : null;
        if (Offline)
        {
            throw new HttpRequestException("Sin conexión");
        }

        if (Down)
        {
            return Json(HttpStatusCode.ServiceUnavailable, new JsonObject { ["error"] = "unavailable" });
        }

        var path = request.RequestUri!.AbsolutePath;
        if (path.StartsWith("/api/access-request", StringComparison.Ordinal) && request.Method != HttpMethod.Get)
        {
            return new HttpResponseMessage(AccessAnswer);
        }

        if (path == "/api/access-password")
        {
            Invited |= PasswordAnswer.Status == HttpStatusCode.NoContent;
            return PasswordAnswer.Error is null ? new HttpResponseMessage(PasswordAnswer.Status) : Json(PasswordAnswer.Status, new JsonObject { ["error"] = PasswordAnswer.Error });
        }

        if (!Invited)
        {
            var refusal = new JsonObject { ["error"] = "not-invited" };
            if (AccessRequest is not null)
            {
                refusal["request"] = AccessRequest;
            }

            if (PasswordHint is not null)
            {
                refusal["passwordHint"] = PasswordHint;
            }

            return Json(HttpStatusCode.Forbidden, refusal);
        }

        var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri.Query);
        switch (request.Method.Method, path)
        {
            case ("GET", "/api/me"):
                return Json(HttpStatusCode.OK, new JsonObject { ["name"] = "Ana", ["email"] = "ana@pruebas.example", ["isAdmin"] = IsAdmin, ["role"] = Role, ["suggestions"] = Suggestions });
            case ("POST", "/api/suggestions"):
                return SuggestionAnswer.Error is { } error
                    ? Json((HttpStatusCode)SuggestionAnswer.Status, new JsonObject { ["error"] = error })
                    : new HttpResponseMessage((HttpStatusCode)SuggestionAnswer.Status);
            case ("GET", "/api/shared-characters"):
                return Role is "master" or "admin" ? Json(HttpStatusCode.OK, new JsonArray([.. Docs.Values.Select(Shared)])) : Json(HttpStatusCode.Forbidden, new JsonObject { ["error"] = "not-master" });
            case ("GET", "/api/data"):
                DuringPull?.Invoke();
                DuringPull = null;
                var since = long.TryParse(query["since"], out var s) ? s : 0;
                var found = Docs.Values.Where(d => (long)d["ts"]! >= since).ToList();
                // Como la API real (DataApi.GetDataAsync): el _ts más reciente, o el `since` si no hay nada.
                var serverTime = found.Select(d => (long)d["ts"]!).DefaultIfEmpty(since).Max();
                return Json(HttpStatusCode.OK, new JsonObject { ["items"] = new JsonArray([.. found.Select(Public)]), ["serverTime"] = serverTime, ["generation"] = Generation });
            case ("GET", "/api/chronicle"):
                return ChronicleAnswer != HttpStatusCode.OK ? new HttpResponseMessage(ChronicleAnswer) : Json(HttpStatusCode.OK, Chronicle.DeepClone());
            case ("GET", "/api/company"):
                return CompanyAnswer != HttpStatusCode.OK ? new HttpResponseMessage(CompanyAnswer) : Json(HttpStatusCode.OK, Company.DeepClone());
            case ("GET", "/api/export"):
                return Json(HttpStatusCode.OK, new JsonObject { ["schemaVersion"] = 1, ["items"] = new JsonArray([.. Docs.Values.Select(Public)]) });
            case ("DELETE", "/api/account"):
                DeleteElsewhere();
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            case ("GET", "/api/access-requests"):
                return Json(HttpStatusCode.OK, AccessRequests.DeepClone());
            case ("GET", "/api/invitations"):
                return Json(HttpStatusCode.OK, new JsonArray(new JsonObject { ["email"] = "bo@pruebas.example", ["invitedAt"] = "2026-11-24T10:00:00Z" }));
        }

        if (request.Method == HttpMethod.Put && path.StartsWith("/api/data/", StringComparison.Ordinal))
        {
            var id = Uri.UnescapeDataString(path["/api/data/".Length..]);
            if (request.Headers.TryGetValues(HackMaster.Domain.Sync.ApiHeaders.Generation, out var generation) && generation.Single() != Generation)
            {
                return Json(HttpStatusCode.Gone, new JsonObject { ["error"] = "account-deleted" });
            }

            if (RejectsBooks && id.StartsWith("book:", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.BadRequest, new JsonObject { ["error"] = "invalid" });
            }

            var doc = JsonNode.Parse(body!)!.AsObject();
            var ifMatch = request.Headers.TryGetValues("If-Match", out var match) ? match.Single() : null;
            var create = request.Headers.TryGetValues("If-None-Match", out var none) && none.Single() == "*";
            Docs.TryGetValue(id, out var current);
            if ((create && current is not null) || (!create && current?["etag"]?.GetValue<string>() != ifMatch))
            {
                return current is null ? Json(HttpStatusCode.Conflict, new JsonObject { ["error"] = "conflict" }) : Json(HttpStatusCode.Conflict, Public(current));
            }

            if (current is not null && !doc["deleted"]!.GetValue<bool>() && !current["deleted"]!.GetValue<bool>()
                && doc["schemaVersion"]!.GetValue<int>() < current["schemaVersion"]!.GetValue<int>())
            {
                return Json(HttpStatusCode.BadRequest, new JsonObject { ["error"] = "older-version" });
            }

            doc["etag"] = NextETag();
            doc["ts"] = ++ServerTime;
            Docs[id] = doc;
            return Json(HttpStatusCode.OK, Public(doc));
        }

        if (path.StartsWith("/api/company/", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(CompanyAnswer);
        }

        if (path.StartsWith("/api/chronicle", StringComparison.Ordinal))
        {
            return request.Method == HttpMethod.Get
                ? Json(HttpStatusCode.OK, new JsonObject { ["name"] = "tesoro.xlsx", ["content"] = "UEsDBA==" })
                : new HttpResponseMessage(ChronicleAnswer);
        }

        if (path.StartsWith("/api/invitations/", StringComparison.Ordinal))
        {
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static JsonObject Shared(JsonObject doc)
    {
        var copy = Public(doc);
        copy["owner"] = "Bo";
        return copy;
    }

    private static JsonObject Public(JsonObject doc)
    {
        var copy = doc.DeepClone().AsObject();
        copy.Remove("ts");
        return copy;
    }

    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode body) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };

    public static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;
}
