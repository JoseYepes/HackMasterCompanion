using HackMaster.Api.Auth;
using HackMaster.Api.Storage;
using HackMaster.Domain;
using HackMaster.Domain.Sync;

namespace HackMaster.Api;

/// <summary>
/// Solicitudes de acceso (F029; specs/030-solicitudes-acceso/plan.md): quien no está invitado lo pide y el
/// administrador lo acepta o no. Pedirlo no da acceso a ningún dato.
/// </summary>
public sealed partial class DataApi
{
    /// <summary>Solicitudes pendientes a la vez: cualquiera puede crear una cuenta.</summary>
    public const int MaxAccessRequests = 50;

    /// <summary>Avisos de GitHub por hora, entre todas las cuentas.</summary>
    public const int MaxAccessNoticesPerHour = Domain.Suggestion.MaxPerHour;

    private const int MaxNameLength = 100;

    public Task<ApiResult> RequestAccessAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, AlreadyInvited, async account =>
        {
            if (await store.GetAsync(CosmosStore.AccessPartition, account.AccountId, ct) is { } existing)
            {
                return Asked(existing);
            }

            if ((await store.ListAccessRequestsAsync(ct)).Count >= MaxAccessRequests)
            {
                return Error(429, "too-many");
            }

            var (outcome, saved) = await store.SaveAsync(
                new CloudDoc
                {
                    Id = account.AccountId,
                    UserId = CosmosStore.AccessPartition,
                    Kind = CosmosStore.AccessKind,
                    SchemaVersion = 1,
                    UpdatedAt = _time.GetUtcNow(),
                    OwnerName = Shorten(account.Name),
                    Payload = account.Email,
                },
                null,
                ct);
            if (outcome != SaveOutcome.Saved)
            {
                // Dos a la vez: la otra ya ha avisado.
                return saved is null ? Error(503, "unavailable") : Asked(saved);
            }

            await NotifyAccessRequestAsync(ct);
            return new ApiResult(204);
        });

    /// <summary>Retira la propia si sigue pendiente. Un rechazo se queda: si no, bastaría retirarlo para repetir.</summary>
    public Task<ApiResult> WithdrawAccessAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, AlreadyInvited, async account =>
        {
            if (await store.GetAsync(CosmosStore.AccessPartition, account.AccountId, ct) is { Deleted: false } request)
            {
                // Con la versión leída: si la rechazan a la vez, el rechazo se queda.
                await store.DeleteAccessRequestAsync(account.AccountId, ct, request.ETag);
            }

            return new ApiResult(204);
        });

    public Task<ApiResult> ListAccessRequestsAsync(string? authorization, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async _ =>
            Ok((await PendingRequestsAsync(ct)).Select(request => new { id = request.Id, name = request.OwnerName, email = request.Payload, requestedAt = request.UpdatedAt })));

    /// <summary>Invita el correo del token con el que se pidió, no uno que mande el navegador.</summary>
    public Task<ApiResult> AcceptAccessAsync(string? authorization, string accountId, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async admin =>
        {
            if (!AccountKeys.IsValidAccountId(accountId) || await store.GetAsync(CosmosStore.AccessPartition, accountId, ct) is not { Deleted: false, Payload: { } email })
            {
                return Error(404, "not-found");
            }

            // Si entretanto se ha invitado a mano, se queda con el rol que le dieron.
            if (await store.FindInvitationAsync(email, ct) is null)
            {
                await store.InviteAsync(email, admin.AccountId, ct: ct);
            }

            await store.ForgetRemovedAsync(email, ct);
            await store.DeleteAccessRequestAsync(accountId, ct);
            return new ApiResult(204);
        });

    /// <summary>Olvida el nombre y el correo; queda la cuenta, para que no lo repita (FR-004).</summary>
    public Task<ApiResult> RejectAccessAsync(string? authorization, string accountId, CancellationToken ct = default) =>
        WithAdminAsync(authorization, ct, async _ =>
        {
            if (AccountKeys.IsValidAccountId(accountId) && await store.GetAsync(CosmosStore.AccessPartition, accountId, ct) is { Deleted: false } request)
            {
                request.Deleted = true;
                request.OwnerName = null;
                request.Payload = null;
                request.UpdatedAt = default;
                var (outcome, current) = await store.SaveAsync(request, request.ETag, ct);
                if (outcome != SaveOutcome.Saved && current is { Deleted: false })
                {
                    return Error(409, "conflict");
                }
            }

            return new ApiResult(204);
        });

    /// <summary>Las pendientes, de la más antigua a la más nueva. Las de quien ya está invitado sobran y se borran.</summary>
    private async Task<IReadOnlyList<CloudDoc>> PendingRequestsAsync(CancellationToken ct)
    {
        var requests = await store.ListAccessRequestsAsync(ct);
        if (requests.Count == 0)
        {
            return requests;
        }

        var invited = (await store.ListInvitationsAsync(ct)).Select(invitation => invitation.Email).ToHashSet(StringComparer.Ordinal);
        foreach (var request in requests.Where(request => invited.Contains(request.Payload ?? "")))
        {
            await store.DeleteAccessRequestAsync(request.Id, ct);
        }

        return [.. requests.Where(request => !invited.Contains(request.Payload ?? "")).OrderBy(request => request.UpdatedAt)];
    }

    /// <summary>Lo que se le dice a quien no está invitado: que no lo está, y cómo va su solicitud.</summary>
    private async Task<ApiResult> NotInvitedAsync(AccountIdentity account, CancellationToken ct)
    {
        var request = await store.GetAsync(CosmosStore.AccessPartition, account.AccountId, ct);
        return new(403, Serialize(new
        {
            error = "not-invited",
            request = request is null ? "none" : request.Deleted ? "rejected" : "pending",
            // Si hay contraseña del grupo (F031), su pista; vacía si no la tiene.
            passwordHint = request is { Deleted: true } ? null : settings.Password?.Hint,
        }));
    }

    private async Task NotifyAccessRequestAsync(CancellationToken ct)
    {
        const string everyone = "_access";
        var id = Guid.NewGuid().ToString("N");
        if (suggestions is null || _limiter.TryStart(everyone, id) != SuggestionTurn.Go)
        {
            return;
        }

        var sent = false;
        try
        {
            sent = await suggestions.NotifyAccessRequestAsync(ct) == SuggestionOutcome.Sent;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // La solicitud ya está guardada y se ve en la aplicación.
        }
        finally
        {
            _limiter.Finish(everyone, id, sent);
        }
    }

    /// <summary>Recorta un nombre muy largo sin partir un emoji por la mitad.</summary>
    internal static string Shorten(string name) =>
        name.Length <= MaxNameLength ? name : name[..(char.IsHighSurrogate(name[MaxNameLength - 1]) ? MaxNameLength - 1 : MaxNameLength)];

    private static ApiResult Asked(CloudDoc request) => request.Deleted ? Error(403, "rejected") : new ApiResult(204);

    private static Task<ApiResult> AlreadyInvited(AccountIdentity account, AccountRole role) => Task.FromResult(Error(409, "already-invited"));
}
