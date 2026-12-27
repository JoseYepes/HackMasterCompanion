using System.Net;
using HackMaster.Api.Auth;
using HackMaster.Domain;
using HackMaster.Domain.Sync;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace HackMaster.Api.Functions;

/// <summary>
/// Rutas HTTP de la API (contracts/api.md). Solo traducen la petición a <see cref="DataApi"/> y
/// añaden CORS; la lógica y sus tests están en <see cref="DataApi"/>.
/// </summary>
public sealed class HttpFunctions(DataApi api, Cors cors)
{

    [Function("Me")]
    public Task<HttpResponseData> Me([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "me")] HttpRequestData req) =>
        HandleAsync(req, () => api.MeAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("Data")]
    public Task<HttpResponseData> Data([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "data")] HttpRequestData req) =>
        HandleAsync(req, () =>
        {
            var since = long.TryParse(Query(req, "since"), out var value) ? value : (long?)null;
            return api.GetDataAsync(Auth(req), since, req.FunctionContext.CancellationToken);
        });

    [Function("PutData")]
    public Task<HttpResponseData> PutData([HttpTrigger(AuthorizationLevel.Anonymous, "put", "options", Route = "data/{id}")] HttpRequestData req, string id) =>
        HandleAsync(req, async () =>
        {
            var body = await req.ReadAsStringAsync();
            return await api.PutAsync(Auth(req), Uri.UnescapeDataString(id), Header(req, "If-Match"), Header(req, "If-None-Match"), body, Header(req, ApiHeaders.Generation), req.FunctionContext.CancellationToken);
        });

    [Function("Export")]
    public Task<HttpResponseData> Export([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "export")] HttpRequestData req) =>
        HandleAsync(req, () => api.ExportAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("DeleteAccount")]
    public Task<HttpResponseData> DeleteAccount([HttpTrigger(AuthorizationLevel.Anonymous, "delete", "options", Route = "account")] HttpRequestData req) =>
        HandleAsync(req, () => api.DeleteAccountAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("SharedCharacters")]
    public Task<HttpResponseData> SharedCharacters([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "shared-characters")] HttpRequestData req) =>
        HandleAsync(req, () => api.SharedCharactersAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("Suggestions")]
    public Task<HttpResponseData> Suggestions([HttpTrigger(AuthorizationLevel.Anonymous, "post", "options", Route = "suggestions")] HttpRequestData req) =>
        HandleAsync(req, () => WithBodyAsync(req, Suggestion.MaxBodyChars, body => api.SuggestAsync(Auth(req), body, req.FunctionContext.CancellationToken)));

    [Function("Chronicle")]
    public Task<HttpResponseData> Chronicle([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "chronicle")] HttpRequestData req) =>
        HandleAsync(req, () => api.ListChronicleAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("ChronicleEntry")]
    public Task<HttpResponseData> ChronicleEntry([HttpTrigger(AuthorizationLevel.Anonymous, "put", "delete", "options", Route = "chronicle/{id}")] HttpRequestData req, string id) =>
        HandleAsync(req, async () =>
        {
            var ct = req.FunctionContext.CancellationToken;
            return req.Method.Equals("PUT", StringComparison.OrdinalIgnoreCase)
                ? await WithBodyAsync(req, DataApi.MaxEntryChars, body => api.PutChronicleAsync(Auth(req), id, Header(req, "If-Match"), Header(req, "If-None-Match"), body, ct))
                : await api.DeleteChronicleAsync(Auth(req), id, ct);
        });

    [Function("ChronicleFile")]
    public Task<HttpResponseData> ChronicleFile([HttpTrigger(AuthorizationLevel.Anonymous, "get", "put", "options", Route = "chronicle-files/{id}")] HttpRequestData req, string id) =>
        HandleAsync(req, async () =>
        {
            var ct = req.FunctionContext.CancellationToken;
            return req.Method.Equals("PUT", StringComparison.OrdinalIgnoreCase)
                ? await WithBodyAsync(req, ChronicleUpload.MaxBodyChars, body => api.PutChronicleFileAsync(Auth(req), id, body, ct))
                : await api.GetChronicleFileAsync(Auth(req), id, ct);
        });

    [Function("Company")]
    public Task<HttpResponseData> Company([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "company")] HttpRequestData req) =>
        HandleAsync(req, () => api.ListCompanyAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("CompanyDocument")]
    public Task<HttpResponseData> CompanyDocument([HttpTrigger(AuthorizationLevel.Anonymous, "put", "options", Route = "company/{id}")] HttpRequestData req, string id) =>
        HandleAsync(req, () => WithBodyAsync(req, DataApi.MaxCompanyChars, body =>
            api.PutCompanyAsync(Auth(req), id, Header(req, "If-Match"), Header(req, "If-None-Match"), body, req.FunctionContext.CancellationToken)));

    [Function("Invitations")]
    public Task<HttpResponseData> Invitations([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "invitations")] HttpRequestData req) =>
        HandleAsync(req, () => api.ListInvitationsAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("Invitation")]
    public Task<HttpResponseData> Invitation([HttpTrigger(AuthorizationLevel.Anonymous, "put", "delete", "options", Route = "invitations/{email}")] HttpRequestData req, string email) =>
        HandleAsync(req, () =>
        {
            var address = Uri.UnescapeDataString(email);
            var ct = req.FunctionContext.CancellationToken;
            return req.Method.Equals("PUT", StringComparison.OrdinalIgnoreCase)
                ? api.InviteAsync(Auth(req), address, Query(req, "role"), ct)
                : api.UninviteAsync(Auth(req), address, ct);
        });

    [Function("AccessRequest")]
    public Task<HttpResponseData> AccessRequest([HttpTrigger(AuthorizationLevel.Anonymous, "post", "delete", "options", Route = "access-request")] HttpRequestData req) =>
        HandleAsync(req, () => req.Method.Equals("POST", StringComparison.OrdinalIgnoreCase)
            ? api.RequestAccessAsync(Auth(req), req.FunctionContext.CancellationToken)
            : api.WithdrawAccessAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("AccessPassword")]
    public Task<HttpResponseData> AccessPassword([HttpTrigger(AuthorizationLevel.Anonymous, "post", "options", Route = "access-password")] HttpRequestData req) =>
        HandleAsync(req, () => WithBodyAsync(req, DataApi.MaxPasswordBodyChars, body => api.EnterWithPasswordAsync(Auth(req), body, req.FunctionContext.CancellationToken)));

    [Function("AccessRequests")]
    public Task<HttpResponseData> AccessRequests([HttpTrigger(AuthorizationLevel.Anonymous, "get", "options", Route = "access-requests")] HttpRequestData req) =>
        HandleAsync(req, () => api.ListAccessRequestsAsync(Auth(req), req.FunctionContext.CancellationToken));

    [Function("AccessDecision")]
    public Task<HttpResponseData> AccessDecision([HttpTrigger(AuthorizationLevel.Anonymous, "put", "delete", "options", Route = "access-requests/{id}")] HttpRequestData req, string id) =>
        HandleAsync(req, () => req.Method.Equals("PUT", StringComparison.OrdinalIgnoreCase)
            ? api.AcceptAccessAsync(Auth(req), id, req.FunctionContext.CancellationToken)
            : api.RejectAccessAsync(Auth(req), id, req.FunctionContext.CancellationToken));

    /// <summary>Lee el cuerpo y sigue; sin token o si es demasiado grande, ni se lee.</summary>
    private static async Task<ApiResult> WithBodyAsync(HttpRequestData req, int maxLength, Func<string?, Task<ApiResult>> action)
    {
        var signedIn = Auth(req) is not null;
        if (signedIn && long.TryParse(Header(req, "Content-Length"), out var length) && length > maxLength)
        {
            return new ApiResult(413, """{"error":"too-large"}""");
        }

        return await action(signedIn ? await req.ReadAsStringAsync() : null);
    }

    private async Task<HttpResponseData> HandleAsync(HttpRequestData req, Func<Task<ApiResult>> action)
    {
        var origin = Header(req, "Origin");
        if (req.Method.Equals("OPTIONS", StringComparison.OrdinalIgnoreCase))
        {
            var preflight = req.CreateResponse(cors.IsAllowed(origin) ? HttpStatusCode.NoContent : HttpStatusCode.Forbidden);
            cors.Apply(preflight.Headers, origin);
            return preflight;
        }

        var result = await action();
        var response = req.CreateResponse((HttpStatusCode)result.Status);
        cors.Apply(response.Headers, origin);
        if (result.Json is not null)
        {
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");
            if (result.FileName is not null)
            {
                response.Headers.Add("Content-Disposition", $"attachment; filename=\"{result.FileName}\"");
            }

            await response.WriteStringAsync(result.Json);
        }

        return response;
    }

    private static string? Auth(HttpRequestData req) => RequestToken.From(req.Headers);

    private static string? Header(HttpRequestData req, string name) =>
        req.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static string? Query(HttpRequestData req, string name) =>
        System.Web.HttpUtility.ParseQueryString(req.Url.Query)[name];
}
