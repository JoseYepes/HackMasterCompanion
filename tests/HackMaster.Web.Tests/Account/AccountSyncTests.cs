using HackMaster.Domain;
using HackMaster.Domain.Sync;
using HackMaster.Web.Account;

namespace HackMaster.Web.Tests.Account;

/// <summary>Sincronización con la cuenta (F006 US1, US2 y US4; contracts/api.md, contracts/ui.md).</summary>
public class AccountSyncTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeApi _api = new();
    private readonly FakeJs _js = new();
    private readonly AccountSession _session = new();
    private readonly BrowserStore _browser;
    private readonly IndexedStore _indexed;
    private readonly PlayerSuites _suites;
    private readonly PlayerCharacters _characters;
    private AccountUser? _user = new("cuenta-a", "Ana");
    private int _signIns;
    private DateTimeOffset _clock = At;
    private int _signOuts;

    public AccountSyncTests()
    {
        _browser = new BrowserStore(_js, _session);
        _indexed = new IndexedStore(_js, _session);
        _suites = new PlayerSuites(TestData.Create(), _browser, _session);
        _characters = new PlayerCharacters(_indexed, _session);
    }

    private AccountSync NewSync(bool configured = true) => new(
        new AccountAuth(
            configured,
            () => Task.FromResult(_user),
            () => Task.FromResult<string?>("token-de-prueba"),
            () => _signIns++,
            () => _signOuts++),
        _api.Client(),
        _session,
        _browser,
        _indexed,
        _suites,
        _js,
        () => _clock);

    private static Character Pj(string id, string name, DateTimeOffset? updated = null) =>
        new() { Id = id, Name = name, CreatedAt = At, UpdatedAt = updated ?? At };

    private static string SuiteFile(string name, DateTimeOffset updated) =>
        StoredData.Write(new PlayerSuitesFile(StoredData.SuitesVersion, [new PlayerSuite { Slug = TextNormalizer.ToSlug(name), Name = name, CreatedAt = updated, UpdatedAt = updated }]));

    private async Task<SyncState> StateAsync() => SyncState.Read(await _browser.GetAsync("hackmaster.sync")).Value!;

    private static ChronicleEntry Entry(string title = "La cripta") => new(new string('a', 32), title, new DateOnly(2026, 12, 20), null, "Texto", []);

    [Fact]
    public async Task The_Chronicle_Is_Read_Again_Without_Connection_By_The_Same_Account__F025_EdgeCases()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        Assert.Null((_api.Offline = true, await sync.ListChronicleAsync()).Item2);
        _api.Offline = false;
        _api.Chronicle.Add(new System.Text.Json.Nodes.JsonObject
        {
            ["id"] = Entry().Id,
            ["author"] = "Bo",
            ["mine"] = false,
            ["createdAt"] = "2026-12-20T10:00:00+00:00",
            ["etag"] = "e1",
            ["schemaVersion"] = 1,
            ["payload"] = Entry().Write(),
        });

        var online = await sync.ListChronicleAsync();
        _api.Offline = true;
        var offline = await sync.ListChronicleAsync();

        Assert.Equal((false, "Bo", "e1", "La cripta"), (online!.FromDevice, online.Items[0].Author, online.Items[0].ETag, online.Items[0].Entry!.Title));
        Assert.True(offline!.FromDevice);
        Assert.Equal("La cripta", Assert.Single(offline.Items).Entry!.Title);
        // La copia es de esta cuenta, no del dispositivo.
        Assert.NotNull((await _indexed.GetDeviceAsync(AccountKeys.For("hackmaster.chronicle", "cuenta-a"))).Value);
        Assert.Null((await _indexed.GetDeviceAsync("hackmaster.chronicle")).Value);
    }

    [Theory]
    [InlineData(System.Net.HttpStatusCode.Unauthorized, true)]
    [InlineData(System.Net.HttpStatusCode.NotFound, true)]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable, true)]
    [InlineData(System.Net.HttpStatusCode.Forbidden, false)]
    public async Task The_Copy_Is_Kept_Unless_The_Invitation_Is_Gone__F025_FR001(System.Net.HttpStatusCode answer, bool kept)
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await sync.ListChronicleAsync();

        _api.ChronicleAnswer = answer;
        Assert.Equal(kept, await sync.ListChronicleAsync() is { FromDevice: true });

        _api.Offline = true;
        Assert.Equal(kept, await sync.ListChronicleAsync() is not null);
    }

    [Theory]
    [InlineData(null, "If-None-Match", "*")]
    [InlineData("\"e1\"", "If-Match", "\"e1\"")]
    public async Task Saving_An_Entry_Says_What_It_Is_Based_On__F025_FR007(string? etag, string header, string value)
    {
        var sync = NewSync();
        await sync.InitializeAsync();

        Assert.Null(await sync.SaveChronicleAsync(Entry(), etag));

        var request = _api.Requests[^1];
        Assert.Equal("/api/chronicle/" + Entry().Id, request.RequestUri!.AbsolutePath);
        Assert.Equal(value, request.Headers.GetValues(header).Single());
        Assert.Contains("\"schemaVersion\":1", _api.Bodies[^1], StringComparison.Ordinal);

        _api.ChronicleAnswer = System.Net.HttpStatusCode.Conflict;
        Assert.Contains("desde otro sitio", await sync.SaveChronicleAsync(Entry(), etag), StringComparison.Ordinal);
        _api.Offline = true;
        Assert.Contains("conexión", await sync.SaveChronicleAsync(Entry(), etag), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Files_Go_Up_And_Down_As_They_Are__F025_US2_SC003()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.ChronicleAnswer = System.Net.HttpStatusCode.NoContent;

        Assert.Null(await sync.UploadChronicleFileAsync("f1", new ChronicleUpload(Entry().Id, "tesoro.xlsx", [0x50, 0x4B, 3, 4])));

        Assert.Contains("\"content\":\"UEsDBA==\"", _api.Bodies[^1], StringComparison.Ordinal);
        Assert.Equal([0x50, 0x4B, 3, 4], await sync.ReadChronicleFileAsync("f1"));
        Assert.Null(await sync.DeleteChronicleAsync(Entry().Id));
    }

    private static CompanyDocument Charter(string name = "Lucero") => new("charter", AdvancedSheet.Empty.With("charter.name", name));

    [Fact]
    public async Task The_Company_Is_Read_Again_Without_Connection__F026_EdgeCases()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Company.Add(new System.Text.Json.Nodes.JsonObject
        {
            ["id"] = "charter",
            ["author"] = "Bo",
            ["updatedAt"] = "2026-12-20T10:00:00+00:00",
            ["etag"] = "e1",
            ["schemaVersion"] = 1,
            ["payload"] = Charter().Write(),
        });

        var online = await sync.ListCompanyAsync();
        _api.Offline = true;
        var offline = await sync.ListCompanyAsync();

        Assert.Equal((false, "Bo", "e1", Charter()), (online!.FromDevice, online.Items[0].Author, online.Items[0].ETag, online.Items[0].Document));
        Assert.True(offline!.FromDevice);
        Assert.Equal(Charter(), Assert.Single(offline.Items).Document);
        Assert.NotNull((await _indexed.GetDeviceAsync(AccountKeys.For("hackmaster.company", "cuenta-a"))).Value);
    }

    [Fact]
    public async Task Without_Invitation_No_Copy_Of_The_Group_Is_Kept__F026_FR001()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await sync.ListCompanyAsync();
        await sync.ListChronicleAsync();

        _api.CompanyAnswer = System.Net.HttpStatusCode.Forbidden;
        Assert.Null(await sync.ListCompanyAsync());

        _api.Offline = true;
        Assert.Null(await sync.ListCompanyAsync());
        Assert.Null(await sync.ListChronicleAsync());
    }

    [Fact]
    public async Task Without_Invitation_On_Opening_No_Copy_Of_The_Group_Is_Kept__F026_FR001()
    {
        var before = NewSync();
        await before.InitializeAsync();
        await before.ListCompanyAsync();
        await before.ListChronicleAsync();
        var keys = new[] { "hackmaster.company", "hackmaster.chronicle" }.Select(key => AccountKeys.For(key, "cuenta-a")).ToList();
        foreach (var key in keys)
        {
            Assert.NotEqual(string.Empty, (await _indexed.GetDeviceAsync(key)).Value);
        }

        _api.Invited = false;
        var sync = NewSync();
        await sync.InitializeAsync();

        Assert.Equal(AccountState.NotInvited, sync.State);
        foreach (var key in keys)
        {
            Assert.Equal(string.Empty, (await _indexed.GetDeviceAsync(key)).Value);
        }
    }

    [Theory]
    [InlineData(null, "If-None-Match", "*")]
    [InlineData("\"e1\"", "If-Match", "\"e1\"")]
    public async Task Saving_A_Document_Says_What_It_Is_Based_On__F026_FR004(string? etag, string header, string value)
    {
        var sync = NewSync();
        await sync.InitializeAsync();

        Assert.Null(await sync.SaveCompanyAsync(Charter(), etag));

        var request = _api.Requests[^1];
        Assert.Equal("/api/company/charter", request.RequestUri!.AbsolutePath);
        Assert.Equal(value, request.Headers.GetValues(header).Single());
        Assert.Contains("\"schemaVersion\":1,\"content\":{\"fields\":{\"charter.name\":\"Lucero\"}", _api.Bodies[^1], StringComparison.Ordinal);

        _api.CompanyAnswer = System.Net.HttpStatusCode.Conflict;
        Assert.Contains("Alguien ha cambiado", await sync.SaveCompanyAsync(Charter(), etag), StringComparison.Ordinal);
        _api.Offline = true;
        Assert.Contains("conexión", await sync.SaveCompanyAsync(Charter(), etag), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_Configuration_There_Is_No_Session__F006_FR012()
    {
        var sync = NewSync(configured: false);

        await sync.InitializeAsync();

        Assert.Equal(AccountState.NotConfigured, sync.State);
        Assert.Null(_session.AccountId);
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task Signed_Out_Uses_The_Device_Data__F006_FR012()
    {
        _user = null;
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal(AccountState.SignedOut, sync.State);
        Assert.Null(_session.AccountId);
    }

    [Fact]
    public async Task Signed_In_Shows_The_Name_And_Uses_The_Account_Keys__F006_FR001()
    {
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal(AccountState.SignedIn, sync.State);
        Assert.Equal("Ana", sync.Name);
        Assert.Equal("cuenta-a", _session.AccountId);
        Assert.Equal("Bearer token-de-prueba", _api.LastToken);
        Assert.Equal(SyncStatus.Synced, sync.Status);
    }

    [Fact]
    public async Task Token_Goes_In_Its_Own_Header_Not_In_Authorization__F006_T004()
    {
        // La Static Web App sustituye la cabecera Authorization antes de llegar a la función.
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal("Bearer token-de-prueba", _api.LastToken);
        Assert.Null(_api.LastAuthorization);
    }

    [Fact]
    public async Task Not_Invited_Stays_Without_Session__F006_FR003()
    {
        _api.Invited = false;
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal(AccountState.NotInvited, sync.State);
        Assert.Null(_session.AccountId);
    }

    private AccountSync NotInvited(string? request)
    {
        (_api.Invited, _api.AccessRequest) = (false, request);
        return NewSync();
    }

    [Theory]
    [InlineData("none", AccessState.None)]
    [InlineData("pending", AccessState.Pending)]
    [InlineData("rejected", AccessState.Rejected)]
    [InlineData("otra", AccessState.Unknown)]
    [InlineData(null, AccessState.Unknown)]
    public async Task The_Service_Says_How_The_Request_Goes__F029_US1_EdgeCases(string? request, AccessState expected)
    {
        var sync = NotInvited(request);

        await sync.InitializeAsync();

        Assert.Equal((AccountState.NotInvited, expected), (sync.State, sync.Access));
    }

    [Fact]
    public async Task The_Right_Password_Enters__F031_US1_1()
    {
        _api.PasswordHint = "Lo dice Alí";
        var sync = NotInvited("none");
        await sync.InitializeAsync();
        Assert.Equal("Lo dice Alí", sync.PasswordHint);

        Assert.Null(await sync.EnterWithPasswordAsync("ábrete"));

        Assert.Equal(AccountState.SignedIn, sync.State);
        Assert.Contains(_api.Bodies, body => body?.Contains("password", StringComparison.Ordinal) == true);
        // Va en el cuerpo: una dirección queda apuntada en muchos sitios.
        Assert.DoesNotContain(_api.Requests, request => request.RequestUri!.Query.Length > 0 && request.RequestUri.AbsolutePath.Contains("password", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(System.Net.HttpStatusCode.Forbidden, "wrong-password", "Esa no es la contraseña", AccessState.None, true)]
    [InlineData(System.Net.HttpStatusCode.Forbidden, "removed", "se le quitó el acceso", AccessState.None, true)]
    [InlineData(System.Net.HttpStatusCode.Forbidden, "rejected", null, AccessState.Rejected, false)]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests, "too-many", "demasiados intentos", AccessState.None, true)]
    [InlineData(System.Net.HttpStatusCode.NotFound, "password-closed", "Ya no se puede entrar con contraseña", AccessState.None, false)]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable, "unavailable", "Comprueba la conexión", AccessState.None, true)]
    public async Task Each_Refusal_Is_Explained__F031_US1_4_EdgeCases(System.Net.HttpStatusCode status, string error, string? said, AccessState access, bool canRetry)
    {
        (_api.PasswordHint, _api.PasswordAnswer) = ("", (status, error));
        var sync = NotInvited("none");
        await sync.InitializeAsync();

        var problem = await sync.EnterWithPasswordAsync("otra");

        Assert.Equal(said is null, problem is null);
        Assert.Contains(said ?? "", problem ?? "", StringComparison.Ordinal);
        Assert.Equal((AccountState.NotInvited, access, canRetry), (sync.State, sync.Access, sync.PasswordHint is not null));
    }

    [Theory]
    [InlineData(System.Net.HttpStatusCode.NoContent, AccessState.Pending, null)]
    [InlineData(System.Net.HttpStatusCode.Forbidden, AccessState.Rejected, null)]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests, AccessState.None, "demasiadas solicitudes")]
    [InlineData(System.Net.HttpStatusCode.ServiceUnavailable, AccessState.None, "No se ha podido hacer")]
    [InlineData(System.Net.HttpStatusCode.Unauthorized, AccessState.None, "sesión ha caducado")]
    public async Task Asking_For_Access_Says_What_Happened__F029_US1_1_FR007(System.Net.HttpStatusCode answer, AccessState expected, string? problem)
    {
        var sync = NotInvited("none");
        await sync.InitializeAsync();
        _api.AccessAnswer = answer;

        var said = await sync.RequestAccessAsync();

        Assert.Equal((HttpMethod.Post, "/api/access-request"), (_api.Requests[^1].Method, _api.Requests[^1].RequestUri!.AbsolutePath));
        Assert.Equal(expected, sync.Access);
        Assert.Equal(problem is null, said is null);
        Assert.Contains(problem ?? "", said ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_Connection_The_Request_Can_Be_Retried__F029_EdgeCases()
    {
        var sync = NotInvited("none");
        await sync.InitializeAsync();
        _api.Offline = true;

        Assert.Contains("Comprueba la conexión", await sync.RequestAccessAsync(), StringComparison.Ordinal);
        Assert.Contains("Comprueba la conexión", await sync.CheckAccessAsync(), StringComparison.Ordinal);

        _api.Offline = false;
        Assert.Null(await sync.RequestAccessAsync());
        Assert.Equal(AccessState.Pending, sync.Access);
    }

    [Fact]
    public async Task Withdrawing_Does_Not_Hide_A_Rejection__F029_FR005()
    {
        var sync = NotInvited("pending");
        await sync.InitializeAsync();
        _api.AccessRequest = "none";
        Assert.Null(await sync.WithdrawAccessAsync());
        Assert.Equal(AccessState.None, sync.Access);

        _api.AccessRequest = "rejected";
        Assert.Null(await sync.WithdrawAccessAsync());
        Assert.Equal(AccessState.Rejected, sync.Access);
    }

    [Fact]
    public async Task Once_Accepted_Checking_Enters__F029_US1_3()
    {
        var sync = NotInvited("pending");
        await sync.InitializeAsync();
        await sync.CheckAccessAsync();
        Assert.Equal((AccountState.NotInvited, AccessState.Pending), (sync.State, sync.Access));

        _api.Invited = true;
        Assert.Null(await sync.CheckAccessAsync());

        Assert.Equal(AccountState.SignedIn, sync.State);
        Assert.Equal("cuenta-a", _session.AccountId);
    }

    [Fact]
    public async Task Coming_Back_Tells_It_Was_Accepted_But_Does_Not_Switch_The_Account__F029_US1_3()
    {
        var sync = NotInvited("pending");
        await sync.InitializeAsync();
        _api.Invited = true;
        _clock = At.AddMinutes(1);

        await sync.SyncOnReturnAsync();

        Assert.Equal((AccountState.NotInvited, AccessState.Accepted), (sync.State, sync.Access));
        Assert.Null(_session.AccountId);
        Assert.Null(await sync.CheckAccessAsync());
        Assert.Equal(AccountState.SignedIn, sync.State);
    }

    [Fact]
    public async Task Withdrawing_Once_Accepted_Does_Not_Enter__F029_US1_3()
    {
        var sync = NotInvited("pending");
        await sync.InitializeAsync();
        (_api.Invited, _api.AccessAnswer) = (true, System.Net.HttpStatusCode.Conflict);

        Assert.Null(await sync.WithdrawAccessAsync());

        Assert.Equal((AccountState.NotInvited, AccessState.Accepted), (sync.State, sync.Access));
        Assert.Null(_session.AccountId);
    }

    [Fact]
    public async Task Coming_Back_Without_Connection_Does_Not_Delay_The_Next_Check__F029_EdgeCases()
    {
        var sync = NotInvited("pending");
        await sync.InitializeAsync();
        (_api.Offline, _clock) = (true, At.AddMinutes(1));
        await sync.SyncOnReturnAsync();
        (_api.Offline, _api.Invited, _clock) = (false, true, At.AddMinutes(1).AddSeconds(1));

        await sync.SyncOnReturnAsync();

        Assert.Equal(AccessState.Accepted, sync.Access);
    }

    [Fact]
    public async Task An_Answer_For_Another_Account_Is_Ignored__F029_FR001()
    {
        var sync = NotInvited("none");
        await sync.InitializeAsync();
        _api.DuringMe = () => sync.SignOutAsync();

        Assert.Null(await sync.CheckAccessAsync());

        Assert.Equal((AccountState.SignedOut, null), (sync.State, sync.AccountId));
    }

    [Fact]
    public async Task The_Requests_Are_Counted_When_The_Service_Comes_Back__F029_US2_1()
    {
        _api.IsAdmin = true;
        _api.AccessRequests.Add(new System.Text.Json.Nodes.JsonObject { ["id"] = "cuenta-e", ["name"] = "Eva", ["email"] = "eva@pruebas.example", ["requestedAt"] = "2026-12-26T10:00:00+00:00" });
        _api.Down = true;
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Down = false;

        await sync.SyncNowAsync();

        Assert.Equal(1, sync.PendingAccessRequests);
    }

    [Fact]
    public async Task The_Admin_Counts_And_Decides_The_Requests__F029_US2()
    {
        _api.IsAdmin = true;
        _api.AccessRequests.Add(new System.Text.Json.Nodes.JsonObject { ["id"] = "cuenta-e", ["name"] = "Eva", ["email"] = "eva@pruebas.example", ["requestedAt"] = "2026-12-26T10:00:00+00:00" });
        var sync = NewSync();
        await sync.InitializeAsync();
        Assert.Equal(1, sync.PendingAccessRequests);

        Assert.Equal(new AccessRequestInfo("cuenta-e", "Eva", "eva@pruebas.example", new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero)), Assert.Single((await sync.ListAccessRequestsAsync())!));
        Assert.Null(await sync.AcceptAccessAsync("cuenta-e"));
        Assert.Equal((HttpMethod.Put, "/api/access-requests/cuenta-e"), (_api.Requests[^1].Method, _api.Requests[^1].RequestUri!.AbsolutePath));
        Assert.Null(await sync.RejectAccessAsync("cuenta-e"));
        Assert.Equal((HttpMethod.Delete, "/api/access-requests/cuenta-e"), (_api.Requests[^1].Method, _api.Requests[^1].RequestUri!.AbsolutePath));

        _api.AccessAnswer = System.Net.HttpStatusCode.NotFound;
        Assert.Contains("ya no está", await sync.AcceptAccessAsync("cuenta-e"), StringComparison.Ordinal);
        _api.AccessRequests.Clear();
        _clock = At.AddMinutes(1);
        await sync.SyncOnReturnAsync();
        Assert.Equal(0, sync.PendingAccessRequests);
    }

    [Fact]
    public async Task A_Player_Does_Not_Ask_For_The_Requests__F029_FR002()
    {
        await NewSync().InitializeAsync();

        Assert.DoesNotContain(_api.Requests, request => request.RequestUri!.AbsolutePath.StartsWith("/api/access", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_Local_Change_Goes_To_The_Account__F006_FR004()
    {
        var sync = NewSync();
        await sync.InitializeAsync();

        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();

        var put = Assert.Single(_api.Puts);
        Assert.Equal("/api/data/character%3Ac1", put.RequestUri!.AbsolutePath);
        Assert.Contains("Brunilda", _api.Docs["character:c1"]["payload"]!.GetValue<string>());
        Assert.Equal(SyncStatus.Synced, sync.Status);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task Edits_And_Deletions_Use_The_Known_Version__F006_FR005()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();

        await _characters.SaveAsync(Pj("c1", "Brunilda la Roja"));
        await sync.WhenIdleAsync();
        await _characters.DeleteAsync("c1");
        await sync.WhenIdleAsync();

        Assert.Equal(3, _api.Puts.Count());
        Assert.True(_api.Docs["character:c1"]["deleted"]!.GetValue<bool>());
        Assert.Equal(SyncStatus.Synced, sync.Status);
    }

    [Fact]
    public async Task Offline_Changes_Wait_And_Go_Up_When_The_Connection_Returns__F006_FR005()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = true;

        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();

        Assert.Equal(SyncStatus.Pending, sync.Status);
        Assert.Single((await StateAsync()).Pending);
        Assert.Single(_characters.Characters);

        _api.Offline = false;
        await sync.SyncNowAsync();

        Assert.Equal(SyncStatus.Synced, sync.Status);
        Assert.True(_api.Docs.ContainsKey("character:c1"));
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task Service_Down_Shows_It_And_Loses_Nothing__F006_Edge_Unavailable()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Down = true;

        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();

        Assert.Equal(SyncStatus.Failed, sync.Status);
        Assert.Single((await StateAsync()).Pending);
    }

    [Fact]
    public async Task Returning_To_The_App_Brings_The_Changes_From_Another_Device__F006_FR006()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Seed("character:c9", SyncKinds.Character, StoredData.CharactersVersion, At.AddMinutes(1),
            System.Text.Json.JsonSerializer.Serialize(Pj("c9", "Del móvil"), GameDataJson.Options));
        _clock = At.AddMinutes(1);

        await sync.SyncOnReturnAsync();
        await _characters.LoadAsync();

        Assert.Equal(["Del móvil"], _characters.Characters.Select(c => c.Name));
    }

    [Fact]
    public async Task Returning_Again_Within_10_Seconds_Does_Not_Ask_Again__F006_FR006()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _clock = At.AddMinutes(1);
        await sync.SyncOnReturnAsync();
        var pulls = PullCount();

        _clock = At.AddMinutes(1).AddSeconds(9);
        await sync.SyncOnReturnAsync();
        Assert.Equal(pulls, PullCount());

        _clock = At.AddMinutes(1).AddSeconds(11);
        await sync.SyncOnReturnAsync();
        Assert.Equal(pulls + 1, PullCount());
    }

    [Fact]
    public async Task A_Failed_Return_Does_Not_Block_The_Next_One__F006_FR006()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = true;
        _clock = At.AddMinutes(1);
        await sync.SyncOnReturnAsync();
        _api.Seed("character:c9", SyncKinds.Character, StoredData.CharactersVersion, At.AddMinutes(1),
            System.Text.Json.JsonSerializer.Serialize(Pj("c9", "Del móvil"), GameDataJson.Options));

        // El móvil vuelve a tener red justo después (`online`), dentro de los 10 s.
        _api.Offline = false;
        _clock = At.AddMinutes(1).AddSeconds(2);
        await sync.SyncOnReturnAsync();
        await _characters.LoadAsync();

        Assert.Equal(["Del móvil"], _characters.Characters.Select(c => c.Name));
    }

    [Fact]
    public async Task Returning_Without_Session_Asks_Nothing__F006_FR012()
    {
        _user = null;
        var sync = NewSync();
        await sync.InitializeAsync();

        await sync.SyncOnReturnAsync();

        Assert.Empty(_api.Requests);
    }

    private int PullCount() => _api.Requests.Count(r => r.Method == HttpMethod.Get && r.RequestUri!.AbsolutePath == "/api/data");

    [Fact]
    public async Task Opening_Brings_The_Changes_From_Another_Device__F006_FR006()
    {
        _api.Seed("character:c9", SyncKinds.Character, StoredData.CharactersVersion, At,
            System.Text.Json.JsonSerializer.Serialize(Pj("c9", "Del móvil"), GameDataJson.Options));
        _api.Seed("suite:del-movil", SyncKinds.Suite, StoredData.SuitesVersion, At,
            System.Text.Json.JsonSerializer.Serialize(new PlayerSuite { Slug = "del-movil", Name = "Del móvil", CreatedAt = At, UpdatedAt = At }, GameDataJson.Options));
        var sync = NewSync();

        await sync.InitializeAsync();
        await _characters.LoadAsync();
        await _suites.LoadAsync();

        Assert.Equal(["Del móvil"], _characters.Characters.Select(c => c.Name));
        Assert.Equal(["Del móvil"], _suites.Suites.Select(s => s.Name));
        Assert.Empty(_api.Puts);
    }

    [Fact]
    public async Task Data_From_The_Account_Notifies_The_Pages_Even_If_The_Status_Stays_The_Same__F006_FR004()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        Assert.Equal(SyncStatus.Synced, sync.Status);
        var changes = 0;
        sync.Changed += () => changes++;
        _api.Seed("character:c9", SyncKinds.Character, StoredData.CharactersVersion, At.AddMinutes(1),
            System.Text.Json.JsonSerializer.Serialize(Pj("c9", "Del móvil"), GameDataJson.Options));

        await sync.SyncNowAsync();

        Assert.Equal(SyncStatus.Synced, sync.Status);
        Assert.True(changes > 0);
    }

    [Fact]
    public async Task Later_Opening_Asks_Only_For_What_Changed__F006_FR006()
    {
        // Con un dato en la cuenta, la hora de la API avanza y la siguiente lectura no pide todo.
        _api.Seed("character:c1", SyncKinds.Character, StoredData.CharactersVersion, At,
            System.Text.Json.JsonSerializer.Serialize(Pj("c1", "Uno"), GameDataJson.Options));
        var sync = NewSync();
        await sync.InitializeAsync();
        var since = (await StateAsync()).LastSync;

        await sync.SyncNowAsync();

        Assert.NotNull(since);
        Assert.True(since!.Value.ToUnixTimeSeconds() > 0);
        var query = _api.Requests.Last(r => r.RequestUri!.AbsolutePath == "/api/data").RequestUri!.Query;
        Assert.Equal($"since={since.Value.ToUnixTimeSeconds()}", System.Web.HttpUtility.ParseQueryString(query).ToString());
    }

    [Fact]
    public async Task Conflict_Keeps_The_Newest_And_Warns__F006_FR007()
    {
        var sync = NewSync();
        var warnings = new List<string>();
        sync.Warning += warnings.Add;
        await sync.InitializeAsync();
        _api.Offline = true;
        await _characters.SaveAsync(Pj("c1", "Del ordenador"));
        await sync.WhenIdleAsync();
        _api.Offline = false;
        _api.Seed("character:c1", SyncKinds.Character, StoredData.CharactersVersion, At.AddMinutes(5),
            System.Text.Json.JsonSerializer.Serialize(Pj("c1", "Del móvil"), GameDataJson.Options));

        await sync.SyncNowAsync();
        await _characters.LoadAsync();

        Assert.Equal(["Del móvil"], _characters.Characters.Select(c => c.Name));
        Assert.Contains(warnings, w => w.Contains("Del móvil", StringComparison.Ordinal));
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task Rejected_Push_Of_A_Newer_Local_Change_Is_Resent__F006_FR007()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Seed("character:c1", SyncKinds.Character, StoredData.CharactersVersion, At.AddMinutes(-5),
            System.Text.Json.JsonSerializer.Serialize(Pj("c1", "Vieja de la nube"), GameDataJson.Options));

        await _characters.SaveAsync(Pj("c1", "Nueva"));
        await sync.WhenIdleAsync();

        Assert.Contains("Nueva", _api.Docs["character:c1"]["payload"]!.GetValue<string>());
        Assert.Equal(SyncStatus.Synced, sync.Status);
    }

    [Fact]
    public async Task A_Save_During_A_Pull_Does_Not_Delete_What_The_Pull_Brings__F006_FR007()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Seed("suite:del-movil", SyncKinds.Suite, StoredData.SuitesVersion, At,
            System.Text.Json.JsonSerializer.Serialize(new PlayerSuite { Slug = "del-movil", Name = "Del movil", CreatedAt = At, UpdatedAt = At }, GameDataJson.Options));
        Task<SuiteSaveResult>? save = null;
        _api.DuringPull = () => save = _suites.SaveAsync("Del ordenador", [new SuiteComponentRef(ElementKind.Skill, "botanica"), new SuiteComponentRef(ElementKind.Skill, "zoologia")], [Ability.INT], null, At);

        await sync.SyncNowAsync();
        Assert.Null((await save!).Problem);
        await sync.WhenIdleAsync();
        await _suites.LoadAsync();

        Assert.False(_api.Docs["suite:del-movil"]["deleted"]!.GetValue<bool>());
        Assert.True(_api.Docs.ContainsKey("suite:del-ordenador"));
        Assert.Equal(["Del movil", "Del ordenador"], _suites.Suites.Select(s => s.Name).Order());
    }

    [Fact]
    public async Task What_Is_Saved_While_Connecting_Goes_To_The_Account__F006_FR004()
    {
        var first = NewSync();
        await first.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Se cambia"));
        await _characters.SaveAsync(Pj("c2", "Se borra"));
        await first.WhenIdleAsync();
        first.Dispose();

        var sync = NewSync();
        _api.DuringMe = async () =>
        {
            Assert.Equal(AccountState.Connecting, sync.State);
            await _characters.SaveAsync(Pj("c1", "Cambiada al conectar", At.AddMinutes(1)));
            await _characters.DeleteAsync("c2");
            await _browser.SetAsync(LocalDocs.RollsKey, StoredData.Write(RollHistoryFile.Empty));
        };
        await sync.InitializeAsync();
        await sync.WhenIdleAsync();

        Assert.Contains("Cambiada al conectar", _api.Docs["character:c1"]["payload"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.True(_api.Docs["character:c2"]["deleted"]!.GetValue<bool>());
        Assert.Contains(_api.Docs.Values, d => d["kind"]!.GetValue<string>() == SyncKinds.Rolls);
        Assert.Empty((await StateAsync()).Pending);
        Assert.Equal(SyncStatus.Synced, sync.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task What_Is_Saved_While_Connecting_Waits_If_The_Connection_Fails__F006_FR005(bool offline)
    {
        var sync = NewSync();
        _api.DuringMe = async () =>
        {
            await _characters.SaveAsync(Pj("c1", "Al conectar"));
            _api.Offline = offline;
            _api.Invited = offline;
        };
        await sync.InitializeAsync();
        await sync.WhenIdleAsync();
        sync.Dispose();
        Assert.Empty(_api.Docs);

        // Al volver a abrir la aplicación, con conexión y con la cuenta invitada, sube.
        (_api.Offline, _api.Invited) = (false, true);
        var again = NewSync();
        await again.InitializeAsync();
        await again.WhenIdleAsync();

        Assert.True(_api.Docs.ContainsKey("character:c1"));
    }

    [Fact]
    public async Task Connecting_Again_With_The_Same_Account_Keeps_What_Was_Waiting__F006_FR005()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = true;
        await _characters.SaveAsync(Pj("c1", "Sin conexión"));
        await sync.WhenIdleAsync();
        _api.Offline = false;
        _api.DuringMe = () => _characters.SaveAsync(Pj("c2", "Al conectar"));

        await sync.InitializeAsync();
        await sync.WhenIdleAsync();

        Assert.True(_api.Docs.ContainsKey("character:c1") && _api.Docs.ContainsKey("character:c2"));
    }

    [Fact]
    public async Task What_Is_Saved_As_The_Session_Starts_Also_Goes_To_The_Account__F006_FR004()
    {
        // Nada más fijarse la cuenta, antes de haber leído lo que hay en el dispositivo.
        var sync = NewSync();
        Task? save = null;
        _session.Changed += () => save ??= Task.WhenAll(
            _characters.SaveAsync(Pj("c1", "Al empezar")),
            _browser.SetAsync(LocalDocs.RollsKey, StoredData.Write(RollHistoryFile.Empty)));

        await sync.InitializeAsync();
        await save!;
        await sync.WhenIdleAsync();

        Assert.True(_api.Docs.ContainsKey("character:c1"));
        Assert.Contains(_api.Docs.Values, d => d["kind"]!.GetValue<string>() == SyncKinds.Rolls);
    }

    /// <summary>Dos fichas ya sincronizadas con la cuenta, y la sesión sin iniciar.</summary>
    private async Task SeedTwoSyncedSheetsAsync()
    {
        var first = NewSync();
        await first.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Antes"));
        await _characters.SaveAsync(Pj("c2", "Otra"));
        await first.WhenIdleAsync();
        await first.SyncNowAsync();
        first.Dispose();
        _session.SetAccount(null);
        _clock = At.AddMinutes(5);
    }

    [Fact]
    public async Task Changing_And_Deleting_Synced_Sheets_As_The_Session_Starts_Reaches_The_Account__F006_FR004()
    {
        await SeedTwoSyncedSheetsAsync();
        var sync = NewSync();
        var warnings = new List<string>();
        sync.Warning += warnings.Add;
        Task? save = null;
        _session.Changed += () => save ??= Task.WhenAll(
            _characters.SaveAsync(Pj("c1", "Editada pronto", At.AddMinutes(5))),
            _characters.DeleteAsync("c2"));

        await sync.InitializeAsync();
        await save!;
        await sync.WhenIdleAsync();

        Assert.Empty(warnings);
        Assert.Contains("Editada pronto", _api.Docs["character:c1"]["payload"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.True(_api.Docs["character:c2"]["deleted"]!.GetValue<bool>());
    }

    [Fact]
    public async Task A_Save_Halfway_When_The_Session_Starts_Stays_On_The_Device__F006_FR009()
    {
        await SeedTwoSyncedSheetsAsync();
        await _characters.SaveAsync(Pj("d1", "Del dispositivo"));
        var sync = NewSync();
        Task? init = null;

        await _characters.SaveAsync(Pj("d1", "Del dispositivo, cambiada"), SaveMode.Upsert, (changed, _) =>
        {
            init = sync.InitializeAsync();
            return changed;
        });
        await init!;
        await sync.WhenIdleAsync();
        await _characters.LoadAsync();

        Assert.False(_api.Docs.ContainsKey("character:d1"));
        Assert.Equal(["c1", "c2"], _characters.Characters.Select(c => c.Id).Order());
        Assert.Contains("cambiada", (await _indexed.GetDeviceAsync(LocalDocs.CharactersKey)).Value, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Going_To_Another_Account_And_Back_Does_Not_Mix_Them__F006_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "De Ana"));
        await sync.WhenIdleAsync();
        var known = (await StateAsync()).Known.Count;
        Task? back = null;
        _js.OnGet = key =>
        {
            if (back is null && key.Contains("cuenta-b", StringComparison.Ordinal))
            {
                _user = new("cuenta-a", "Ana");
                back = sync.InitializeAsync();
            }
        };
        _user = new("cuenta-b", "Bo");

        await sync.InitializeAsync();
        await back!;
        await _characters.SaveAsync(Pj("c1", "De Ana, cambiada", At.AddMinutes(1)));
        await sync.WhenIdleAsync();

        Assert.Equal("cuenta-a", _session.AccountId);
        Assert.Equal(known, (await StateAsync()).Known.Count);
        Assert.Contains("cambiada", _api.Docs["character:c1"]["payload"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unreadable_Sync_State_Keeps_Local_Edits_And_Backs_Up_The_Old_One__F006_Edge_Unreadable()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = true;
        await _characters.SaveAsync(Pj("c1", "Editada sin conexión", At.AddMinutes(10)));
        await sync.WhenIdleAsync();
        _api.Offline = false;
        _api.Seed("character:c1", SyncKinds.Character, StoredData.CharactersVersion, At,
            System.Text.Json.JsonSerializer.Serialize(Pj("c1", "Vieja de la nube"), GameDataJson.Options));
        _js.Local["hackmaster.u.cuenta-a.sync"] = "estropeado";

        var again = NewSync();
        await again.InitializeAsync();
        await again.WhenIdleAsync();
        await _characters.LoadAsync();

        Assert.Equal(["Editada sin conexión"], _characters.Characters.Select(c => c.Name));
        Assert.Contains("Editada sin conexión", _api.Docs["character:c1"]["payload"]!.GetValue<string>());
        Assert.Equal("estropeado", _js.Local["hackmaster.u.cuenta-a.sync.roto"]);
    }

    [Fact]
    public async Task Not_Invited_Shows_The_Account_Id_For_The_Admin__F006_FR003()
    {
        _api.Invited = false;
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal("cuenta-a", sync.AccountId);
    }

    [Fact]
    public async Task Signing_Out_Goes_Back_To_The_Device_Data__F006_US1()
    {
        var sync = NewSync();
        await sync.InitializeAsync();

        await sync.SignOutAsync();

        Assert.Null(_session.AccountId);
        Assert.Equal(1, _signOuts);
    }

    [Fact]
    public async Task First_Session_Offers_To_Upload_The_Device_Data__F006_US4()
    {
        await _browser.SetAsync("hackmaster.suites", SuiteFile("Del dispositivo", At));
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.True(sync.NeedsDeviceChoice);
        Assert.False(sync.AccountHasData);
    }

    [Fact]
    public async Task Without_Device_Data_Nothing_Is_Asked__F006_US4()
    {
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.False(sync.NeedsDeviceChoice);
    }

    [Fact]
    public async Task Uploading_Adds_Device_Data_Keeping_The_Newest__F006_FR010()
    {
        await _browser.SetAsync("hackmaster.suites", SuiteFile("Del dispositivo", At));
        await _indexed.SetAsync("hackmaster.characters", StoredData.Write(new CharactersFile(StoredData.CharactersVersion, [Pj("c1", "Vieja del dispositivo", At.AddDays(-1)), Pj("c2", "Solo del dispositivo")])));
        _api.Seed("character:c1", SyncKinds.Character, StoredData.CharactersVersion, At,
            System.Text.Json.JsonSerializer.Serialize(Pj("c1", "De la cuenta"), GameDataJson.Options));
        var sync = NewSync();
        await sync.InitializeAsync();
        Assert.True(sync.AccountHasData);

        await sync.UploadDeviceDataAsync();
        await sync.WhenIdleAsync();
        await _characters.LoadAsync();
        await _suites.LoadAsync();

        Assert.Equal(["De la cuenta", "Solo del dispositivo"], _characters.Characters.Select(c => c.Name));
        Assert.Equal(["Del dispositivo"], _suites.Suites.Select(s => s.Name));
        Assert.True(_api.Docs.ContainsKey("suite:del-dispositivo"));
        Assert.False(sync.NeedsDeviceChoice);
    }

    [Fact]
    public async Task Keeping_Device_Data_Apart_Touches_Nothing_And_Is_Not_Asked_Again__F006_FR010()
    {
        await _browser.SetAsync("hackmaster.suites", SuiteFile("Del dispositivo", At));
        var sync = NewSync();
        await sync.InitializeAsync();

        await sync.KeepDeviceDataAsync();
        await sync.WhenIdleAsync();

        Assert.False(sync.NeedsDeviceChoice);
        Assert.Empty(_api.Puts);
        _session.SetAccount(null);
        await _suites.LoadAsync();
        Assert.Equal(["Del dispositivo"], _suites.Suites.Select(s => s.Name));

        var again = NewSync();
        await again.InitializeAsync();
        Assert.False(again.NeedsDeviceChoice);
    }

    [Fact]
    public async Task Theme_Change_Goes_To_The_Account_And_Comes_Back__F006_FR004()
    {
        var sync = NewSync();
        await sync.InitializeAsync();

        await sync.ThemeChangedAsync("dark");
        await sync.WhenIdleAsync();

        Assert.Contains("dark", _api.Docs["theme:main"]["payload"]!.GetValue<string>());

        _api.Seed("theme:main", SyncKinds.Theme, 1, At.AddHours(1), """{"schemaVersion":1,"mode":"light"}""");
        await sync.SyncNowAsync();
        Assert.Equal("light", _js.Theme);
    }

    [Fact]
    public async Task Export_Downloads_A_File_And_Delete_Clears_The_Cloud__F006_FR011()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();

        Assert.Null(await sync.DownloadAccountDataAsync());
        Assert.Equal(["hackmaster-cuenta.json"], _js.Downloads);
        Assert.Null(await sync.DeleteAccountAsync());

        Assert.Empty(_api.Docs);
        Assert.Equal(1, _signOuts);
        _session.SetAccount("cuenta-a");
        await _characters.LoadAsync();
        Assert.Single(_characters.Characters);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Another_Device_Does_Not_Upload_A_Deleted_Account__F006_FR011(bool savesFirst)
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();
        _api.DeleteElsewhere();

        if (savesFirst)
        {
            // Aún no sabe que se ha borrado: guarda y sube.
            await _characters.SaveAsync(Pj("c1", "Brunilda II"));
            await sync.WhenIdleAsync();
        }

        await sync.SyncNowAsync();
        await _characters.SaveAsync(Pj("c2", "Cid"));
        await sync.WhenIdleAsync();
        await sync.SyncNowAsync();

        Assert.Empty(_api.Docs);
        Assert.True(sync.AccountWasDeleted);
        Assert.Equal(SyncStatus.Synced, sync.Status);
        Assert.Equal(2, _characters.Characters.Count);

        // Al abrir de nuevo sigue igual.
        var again = NewSync();
        await again.InitializeAsync();
        Assert.True(again.AccountWasDeleted);
        Assert.Empty(_api.Docs);
    }

    [Fact]
    public async Task A_Deleted_Account_Can_Be_Used_Again_With_What_The_Device_Has__F006_FR011()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.WhenIdleAsync();
        _api.DeleteElsewhere();
        await sync.SyncNowAsync();
        await _characters.SaveAsync(Pj("c2", "Cid"));

        await sync.RestoreAccountAsync();
        await sync.WhenIdleAsync();

        Assert.False(sync.AccountWasDeleted);
        Assert.Equal(["character:c1", "character:c2"], _api.Docs.Keys.Order());
        await _characters.SaveAsync(Pj("c3", "Dora"));
        await sync.WhenIdleAsync();
        Assert.Contains("character:c3", _api.Docs.Keys);
    }

    [Fact]
    public async Task Deleting_Says_So_Once_And_Uploads_Nothing_When_Coming_Back__F006_FR011()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.DeleteAccountAsync();

        Assert.True(await sync.TakeAccountDeletedAsync());
        Assert.False(await sync.TakeAccountDeletedAsync());
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda II"));
        await sync.WhenIdleAsync();
        Assert.True(sync.AccountWasDeleted);
        Assert.Empty(_api.Docs);
    }

    [Fact]
    public async Task Opening_Offline_With_The_Account_Deleted_Leaves_Nothing_Pending__F006_FR011()
    {
        var first = NewSync();
        await first.InitializeAsync();
        _api.DeleteElsewhere();
        await first.SyncNowAsync();
        _api.Offline = true;
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = false;

        await sync.SyncNowAsync();

        Assert.True(sync.AccountWasDeleted);
        Assert.Equal(SyncStatus.Synced, sync.Status);
    }

    [Fact]
    public async Task A_Later_Sign_Out_Does_Not_Say_The_Account_Was_Deleted__F006_FR011()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await sync.DeleteAccountAsync();
        // No llega a volver de la página de Entra; más tarde entra y sale con normalidad.
        await sync.InitializeAsync();
        await sync.RestoreAccountAsync();
        await sync.SignOutAsync();

        Assert.False(await sync.TakeAccountDeletedAsync());
    }

    [Fact]
    public async Task Using_The_Account_Again_Keeps_The_Rolls_Another_Device_Uploaded__F006_FR011()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _browser.SetAsync(LocalDocs.RollsKey, StoredData.Write(RollHistoryFile.Empty));
        await sync.WhenIdleAsync();
        _api.DeleteElsewhere();
        await sync.SyncNowAsync();
        // Otro dispositivo ya ha vuelto a usarla y ha tirado dados.
        _api.Seed("rolls:main", SyncKinds.Rolls, StoredData.RollsVersion, At.AddMinutes(1), StoredData.Write(RollHistoryFile.Empty));
        var theirs = _api.Docs["rolls:main"]["etag"]!.GetValue<string>();
        _clock = At.AddHours(1);

        await sync.RestoreAccountAsync();
        await sync.WhenIdleAsync();

        Assert.Equal(theirs, _api.Docs["rolls:main"]["etag"]!.GetValue<string>());
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task A_Mode_Change_During_A_Read_Is_Not_Lost__F006_FR007()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Seed("theme:main", SyncKinds.Theme, 1, At.AddHours(1), """{"schemaVersion":1,"mode":"light"}""");
        _api.DuringPull = () => _clock = At.AddHours(2);

        await Task.WhenAll(sync.SyncNowAsync(), sync.ThemeChangedAsync("dark"));
        await sync.WhenIdleAsync();

        Assert.Contains("dark", _api.Docs["theme:main"]["payload"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task An_Older_Api_Without_Generation_Works_As_Before__F006_FR011()
    {
        _api.Generation = null;
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Brunilda"));
        await sync.SyncNowAsync();

        Assert.Single(_api.Docs);
        Assert.False(sync.AccountWasDeleted);
        Assert.All(_api.Puts, put => Assert.False(put.Headers.Contains(ApiHeaders.Generation)));
    }

    [Theory]
    [InlineData(1, "De aquí")]
    [InlineData(-1, "De la nube")]
    public async Task A_Save_While_Cloud_Data_Waits_Is_Not_Covered__F006_FR007(int hours, string expected)
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        await _characters.SaveAsync(Pj("c1", "Primera"));
        await sync.WhenIdleAsync();
        var json = StoredData.Write(new CharactersFile(StoredData.CharactersVersion, [Pj("c1", "De la nube")]));
        var payload = LocalDocs.Split(LocalDocs.CharactersKey, json, At)!.Single();
        _api.Seed("character:c1", SyncKinds.Character, payload.SchemaVersion, At.AddHours(5), payload.Payload);

        // Una ficha se está guardando (tiene el turno) cuando llega otra versión de la nube.
        await _session.DataGate.WaitAsync();
        var pull = sync.SyncNowAsync();
        Assert.False(pull.IsCompleted);
        _clock = At.AddHours(5 + hours);
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(new CharactersFile(StoredData.CharactersVersion, [Pj("c1", "De aquí")])));
        _session.DataGate.Release();
        await pull;
        await sync.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal(expected, Assert.Single(_characters.Characters).Name);
        Assert.Contains(expected, _api.Docs["character:c1"]["payload"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task Admin_Manages_Invitations__F006_FR003()
    {
        _api.IsAdmin = true;
        var sync = NewSync();
        await sync.InitializeAsync();

        var list = await sync.ListInvitationsAsync();

        Assert.True(sync.IsAdmin);
        Assert.Equal(["bo@pruebas.example"], list!.Select(i => i.Email));
        Assert.Equal(AccountRole.Admin, sync.Role);
        Assert.Equal(AccountRole.Player, list!.Single().AccountRole);
        Assert.Null(await sync.InviteAsync("cid@pruebas.example", AccountRole.Master));
        Assert.EndsWith("/api/invitations/cid%40pruebas.example?role=master", _api.Requests[^1].RequestUri!.AbsoluteUri, StringComparison.Ordinal);
        Assert.Null(await sync.UninviteAsync("bo@pruebas.example"));
    }

    [Theory]
    [InlineData("player", AccountRole.Player)]
    [InlineData("master", AccountRole.Master)]
    [InlineData("admin", AccountRole.Admin)]
    [InlineData("otro", AccountRole.Player)]
    [InlineData(null, AccountRole.Player)]
    public async Task The_Role_Comes_From_The_Service__F015_FR001_FR004(string? role, AccountRole expected)
    {
        _api.Role = role;
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.Equal(expected, sync.Role);
        await sync.SignOutAsync();
        Assert.Equal(AccountRole.Player, sync.Role);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_Role_Arrives_When_The_Connection_Returns__F015_FR005(bool offline)
    {
        _api.Role = "admin";
        _api.Offline = offline;
        _api.Down = !offline;
        var sync = NewSync();
        Assert.False(sync.RoleKnown);
        await sync.InitializeAsync();
        Assert.False(sync.RoleKnown);
        var changes = 0;
        sync.Changed += () => changes++;

        _api.Offline = _api.Down = false;
        await sync.SyncNowAsync();

        Assert.True(sync.RoleKnown);
        Assert.Equal(AccountRole.Admin, sync.Role);
        Assert.True(changes > 0);
        // Con el rol sabido no se vuelve a preguntar en cada sincronización.
        var asked = _api.Requests.Count(r => r.RequestUri!.AbsolutePath == "/api/me");
        await sync.SyncNowAsync();
        Assert.Equal(asked, _api.Requests.Count(r => r.RequestUri!.AbsolutePath == "/api/me"));
    }

    [Fact]
    public async Task Not_Invited_On_Return_Leaves_The_Account__F015_FR003()
    {
        _api.Offline = true;
        var sync = NewSync();
        await sync.InitializeAsync();
        _api.Offline = false;
        _api.Invited = false;

        await sync.SyncNowAsync();

        Assert.Equal(AccountState.NotInvited, sync.State);
        Assert.Null(_session.AccountId);
    }

    [Fact]
    public async Task Recovering_The_Mark_Keeps_What_Is_Only_On_The_Device__F015_FR013()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        foreach (var (id, shared) in new[] { ("c1", true), ("c2", false) })
        {
            var file = StoredData.Write(CharactersFile.Empty with { Characters = [Pj(id, "En la nube") with { SharedWithMaster = shared }] });
            var doc = LocalDocs.Split(LocalDocs.CharactersKey, file, At)!.Single();
            _api.Seed(doc.Id, doc.Kind, doc.SchemaVersion, At, doc.Payload);
        }

        await sync.SyncNowAsync();
        sync.Dispose();
        // Cambios guardados aquí que nunca llegaron a la cola de subida.
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(await StateAsync() with { SharingRead = false }));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Solo aquí 1"), Pj("c2", "Solo aquí 2")] }));
        // Lo que ha cambiado en la nube sí se trae.
        var other = StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c3", "Nueva")] });
        var added = LocalDocs.Split(LocalDocs.CharactersKey, other, At)!.Single();
        _api.Seed(added.Id, added.Kind, added.SchemaVersion, At, added.Payload);

        await NewSync().InitializeAsync();

        await _characters.LoadAsync();
        Assert.Equal(("Solo aquí 1", true), (_characters.Find("c1")!.Name, _characters.Find("c1")!.SharedWithMaster));
        Assert.Equal(("Solo aquí 2", false), (_characters.Find("c2")!.Name, _characters.Find("c2")!.SharedWithMaster));
        Assert.Equal("Nueva", _characters.Find("c3")!.Name);
    }

    [Fact]
    public async Task After_Updating_The_App_The_Sharing_Mark_Is_Recovered__F015_FR013()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        var shared = StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Brunilda") with { SharedWithMaster = true }] });
        var doc = LocalDocs.Split(LocalDocs.CharactersKey, shared, At)!.Single();
        _api.Seed(doc.Id, doc.Kind, doc.SchemaVersion, At, doc.Payload);
        await sync.SyncNowAsync();
        sync.Dispose();
        // Lo que deja una versión anterior: la ficha sin la marca, y el estado al día y sin el dato nuevo.
        var state = await StateAsync() with { SharingRead = false, LastSync = DateTimeOffset.FromUnixTimeSeconds(_api.ServerTime + 1) };
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(state));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Brunilda")] }));

        await NewSync().InitializeAsync();

        await _characters.LoadAsync();
        Assert.True(_characters.Find("c1")!.SharedWithMaster);
        Assert.True((await StateAsync()).SharingRead);
    }

    private static SpellBook Libro(string id, string name) => new() { Id = id, Name = name, CreatedAt = At, UpdatedAt = At };

    private static string BooksJson(params SpellBook[] books) => StoredData.Write(BooksFile.Empty with { Books = books });

    [Fact]
    public async Task A_Book_Reaches_Another_Device_And_Its_Removal_Too__F024_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        var books = new PlayerBooks(_indexed, _session);
        Assert.Null(await books.SaveAsync(Libro("b1", "Tomo")));
        await sync.WhenIdleAsync();
        Assert.Contains("Tomo", _api.Docs["book:b1"]["payload"]!.GetValue<string>());
        sync.Dispose();

        // Otro dispositivo: nada guardado.
        _js.Indexed.Clear();
        _js.Local.Clear();
        var other = NewSync();
        await other.InitializeAsync();
        await books.LoadAsync();
        Assert.Equal("Tomo", Assert.Single(books.Books).Name);

        Assert.Null(await books.DeleteAsync("b1"));
        await other.WhenIdleAsync();
        Assert.True(_api.Docs["book:b1"]["deleted"]!.GetValue<bool>());
    }

    [Fact]
    public async Task After_Updating_The_App_The_Skipped_Books_Arrive_Once__F024_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        var characters = StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "En la nube")] });
        var sheet = LocalDocs.Split(LocalDocs.CharactersKey, characters, At)!.Single();
        _api.Seed(sheet.Id, sheet.Kind, sheet.SchemaVersion, At, sheet.Payload);
        await sync.SyncNowAsync();
        sync.Dispose();
        var book = LocalDocs.Split(LocalDocs.BooksKey, BooksJson(Libro("b1", "Tomo")), At)!.Single();
        _api.Seed(book.Id, book.Kind, book.SchemaVersion, At, book.Payload);
        // Lo que deja una versión sin libros: el estado al día, y una ficha cambiada aquí que no llegó a la cola.
        var state = await StateAsync() with { BooksRead = false, LastSync = DateTimeOffset.FromUnixTimeSeconds(_api.ServerTime + 1) };
        Assert.True(state.SharingRead);
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(state));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Solo aquí")] }));

        await NewSync().InitializeAsync();

        var books = new PlayerBooks(_indexed, _session);
        await books.LoadAsync();
        Assert.Equal("Tomo", Assert.Single(books.Books).Name);
        await _characters.LoadAsync();
        Assert.Equal("Solo aquí", _characters.Find("c1")!.Name);
        Assert.True((await StateAsync()).BooksRead);
    }

    [Fact]
    public async Task Books_On_The_Device_Are_Offered_And_Uploaded__F024_FR009()
    {
        _js.Indexed[LocalDocs.BooksKey] = BooksJson(Libro("b1", "Sin cuenta"));
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.True(sync.NeedsDeviceChoice);
        await sync.UploadDeviceDataAsync();
        await sync.WhenIdleAsync();
        Assert.True(_api.Docs.ContainsKey("book:b1"));
    }

    [Fact]
    public async Task A_Book_Waits_For_An_Api_That_Does_Not_Know_Books_Yet__F024_FR009()
    {
        _api.RejectsBooks = true;
        var sync = NewSync();
        await sync.InitializeAsync();
        var books = new PlayerBooks(_indexed, _session);
        Assert.Null(await books.SaveAsync(Libro("b1", "Tomo")));
        Assert.Null(await _characters.SaveAsync(Pj("c1", "Ficha")));
        await sync.WhenIdleAsync();

        // La ficha sube igual; el libro sigue pendiente.
        Assert.True(_api.Docs.ContainsKey("character:c1"));
        Assert.Equal("book:b1", Assert.Single((await StateAsync()).Pending).Id);
        Assert.Equal(SyncStatus.Pending, sync.Status);

        _api.RejectsBooks = false;
        await sync.SyncNowAsync();

        Assert.True(_api.Docs.ContainsKey("book:b1"));
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task A_Broken_Sync_State_Does_Not_Lose_The_Books__F024_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        sync.Dispose();
        _js.Indexed[_session.Key(LocalDocs.BooksKey)] = BooksJson(Libro("b1", "Sin subir"));
        await _browser.SetAsync("hackmaster.sync", "basura");

        var again = NewSync();
        await again.InitializeAsync();
        await again.WhenIdleAsync();

        Assert.True(_api.Docs.ContainsKey("book:b1"));
    }

    [Theory]
    [InlineData(204, null, null)]
    [InlineData(429, "too-many", "última hora")]
    [InlineData(413, "too-large", "demasiado grande")]
    [InlineData(409, "in-progress", "sigue en marcha")]
    [InlineData(401, "unauthorized", "ha caducado")]
    [InlineData(403, "not-invited", "ya no está invitada")]
    [InlineData(503, "suggestions-closed", "buzón no funciona")]
    [InlineData(503, "unavailable", "No se ha podido enviar")]
    public async Task A_Suggestion_Is_Posted_And_Its_Failure_Explained__F021_FR006(int status, string? error, string? expected)
    {
        _api.Suggestions = true;
        _api.SuggestionAnswer = (status, error);
        var sync = NewSync();
        await sync.InitializeAsync();
        Assert.True(sync.CanSuggest);

        var message = await sync.SuggestAsync(new Suggestion(new string('a', 32), "Idea", "dados", "a1b2c3d", false, [0xFF, 0xD8, 0xFF]));

        if (expected is null)
        {
            Assert.Null(message);
        }
        else
        {
            Assert.Contains(expected, message, StringComparison.Ordinal);
        }

        Assert.Equal((HttpMethod.Post, "/api/suggestions"), (_api.Requests[^1].Method, _api.Requests[^1].RequestUri!.AbsolutePath));
        Assert.Contains("\"image\":\"/9j/\"", _api.Bodies[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_Api_Without_Suggestions_Keeps_The_Box_Closed__F021_FR006()
    {
        var sync = NewSync();

        await sync.InitializeAsync();

        Assert.False(sync.CanSuggest);
    }

    [Fact]
    public async Task Another_Account_Does_Not_Inherit_The_Role__F015_FR003()
    {
        _api.Role = "admin";
        var sync = NewSync();
        await sync.InitializeAsync();

        _user = new("cuenta-b", "Bo");
        _api.Offline = true;
        await sync.InitializeAsync();

        Assert.Equal(AccountRole.Player, sync.Role);
    }

    [Fact]
    public async Task A_Master_Reads_The_Shared_Sheets_Even_If_One_Is_Broken__F015_US4()
    {
        _api.Role = "master";
        var sync = NewSync();
        await sync.InitializeAsync();
        var file = StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Brunilda")] });
        var doc = LocalDocs.Split(LocalDocs.CharactersKey, file, At)!.Single();
        _api.Seed(doc.Id, doc.Kind, doc.SchemaVersion, At, doc.Payload);
        _api.Seed("character:c2", SyncKinds.Character, doc.SchemaVersion, At, "no es json");

        var shared = await sync.ListSharedCharactersAsync();

        Assert.Equal(["Brunilda", null], shared!.Select(s => s.Character?.Name));
        Assert.All(shared!, s => Assert.Equal("Bo", s.Owner));
        _api.Offline = true;
        Assert.Null(await sync.ListSharedCharactersAsync());
    }

    private static readonly AdvancedSheet Advanced = AdvancedSheet.Empty.With("identity.player", "Ana");

    private void SeedSheet(Character character)
    {
        var doc = LocalDocs.Split(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [character] }), At)!.Single();
        _api.Seed(doc.Id, doc.Kind, doc.SchemaVersion, character.UpdatedAt, doc.Payload);
    }

    private Character Uploaded(string id) =>
        LocalDocs.ReadCharacter(new SyncDoc($"character:{id}", SyncKinds.Character, StoredData.CharactersVersion, At, false, _api.Docs[$"character:{id}"]["payload"]!.GetValue<string>()))!;

    [Theory]
    [InlineData(-5, "En la nube")]
    [InlineData(5, "Solo aquí")]
    public async Task After_Updating_The_App_The_Advanced_Sheet_Is_Recovered__F020_FR009(int minutes, string expected)
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "En la nube") with { Advanced = Advanced });
        await sync.SyncNowAsync();
        sync.Dispose();
        // Lo que deja una versión sin ficha avanzada: su cambio se quedó aquí y la nube no lo admitió.
        var state = await StateAsync() with { SheetsRead = false, LastSync = DateTimeOffset.FromUnixTimeSeconds(_api.ServerTime + 1) };
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(state));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Solo aquí", At.AddMinutes(minutes))] }));

        var updated = NewSync();
        await updated.InitializeAsync();
        await updated.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal((expected, Advanced), (_characters.Find("c1")!.Name, _characters.Find("c1")!.Advanced));
        Assert.Equal((expected, Advanced), (Uploaded("c1").Name, Uploaded("c1").Advanced));
        state = await StateAsync();
        Assert.True(state.SheetsRead);
        Assert.Empty(state.Pending);
    }

    [Theory]
    [InlineData(-5, "En la nube")]
    [InlineData(5, "Solo aquí")]
    public async Task After_Updating_The_App_The_Suites_Of_A_Sheet_Are_Recovered__F011_FR005(int minutes, string expected)
    {
        var suite = new CharacterSkill("acrobata", "Acróbata", 40)
        {
            Suite = new(ElementKind.Suite, false, [Ability.DES], "d6", 6, ["Todas"], [new(ElementKind.Skill, "saltar", "Saltar")]),
        };
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "En la nube") with { Skills = [suite] });
        await sync.SyncNowAsync();
        sync.Dispose();
        // La versión anterior ya conocía lo avanzado, pero no los conjuntos.
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(await StateAsync() with { SheetSuitesRead = false }));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Solo aquí", At.AddMinutes(minutes))] }));

        var updated = NewSync();
        await updated.InitializeAsync();
        await updated.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal((expected, suite), (_characters.Find("c1")!.Name, Assert.Single(_characters.Find("c1")!.Skills)));
        Assert.Equal((expected, suite), (Uploaded("c1").Name, Assert.Single(Uploaded("c1").Skills)));
        Assert.True((await StateAsync()).SheetSuitesRead);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Suite_Added_Before_Reading_The_Cloud_Is_Stored_In_The_Format_That_Has_It__F011_FR005(bool inCloud)
    {
        var suite = new CharacterSkill("acrobata", "Acróbata", 40)
        {
            Suite = new(ElementKind.Suite, false, [Ability.DES], "d6", 6, ["Todas"], [new(ElementKind.Skill, "saltar", "Saltar")]),
        };
        var first = NewSync();
        await first.InitializeAsync();
        await first.WhenIdleAsync();
        first.Dispose();
        if (inCloud)
        {
            SeedSheet(Pj("c1", "En la nube") with { Advanced = Advanced });
        }

        // El estado estropeado deja todo lo de aquí pendiente sin saber qué hay en la nube.
        await _browser.SetAsync("hackmaster.sync", "roto");
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Aquí", At.AddMinutes(5)) with { Skills = [suite] }] }));

        var sync = NewSync();
        await sync.InitializeAsync();
        await sync.WhenIdleAsync();

        Assert.Equal(StoredData.CharactersVersion, _api.Docs["character:c1"]["schemaVersion"]!.GetValue<int>());
        Assert.Equal(suite, Assert.Single(Uploaded("c1").Skills));
        Assert.Equal(inCloud ? Advanced : null, Uploaded("c1").Advanced);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Theory]
    [InlineData(-5, "En la nube")]
    [InlineData(5, "Solo aquí")]
    public async Task After_Updating_The_App_A_Sheet_Without_Advanced_Data_Is_Not_Left_Behind__F020_FR009(int minutes, string expected)
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "En la nube"));
        await sync.SyncNowAsync();
        sync.Dispose();
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(await StateAsync() with { SheetsRead = false }));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Solo aquí", At.AddMinutes(minutes))] }));

        var updated = NewSync();
        await updated.InitializeAsync();
        await updated.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal((expected, expected), (_characters.Find("c1")!.Name, Uploaded("c1").Name));
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task A_Change_Sent_Before_The_First_Read_After_Updating_Is_Completed_And_Sent__F020_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "En la nube"));
        await sync.SyncNowAsync();
        sync.Dispose();
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(await StateAsync() with { SheetsRead = false }));
        _api.Offline = true;
        var updated = NewSync();
        await updated.InitializeAsync();

        // Vuelve la red y el primer aviso es un guardado, no una lectura.
        _api.Offline = false;
        _clock = At.AddMinutes(10);
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Al volver", _clock)] }));
        await updated.WhenIdleAsync();

        Assert.Equal("Al volver", Uploaded("c1").Name);
        Assert.Empty((await StateAsync()).Pending);
    }

    [Fact]
    public async Task A_Change_Made_Before_The_First_Read_After_Updating_Does_Not_Erase_The_Advanced_Sheet__F020_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "En la nube") with { Advanced = Advanced });
        await sync.SyncNowAsync();
        sync.Dispose();
        await _browser.SetAsync("hackmaster.sync", SyncState.Write(await StateAsync() with { SheetsRead = false }));
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "En la nube")] }));
        _api.Offline = true;
        var updated = NewSync();
        await updated.InitializeAsync();
        _clock = At.AddMinutes(10);
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Sin conexión", _clock)] }));
        await updated.WhenIdleAsync();

        _api.Offline = false;
        await updated.SyncNowAsync();
        await updated.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal(("Sin conexión", Advanced), (_characters.Find("c1")!.Name, _characters.Find("c1")!.Advanced));
        Assert.Equal(("Sin conexión", Advanced), (Uploaded("c1").Name, Uploaded("c1").Advanced));
    }

    [Fact]
    public async Task A_Conflict_While_Sending_Keeps_The_Advanced_Sheet_Of_Both__F020_FR009()
    {
        var sync = NewSync();
        await sync.InitializeAsync();
        SeedSheet(Pj("c1", "Primera"));
        await sync.SyncNowAsync();
        // Otro dispositivo sin actualizar la cambia más tarde, y aquí se escribe lo avanzado a la vez.
        SeedSheet(Pj("c1", "Otro dispositivo", At.AddMinutes(30)));
        _api.Docs["character:c1"]["schemaVersion"] = 3;
        _clock = At.AddMinutes(10);
        await _indexed.SetAsync(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [Pj("c1", "Aquí", _clock) with { Advanced = Advanced }] }));
        await sync.WhenIdleAsync();

        await _characters.LoadAsync();
        Assert.Equal(("Otro dispositivo", Advanced), (_characters.Find("c1")!.Name, _characters.Find("c1")!.Advanced));
        Assert.Equal(("Otro dispositivo", Advanced), (Uploaded("c1").Name, Uploaded("c1").Advanced));
        Assert.Empty((await StateAsync()).Pending);
    }
}
