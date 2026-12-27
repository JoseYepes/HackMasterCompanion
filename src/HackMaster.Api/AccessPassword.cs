using System.Security.Cryptography;
using System.Text;

namespace HackMaster.Api;

/// <summary>
/// Contraseña del grupo para entrar sin esperar invitación (F031). Sale de los ajustes de Azure, nunca del
/// repositorio, que es público.
/// </summary>
public sealed class AccessPassword
{
    /// <summary>Más largo que esto no se compara.</summary>
    public const int MaxLength = 200;

    private readonly byte[] _hash;

    private AccessPassword(byte[] hash, string hint)
    {
        _hash = hash;
        Hint = hint;
    }

    /// <summary>La pista para quien no la recuerda; vacía si no hay.</summary>
    public string Hint { get; }

    /// <summary>La contraseña, o nulo si no está en los ajustes: entonces solo se entra invitado.</summary>
    public static AccessPassword? Create(string? password, string? hint) =>
        !string.IsNullOrWhiteSpace(password) && Hash(password) is { } hash ? new(hash, hint?.Trim() ?? "") : null;

    /// <summary>Sin distinguir mayúsculas ni contar los espacios de los extremos (FR-002).</summary>
    public bool Matches(string? written) => written is not null && Hash(written) is { } hash && CryptographicOperations.FixedTimeEquals(hash, _hash);

    private static byte[]? Hash(string text)
    {
        if (text.Length > MaxLength)
        {
            return null;
        }

        try
        {
            return SHA256.HashData(Encoding.UTF8.GetBytes(text.Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant()));
        }
        catch (ArgumentException)
        {
            // Medio emoji suelto: no es un texto válido.
            return null;
        }
    }
}

/// <summary>
/// Tope de contraseñas falladas por hora (F031, FR-004). Vive en la memoria del servicio, como el del buzón. El total
/// frena a quien prueba con muchas cuentas.
/// </summary>
public sealed class PasswordAttempts(TimeProvider time)
{
    public const int MaxPerAccount = 5;
    public const int MaxInAll = 100;

    private readonly Lock _lock = new();
    private readonly List<(string AccountId, DateTimeOffset At)> _failed = [];

    /// <summary>Apunta el intento como fallido antes de comparar: así muchos a la vez no se saltan el tope.</summary>
    public bool TryStart(string accountId)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            _failed.RemoveAll(attempt => now - attempt.At >= TimeSpan.FromHours(1));
            if (_failed.Count >= MaxInAll || _failed.Count(attempt => attempt.AccountId == accountId) >= MaxPerAccount)
            {
                return false;
            }

            _failed.Add((accountId, now));
            return true;
        }
    }

    /// <summary>Ha acertado: sus fallos ya no cuentan.</summary>
    public void Forget(string accountId)
    {
        lock (_lock)
        {
            _failed.RemoveAll(attempt => attempt.AccountId == accountId);
        }
    }
}
