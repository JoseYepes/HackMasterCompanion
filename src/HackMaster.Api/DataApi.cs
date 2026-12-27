using System.Net.Mail;
using System.Text.Json;
using HackMaster.Api.Auth;
using HackMaster.Api.Storage;
using HackMaster.Domain;
using HackMaster.Domain.Sync;
using Microsoft.Azure.Cosmos;

namespace HackMaster.Api;

/// <summary>Respuesta de la API, independiente de Azure Functions para poder probarla.</summary>
public sealed record ApiResult(int Status, string? Json = null, string? FileName = null);

/// <summary>Documento tal como viaja entre la aplicación y la API (contracts/api.md).</summary>
public sealed record DocDto(
    string Id,
    string Kind,
    int SchemaVersion,
    DateTimeOffset UpdatedAt,
    bool Deleted,
    string? Payload,
    [property: System.Text.Json.Serialization.JsonPropertyName("etag")] string? ETag = null);

/// <summary>
/// Lo que hace cada ruta de la API (contracts/api.md). Comprueba el token y la invitación en cada
/// petición y solo toca la partición de la cuenta del token (FR-003, FR-008), salvo las fichas que otras
/// cuentas comparten con el máster, que solo se leen (F015), y la crónica, que es de todas (F025).
/// </summary>
public sealed partial class DataApi(TokenValidator tokens, CosmosStore store, ApiSettings settings, SuggestionBox? suggestions = null, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly SuggestionLimiter _limiter = new(time ?? TimeProvider.System);

    /// <summary>Tamaño máximo del documento: Cosmos admite 2 MB y deja margen para los demás campos.</summary>
    public const int MaxPayloadChars = 2 * 1024 * 1024 - 64 * 1024;

    private const int MaxItemIdLength = 200;

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<ApiResult> MeAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(
            authorization,
            ct,
            (account, role) =>
                // isAdmin se queda para las aplicaciones que aún no conocen los roles (F015).
                Task.FromResult(Ok(new { name = account.Name, email = account.Email, isAdmin = role == AccountRole.Admin, role = AccountRoles.Id(role), suggestions = suggestions is not null })),
            account => NotInvitedAsync(account, ct));

    public Task<ApiResult> GetDataAsync(string? authorization, long? since, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            // La hora se saca de la base de datos (el _ts más reciente) y no del reloj de la función,
            // que puede ir adelantado: así ningún cambio se queda sin traer. Repetir el último es inocuo.
            // La copia se mira antes que los datos: si la cuenta se borra en medio, la próxima lectura lo nota.
            var generation = await store.EnsureGenerationAsync(account.AccountId, ct);
            var items = await store.ListAsync(account.AccountId, since, ct);
            var serverTime = items.Select(i => i.Timestamp ?? 0).DefaultIfEmpty(since ?? 0).Max();
            return Ok(new { items = items.Select(ToDto), serverTime, generation });
        });

    public Task<ApiResult> PutAsync(string? authorization, string id, string? ifMatch, string? ifNoneMatch, string? body, string? generation = null, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            DocDto? doc;
            try
            {
                doc = JsonSerializer.Deserialize<DocDto>(body ?? "", JsonOptions);
            }
            catch (JsonException)
            {
                return Error(400, "invalid-json");
            }

            if (doc is null || doc.Id != id || !IsValidId(doc.Id, doc.Kind) || doc.SchemaVersion < 1)
            {
                return Error(400, "invalid-document");
            }

            if (doc.Payload is { Length: > MaxPayloadChars })
            {
                return Error(413, "too-large");
            }

            var create = ifNoneMatch == "*";
            if (create == (ifMatch is not null))
            {
                return Error(400, "precondition-required");
            }

            var cloud = new CloudDoc
            {
                Id = doc.Id,
                UserId = account.AccountId,
                Kind = doc.Kind,
                SchemaVersion = doc.SchemaVersion,
                UpdatedAt = doc.UpdatedAt,
                Deleted = doc.Deleted,
                Payload = doc.Deleted ? null : doc.Payload,
            };
            if (LocalDocs.IsSharedCharacter(new SyncDoc(doc.Id, doc.Kind, doc.SchemaVersion, doc.UpdatedAt, doc.Deleted, doc.Payload)))
            {
                cloud.Shared = true;
                // Sin nombre, la cuenta se llama como su correo, y el correo no se enseña al máster.
                cloud.OwnerName = account.Name.Contains('@', StringComparison.Ordinal) ? null : account.Name;
            }

            if (System.Text.Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(cloud, JsonOptions)) > MaxPayloadChars)
            {
                return Error(413, "too-large");
            }

            // La cuenta se borró desde otro dispositivo: este no debe volver a subir lo que tenía. Una aplicación
            // sin actualizar no manda la cabecera y sigue como antes.
            if (generation is not null && generation != await store.GetGenerationAsync(account.AccountId, ct))
            {
                return Error(410, "account-deleted");
            }

            // Una aplicación sin actualizar no conoce todo lo que guarda la nueva y lo borraría (F020, FR-009). Si
            // además su versión es vieja, sigue el camino normal y recibe el conflicto.
            if (!create && !doc.Deleted && doc.SchemaVersion < SyncKinds.CurrentVersion(doc.Kind)
                && await store.GetAsync(account.AccountId, doc.Id, ct) is { Deleted: false } current
                && current.ETag == ifMatch && current.SchemaVersion > doc.SchemaVersion)
            {
                return Error(400, "older-version");
            }

            var (outcome, saved) = await store.SaveAsync(cloud, create ? null : ifMatch, ct);
            if (generation is not null && outcome == SaveOutcome.Saved && generation != await store.GetGenerationAsync(account.AccountId, ct))
            {
                // Se ha borrado mientras se guardaba.
                await store.DeleteUserDocAsync(account.AccountId, doc.Id, ct);
                return Error(410, "account-deleted");
            }

            return outcome == SaveOutcome.Saved
                ? Ok(ToDto(saved!))
                : saved is null ? Error(409, "conflict") : new ApiResult(409, Serialize(ToDto(saved)));
        });

    public Task<ApiResult> ExportAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            var items = await store.ListAsync(account.AccountId, null, ct);
            var chronicle = (await store.ListChronicleAsync(ct)).Where(entry => entry.AuthorId == account.AccountId).Select(entry => entry.Payload);
            var export = new { schemaVersion = 1, exportedAt = DateTimeOffset.UtcNow, items = items.Where(i => !i.Deleted).Select(ToDto), chronicle };
            return new ApiResult(200, Serialize(export), "hackmaster-cuenta.json");
        });

    public Task<ApiResult> DeleteAccountAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            // Lo primero: desde aquí ningún dispositivo puede volver a subir lo que tenía.
            await store.DeleteGenerationAsync(account.AccountId, ct);
            await store.DeleteChronicleOfAsync(account.AccountId, ct);
            await ForgetInCompanyAsync(account.AccountId, ct);
            await store.DeleteAllAsync(account.AccountId, ct);
            // Lo que quede de cuando pidió acceso (F029). Está invitada: no le sirve para saltarse un rechazo.
            await store.DeleteAccessRequestAsync(account.AccountId, ct);
            return new ApiResult(204);
        });

    /// <summary>Fichas que otras cuentas comparten, para el máster y el administrador (F015).</summary>
    public Task<ApiResult> SharedCharactersAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, role) => role < AccountRole.Master
            ? Error(403, "not-master")
            : Ok((await store.ListSharedCharactersAsync(account.AccountId, ct))
                .Select(d => new { id = d.Id, owner = d.OwnerName, schemaVersion = d.SchemaVersion, updatedAt = d.UpdatedAt, payload = d.Payload })));

    /// <summary>Manda una sugerencia al repositorio privado (F021). Nunca lleva el correo ni el identificador de la cuenta.</summary>
    public Task<ApiResult> SuggestAsync(string? authorization, string? body, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            if (suggestions is null)
            {
                return Error(503, "suggestions-closed");
            }

            if (body is { Length: > Suggestion.MaxBodyChars })
            {
                return Error(413, "too-large");
            }

            Suggestion? suggestion;
            try
            {
                suggestion = JsonSerializer.Deserialize<Suggestion>(body ?? "", JsonOptions);
            }
            catch (JsonException)
            {
                return Error(400, "invalid-json");
            }

            if (suggestion is null || suggestion.Problem() is not null)
            {
                return Error(400, "invalid-suggestion");
            }

            switch (_limiter.TryStart(account.AccountId, suggestion.Id))
            {
                case SuggestionTurn.InProgress:
                    return Error(409, "in-progress");
                case SuggestionTurn.AlreadySent:
                    return new ApiResult(204);
                case SuggestionTurn.TooMany:
                    return Error(429, "too-many");
            }

            var outcome = SuggestionOutcome.Unavailable;
            try
            {
                // Sin nombre, la cuenta se llama como su correo, y el correo no se manda.
                var name = suggestion.WithName && !account.Name.Contains('@', StringComparison.Ordinal) ? account.Name : null;
                outcome = await suggestions.SendAsync(suggestion, name, ct);
            }
            finally
            {
                _limiter.Finish(account.AccountId, suggestion.Id, outcome == SuggestionOutcome.Sent);
            }

            return outcome switch
            {
                SuggestionOutcome.Sent => new ApiResult(204),
                SuggestionOutcome.Closed => Error(503, "suggestions-closed"),
                _ => Error(503, "unavailable"),
            };
        });

    public Task<ApiResult> ListInvitationsAsync(string? authorization, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async _ =>
            Ok((await store.ListInvitationsAsync(ct)).Select(i => new { email = i.Email, invitedAt = i.InvitedAt, role = AccountRoles.Id(AccountRoles.Parse(i.Role)), byPassword = i.InvitedBy == InvitedByPassword })));

    public Task<ApiResult> InviteAsync(string? authorization, string email, string? role = null, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async admin =>
        {
            if (!IsEmail(email))
            {
                return Error(400, "invalid-email");
            }

            // El administrador se fija en la configuración del servicio, nunca desde la web (F015).
            if (role is not null && role != AccountRoles.Id(AccountRole.Player) && role != AccountRoles.Id(AccountRole.Master))
            {
                return Error(400, "invalid-role");
            }

            await store.InviteAsync(email, admin.AccountId, role is null ? null : AccountRoles.Parse(role), ct);
            await store.ForgetRemovedAsync(email, ct);
            return new ApiResult(204);
        });

    public Task<ApiResult> UninviteAsync(string? authorization, string email, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async _ =>
        {
            // Antes de quitarla: así no queda un momento en el que la contraseña le deje volver (F031).
            await store.MarkRemovedAsync(email, ct);
            await store.UninviteAsync(email, ct);
            return new ApiResult(204);
        });

    private bool IsAdmin(AccountIdentity account) =>
        settings.AdminAccountIds.Contains(account.AccountId, StringComparer.OrdinalIgnoreCase);

    /// <summary>Ejecuta la acción con la cuenta del token si está invitada. Si no, <paramref name="notInvited"/> o un 403.</summary>
    private async Task<ApiResult> WithAccountAsync(
        string? authorization, CancellationToken ct, Func<AccountIdentity, AccountRole, Task<ApiResult>> action, Func<AccountIdentity, Task<ApiResult>>? notInvited = null)
    {
        try
        {
            var account = await tokens.ValidateAsync(authorization, ct);
            if (account is null)
            {
                return Error(401, "unauthorized");
            }

            if (IsAdmin(account))
            {
                return await action(account, AccountRole.Admin);
            }

            if (await store.FindInvitationAsync(account.Email, ct) is not { } invitation)
            {
                return notInvited is null ? Error(403, "not-invited") : await notInvited(account);
            }

            // El administrador solo lo es por la configuración, diga lo que diga la invitación.
            var role = AccountRoles.Parse(invitation.Role) == AccountRole.Master ? AccountRole.Master : AccountRole.Player;
            return await action(account, role);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.RequestEntityTooLarge)
        {
            return Error(413, "too-large");
        }
        catch (Exception ex) when (ex is CosmosException or HttpRequestException or TaskCanceledException or AuthUnavailableException)
        {
            return Error(503, "unavailable");
        }
    }

    private Task<ApiResult> WithAdminAsync(string? authorization, CancellationToken ct, Func<AccountIdentity, Task<ApiResult>> action) =>
        WithAccountAsync(authorization, ct, (account, role) => role == AccountRole.Admin ? action(account) : Task.FromResult(Error(403, "not-admin")));

    private static bool IsValidId(string id, string kind)
    {
        if (SyncKinds.CurrentVersion(kind) is null || !id.StartsWith(kind + ":", StringComparison.Ordinal))
        {
            return false;
        }

        var itemId = id[(kind.Length + 1)..];
        return itemId.Length is > 0 and <= MaxItemIdLength && !itemId.Any(c => c is '/' or '\\' or '?' or '#' || char.IsControl(c));
    }

    private static bool IsEmail(string email) =>
        MailAddress.TryCreate(email.Trim(), out var address) && address.Address == email.Trim() && email.Contains('@');

    private static DocDto ToDto(CloudDoc doc) =>
        new(doc.Id, doc.Kind, doc.SchemaVersion, doc.UpdatedAt, doc.Deleted, doc.Payload, doc.ETag);

    private static string Serialize(object value) => JsonSerializer.Serialize(value, JsonOptions);

    private static ApiResult Ok(object value) => new(200, Serialize(value));

    private static ApiResult Error(int status, string error) => new(status, Serialize(new { error }));
}
