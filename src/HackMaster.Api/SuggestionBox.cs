using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HackMaster.Domain;

namespace HackMaster.Api;

/// <summary>Qué ha pasado al mandar una sugerencia.</summary>
public enum SuggestionOutcome
{
    Sent,

    /// <summary>GitHub no responde o falla: se puede reintentar.</summary>
    Unavailable,

    /// <summary>La clave ha caducado o no llega al repositorio: reintentar no sirve.</summary>
    Closed,
}

/// <summary>
/// Buzón de sugerencias (F021): cada una es una incidencia en un repositorio privado de GitHub, y su captura, un
/// archivo en él. La clave solo está en los ajustes de Azure.
/// </summary>
public sealed partial class SuggestionBox
{
    private const int MaxTitleLength = 80;

    private readonly HttpClient _http;
    private readonly string _repository;
    private readonly string _token;
    private readonly string _origin;

    private SuggestionBox(HttpClient http, string repository, string token, string origin)
    {
        _http = http;
        _repository = repository;
        _token = token;
        _origin = origin;
    }

    /// <summary>El buzón, o nulo si falta el repositorio (<c>dueño/nombre</c>) o la clave.</summary>
    public static SuggestionBox? Create(HttpClient http, string? repository, string? token, string? origin) =>
        repository is not null && RepositoryRegex().IsMatch(repository) && !string.IsNullOrWhiteSpace(token)
            ? new(http, repository, token.Trim(), string.IsNullOrWhiteSpace(origin) ? "sin indicar" : origin)
            : null;

    public async Task<SuggestionOutcome> SendAsync(Suggestion suggestion, string? name, CancellationToken ct = default)
    {
        var imagePath = suggestion.Image is null ? null : $"capturas/{suggestion.Id}.jpg";
        // Antes de subir nada: así un fallo al prepararla no deja una captura suelta.
        var issue = new { title = Title(suggestion.Text), body = Body(suggestion, name, imagePath) };
        if (suggestion.Image is { } image)
        {
            var (status, failure) = await SendAsync(HttpMethod.Put, "contents/" + imagePath, new { message = "Captura de una sugerencia", content = Convert.ToBase64String(image) }, ct);
            // 422: ya estaba, de un intento anterior en el que falló la incidencia.
            if (status is not (HttpStatusCode.Created or HttpStatusCode.OK or HttpStatusCode.UnprocessableEntity))
            {
                return failure;
            }
        }

        var (created, problem) = await SendAsync(HttpMethod.Post, "issues", issue, ct);
        return created == HttpStatusCode.Created ? SuggestionOutcome.Sent : problem;
    }

    /// <summary>Avisa al administrador de que alguien ha pedido acceso (F029), sin decir quién.</summary>
    public async Task<SuggestionOutcome> NotifyAccessRequestAsync(CancellationToken ct = default)
    {
        var body = $"Alguien ha pedido acceso a la aplicación. Ábrela y entra en «Invitaciones» para aceptarlo o rechazarlo.\n\n- Web: {_origin}\n";
        var (created, problem) = await SendAsync(HttpMethod.Post, "issues", new { title = "Solicitud de acceso", body }, ct);
        return created == HttpStatusCode.Created ? SuggestionOutcome.Sent : problem;
    }

    /// <summary>La primera línea con algo visible, recortada; si no la hay, un título fijo.</summary>
    internal static string Title(string text)
    {
        var line = text.Split('\n').Select(OneLine).FirstOrDefault(l => VisibleRegex().IsMatch(l)) ?? "Sugerencia";
        return line.Length <= MaxTitleLength ? line : string.Concat(line.AsSpan(0, char.IsHighSurrogate(line[MaxTitleLength - 2]) ? MaxTitleLength - 2 : MaxTitleLength - 1), "…");
    }

