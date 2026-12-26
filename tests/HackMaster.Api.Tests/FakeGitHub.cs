using System.Net;
using System.Text.Json;

namespace HackMaster.Api.Tests;

/// <summary>GitHub falso: apunta lo que recibe y responde lo que se le diga (F021).</summary>
public sealed class FakeGitHub : HttpMessageHandler
{
    public const string Repository = "alguien/buzon-de-prueba";
    public const string Token = "clave-de-prueba";

    public List<(HttpMethod Method, string Path, JsonElement Body)> Requests { get; } = [];

    public List<HttpRequestMessage> Raw { get; } = [];

    public HttpStatusCode ImageStatus { get; set; } = HttpStatusCode.Created;

    public HttpStatusCode IssueStatus { get; set; } = HttpStatusCode.Created;

    public bool Down { get; set; }

    /// <summary>Como el límite temporal de peticiones de GitHub.</summary>
    public bool RateLimited { get; set; }

    /// <summary>Retiene las respuestas, para ver qué pasa mientras tanto.</summary>
    public TaskCompletionSource? Held { get; set; }

    public SuggestionBox Box() => SuggestionBox.Create(new HttpClient(this), Repository, Token, "pruebas")!;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Down)
        {
            throw new HttpRequestException("Sin conexión");
        }

        Raw.Add(request);
        using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Requests.Add((request.Method, request.RequestUri!.ToString(), body.RootElement.Clone()));
        if (Held is { } held)
        {
            await held.Task;
        }

        var response = new HttpResponseMessage(RateLimited ? HttpStatusCode.Forbidden : request.Method == HttpMethod.Put ? ImageStatus : IssueStatus);
        if (RateLimited)
        {
            response.Headers.Add("x-ratelimit-remaining", "0");
        }

        return response;
    }
}
