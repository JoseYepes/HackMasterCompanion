using System.Text.Json;
using HackMaster.Api.Storage;
using HackMaster.Domain;

namespace HackMaster.Api.Tests;

/// <summary>La crónica del grupo (F025; specs/028-cronica/plan.md) contra el emulador de Cosmos DB.</summary>
[Collection(EmulatorCollection.Name)]
public class ChronicleTests(EmulatorFixture fixture)
{
    private static readonly byte[] Xlsx = [0x50, 0x4B, 0x03, 0x04, 1, 2, 3];

    private static JsonElement Body(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement;

    private static string? Error(ApiResult result) => Body(result).GetProperty("error").GetString();

    private static ChronicleEntry New(string title = "La cripta", params ChronicleFile[] files) =>
        new(ChronicleEntry.NewId(), title, new DateOnly(2026, 12, 20), "3 de Marpenoth", "Entramos.", files);

    private static string Json(ChronicleEntry entry, int version = 1) => JsonSerializer.Serialize(new { schemaVersion = version, entry }, DataApi.JsonOptions);

    private static string Json(ChronicleUpload upload) => JsonSerializer.Serialize(upload, DataApi.JsonOptions);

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
        var result = await fixture.Api().ListChronicleAsync(auth);
        Assert.Equal(200, result.Status);
        return Body(result).EnumerateArray().Where(item => item.GetProperty("id").GetString() == id).Select(item => (JsonElement?)item).SingleOrDefault();
    }

    [Fact]
    public async Task Every_Route_Asks_For_A_Session__F025_FR001()
    {
        var api = fixture.Api();
        var id = ChronicleEntry.NewId();

        Assert.All(
            new[]
            {
                await api.ListChronicleAsync(null),
                await api.PutChronicleAsync(null, id, null, "*", "{}"),
                await api.DeleteChronicleAsync(null, id),
                await api.PutChronicleFileAsync(null, id, "{}"),
                await api.GetChronicleFileAsync(null, id),
            },
            result => Assert.Equal(401, result.Status));
    }

    [EmulatorFact]
    public async Task Every_Route_Asks_For_An_Invitation__F025_FR001()
    {
        var api = fixture.Api();
        var stranger = fixture.Tokens.Bearer(Guid.NewGuid().ToString(), "nadie@pruebas.example");
        var entry = New();

        Assert.All(
            new[]
            {
                await api.ListChronicleAsync(stranger),
                await api.PutChronicleAsync(stranger, entry.Id, null, "*", Json(entry)),
                await api.DeleteChronicleAsync(stranger, entry.Id),
                await api.PutChronicleFileAsync(stranger, ChronicleEntry.NewId(), Json(new ChronicleUpload(entry.Id, "t.xlsx", Xlsx))),
                await api.GetChronicleFileAsync(stranger, entry.Id),
            },
            result => Assert.Equal(403, result.Status));
    }

