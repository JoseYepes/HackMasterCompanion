namespace HackMaster.Api;

/// <summary>
/// Ajustes de la API. Se leen de los ajustes de la aplicación en Azure (nunca del repositorio):
/// <c>AUTH_AUTHORITY</c>, <c>AUTH_AUDIENCE</c>, <c>ALLOWED_ORIGINS</c>, <c>ADMIN_ACCOUNT_IDS</c>,
/// <c>COSMOS_ENDPOINT</c>, <c>COSMOS_KEY</c> y <c>COSMOS_DATABASE</c>. El buzón de sugerencias (F021) es
/// opcional: <c>SUGGESTIONS_REPOSITORY</c>, <c>SUGGESTIONS_TOKEN</c> y <c>SUGGESTIONS_ORIGIN</c>.
/// También la contraseña del grupo (F031): <c>ACCESS_PASSWORD</c> y su pista, <c>ACCESS_HINT</c>.
/// </summary>
public sealed record ApiSettings
{
    /// <summary>
    /// Identificadores (<c>oid</c>) de las cuentas de administración. Se usa el identificador y no el
    /// correo, porque el correo de un token no siempre está verificado.
    /// </summary>
    public IReadOnlyList<string> AdminAccountIds { get; init; } = [];

    public IReadOnlyList<string> AllowedOrigins { get; init; } = [];

    /// <summary>Contraseña del grupo (F031); nulo, solo se entra invitado.</summary>
    public AccessPassword? Password { get; init; }

    public static IReadOnlyList<string> SplitList(string? value) =>
        (value ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
