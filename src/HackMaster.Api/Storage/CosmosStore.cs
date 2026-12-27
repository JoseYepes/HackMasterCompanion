using System.Net;
using HackMaster.Domain;
using Microsoft.Azure.Cosmos;

namespace HackMaster.Api.Storage;

/// <summary>Documento de la cuenta tal como se guarda en el contenedor <c>userdata</c> (data-model.md).</summary>
public sealed class CloudDoc
{
    public string Id { get; set; } = "";

    public string UserId { get; set; } = "";

    public string Kind { get; set; } = "";

    public int SchemaVersion { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public bool Deleted { get; set; }

    public string? Payload { get; set; }

    /// <summary>La ficha se comparte con el máster (F015); lo decide la API al guardarla, a partir de su contenido.</summary>
    public bool? Shared { get; set; }

    /// <summary>Nombre de la cuenta de quien la comparte, para que el máster sepa de quién es.</summary>
    public string? OwnerName { get; set; }

    /// <summary>Cuenta que escribió la entrada de la crónica o subió el adjunto (F025), o que cambió por última vez el documento de la compañía (F026).</summary>
    public string? AuthorId { get; set; }

    /// <summary>Entrada de la crónica a la que pertenece el adjunto.</summary>
    public string? EntryId { get; set; }

    /// <summary>Cuándo se creó la entrada de la crónica.</summary>
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>Hora de la nube del último cambio (segundos Unix), la pone Cosmos.</summary>
    [Newtonsoft.Json.JsonProperty("_ts")]
    public long? Timestamp { get; set; }

    [Newtonsoft.Json.JsonProperty("_etag")]
    public string? ETag { get; set; }
}

/// <summary>Una invitación del contenedor <c>invitations</c>.</summary>
public sealed class Invitation
{
    public string Id { get; set; } = "";

    public string Email { get; set; } = "";

    public DateTimeOffset InvitedAt { get; set; }

    public string InvitedBy { get; set; } = "";

    /// <summary>Rol de la cuenta (<see cref="AccountRoles"/>); las invitaciones de antes de F015 no lo tienen.</summary>
    public string? Role { get; set; }
}

/// <summary>Resultado de guardar un documento.</summary>
public enum SaveOutcome
{
    Saved,
    Conflict,
}

/// <summary>Acceso a Cosmos DB (research.md R3). Toda consulta de datos va por la partición de la cuenta.</summary>
public sealed class CosmosStore(Container userData, Container invitations)
{
    public const string UserDataContainer = "userdata";
    public const string InvitationsContainer = "invitations";

    /// <summary>Partición de la crónica del grupo (F025). El guion bajo no vale en un identificador de cuenta.</summary>
    public const string ChroniclePartition = "_chronicle";

    /// <summary>Partición de los documentos de la compañía (F026); tampoco puede ser una cuenta.</summary>
    public const string CompanyPartition = "_company";

    /// <summary>Partición de las solicitudes de acceso (F029); tampoco puede ser una cuenta.</summary>
    public const string AccessPartition = "_requests";

    public const string AccessKind = "access-request";
    public const string RemovedKind = "access-removed";

    /// <summary>Partición con la copia actual de cada cuenta (<see cref="HackMaster.Domain.Sync.ApiHeaders.Generation"/>).</summary>
    public const string GenerationPartition = "_generations";

    private const string DeletingKind = "deleting";
    public const string CompanyKind = "company-document";
    public const string ChronicleEntryKind = "chronicle-entry";
    public const string ChronicleFileKind = "chronicle-file";

    public static CosmosClient CreateClient(string endpoint, string key, bool emulator = false) =>
        new(endpoint, key, new CosmosClientOptions
        {
            ApplicationName = "hackmaster-api",
            SerializerOptions = new CosmosSerializationOptions { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase, IgnoreNullValues = true },
            ConnectionMode = emulator ? ConnectionMode.Gateway : ConnectionMode.Direct,
            LimitToEndpoint = emulator,
        });

    public static CosmosStore Create(CosmosClient client, string database) =>
        new(client.GetContainer(database, UserDataContainer), client.GetContainer(database, InvitationsContainer));

