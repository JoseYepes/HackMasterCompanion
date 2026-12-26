using System.Text.Json;
using HackMaster.Api.Storage;

namespace HackMaster.Api.Tests;

/// <summary>Solicitudes de acceso (F029; specs/030-solicitudes-acceso/plan.md) contra el emulador de Cosmos DB.</summary>
[Collection(EmulatorCollection.Name)]
public class AccessRequestTests(EmulatorFixture fixture)
{
    private readonly FakeGitHub _gitHub = new();

    private sealed record Person(string Oid, string Email, string Auth);

    private Person New(string name = "Eva")
    {
        var oid = Guid.NewGuid().ToString();
        var email = $"{oid}@pruebas.example";
        return new(oid, email, "Bearer " + fixture.Tokens.Create(oid, email, name));
    }

    private static JsonElement Body(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement;

    private static string? Error(ApiResult result) => Body(result).GetProperty("error").GetString();

    private async Task<string?> StateAsync(Person person)
    {
        var me = await fixture.Api().MeAsync(person.Auth);
        Assert.Equal((403, "not-invited"), (me.Status, Error(me)));
        return Body(me).GetProperty("request").GetString();
    }

    private async Task<JsonElement?> ListedAsync(Person person)
    {
        var list = await fixture.Api().ListAccessRequestsAsync(fixture.AdminBearer());
        Assert.Equal(200, list.Status);
        return Body(list).EnumerateArray().Where(item => item.GetProperty("id").GetString() == person.Oid).Select(item => (JsonElement?)item).SingleOrDefault();
    }

    [Fact]
    public async Task Every_Route_Asks_For_A_Session__F029_FR001()
    {
        var api = fixture.Api();
        foreach (var result in new[]
        {
            await api.RequestAccessAsync(null),
            await api.WithdrawAccessAsync(null),
            await api.ListAccessRequestsAsync(null),
            await api.AcceptAccessAsync(null, "x"),
            await api.RejectAccessAsync(null, "x"),
        })
        {
            Assert.Equal(401, result.Status);
        }
    }

    [EmulatorFact]
    public async Task Asking_Twice_Is_One_Request_And_One_Notice__F029_US1_1_US1_2_EdgeCases()
    {
        var (eva, api) = (New(), fixture.Api(_gitHub.Box()));
        Assert.Equal("none", await StateAsync(eva));

        Assert.Equal(204, (await api.RequestAccessAsync(eva.Auth)).Status);
        Assert.Equal(204, (await api.RequestAccessAsync(eva.Auth)).Status);

        Assert.Equal("pending", await StateAsync(eva));
        var listed = (await ListedAsync(eva))!.Value;
        Assert.Equal(("Eva", eva.Email), (listed.GetProperty("name").GetString(), listed.GetProperty("email").GetString()));
        Assert.Single(_gitHub.Requests);
        // Pedirlo no da nada: sigue sin poder leer ni guardar.
        Assert.Equal(403, (await api.GetDataAsync(eva.Auth, null)).Status);
        Assert.Equal(403, (await api.ListCompanyAsync(eva.Auth)).Status);
        await api.WithdrawAccessAsync(eva.Auth);
    }

    [EmulatorFact]
    public async Task Accepting_Invites_As_Player_And_Clears_The_Request__F029_US2_1_US2_2_FR003()
    {
        var (eva, api, admin) = (New(), fixture.Api(), fixture.AdminBearer());
        await api.RequestAccessAsync(eva.Auth);
        Assert.NotNull(await ListedAsync(eva));

        Assert.Equal(204, (await api.AcceptAccessAsync(admin, eva.Oid)).Status);

        var me = await api.MeAsync(eva.Auth);
        Assert.Equal((200, "player"), (me.Status, Body(me).GetProperty("role").GetString()));
        Assert.Null(await ListedAsync(eva));
        Assert.Equal(404, (await api.AcceptAccessAsync(admin, eva.Oid)).Status);
        Assert.Equal((409, "already-invited"), (await api.RequestAccessAsync(eva.Auth)) is var again ? (again.Status, Error(again)) : default);
    }

    [EmulatorFact]
    public async Task Rejecting_Forgets_Who_It_Was_And_Cannot_Be_Repeated__F029_US1_4_US2_3_FR004()
    {
        var (eva, api, admin) = (New(), fixture.Api(), fixture.AdminBearer());
        await api.RequestAccessAsync(eva.Auth);

        Assert.Equal(204, (await api.RejectAccessAsync(admin, eva.Oid)).Status);

        Assert.Equal("rejected", await StateAsync(eva));
        Assert.Null(await ListedAsync(eva));
        var left = (await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid))!;
        Assert.Equal((null, null, default(DateTimeOffset)), (left.OwnerName, left.Payload, left.UpdatedAt));
        Assert.Equal((403, "rejected"), (await api.RequestAccessAsync(eva.Auth)) is var again ? (again.Status, Error(again)) : default);
        // Retirarla no borra el rechazo, ni aceptarla después lo salta.
        await api.WithdrawAccessAsync(eva.Auth);
        Assert.Equal("rejected", await StateAsync(eva));
        Assert.Equal(404, (await api.AcceptAccessAsync(admin, eva.Oid)).Status);
        // Cambiar de idea: se invita el correo a mano.
        await api.InviteAsync(admin, eva.Email);
        Assert.Equal(200, (await api.MeAsync(eva.Auth)).Status);
    }

