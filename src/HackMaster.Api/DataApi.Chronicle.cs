using System.Text.Json;
using HackMaster.Api.Auth;
using HackMaster.Api.Storage;
using HackMaster.Domain;
using Microsoft.Azure.Cosmos;

namespace HackMaster.Api;

/// <summary>
/// La crónica del grupo (F025; specs/028-cronica/plan.md): la leen todas las cuentas invitadas, cada entrada la cambia
/// solo quien la escribió y la borra además el administrador.
/// </summary>
public sealed partial class DataApi
{
    /// <summary>Tamaño máximo de una entrada: el texto, que en JSON puede ocupar seis veces más, y lo demás.</summary>
    public const int MaxEntryChars = (ChronicleEntry.MaxTextLength * 6) + (32 * 1024);

    private sealed record EntryBody(int SchemaVersion, ChronicleEntry? Entry);

    private static string EntryDocId(string id) => "entry:" + id;

    private static string FileDocId(string id) => "file:" + id;

    public Task<ApiResult> ListChronicleAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) => Ok((await store.ListChronicleAsync(ct)).Select(doc => EntryDto(doc, account))));

    public Task<ApiResult> PutChronicleAsync(string? authorization, string id, string? ifMatch, string? ifNoneMatch, string? body, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            if (body is { Length: > MaxEntryChars })
            {
                return Error(413, "too-large");
            }

            if (Parse<EntryBody>(body) is not { SchemaVersion: ChronicleEntry.CurrentSchemaVersion, Entry: { } entry } || entry.Id != id || entry.Problem() is not null)
            {
                return Error(400, "invalid-entry");
            }

            var create = ifNoneMatch == "*";
            if (create == (ifMatch is not null))
            {
                return Error(400, "precondition-required");
            }

            var current = await store.GetAsync(CosmosStore.ChroniclePartition, EntryDocId(id), ct);
            if (current is not null && current.AuthorId != account.AccountId)
            {
                return Error(403, "not-author");
            }

            // Repetir un guardado cuya respuesta se perdió no es un conflicto.
            var repeated = current is not null && current.Payload == entry.Write();
            if (!repeated && (create ? current is not null : current?.ETag != ifMatch))
            {
                return Error(409, "conflict");
            }

            var stored = await store.ListChronicleFilesAsync(id, ct);
            var mine = stored.Where(file => file.AuthorId == account.AccountId).Select(file => file.Id).ToHashSet(StringComparer.Ordinal);
            if (entry.Files.Any(file => !mine.Contains(FileDocId(file.Id))))
            {
                return Error(400, "missing-file");
            }

            if (repeated)
            {
                return Ok(EntryDto(current!, account));
            }

            var now = _time.GetUtcNow();
            var (outcome, saved) = await store.SaveAsync(
                new CloudDoc
                {
                    Id = EntryDocId(id),
                    UserId = CosmosStore.ChroniclePartition,
                    Kind = CosmosStore.ChronicleEntryKind,
                    SchemaVersion = ChronicleEntry.CurrentSchemaVersion,
                    UpdatedAt = now,
                    CreatedAt = current?.CreatedAt ?? now,
                    AuthorId = account.AccountId,
                    // Sin nombre, la cuenta se llama como su correo, y el correo no se enseña.
                    OwnerName = account.Name.Contains('@', StringComparison.Ordinal) ? null : account.Name,
                    Payload = entry.Write(),
                },
                create ? null : ifMatch,
                ct);
            if (outcome != SaveOutcome.Saved)
            {
                return Error(409, "conflict");
            }

            // Los adjuntos que la entrada ya no cita no los puede abrir nadie.
            try
            {
                foreach (var unused in mine.Except(entry.Files.Select(file => FileDocId(file.Id)), StringComparer.Ordinal))
                {
                    await store.DeleteChronicleDocAsync(unused, ct);
                }
            }
            catch (CosmosException)
            {
                // La entrada ya está guardada: los que queden se borran la próxima vez que se guarde.
            }

            return Ok(EntryDto(saved!, account));
        });

    public Task<ApiResult> DeleteChronicleAsync(string? authorization, string id, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, role) =>
        {
            if (!ChronicleEntry.IsValidId(id))
            {
                return Error(400, "invalid-entry");
            }

            var current = await store.GetAsync(CosmosStore.ChroniclePartition, EntryDocId(id), ct);
            if (current is null)
            {
                return new ApiResult(204);
            }

            if (current.AuthorId != account.AccountId && role != AccountRole.Admin)
            {
                return Error(403, "not-author");
            }

            // La entrada, al final: si algo falla antes, se puede volver a borrar.
            foreach (var file in await store.ListChronicleFilesAsync(id, ct))
            {
                await store.DeleteChronicleDocAsync(file.Id, ct);
            }

            await store.DeleteChronicleDocAsync(current.Id, ct);
            return new ApiResult(204);
        });

    /// <summary>Sube un adjunto antes de guardar la entrada que lo cita. Repetirlo es inocuo.</summary>
    public Task<ApiResult> PutChronicleFileAsync(string? authorization, string id, string? body, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            if (body is { Length: > ChronicleUpload.MaxBodyChars })
            {
                return Error(413, "too-large");
            }

            if (!ChronicleEntry.IsValidId(id) || Parse<ChronicleUpload>(body) is not { } upload || upload.Problem() is not null)
            {
                return Error(400, "invalid-file");
            }

            if (await store.GetAsync(CosmosStore.ChroniclePartition, EntryDocId(upload.EntryId), ct) is { } entry && entry.AuthorId != account.AccountId)
            {
                return Error(403, "not-author");
            }

            // El doble de lo que admite una entrada: los que se van a quitar y los que se añaden.
            var stored = await store.ListChronicleFilesAsync(upload.EntryId, ct);
            if (stored.Count(file => file.AuthorId == account.AccountId && file.Id != FileDocId(id)) >= 2 * ChronicleEntry.MaxFiles)
            {
                return Error(400, "too-many-files");
            }

            var (outcome, existing) = await store.SaveAsync(
                new CloudDoc
                {
                    Id = FileDocId(id),
                    UserId = CosmosStore.ChroniclePartition,
                    Kind = CosmosStore.ChronicleFileKind,
                    SchemaVersion = 1,
                    UpdatedAt = _time.GetUtcNow(),
                    AuthorId = account.AccountId,
                    EntryId = upload.EntryId,
                    Payload = Serialize(new { name = upload.Name, content = upload.Content }),
                },
                null,
                ct);
            return outcome == SaveOutcome.Saved || (existing?.AuthorId == account.AccountId && existing.EntryId == upload.EntryId)
                ? new ApiResult(204)
                : Error(403, "not-author");
        });

    public Task<ApiResult> GetChronicleFileAsync(string? authorization, string id, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (_, _) =>
            ChronicleEntry.IsValidId(id) && await store.GetAsync(CosmosStore.ChroniclePartition, FileDocId(id), ct) is { Payload: { } payload }
                ? new ApiResult(200, payload)
                : Error(404, "not-found"));

    private static object EntryDto(CloudDoc doc, AccountIdentity account) => new
    {
        id = doc.Id["entry:".Length..],
        author = doc.OwnerName,
        mine = doc.AuthorId == account.AccountId,
        createdAt = doc.CreatedAt,
        etag = doc.ETag,
        schemaVersion = doc.SchemaVersion,
        payload = doc.Payload,
    };

    private static T? Parse<T>(string? body)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body ?? "", JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
