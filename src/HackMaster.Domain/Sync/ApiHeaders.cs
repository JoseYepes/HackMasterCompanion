namespace HackMaster.Domain.Sync;

/// <summary>Cabeceras que comparten la aplicación y la API (contracts/api.md).</summary>
public static class ApiHeaders
{
    /// <summary>
    /// Cabecera con el token de acceso (<c>Bearer {token}</c>). No se usa <c>Authorization</c>
    /// porque la Static Web App la sustituye por la suya antes de llegar a la función
    /// (comprobado en el despliegue real, 2026-12-15).
    /// </summary>
    public const string Token = "X-HackMaster-Token";
}