    /// <summary>Solo para los tests: en Azure la base de datos y los contenedores los crea Bicep.</summary>
    public static async Task<CosmosStore> CreateForTestsAsync(CosmosClient client, string database)
    {
        var db = (await client.CreateDatabaseIfNotExistsAsync(database)).Database;
        var data = (await db.CreateContainerIfNotExistsAsync(UserDataContainer, "/userId")).Container;
        var invites = (await db.CreateContainerIfNotExistsAsync(InvitationsContainer, "/email")).Container;
        return new(data, invites);
    }

    public async Task<IReadOnlyList<CloudDoc>> ListAsync(string userId, long? since, CancellationToken ct = default)
    {
        var query = since is null
            ? new QueryDefinition("SELECT * FROM c")
            : new QueryDefinition("SELECT * FROM c WHERE c._ts >= @since").WithParameter("@since", since.Value);
        var options = new QueryRequestOptions { PartitionKey = new PartitionKey(userId) };
        var items = new List<CloudDoc>();
        using var iterator = userData.GetItemQueryIterator<CloudDoc>(query, requestOptions: options);
        while (iterator.HasMoreResults)
        {
            items.AddRange(await iterator.ReadNextAsync(ct));
        }

        return items;
    }

    public async Task<CloudDoc?> GetAsync(string userId, string id, CancellationToken ct = default)
    {
        try
        {
            return (await userData.ReadItemAsync<CloudDoc>(id, new PartitionKey(userId), cancellationToken: ct)).Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <summary>
    /// Crea (sin <paramref name="ifMatch"/>) o sustituye (con la versión esperada). Si la nube tiene
    /// otra versión, devuelve <see cref="SaveOutcome.Conflict"/> con la de la nube.
    /// </summary>
    public async Task<(SaveOutcome Outcome, CloudDoc? Doc)> SaveAsync(CloudDoc doc, string? ifMatch, CancellationToken ct = default)
    {
        try
        {
            var response = ifMatch is null
                ? await userData.CreateItemAsync(doc, new PartitionKey(doc.UserId), cancellationToken: ct)
                : await userData.ReplaceItemAsync(doc, doc.Id, new PartitionKey(doc.UserId), new ItemRequestOptions { IfMatchEtag = ifMatch }, ct);
            return (SaveOutcome.Saved, response.Resource);
        }
        catch (CosmosException ex) when (ex.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.PreconditionFailed or HttpStatusCode.NotFound)
        {
            return (SaveOutcome.Conflict, await GetAsync(doc.UserId, doc.Id, ct));
        }
    }

    public async Task DeleteAllAsync(string userId, CancellationToken ct = default)
    {
        foreach (var doc in await ListAsync(userId, null, ct))
        {
            try
            {
                await userData.DeleteItemAsync<CloudDoc>(doc.Id, new PartitionKey(userId), cancellationToken: ct);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                // Ya no estaba.
            }
        }
    }

    /// <summary>
    /// Fichas que otras cuentas comparten (F015). Es la única consulta que mira más de una cuenta: el
    /// filtro va en la base de datos, así que nunca sale de ella una ficha sin compartir.
    /// </summary>
    public async Task<IReadOnlyList<CloudDoc>> ListSharedCharactersAsync(string exceptUserId, CancellationToken ct = default)
    {
        var query = new QueryDefinition("SELECT * FROM c WHERE c.kind = @kind AND c.shared = true AND c.deleted = false AND c.userId != @me")
            .WithParameter("@kind", HackMaster.Domain.Sync.SyncKinds.Character)
            .WithParameter("@me", exceptUserId);
        var items = new List<CloudDoc>();
        using var iterator = userData.GetItemQueryIterator<CloudDoc>(query);
        while (iterator.HasMoreResults)
        {
            items.AddRange(await iterator.ReadNextAsync(ct));
        }

        return items;
    }

    public Task<IReadOnlyList<CloudDoc>> ListChronicleAsync(CancellationToken ct = default) =>
        ChronicleAsync(new QueryDefinition("SELECT * FROM c WHERE c.kind = @kind").WithParameter("@kind", ChronicleEntryKind), ct);

    /// <summary>Los adjuntos de una entrada, sin su contenido.</summary>
    public Task<IReadOnlyList<CloudDoc>> ListChronicleFilesAsync(string entryId, CancellationToken ct = default) =>
        ChronicleAsync(
            new QueryDefinition("SELECT c.id, c.authorId, c.entryId FROM c WHERE c.kind = @kind AND c.entryId = @entry").WithParameter("@kind", ChronicleFileKind).WithParameter("@entry", entryId),
            ct);

    /// <summary>Las solicitudes de acceso pendientes: las rechazadas se quedan en la base de datos.</summary>
    public async Task<IReadOnlyList<CloudDoc>> ListAccessRequestsAsync(CancellationToken ct = default)
    {
        var items = new List<CloudDoc>();
        using var iterator = userData.GetItemQueryIterator<CloudDoc>(
            new QueryDefinition("SELECT * FROM c WHERE c.deleted = false"), requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(AccessPartition) });
        while (iterator.HasMoreResults)
        {
            items.AddRange(await iterator.ReadNextAsync(ct));
        }

        return items;
    }

    /// <summary>Borra una solicitud; con <paramref name="ifMatch"/>, solo si nadie la ha cambiado.</summary>
    public Task DeleteAccessRequestAsync(string accountId, CancellationToken ct = default, string? ifMatch = null) => DeleteDocAsync(AccessPartition, accountId, ct, ifMatch);

    /// <summary>
    /// Recuerda que a este correo se le quitó la invitación, para que no vuelva con la contraseña (F031). Se guarda la
    /// huella y no el correo, y como borrada: no es una solicitud pendiente.
    /// </summary>
    public Task MarkRemovedAsync(string email, CancellationToken ct = default) =>
        SaveAsync(new CloudDoc { Id = RemovedId(email), UserId = AccessPartition, Kind = RemovedKind, SchemaVersion = 1, Deleted = true }, null, ct);

    public async Task<bool> IsRemovedAsync(string email, CancellationToken ct = default) => await GetAsync(AccessPartition, RemovedId(email), ct) is not null;

    public Task ForgetRemovedAsync(string email, CancellationToken ct = default) => DeleteDocAsync(AccessPartition, RemovedId(email), ct);

    /// <summary>Con prefijo, para que no se pueda confundir con el identificador de una cuenta.</summary>
    internal static string RemovedId(string email) =>
        "_removed-" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Auth.TokenValidator.NormalizeEmail(email))));

    public async Task<string?> GetGenerationAsync(string accountId, CancellationToken ct = default) =>
        (await GetAsync(GenerationPartition, accountId, ct))?.Payload;

    /// <summary>La copia actual de la cuenta; si no tiene, se crea. Si dos la crean a la vez, vale la primera.</summary>
    public async Task<string?> EnsureGenerationAsync(string accountId, CancellationToken ct = default) =>
        await GetGenerationAsync(accountId, ct)
        ?? (await SaveAsync(new CloudDoc { Id = accountId, UserId = GenerationPartition, Kind = "generation", SchemaVersion = 1, Payload = Guid.NewGuid().ToString("N") }, null, ct)).Doc?.Payload;

    /// <summary>La marca de que se está borrando la cuenta, o nulo.</summary>
    public async Task<CloudDoc?> FindDeletingAsync(string accountId, CancellationToken ct = default) =>
        await GetAsync(GenerationPartition, accountId, ct) is { Kind: DeletingKind } marker ? marker : null;

    /// <summary>
    /// Cambia la copia actual por la marca de que se está borrando la cuenta. Con <paramref name="ifMatch"/>, solo si
    /// nadie la ha cambiado; dice si ha podido.
    /// </summary>
    public async Task<bool> MarkDeletingAsync(string accountId, DateTimeOffset now, string? ifMatch = null, CancellationToken ct = default)
    {
        var marker = new CloudDoc { Id = accountId, UserId = GenerationPartition, Kind = DeletingKind, SchemaVersion = 1, UpdatedAt = now };
        if (ifMatch is not null)
        {
            return (await SaveAsync(marker, ifMatch, ct)).Outcome == SaveOutcome.Saved;
        }

        await userData.UpsertItemAsync(marker, new PartitionKey(GenerationPartition), cancellationToken: ct);
        return true;
    }

    public Task DeleteGenerationAsync(string accountId, CancellationToken ct = default) => DeleteDocAsync(GenerationPartition, accountId, ct);

    /// <summary>Borra un documento de la cuenta, solo si sigue en esa versión.</summary>
    public Task DeleteUserDocAsync(string accountId, string id, string? ifMatch, CancellationToken ct = default) => DeleteDocAsync(accountId, id, ct, ifMatch);

    public Task DeleteChronicleDocAsync(string id, CancellationToken ct = default) => DeleteDocAsync(ChroniclePartition, id, ct);

    private async Task DeleteDocAsync(string partition, string id, CancellationToken ct, string? ifMatch = null)
    {
        try
        {
            await userData.DeleteItemAsync<CloudDoc>(id, new PartitionKey(partition), new ItemRequestOptions { IfMatchEtag = ifMatch }, ct);
        }
        catch (CosmosException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.PreconditionFailed)
        {
            // Ya no estaba, o ya no es la que se leyó.
        }
    }

    /// <summary>Borra las entradas y los adjuntos de una cuenta.</summary>
    public async Task DeleteChronicleOfAsync(string accountId, CancellationToken ct = default)
    {
        foreach (var doc in await ChronicleAsync(new QueryDefinition("SELECT c.id FROM c WHERE c.authorId = @me").WithParameter("@me", accountId), ct))
        {
            await DeleteChronicleDocAsync(doc.Id, ct);
        }
    }

    private async Task<IReadOnlyList<CloudDoc>> ChronicleAsync(QueryDefinition query, CancellationToken ct)
    {
        var items = new List<CloudDoc>();
        using var iterator = userData.GetItemQueryIterator<CloudDoc>(query, requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(ChroniclePartition) });
        while (iterator.HasMoreResults)
        {
            items.AddRange(await iterator.ReadNextAsync(ct));
        }

        return items;
    }

    /// <summary>La invitación de un correo, o nulo si no está invitado.</summary>
    public async Task<Invitation?> FindInvitationAsync(string email, CancellationToken ct = default)
    {
        try
        {
            return (await invitations.ReadItemAsync<Invitation>(email, new PartitionKey(email), cancellationToken: ct)).Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <summary>
    /// Invita un correo o, si ya lo estaba, cambia su rol y conserva lo demás. Sin
    /// <paramref name="role"/>, el que tuviera; si es nuevo, jugador (F015).
    /// </summary>
    public async Task InviteAsync(string email, string invitedBy, AccountRole? role = null, CancellationToken ct = default)
    {
        email = Auth.TokenValidator.NormalizeEmail(email);
        var invitation = await FindInvitationAsync(email, ct)
            ?? new Invitation { Id = email, Email = email, InvitedAt = DateTimeOffset.UtcNow, InvitedBy = invitedBy };
        invitation.Role = AccountRoles.Id(role ?? AccountRoles.Parse(invitation.Role));
        await invitations.UpsertItemAsync(invitation, new PartitionKey(email), cancellationToken: ct);
    }

    public async Task UninviteAsync(string email, CancellationToken ct = default)
    {
        email = Auth.TokenValidator.NormalizeEmail(email);
        try
        {
            await invitations.DeleteItemAsync<Invitation>(email, new PartitionKey(email), cancellationToken: ct);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // Ya no estaba.
        }
    }

    public async Task<IReadOnlyList<Invitation>> ListInvitationsAsync(CancellationToken ct = default)
    {
        var items = new List<Invitation>();
        using var iterator = invitations.GetItemQueryIterator<Invitation>("SELECT * FROM c");
        while (iterator.HasMoreResults)
        {
            items.AddRange(await iterator.ReadNextAsync(ct));
        }

        return [.. items.OrderBy(i => i.Email, StringComparer.Ordinal)];
    }
}
