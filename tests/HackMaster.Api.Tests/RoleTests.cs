using System.Text.Json;
using System.Text.Json.Nodes;
using HackMaster.Domain;

namespace HackMaster.Api.Tests;

/// <summary>Roles y fichas compartidas con el máster (F015; specs/021-roles/plan.md).</summary>
[Collection(EmulatorCollection.Name)]
public class RoleTests(EmulatorFixture fixture)
{
    private static JsonElement Body(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement;

    private static string Doc(string id, string name, bool shared, bool deleted = false, string kind = "character", int schemaVersion = 3) => new JsonObject
    {
        ["id"] = id,
        ["kind"] = kind,
        ["schemaVersion"] = schemaVersion,
        ["updatedAt"] = "2026-12-25T10:00:00+00:00",
        ["deleted"] = deleted,
        ["payload"] = new JsonObject { ["name"] = name, ["sharedWithMaster"] = shared }.ToJsonString(),
        // Lo que decida la API no se puede imponer desde fuera.
        ["shared"] = true,
        ["ownerName"] = "Otra persona",
    }.ToJsonString();

    private async Task<string> AccountAsync(AccountRole role, string name = "Prueba")
    {
        var oid = Guid.NewGuid().ToString();
        var email = $"{oid}@pruebas.example";
        await fixture.Store.InviteAsync(email, EmulatorFixture.AdminOid, role);
        return "Bearer " + fixture.Tokens.Create(oid, email, name);
    }

    private async Task<List<string>> SharedNamesAsync(string auth, string prefix) =>
        [.. Body(await fixture.Api().SharedCharactersAsync(auth)).EnumerateArray()
            .Select(item => JsonNode.Parse(item.GetProperty("payload").GetString()!)!["name"]!.GetValue<string>())
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))];

    [EmulatorFact]
    public async Task Me_Says_The_Role__F015_FR001_FR005()
    {
        var api = fixture.Api();

        foreach (var (auth, role, isAdmin) in new[]
        {
            (await AccountAsync(AccountRole.Player), "player", false),
            (await AccountAsync(AccountRole.Master), "master", false),
            (fixture.AdminBearer(), "admin", true),
        })
        {
            var me = Body(await api.MeAsync(auth));
            Assert.Equal(role, me.GetProperty("role").GetString());
            Assert.Equal(isAdmin, me.GetProperty("isAdmin").GetBoolean());
        }
    }

    [EmulatorFact]
    public async Task Changing_The_Role_Keeps_The_Invitation_And_The_Data__F015_FR002_SC002()
    {
        var api = fixture.Api();
        var admin = fixture.AdminBearer();
        var oid = Guid.NewGuid().ToString();
        var email = $"{oid}@pruebas.example";
        var player = fixture.Tokens.Bearer(oid, email);
        Assert.Equal(204, (await api.InviteAsync(admin, email)).Status);
        await api.PutAsync(player, "character:c1", null, "*", Doc("character:c1", "Mía", shared: false));
        var before = Row(await api.ListInvitationsAsync(admin), email);
        Assert.Equal("player", before.GetProperty("role").GetString());

        Assert.Equal(204, (await api.InviteAsync(admin, email, "master")).Status);

        var after = Row(await api.ListInvitationsAsync(admin), email);
        Assert.Equal("master", after.GetProperty("role").GetString());
        Assert.Equal(before.GetProperty("invitedAt").GetString(), after.GetProperty("invitedAt").GetString());
        Assert.Equal("master", Body(await api.MeAsync(player)).GetProperty("role").GetString());
        Assert.Single(Body(await api.GetDataAsync(player, null)).GetProperty("items").EnumerateArray());

        // Una aplicación sin actualizar invita sin decir el rol: se conserva el que tenía.
        Assert.Equal(204, (await api.InviteAsync(admin, email)).Status);
        Assert.Equal("master", Row(await api.ListInvitationsAsync(admin), email).GetProperty("role").GetString());

        static JsonElement Row(ApiResult list, string email) =>
            Body(list).EnumerateArray().Single(row => row.GetProperty("email").GetString() == email);
    }

    [EmulatorTheory]
    [InlineData("admin")]
    [InlineData("otro")]
    [InlineData("")]
    public async Task Only_Player_And_Master_Can_Be_Given__F015_FR002(string role)
    {
        var api = fixture.Api();
        var email = $"{Guid.NewGuid()}@pruebas.example";

        Assert.Equal(400, (await api.InviteAsync(fixture.AdminBearer(), email, role)).Status);
        Assert.DoesNotContain(email, (await api.ListInvitationsAsync(fixture.AdminBearer())).Json, StringComparison.Ordinal);
    }

    [EmulatorFact]
    public async Task A_Master_Does_Not_Administer__F015_FR003_SC003()
    {
        var api = fixture.Api();
        var master = await AccountAsync(AccountRole.Master);

        Assert.Equal(403, (await api.ListInvitationsAsync(master)).Status);
        Assert.Equal(403, (await api.InviteAsync(master, "x@pruebas.example", "master")).Status);
        Assert.Equal(403, (await api.UninviteAsync(master, "x@pruebas.example")).Status);
    }

    [EmulatorFact]
    public async Task A_Player_Cannot_Ask_For_Shared_Sheets__F015_US4_5()
    {
        var result = await fixture.Api().SharedCharactersAsync(await AccountAsync(AccountRole.Player));

        Assert.Equal(403, result.Status);
        Assert.Contains("not-master", result.Json, StringComparison.Ordinal);
        Assert.Equal(401, (await fixture.Api().SharedCharactersAsync(null)).Status);
    }

    [EmulatorFact]
    public async Task A_Master_Sees_Only_The_Shared_Sheets_With_The_Owner_Name__F015_FR006_SC005()
    {
        var api = fixture.Api();
        var mark = Guid.NewGuid().ToString("N");
        var ana = await AccountAsync(AccountRole.Player, "Ana");
        var master = await AccountAsync(AccountRole.Master);
        await api.PutAsync(ana, "character:c1", null, "*", Doc("character:c1", mark + " compartida", shared: true));
        await api.PutAsync(ana, "character:c2", null, "*", Doc("character:c2", mark + " privada", shared: false));
        await api.PutAsync(ana, "suite:s1", null, "*", Doc("suite:s1", mark + " conjunto", shared: true, kind: "suite", schemaVersion: 1));

        Assert.Equal([mark + " compartida"], await SharedNamesAsync(master, mark));
        Assert.Equal([mark + " compartida"], await SharedNamesAsync(fixture.AdminBearer(), mark));
        var item = Body(await api.SharedCharactersAsync(master)).EnumerateArray().Single(i => i.GetProperty("payload").GetString()!.Contains(mark, StringComparison.Ordinal));
        Assert.Equal("Ana", item.GetProperty("owner").GetString());
        Assert.Equal(["id", "owner", "payload", "schemaVersion", "updatedAt"], item.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [EmulatorFact]
    public async Task The_Email_Of_An_Account_Without_Name_Is_Not_Shown__F015_US4()
    {
        var mark = Guid.NewGuid().ToString("N");
        // Sin nombre en el token, la cuenta se llama como su correo (TokenValidator).
        var ana = await AccountAsync(AccountRole.Player, mark + "@pruebas.example");
        await fixture.Api().PutAsync(ana, "character:c1", null, "*", Doc("character:c1", "Sin nombre", shared: true).Replace("Sin nombre", mark, StringComparison.Ordinal));

        var item = Body(await fixture.Api().SharedCharactersAsync(await AccountAsync(AccountRole.Master))).EnumerateArray()
            .Single(i => i.GetProperty("payload").GetString()!.Contains(mark, StringComparison.Ordinal));

        Assert.True(!item.TryGetProperty("owner", out var owner) || owner.ValueKind == JsonValueKind.Null);
    }

    [EmulatorFact]
    public async Task Unsharing_Deleting_Or_Closing_The_Account_Hides_The_Sheet__F015_US4_4()
    {
        var api = fixture.Api();
        var mark = Guid.NewGuid().ToString("N");
        var ana = await AccountAsync(AccountRole.Player);
        var master = await AccountAsync(AccountRole.Master);
        var etags = new Dictionary<string, string?>();
        foreach (var id in new[] { "character:c1", "character:c2", "character:c3" })
        {
            etags[id] = Body(await api.PutAsync(ana, id, null, "*", Doc(id, $"{mark} {id}", shared: true))).GetProperty("etag").GetString();
        }

        Assert.Equal(3, (await SharedNamesAsync(master, mark)).Count);

        await api.PutAsync(ana, "character:c1", etags["character:c1"], null, Doc("character:c1", mark + " character:c1", shared: false));
        await api.PutAsync(ana, "character:c2", etags["character:c2"], null, Doc("character:c2", mark, shared: true, deleted: true));
        Assert.Equal([mark + " character:c3"], await SharedNamesAsync(master, mark));

        await api.DeleteAccountAsync(ana);
        Assert.Empty(await SharedNamesAsync(master, mark));
    }

    [EmulatorFact]
    public async Task Own_Shared_Sheets_Are_Not_Listed__F015_US4()
    {
        var mark = Guid.NewGuid().ToString("N");
        var master = await AccountAsync(AccountRole.Master);
        await fixture.Api().PutAsync(master, "character:c1", null, "*", Doc("character:c1", mark, shared: true));

        Assert.Empty(await SharedNamesAsync(master, mark));
    }
}