    [EmulatorFact]
    public async Task Deleting_The_Account_Also_Forgets_The_Request__F029_FR008()
    {
        var (eva, api, admin) = (New(), fixture.Api(), fixture.AdminBearer());
        await api.RequestAccessAsync(eva.Auth);
        await api.RejectAccessAsync(admin, eva.Oid);
        await api.InviteAsync(admin, eva.Email);

        Assert.Equal(204, (await api.DeleteAccountAsync(eva.Auth)).Status);

        Assert.Null(await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid));
    }

    [EmulatorFact]
    public async Task An_Old_Withdrawal_Does_Not_Delete_A_Rejection__F029_FR004()
    {
        var (eva, api) = (New(), fixture.Api());
        await api.RequestAccessAsync(eva.Auth);
        var read = (await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid))!;
        await api.RejectAccessAsync(fixture.AdminBearer(), eva.Oid);

        await fixture.Store.DeleteAccessRequestAsync(eva.Oid, ifMatch: read.ETag);

        Assert.Equal("rejected", await StateAsync(eva));
    }

    [EmulatorTheory]
    [InlineData("_requests")]
    [InlineData("../invitations")]
    [InlineData("")]
    [InlineData("no-existe")]
    public async Task Strange_Ids_Find_Nothing__F029_FR002(string id)
    {
        Assert.Equal(404, (await fixture.Api().AcceptAccessAsync(fixture.AdminBearer(), id)).Status);
        Assert.Equal(204, (await fixture.Api().RejectAccessAsync(fixture.AdminBearer(), id)).Status);
    }

    [EmulatorFact]
    public async Task Withdrawing_Leaves_Nothing__F029_FR005()
    {
        var (eva, api) = (New(), fixture.Api());
        await api.RequestAccessAsync(eva.Auth);

        Assert.Equal(204, (await api.WithdrawAccessAsync(eva.Auth)).Status);

        Assert.Equal("none", await StateAsync(eva));
        Assert.Null(await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid));
        Assert.Equal(204, (await api.WithdrawAccessAsync(eva.Auth)).Status);
    }

    [EmulatorFact]
    public async Task Inviting_By_Hand_Clears_The_Request__F029_EdgeCases()
    {
        var (eva, api) = (New(), fixture.Api());
        await api.RequestAccessAsync(eva.Auth);

        await api.InviteAsync(fixture.AdminBearer(), eva.Email);

        Assert.Null(await ListedAsync(eva));
        Assert.Null(await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid));
    }

    [EmulatorFact]
    public async Task Accepting_Someone_Already_Invited_Keeps_The_Role__F029_EdgeCases()
    {
        var (eva, api, admin) = (New(), fixture.Api(), fixture.AdminBearer());
        await api.RequestAccessAsync(eva.Auth);
        await api.InviteAsync(admin, eva.Email, "master");

        Assert.Equal(204, (await api.AcceptAccessAsync(admin, eva.Oid)).Status);

        Assert.Equal("master", Body(await api.MeAsync(eva.Auth)).GetProperty("role").GetString());
    }

    [EmulatorFact]
    public async Task Only_The_Admin_Decides__F029_FR002()
    {
        var (eva, api) = (New(), fixture.Api());
        await api.RequestAccessAsync(eva.Auth);

        foreach (var auth in new[] { eva.Auth, await fixture.InvitedAccountAsync() })
        {
            Assert.Equal(403, (await api.ListAccessRequestsAsync(auth)).Status);
            Assert.Equal(403, (await api.AcceptAccessAsync(auth, eva.Oid)).Status);
            Assert.Equal(403, (await api.RejectAccessAsync(auth, eva.Oid)).Status);
        }

        Assert.Equal("pending", await StateAsync(eva));
        await api.WithdrawAccessAsync(eva.Auth);
    }

    [EmulatorFact]
    public async Task A_Failing_GitHub_Does_Not_Lose_The_Request__F029_EdgeCases()
    {
        var eva = New();
        _gitHub.Down = true;

        Assert.Equal(204, (await fixture.Api(_gitHub.Box()).RequestAccessAsync(eva.Auth)).Status);

        Assert.Equal("pending", await StateAsync(eva));
        await fixture.Api().WithdrawAccessAsync(eva.Auth);
    }

    [EmulatorFact]
    public async Task There_Is_A_Limit_Of_Pending_Requests_And_Of_Notices__F029_FR007()
    {
        var api = fixture.Api(_gitHub.Box());
        var asked = new List<Person>();
        try
        {
            ApiResult result;
            do
            {
                asked.Add(New());
                result = await api.RequestAccessAsync(asked[^1].Auth);
            }
            while (result.Status == 204 && asked.Count <= DataApi.MaxAccessRequests);

            Assert.Equal((429, "too-many"), (result.Status, Error(result)));
            Assert.Equal(DataApi.MaxAccessRequests, (await fixture.Store.ListAccessRequestsAsync()).Count);
            Assert.Equal("none", await StateAsync(asked[^1]));
            Assert.Equal(DataApi.MaxAccessNoticesPerHour, _gitHub.Requests.Count);
        }
        finally
        {
            foreach (var person in asked)
            {
                await api.WithdrawAccessAsync(person.Auth);
            }
        }
    }
}

