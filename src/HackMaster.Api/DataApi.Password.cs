using System.Text.Json;
using HackMaster.Api.Storage;

namespace HackMaster.Api;

/// <summary>Entrada con la contraseña del grupo (F031; specs/032-entrada-con-contrasena/plan.md).</summary>
public sealed partial class DataApi
{
    /// <summary>Tamaño máximo de lo que se manda con la contraseña.</summary>
    public const int MaxPasswordBodyChars = 2000;

    /// <summary>Lo que se apunta como «quién invitó» a quien entró con la contraseña.</summary>
    private const string InvitedByPassword = "password";

    private readonly PasswordAttempts _attempts = new(time ?? TimeProvider.System);

    private sealed record PasswordBody(string? Password);

    /// <summary>Si la contraseña es la del grupo, la cuenta queda invitada como jugadora.</summary>
    public Task<ApiResult> EnterWithPasswordAsync(string? authorization, string? body, CancellationToken ct = default) =>
        // Ya invitada: se perdió la respuesta anterior, o la han invitado mientras tanto.
        WithAccountAsync(authorization, ct, (_, _) => Task.FromResult(new ApiResult(204)), async account =>
        {
            if (settings.Password is not { } password)
            {
                return Error(404, "password-closed");
            }

            PasswordBody? written;
            try
            {
                written = body is { Length: <= MaxPasswordBodyChars } ? JsonSerializer.Deserialize<PasswordBody>(body, JsonOptions) : null;
            }
            catch (JsonException)
            {
                written = null;
            }

            if (written is null)
            {
                return Error(400, "invalid-json");
            }

            // Lo que ha decidido el administrador manda sobre la contraseña (FR-005).
            if (await store.GetAsync(CosmosStore.AccessPartition, account.AccountId, ct) is { Deleted: true })
            {
                return Error(403, "rejected");
            }

            if (await store.IsRemovedAsync(account.Email, ct))
            {
                return Error(403, "removed");
            }

            if (!_attempts.TryStart(account.AccountId))
            {
                return Error(429, "too-many");
            }

            if (!password.Matches(written.Password))
            {
                return Error(403, "wrong-password");
            }

            _attempts.Forget(account.AccountId);
            await store.InviteAsync(account.Email, InvitedByPassword, ct: ct);
            // Si entretanto el administrador ha rechazado o quitado a esta cuenta, manda lo suyo (FR-005).
            var request = await store.GetAsync(CosmosStore.AccessPartition, account.AccountId, ct);
            var rejected = request is { Deleted: true };
            if (rejected || await store.IsRemovedAsync(account.Email, ct))
            {
                await store.UninviteAsync(account.Email, ct);
                return Error(403, rejected ? "rejected" : "removed");
            }

            if (request is not null)
            {
                await store.DeleteAccessRequestAsync(account.AccountId, ct, request.ETag);
            }

            return new ApiResult(204);
        });
}
