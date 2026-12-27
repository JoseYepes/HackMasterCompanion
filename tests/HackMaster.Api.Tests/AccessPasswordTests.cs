using System.Text.Json;
using HackMaster.Api.Storage;

namespace HackMaster.Api.Tests;

/// <summary>La contraseña del grupo y su tope de fallos (F031), sin base de datos.</summary>
public class AccessPasswordTests
{
    [Theory]
    [InlineData("Ábrete Sésamo", true)]
    [InlineData("ábrete sésamo", true)]
    [InlineData("ÁBRETE SÉSAMO", true)]
    [InlineData("  ábrete Sésamo\n", true)]
    [InlineData("A\u0301brete Se\u0301samo", true)]
    [InlineData("Abrete Sesamo", false)]
    [InlineData("ábretesésamo", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Case_And_Outer_Spaces_Do_Not_Count__F031_FR002(string? written, bool expected) =>
        Assert.Equal(expected, AccessPassword.Create("Ábrete Sésamo", null)!.Matches(written));

    [Fact]
    public void Strange_Texts_Do_Not_Match_Nor_Fail__F031_FR002()
    {
        var password = AccessPassword.Create("ábrete", " Lo dice Alí ")!;
        Assert.False(password.Matches(new string('a', 100_000)));
        Assert.False(password.Matches("\ud83c"));
        Assert.Equal("Lo dice Alí", password.Hint);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Without_A_Password_There_Is_No_Such_Entrance__F031_FR007(string? password) =>
        Assert.Null(AccessPassword.Create(password, "pista"));

    [Fact]
    public void Five_Failures_Per_Account_And_Hour__F031_FR004()
    {
        var clock = new Clock();
        var attempts = new PasswordAttempts(clock);
        for (var i = 0; i < PasswordAttempts.MaxPerAccount; i++)
        {
            Assert.True(attempts.TryStart("eva"));
        }

        Assert.False(attempts.TryStart("eva"));
        Assert.True(attempts.TryStart("bo"));

        clock.Now += TimeSpan.FromHours(1);
        Assert.True(attempts.TryStart("eva"));
    }

    [Fact]
    public void Attempts_At_The_Same_Time_Do_Not_Avoid_The_Limit__F031_FR004()
    {
        var attempts = new PasswordAttempts(new Clock());
        var started = 0;
        Parallel.For(0, 200, _ =>
        {
            if (attempts.TryStart("eva"))
            {
                Interlocked.Increment(ref started);
            }
        });

        Assert.Equal(PasswordAttempts.MaxPerAccount, started);
    }

    [Fact]
    public void Many_Accounts_Do_Not_Avoid_The_Limit_And_A_Hit_Does_Not_Count__F031_FR004()
    {
        var attempts = new PasswordAttempts(new Clock());
        Assert.True(attempts.TryStart("acierta"));
        attempts.Forget("acierta");
        for (var i = 0; i < PasswordAttempts.MaxInAll; i++)
        {
            Assert.True(attempts.TryStart("cuenta-" + i));
        }

        Assert.False(attempts.TryStart("otra"));
    }

    [Fact]
    public void The_Mark_Of_A_Removed_Person_Hides_The_Email__F031_FR005_FR008()
    {
        var id = CosmosStore.RemovedId("Eva@Pruebas.example ");
        Assert.Equal(CosmosStore.RemovedId("eva@pruebas.example"), id);
        Assert.DoesNotContain("eva", id, StringComparison.OrdinalIgnoreCase);
        Assert.False(HackMaster.Domain.Sync.AccountKeys.IsValidAccountId(id));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

/// <summary>Entrar con la contraseña del grupo (F031) contra el emulador de Cosmos DB.</summary>
[Collection(EmulatorCollection.Name)]
public class EnterWithPasswordTests(EmulatorFixture fixture)
{
    private const string Right = """{"password":"ÁBRETE sésamo"}""";
    private const string Wrong = """{"password":"otra"}""";

    private sealed record Person(string Oid, string Email, string Auth);

    private Person New()
    {
        var oid = Guid.NewGuid().ToString();
        var email = $"{oid}@pruebas.example";
        return new(oid, email, "Bearer " + fixture.Tokens.Create(oid, email, "Eva"));
    }

    private DataApi Open() => fixture.Api(password: AccessPassword.Create("Ábrete Sésamo", "Lo dice Alí"));

    private static JsonElement Body(ApiResult result) => JsonDocument.Parse(result.Json!).RootElement;

    private static (int, string?) Refusal(ApiResult result) => (result.Status, Body(result).GetProperty("error").GetString());

    private static string? Hint(ApiResult me) => Body(me).GetProperty("passwordHint").GetString();

    [Fact]
    public async Task It_Asks_For_A_Session__F031_FR001() =>
        Assert.Equal(401, (await Open().EnterWithPasswordAsync(null, Right)).Status);

    [EmulatorFact]
    public async Task The_Password_Lets_In_As_Player_For_Good__F031_US1_1_US1_2_US2_1_FR003_FR006()
    {
        var (eva, api) = (New(), Open());
        Assert.Equal("Lo dice Alí", Hint(await api.MeAsync(eva.Auth)));
        await api.RequestAccessAsync(eva.Auth);

        Assert.Equal(204, (await api.EnterWithPasswordAsync(eva.Auth, Right)).Status);
        Assert.Equal(204, (await api.EnterWithPasswordAsync(eva.Auth, Wrong)).Status);

        // Sigue dentro aunque se quite la contraseña (FR-007).
        var me = await fixture.Api().MeAsync(eva.Auth);
        Assert.Equal((200, "player"), (me.Status, Body(me).GetProperty("role").GetString()));
        Assert.Null(await fixture.Store.GetAsync(CosmosStore.AccessPartition, eva.Oid));
        var listed = Body(await api.ListInvitationsAsync(fixture.AdminBearer())).EnumerateArray().Single(item => item.GetProperty("email").GetString() == eva.Email);
        Assert.True(listed.GetProperty("byPassword").GetBoolean());
    }

    [EmulatorFact]
    public async Task A_Wrong_Password_Gives_Nothing_And_Is_Limited__F031_US1_4_FR004_SC002()
    {
        var (eva, api) = (New(), Open());
        for (var i = 0; i < PasswordAttempts.MaxPerAccount; i++)
        {
            Assert.Equal((403, "wrong-password"), Refusal(await api.EnterWithPasswordAsync(eva.Auth, Wrong)));
        }

        Assert.Equal((429, "too-many"), Refusal(await api.EnterWithPasswordAsync(eva.Auth, Right)));
        Assert.Equal(403, (await api.GetDataAsync(eva.Auth, null)).Status);
        // Le queda pedir acceso.
        Assert.Equal(204, (await api.RequestAccessAsync(eva.Auth)).Status);
        await api.WithdrawAccessAsync(eva.Auth);
    }

    [EmulatorTheory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("""{"password":7}""")]
    public async Task A_Broken_Body_Is_Refused__F031_FR001(string? body) =>
        Assert.Equal((400, "invalid-json"), Refusal(await Open().EnterWithPasswordAsync(New().Auth, body)));

    [EmulatorFact]
    public async Task Without_Password_In_The_Settings_It_Is_Closed__F031_US2_3_FR007()
    {
        var (eva, api) = (New(), fixture.Api());
        Assert.Null(Hint(await api.MeAsync(eva.Auth)));
        Assert.Equal((404, "password-closed"), Refusal(await api.EnterWithPasswordAsync(eva.Auth, Right)));
    }

    [EmulatorFact]
    public async Task A_Rejection_Is_Not_Skipped__F031_FR005()
    {
        var (eva, api) = (New(), Open());
        await api.RequestAccessAsync(eva.Auth);
        await api.RejectAccessAsync(fixture.AdminBearer(), eva.Oid);

        Assert.Null(Hint(await api.MeAsync(eva.Auth)));
        Assert.Equal((403, "rejected"), Refusal(await api.EnterWithPasswordAsync(eva.Auth, Right)));
    }

    [EmulatorTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Someone_Removed_Only_Comes_Back_If_The_Admin_Wants__F031_US2_2_FR005(bool byRequest)
    {
        var (eva, api, admin) = (New(), Open(), fixture.AdminBearer());
        await api.EnterWithPasswordAsync(eva.Auth, Right);
        await api.UninviteAsync(admin, eva.Email);
        await api.UninviteAsync(admin, eva.Email);

        Assert.Equal((403, "removed"), Refusal(await api.EnterWithPasswordAsync(eva.Auth, Right)));
        Assert.DoesNotContain(Body(await api.ListAccessRequestsAsync(admin)).EnumerateArray(), item => item.GetProperty("id").GetString()!.StartsWith('_'));

        if (byRequest)
        {
            await api.RequestAccessAsync(eva.Auth);
            await api.AcceptAccessAsync(admin, eva.Oid);
        }
        else
        {
            await api.InviteAsync(admin, eva.Email);
        }

        Assert.Equal(200, (await api.MeAsync(eva.Auth)).Status);
        Assert.False(await fixture.Store.IsRemovedAsync(eva.Email));
    }
}