/// <summary>El aviso de GitHub de una solicitud (F029); no necesita el emulador.</summary>
public class AccessNoticeTests
{
    [Fact]
    public void The_Partition_Cannot_Be_An_Account_And_Names_Are_Cut_Whole__F029()
    {
        Assert.False(HackMaster.Domain.Sync.AccountKeys.IsValidAccountId(CosmosStore.AccessPartition));
        Assert.Equal(new string('x', 100), DataApi.Shorten(new string('x', 130)));
        Assert.Equal(new string('x', 99), DataApi.Shorten(new string('x', 99) + "🎲🎲"));
    }

    [Fact]
    public async Task The_Notice_Says_Nothing_Of_Who_Asks__F029_US3_1_FR006()
    {
        var gitHub = new FakeGitHub();

        await gitHub.Box().NotifyAccessRequestAsync();

        var issue = Assert.Single(gitHub.Requests);
        Assert.Equal((HttpMethod.Post, $"https://api.github.com/repos/{FakeGitHub.Repository}/issues"), (issue.Method, issue.Path));
        Assert.Equal("Solicitud de acceso", issue.Body.GetProperty("title").GetString());
        Assert.Equal("Alguien ha pedido acceso a la aplicación. Ábrela y entra en «Invitaciones» para aceptarlo o rechazarlo.\n\n- Web: pruebas\n", issue.Body.GetProperty("body").GetString());
    }
}
