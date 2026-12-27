using System.Net.Http.Headers;
using HackMaster.Domain.Sync;

namespace HackMaster.Api.Auth;

/// <summary>
/// CORS de la API (research.md R2): la interfaz vive en GitHub Pages, otro origen. Solo se admiten
/// los orígenes de <c>ALLOWED_ORIGINS</c> y el servidor de desarrollo, <c>http://localhost:5238</c>.
/// </summary>
public sealed class Cors(IReadOnlyList<string> allowedOrigins)
{
    /// <summary>Puerto del servidor de desarrollo (perfil http de Properties/launchSettings.json).</summary>
    public const int DevPort = 5238;

    public bool IsAllowed(string? origin)
    {
        if (string.IsNullOrEmpty(origin) || !Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme == Uri.UriSchemeHttp && uri.Host == "localhost" && uri.Port == DevPort)
        {
            return true;
        }

        return allowedOrigins.Any(a => string.Equals(a.TrimEnd('/'), origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
    }

    public void Apply(HttpHeaders headers, string? origin)
    {
        if (!IsAllowed(origin))
        {
            return;
        }

        headers.Add("Access-Control-Allow-Origin", origin!);
        headers.Add("Vary", "Origin");
        headers.Add("Access-Control-Allow-Methods", "GET, PUT, POST, DELETE, OPTIONS");
        headers.Add("Access-Control-Allow-Headers", ApiHeaders.Token + ", " + ApiHeaders.Generation + ", Content-Type, If-Match, If-None-Match");
        headers.Add("Access-Control-Expose-Headers", "Content-Disposition");
        headers.Add("Access-Control-Max-Age", "600");
    }
}