    /// <summary>El texto va en un bloque literal: ni menciones, ni enlaces, ni formato (spec, casos límite).</summary>
    internal string Body(Suggestion suggestion, string? name, string? imagePath)
    {
        var fence = new string('`', Math.Max(3, BackticksRegex().Matches(suggestion.Text).Select(m => m.Length + 1).DefaultIfEmpty(3).Max()));
        var body = new StringBuilder()
            .Append(fence).Append("text\n").Append(suggestion.Text.ReplaceLineEndings("\n").Trim('\n')).Append('\n').Append(fence).Append("\n\n")
            .Append("- Pantalla: `/").Append(suggestion.Screen).Append("`\n")
            .Append("- Versión: `").Append(suggestion.Version).Append("`\n")
            .Append("- Web: ").Append(_origin).Append('\n')
            .Append("- Nombre: ").Append(name is null ? "no lo ha indicado" : $"`{OneLine(name).Replace('`', '\'')}`").Append('\n');
        if (imagePath is not null)
        {
            body.Append("\n![Captura](https://github.com/").Append(_repository).Append("/blob/HEAD/").Append(imagePath).Append("?raw=true)\n");
        }

        return body.ToString();
    }

    private static string OneLine(string text) => SpacesRegex().Replace(text, " ").Trim();

    /// <summary>Un 403 también puede ser un límite temporal de GitHub, y ese sí se puede reintentar.</summary>
    private static SuggestionOutcome Failure(HttpResponseMessage response) =>
        response.Headers.RetryAfter is null
            && !(response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.Contains("0"))
            && response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.Gone
            ? SuggestionOutcome.Closed
            : SuggestionOutcome.Unavailable;

    private async Task<(HttpStatusCode Status, SuggestionOutcome Failure)> SendAsync(HttpMethod method, string path, object body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, $"https://api.github.com/repos/{_repository}/{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.UserAgent.ParseAdd("hackmaster-api");
        request.Headers.Add("X-GitHub-Api-Version", "2026-03-10");
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request, ct);
        return (response.StatusCode, Failure(response));
    }

    [GeneratedRegex(@"\A[A-Za-z0-9-]+/[A-Za-z0-9._-]+\z")]
    private static partial Regex RepositoryRegex();

    [GeneratedRegex("`+")]
    private static partial Regex BackticksRegex();

    // Sin \p{C}: incluye las mitades de los emojis y los borraría.
    [GeneratedRegex(@"[\s\p{Cc}]+")]
    private static partial Regex SpacesRegex();

    [GeneratedRegex(@"[^\s\p{Cc}\p{Cf}]")]
    private static partial Regex VisibleRegex();
}

/// <summary>Si toca mandar una sugerencia.</summary>
public enum SuggestionTurn
{
    Go,

    /// <summary>El mismo envío sigue en marcha: aún no se sabe si llegará.</summary>
    InProgress,
    AlreadySent,
    TooMany,
}

/// <summary>
/// Límite de envíos por cuenta y hora (F021). Vive en la memoria del servicio y se olvida al reiniciarse: basta para
/// personas invitadas y no guarda nada de ellas.
/// </summary>
public sealed class SuggestionLimiter(TimeProvider time)
{
    private sealed record Entry(string Id, DateTimeOffset At, bool Done);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, List<Entry>> _sent = new(StringComparer.Ordinal);

    public SuggestionTurn TryStart(string accountId, string id)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            var recent = _sent.TryGetValue(accountId, out var list) ? list : _sent[accountId] = [];
            recent.RemoveAll(sent => now - sent.At >= TimeSpan.FromHours(1));
            if (recent.Find(sent => sent.Id == id) is { } same)
            {
                return same.Done ? SuggestionTurn.AlreadySent : SuggestionTurn.InProgress;
            }

            if (recent.Count >= Suggestion.MaxPerHour)
            {
                return SuggestionTurn.TooMany;
            }

            recent.Add(new(id, now, Done: false));
            return SuggestionTurn.Go;
        }
    }

    /// <summary>El envío ha terminado. Si ha fallado, no cuenta y se puede repetir.</summary>
    public void Finish(string accountId, string id, bool sent)
    {
        lock (_lock)
        {
            if (_sent.TryGetValue(accountId, out var recent) && recent.FindIndex(entry => entry.Id == id) is >= 0 and var index)
            {
                if (sent)
                {
                    recent[index] = recent[index] with { Done = true };
                }
                else
                {
                    recent.RemoveAt(index);
                }
            }
        }
    }
}