    [EmulatorFact]
    public async Task What_One_Writes_Everyone_Reads_With_The_Name_Only__F025_US1_1_FR005_SC001()
    {
        var (ana, bo, unnamed) = (await AccountAsync(), await AccountAsync("Bo"), await AccountAsync(null));
        var (entry, other) = (New(), New());
        Assert.Equal(200, (await fixture.Api().PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))).Status);
        Assert.Equal(200, (await fixture.Api().PutChronicleAsync(unnamed, other.Id, null, "*", Json(other))).Status);

        var seen = (await FindAsync(bo, entry.Id))!.Value;

        Assert.Equal(("Ana", false), (seen.GetProperty("author").GetString(), seen.GetProperty("mine").GetBoolean()));
        Assert.Equal(entry.Write(), seen.GetProperty("payload").GetString());
        Assert.True((await FindAsync(ana, entry.Id))!.Value.GetProperty("mine").GetBoolean());
        Assert.Equal(JsonValueKind.Null, (await FindAsync(bo, other.Id))!.Value.GetProperty("author").ValueKind);
        Assert.DoesNotContain("@", (await FindAsync(bo, other.Id))!.Value.GetRawText(), StringComparison.Ordinal);
    }

    [EmulatorFact]
    public async Task Only_The_Author_Changes_It_And_The_Admin_Can_Delete_It__F025_US1_3_US1_4_FR003_SC002()
    {
        var api = fixture.Api();
        var (ana, bo) = (await AccountAsync(), await AccountAsync("Bo"));
        var entry = New();
        var etag = Body(await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))).GetProperty("etag").GetString();
        var changed = Json(entry with { Title = "Otra" });

        foreach (var other in new[] { bo, fixture.AdminBearer() })
        {
            Assert.Equal("not-author", Error(await api.PutChronicleAsync(other, entry.Id, etag, null, changed)));
            Assert.Equal("not-author", Error(await api.PutChronicleAsync(other, entry.Id, null, "*", changed)));
            Assert.Equal("not-author", Error(await api.PutChronicleFileAsync(other, ChronicleEntry.NewId(), Json(new ChronicleUpload(entry.Id, "t.xlsx", Xlsx)))));
        }

        Assert.Equal("not-author", Error(await api.DeleteChronicleAsync(bo, entry.Id)));
        Assert.NotNull(await FindAsync(bo, entry.Id));
        Assert.Equal(204, (await api.DeleteChronicleAsync(fixture.AdminBearer(), entry.Id)).Status);
        Assert.Null(await FindAsync(ana, entry.Id));
        Assert.Equal(204, (await api.DeleteChronicleAsync(ana, entry.Id)).Status);
    }

    [EmulatorFact]
    public async Task An_Old_Version_Does_Not_Overwrite__F025_FR007()
    {
        var api = fixture.Api();
        var ana = await AccountAsync();
        var entry = New();
        var first = Body(await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry)));
        var second = await api.PutChronicleAsync(ana, entry.Id, first.GetProperty("etag").GetString(), null, Json(entry with { Title = "Segunda" }));
        Assert.Equal(200, second.Status);

        Assert.Equal(409, (await api.PutChronicleAsync(ana, entry.Id, first.GetProperty("etag").GetString(), null, Json(entry with { Title = "Vieja" }))).Status);
        Assert.Equal(409, (await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))).Status);
        Assert.Equal(400, (await api.PutChronicleAsync(ana, entry.Id, null, null, Json(entry))).Status);

        var seen = (await FindAsync(ana, entry.Id))!.Value;
        Assert.Contains("Segunda", seen.GetProperty("payload").GetString(), StringComparison.Ordinal);
        Assert.Equal(first.GetProperty("createdAt").GetString(), seen.GetProperty("createdAt").GetString());
    }

    [EmulatorFact]
    public async Task Files_Are_Kept_As_They_Are_While_The_Entry_Names_Them__F025_US2_2_FR006_SC003()
    {
        var api = fixture.Api();
        var (ana, bo) = (await AccountAsync(), await AccountAsync("Bo"));
        var file = new ChronicleFile(ChronicleEntry.NewId(), "tesoro.xlsx");
        var entry = New(files: file);
        Assert.Equal("missing-file", Error(await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))));
        var upload = Json(new ChronicleUpload(entry.Id, file.Name, Xlsx));
        Assert.Equal(204, (await api.PutChronicleFileAsync(ana, file.Id, upload)).Status);
        Assert.Equal(204, (await api.PutChronicleFileAsync(ana, file.Id, upload)).Status);
        Assert.Equal("not-author", Error(await api.PutChronicleFileAsync(bo, file.Id, upload)));
        var saved = Body(await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry)));

        var read = Body(await api.GetChronicleFileAsync(bo, file.Id));
        Assert.Equal((file.Name, Convert.ToBase64String(Xlsx)), (read.GetProperty("name").GetString(), read.GetProperty("content").GetString()));

        await api.PutChronicleAsync(ana, entry.Id, saved.GetProperty("etag").GetString(), null, Json(entry with { Files = [] }));
        Assert.Equal(404, (await api.GetChronicleFileAsync(ana, file.Id)).Status);
    }

    [EmulatorFact]
    public async Task Repeating_A_Save_Is_Fine_And_An_Old_Version_Is_A_Conflict_Even_Without_Its_Files__F025_FR007_EdgeCases()
    {
        var api = fixture.Api();
        var ana = await AccountAsync();
        var file = new ChronicleFile(ChronicleEntry.NewId(), "tesoro.xlsx");
        var entry = New(files: file);
        await api.PutChronicleFileAsync(ana, file.Id, Json(new ChronicleUpload(entry.Id, file.Name, Xlsx)));
        var first = Body(await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))).GetProperty("etag").GetString();
        var again = await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry));
        Assert.Equal((200, first), (again.Status, Body(again).GetProperty("etag").GetString()));
        await api.PutChronicleAsync(ana, entry.Id, first, null, Json(entry with { Files = [] }));

        // Otro dispositivo, con la versión de antes, cita el adjunto que ya no está.
        Assert.Equal("conflict", Error(await api.PutChronicleAsync(ana, entry.Id, first, null, Json(entry with { Text = "Otro texto" }))));

        await api.DeleteChronicleAsync(ana, entry.Id);
        Assert.Equal("conflict", Error(await api.PutChronicleAsync(ana, entry.Id, first, null, Json(entry))));
    }

    [EmulatorFact]
    public async Task The_Longest_Text_Fits_And_Files_Have_A_Limit__F025_FR002_FR006()
    {
        var api = fixture.Api();
        var ana = await AccountAsync();
        // En JSON, cada una de estas letras ocupa seis caracteres.
        var entry = New() with { Text = new string('ñ', ChronicleEntry.MaxTextLength) };
        Assert.Equal(200, (await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry))).Status);
        Assert.Equal(413, (await api.PutChronicleAsync(ana, entry.Id, null, "*", new string(' ', DataApi.MaxEntryChars + 1))).Status);

        var upload = Json(new ChronicleUpload(entry.Id, "t.xlsx", Xlsx));
        for (var i = 0; i < 2 * ChronicleEntry.MaxFiles; i++)
        {
            Assert.Equal(204, (await api.PutChronicleFileAsync(ana, ChronicleEntry.NewId(), upload)).Status);
        }

        Assert.Equal("too-many-files", Error(await api.PutChronicleFileAsync(ana, ChronicleEntry.NewId(), upload)));
    }

    [EmulatorFact]
    public async Task What_Is_Not_Valid_Is_Rejected__F025_FR006()
    {
        var api = fixture.Api();
        var ana = await AccountAsync();
        var entry = New();
        var fileId = ChronicleEntry.NewId();
        ApiResult[] bad =
        [
            await api.PutChronicleAsync(ana, entry.Id, null, "*", "{"),
            await api.PutChronicleAsync(ana, entry.Id, null, "*", "{}"),
            await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry, version: 2)),
            await api.PutChronicleAsync(ana, ChronicleEntry.NewId(), null, "*", Json(entry)),
            await api.PutChronicleAsync(ana, entry.Id, null, "*", Json(entry with { Title = "" })),
            await api.PutChronicleFileAsync(ana, fileId, Json(new ChronicleUpload(entry.Id, "t.html", Xlsx))),
            await api.PutChronicleFileAsync(ana, fileId, Json(new ChronicleUpload(entry.Id, "t.xlsx", [1, 2, 3, 4]))),
            await api.PutChronicleFileAsync(ana, "otra", Json(new ChronicleUpload(entry.Id, "t.xlsx", Xlsx))),
        ];
        Assert.All(bad, result => Assert.Equal(400, result.Status));

        // Lo más grande que se admite cabe en un documento.
        var largest = new byte[ChronicleUpload.MaxBytes];
        Xlsx.CopyTo(largest, 0);
        Assert.Equal(204, (await api.PutChronicleFileAsync(ana, fileId, Json(new ChronicleUpload(entry.Id, "t.xlsx", largest)))).Status);
        Assert.Equal(413, (await api.PutChronicleFileAsync(ana, fileId, new string(' ', ChronicleUpload.MaxBodyChars + 1))).Status);
    }

    [EmulatorFact]
    public async Task My_Entries_Are_Exported_And_Go_With_My_Account__F025_FR008()
    {
        var api = fixture.Api();
        var (ana, bo) = (await AccountAsync(), await AccountAsync("Bo"));
        var file = new ChronicleFile(ChronicleEntry.NewId(), "tesoro.xlsx");
        var (mine, his) = (New("La mía", file), New("La de Bo"));
        await api.PutChronicleFileAsync(ana, file.Id, Json(new ChronicleUpload(mine.Id, file.Name, Xlsx)));
        await api.PutChronicleAsync(ana, mine.Id, null, "*", Json(mine));
        await api.PutChronicleAsync(bo, his.Id, null, "*", Json(his));

        var exported = Body(await api.ExportAsync(ana)).GetProperty("chronicle").EnumerateArray().Select(entry => entry.GetString());
        Assert.Equal([mine.Write()], exported);

        Assert.Equal(204, (await api.DeleteAccountAsync(ana)).Status);
        Assert.Null(await FindAsync(bo, mine.Id));
        Assert.Equal(404, (await api.GetChronicleFileAsync(bo, file.Id)).Status);
        Assert.NotNull(await FindAsync(bo, his.Id));
    }

    [Fact]
    public void The_Shared_Partition_Cannot_Be_An_Account__F025_Plan() =>
        Assert.False(HackMaster.Domain.Sync.AccountKeys.IsValidAccountId(CosmosStore.ChroniclePartition));
}
