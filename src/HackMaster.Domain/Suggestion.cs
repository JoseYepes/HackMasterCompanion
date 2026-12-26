using System.Text.RegularExpressions;

namespace HackMaster.Domain;

/// <summary>
/// Sugerencia de mejora, tal como viaja de la aplicación a la API (F021). No lleva la cuenta: la API sabe quién
/// es por la sesión y solo añade el nombre si <paramref name="WithName"/>.
/// </summary>
/// <param name="Id">Identificador del envío, para no repetirlo si se reintenta.</param>
/// <param name="Text">Lo que escribe la persona.</param>
/// <param name="Screen">Pantalla desde la que escribe; vacía, el inicio.</param>
/// <param name="Version">Versión de la aplicación.</param>
/// <param name="WithName">Si quiere que se vea su nombre.</param>
/// <param name="Image">Captura en JPEG, si la hay.</param>
public sealed partial record Suggestion(string Id, string Text, string Screen, string Version, bool WithName, byte[]? Image = null)
{
    public const int MaxTextLength = 4000;

    /// <summary>Tamaño máximo de la captura, ya reducida.</summary>
    public const int MaxImageBytes = 3 * 1024 * 1024;

    /// <summary>Tamaño máximo de la petición: la captura en base 64 y el texto escapado.</summary>
    public const int MaxBodyChars = MaxImageBytes / 3 * 4 + 64 * 1024;

    public const int MaxPerHour = 5;

    private static ReadOnlySpan<byte> JpegStart => [0xFF, 0xD8, 0xFF];

    /// <summary>Lo primero que impide enviarla, o nulo.</summary>
    public string? Problem() =>
        Id is null || !IdRegex().IsMatch(Id) ? "El envío no tiene un identificador válido."
        : string.IsNullOrWhiteSpace(Text) ? "Escribe la sugerencia."
        : Text.Length > MaxTextLength ? $"El texto no puede pasar de {MaxTextLength} caracteres."
        : Screen is null || !ScreenRegex().IsMatch(Screen) ? "La pantalla no es válida."
        : Version is null || !VersionRegex().IsMatch(Version) ? "La versión no es válida."
        : Image is { Length: > MaxImageBytes } ? "La captura es demasiado grande."
        : Image is not null && !Image.AsSpan().StartsWith(JpegStart) ? "La captura no es una imagen válida."
        : null;

    /// <summary>Pantalla a partir de la dirección, sin parámetros; vacía si no se reconoce.</summary>
    public static string ScreenFrom(string? path)
    {
        var screen = (path ?? string.Empty).Split('?', '#')[0].Trim('/');
        return ScreenRegex().IsMatch(screen) ? screen : string.Empty;
    }

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex IdRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9/_-]{0,200}\z")]
    private static partial Regex ScreenRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9.+-]{1,60}\z")]
    private static partial Regex VersionRegex();
}
