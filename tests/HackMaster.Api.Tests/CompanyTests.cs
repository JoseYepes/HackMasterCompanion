using System.Text.Json;
using HackMaster.Api.Storage;
using HackMaster.Domain;

namespace HackMaster.Api.Tests;

/// <summary>Los documentos de la compañía (F026; specs/029-documentos-compania/plan.md) contra el emulador de Cosmos DB.</summary>
[Collection(EmulatorCollection.Name)]
public class CompanyTests(EmulatorFixture fixture)
{
    private static JsonElement Body(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement;

    private static string? Error(ApiResult result) => Body(result).GetProperty("error").GetString();

    private static AdvancedSheet Content(string text) => AdvancedSheet.Empty.With("texto", text);

    private static string Json(AdvancedSheet content, int version = 1) => JsonSerializer.Serialize(new { schemaVersion = version, content }, DataApi.JsonOptions);

    private async Task<string> AccountAsync(string? name = "Ana")
    {
        var oid = Guid.NewGuid().ToString();
        var email = $"{oid}@pruebas.example";
        await fixture.Store.InviteAsync(email, EmulatorFixture.AdminOid);
        // Sin nombre, la cuenta se llama como su correo.
        return "Bearer " + fixture.Tokens.Create(oid, email, name ?? email);
    }

    private async Task<JsonElement?> FindAsync(string auth, string id)
    {
        var result = await fixture.Api().ListCompanyAsync(auth);
        Assert.Equal(200, result.Status);
        return Body(result).EnumerateArray().Where(item => item.GetProperty("id").GetString() == id).Select(item => (JsonElement?)item).SingleOrDefault();
    }

    /// <summary>Guarda sobre lo que haya: los documentos son siempre los mismos y otra prueba puede haberlos escrito.</summary>
    private async Task<JsonElement> SaveAsync(string auth, string id, AdvancedSheet content)
    {
        var etag = (await FindAsync(auth, id))?.GetProperty("etag").GetString();
        var result = await fixture.Api().PutCompanyAsync(auth, id, etag, etag is null ? "*" : null, Json(content));
        Assert.Equal(200, result.Status);
        return Body(result);
    }

    [Fact]
    public async Task Every_Route_Asks_For_A_Session__F026_FR001()
    {
        Assert.Equal(401, (await fixture.Api().ListCompanyAsync(null)).Status);
        Assert.Equal(401, (await fixture.Api().PutCompanyAsync(null, "charter", null, "*", Json(Content("a")))).Status);
    }

    [EmulatorFact]
    public async Task Every_Route_Asks_For_An_Invitation__F026_FR001_SC003()
    {
        var stranger = fixture.Tokens.Bearer(Guid.NewGuid().ToString(), "nadie@pruebas.example");

        Assert.Equal(403, (await fixture.Api().ListCompanyAsync(stranger)).Status);
        Assert.Equal(403, (await fixture.Api().PutCompanyAsync(stranger, "charter", null, "*", Json(Content("a")))).Status);
    }

    [EmulatorFact]
    public async Task Everyone_Changes_It_And_Sees_Who_Did_It_Last__F026_US1_2_FR003_SC001()
    {
        var (ana, bo, unnamed) = (await AccountAsync(), await AccountAsync("Bo"), await AccountAsync(null));

        await SaveAsync(ana, "charter", Content("De Ana"));
        var seen = (await FindAsync(bo, "charter"))!.Value;
        Assert.Equal("Ana", seen.GetProperty("author").GetString());
        Assert.Equal(Content("De Ana"), CompanyDocument.Read("charter", seen.GetProperty("schemaVersion").GetInt32(), seen.GetProperty("payload").GetString())!.Content);

        await SaveAsync(bo, "charter", Content("De Bo"));
        Assert.Equal("Bo", (await FindAsync(ana, "charter"))!.Value.GetProperty("author").GetString());

        await SaveAsync(unnamed, "charter", Content("De nadie"));
        seen = (await FindAsync(ana, "charter"))!.Value;
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("author").ValueKind);
        Assert.DoesNotContain("@", seen.GetRawText(), StringComparison.Ordinal);
    }

    [EmulatorFact]
    public async Task Two_Changes_At_Once_Do_Not_Overwrite_Each_Other__F026_US1_3_FR004_SC002()
    {
        var api = fixture.Api();
        var (ana, bo) = (await AccountAsync(), await AccountAsync("Bo"));
        var etag = (await SaveAsync(ana, "contract", Content("Antes"))).GetProperty("etag").GetString();

        Assert.Equal(200, (await api.PutCompanyAsync(bo, "contract", etag, null, Json(Content("De Bo")))).Status);
        Assert.Equal("conflict", Error(await api.PutCompanyAsync(ana, "contract", etag, null, Json(Content("De Ana")))));
        Assert.Equal("conflict", Error(await api.PutCompanyAsync(ana, "contract", null, "*", Json(Content("De Ana")))));
        Assert.Contains("De Bo", (await FindAsync(ana, "contract"))!.Value.GetProperty("payload").GetString(), StringComparison.Ordinal);

        // Repetir el guardado de Bo, por si no le llegó la respuesta, está bien.
        Assert.Equal(200, (await api.PutCompanyAsync(bo, "contract", etag, null, Json(Content("De Bo")))).Status);
    }

    [EmulatorFact]
    public async Task What_Is_Not_Valid_Is_Rejected_And_The_Longest_Fits__F026_FR007()
    {
        var api = fixture.Api();
        var ana = await AccountAsync();
        var good = Json(Content("a"));

        Assert.Equal(400, (await api.PutCompanyAsync(ana, "will", null, "*", good)).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", null, "*", Json(Content("a"), version: 2))).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", null, "*", "roto")).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", null, "*", """{"schemaVersion":1,"content":{"fields":{"a":null}}}""")).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", null, null, good)).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", "\"x\"", "*", good)).Status);
        Assert.Equal(400, (await api.PutCompanyAsync(ana, "charter", null, "*", Json(Content(new string('a', CompanyDocument.MaxLength))))).Status);
        Assert.Equal(413, (await api.PutCompanyAsync(ana, "charter", null, "*", new string(' ', DataApi.MaxCompanyChars + 1))).Status);

        // Lo que más ocupa en JSON: seis caracteres por cada uno.
        await SaveAsync(ana, "procedures", Content(new string('\u0001', CompanyDocument.MaxLength - "texto".Length)));
    }

    [EmulatorFact]
    public async Task Deleting_An_Account_Leaves_The_Documents_Without_Its_Name__F026_FR008()
    {
        var (ana, bo) = (await AccountAsync(), await AccountAsync("Bo"));
        await SaveAsync(ana, "charter", Content("La carta"));
        await SaveAsync(bo, "treasure", Content("El tesoro"));

        Assert.Equal(204, (await fixture.Api().DeleteAccountAsync(ana)).Status);

        var charter = (await FindAsync(bo, "charter"))!.Value;
        Assert.Contains("La carta", charter.GetProperty("payload").GetString(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, charter.GetProperty("author").ValueKind);
        Assert.Equal("Bo", (await FindAsync(bo, "treasure"))!.Value.GetProperty("author").GetString());
    }

    [Fact]
    public void The_Shared_Partition_Cannot_Be_An_Account__F026_Plan() =>
        Assert.False(HackMaster.Domain.Sync.AccountKeys.IsValidAccountId(CosmosStore.CompanyPartition));
}
