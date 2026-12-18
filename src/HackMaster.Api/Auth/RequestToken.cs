using System.Net.Http.Headers;
using HackMaster.Domain.Sync;

namespace HackMaster.Api.Auth;

/// <summary>
/// Token de la petición. Llega en <see cref="ApiHeaders.Token"/> y no en <c>Authorization</c>,
/// porque la Static Web App sustituye esa cabecera por la suya antes de llegar a la función.
/// </summary>
public static class RequestToken
{
    public static string? From(HttpHeaders headers) =>
        headers.TryGetValues(ApiHeaders.Token, out var values) ? values.FirstOrDefault() : null;
}
