using HackMaster.Api.Storage;
using HackMaster.Domain;

namespace HackMaster.Api;

/// <summary>
/// Documentos de la compañía (F026; specs/029-documentos-compania/plan.md): los leen y los cambian todas las cuentas
/// invitadas; un cambio basado en una versión anterior se rechaza.
/// </summary>
public sealed partial class DataApi
{
    /// <summary>Tamaño máximo de un documento: el texto, que en JSON puede ocupar seis veces más, y lo demás.</summary>
    public const int MaxCompanyChars = (CompanyDocument.MaxLength * 6) + (64 * 1024);

    private sealed record CompanyBody(int SchemaVersion, AdvancedSheet? Content);

    public Task<ApiResult> ListCompanyAsync(string? authorization, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (_, _) => Ok((await store.ListAsync(CosmosStore.CompanyPartition, null, ct)).Select(CompanyDto)));

    public Task<ApiResult> PutCompanyAsync(string? authorization, string id, string? ifMatch, string? ifNoneMatch, string? body, CancellationToken ct = default) =>
        WithAccountAsync(authorization, ct, async (account, _) =>
        {
            if (body is { Length: > MaxCompanyChars })
            {
                return Error(413, "too-large");
            }

            if (Parse<CompanyBody>(body) is not { SchemaVersion: CompanyDocument.CurrentSchemaVersion, Content: { } content } || new CompanyDocument(id, content) is var document && document.Problem() is not null)
            {
                return Error(400, "invalid-document");
            }

            var create = ifNoneMatch == "*";
            if (create == (ifMatch is not null))
            {
                return Error(400, "precondition-required");
            }

            // Repetir un guardado cuya respuesta se perdió no es un conflicto.
            if (await store.GetAsync(CosmosStore.CompanyPartition, id, ct) is { } current && current.Payload == document.Write())
            {
                return Ok(CompanyDto(current));
            }

            var (outcome, saved) = await store.SaveAsync(
                new CloudDoc
                {
                    Id = id,
                    UserId = CosmosStore.CompanyPartition,
                    Kind = CosmosStore.CompanyKind,
                    SchemaVersion = CompanyDocument.CurrentSchemaVersion,
                    UpdatedAt = _time.GetUtcNow(),
                    AuthorId = account.AccountId,
                    // Sin nombre, la cuenta se llama como su correo, y el correo no se enseña.
                    OwnerName = account.Name.Contains('@', StringComparison.Ordinal) ? null : account.Name,
                    Payload = document.Write(),
                },
                create ? null : ifMatch,
                ct);
            return outcome == SaveOutcome.Saved ? Ok(CompanyDto(saved!)) : Error(409, "conflict");
        });

    /// <summary>Los documentos son del grupo: se quedan, sin el nombre de quien borra su cuenta (FR-008).</summary>
    private async Task ForgetInCompanyAsync(string accountId, CancellationToken ct)
    {
        foreach (var listed in await store.ListAsync(CosmosStore.CompanyPartition, null, ct))
        {
            var doc = listed;
            while (doc is { ETag: { } etag } && doc.AuthorId == accountId)
            {
                doc.AuthorId = null;
                doc.OwnerName = null;
                (var outcome, doc) = await store.SaveAsync(doc, etag, ct);
                if (outcome == SaveOutcome.Saved)
                {
                    break;
                }
            }
        }
    }

    private static object CompanyDto(CloudDoc doc) => new
    {
        id = doc.Id,
        author = doc.OwnerName,
        updatedAt = doc.UpdatedAt,
        etag = doc.ETag,
        schemaVersion = doc.SchemaVersion,
        payload = doc.Payload,
    };
}
