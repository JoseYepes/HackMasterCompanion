using System.Text.Json;
using System.Text.RegularExpressions;

namespace HackMaster.Domain;

/// <summary>Adjunto de una entrada de la crónica: su identificador en el servicio y su nombre.</summary>
public sealed record ChronicleFile(string Id, string Name)
{
    /// <summary>Si es una imagen, que se ve en la página; si no, un Excel, que se descarga.</summary>
    public bool IsImage => Name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Una entrada de la crónica del grupo (F025). Quién la escribió lo sabe el servicio por la sesión.</summary>
/// <param name="PlayedOn">Día en que se jugó la sesión.</param>
/// <param name="WorldDate">Fecha en el mundo de la campaña, escrita a mano.</param>
public sealed partial record ChronicleEntry(string Id, string Title, DateOnly PlayedOn, string? WorldDate, string Text, IReadOnlyList<ChronicleFile> Files)
{
    public const int CurrentSchemaVersion = 1;
    public const int MaxTitleLength = 120;
    public const int MaxWorldDateLength = 60;
    public const int MaxTextLength = 20000;
    public const int MaxFiles = 10;

    public static string NewId() => Guid.NewGuid().ToString("N");

    public static bool IsValidId(string? id) => id is not null && IdRegex().IsMatch(id);

    /// <summary>Lo primero que impide guardarla, o nulo.</summary>
    public string? Problem() =>
        !IsValidId(Id) ? "La entrada no tiene un identificador válido."
        : PlayedOn == default ? "Elige la fecha en que jugasteis."
        : string.IsNullOrWhiteSpace(Title) ? "Escribe un título."
        : Title.Length > MaxTitleLength ? $"El título no puede pasar de {MaxTitleLength} caracteres."
        : WorldDate is { Length: > MaxWorldDateLength } ? $"La fecha del mundo no puede pasar de {MaxWorldDateLength} caracteres."
        : Text is null || Text.Length > MaxTextLength ? $"El texto no puede pasar de {MaxTextLength} caracteres."
        : Files is null || Files.Any(file => file is null || !IsValidId(file.Id) || !ChronicleUpload.IsValidName(file.Name)) ? "Un adjunto no es válido."
        : Files.Count > MaxFiles ? $"Una entrada no puede llevar más de {MaxFiles} adjuntos."
        : Files.Select(file => file.Id).Distinct(StringComparer.Ordinal).Count() != Files.Count ? "Un adjunto está repetido."
        : null;

    public string Write() => JsonSerializer.Serialize(this, JsonSerializerOptions.Web);

    /// <summary>La entrada guardada, o nulo si no se puede leer (por ejemplo, la escribió una versión más nueva).</summary>
    public static ChronicleEntry? Read(int schemaVersion, string? payload)
    {
        if (schemaVersion != CurrentSchemaVersion || payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ChronicleEntry>(payload, JsonSerializerOptions.Web) is { } entry && entry.Problem() is null ? entry : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\A[0-9a-f]{32}\z")]
    private static partial Regex IdRegex();
}

/// <summary>Un adjunto tal como se sube: imagen JPEG, ya reducida, o Excel (F025, FR-006).</summary>
public sealed record ChronicleUpload(string EntryId, string Name, byte[] Content)
{
    public const int MaxBytes = 1024 * 1024;
    public const int MaxNameLength = 120;

    /// <summary>Tamaño máximo de la petición: el contenido en base 64 y lo demás.</summary>
    public const int MaxBodyChars = ((MaxBytes + 2) / 3 * 4) + (16 * 1024);

    // Los primeros bytes de cada tipo: con la extensión sola valdría cualquier archivo.
    private static readonly (string Extension, byte[] Start)[] Types =
    [
        (".jpg", [0xFF, 0xD8, 0xFF]),
        (".xlsx", [0x50, 0x4B, 0x03, 0x04]),
        (".xls", [0xD0, 0xCF, 0x11, 0xE0]),
    ];

    /// <summary>Un nombre de archivo corto, sin rutas y con una de las extensiones admitidas.</summary>
    public static bool IsValidName(string? name) =>
        name is { Length: > 4 and <= MaxNameLength }
        && !name.Any(c => char.IsControl(c) || "/\\:*?\"<>|".Contains(c, StringComparison.Ordinal))
        && Types.Any(type => name.EndsWith(type.Extension, StringComparison.OrdinalIgnoreCase));

    /// <summary>Lo primero que impide subirlo, o nulo.</summary>
    public string? Problem() =>
        !ChronicleEntry.IsValidId(EntryId) ? "La entrada no es válida."
        : !IsValidName(Name) ? "Solo se pueden adjuntar imágenes y archivos de Excel (.xlsx o .xls)."
        : Content is not { Length: > 0 } ? "El archivo está vacío."
        : Content.Length > MaxBytes ? "El archivo pasa de 1 MB."
        : !Types.Any(type => Name.EndsWith(type.Extension, StringComparison.OrdinalIgnoreCase) && Content.AsSpan().StartsWith(type.Start)) ? "El contenido del archivo no corresponde a su tipo."
        : null;
}
