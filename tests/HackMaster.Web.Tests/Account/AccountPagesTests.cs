using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests.Account;

/// <summary>Pantallas de la cuenta (F006; contracts/ui.md) con un servicio de cuentas falso.</summary>
public class AccountPagesTests : BunitContext
{
    private readonly FakeAccountSync _sync = new();

    public AccountPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IAccountSync>(_sync);
    }

    [Fact]
    public void Without_Configuration_Nothing_Is_Shown__F006_FR012()
    {
        _sync.State = AccountState.NotConfigured;

        var cut = Render<LoginDisplay>();

        Assert.Empty(cut.FindAll("[data-testid=account-menu]"));
    }

    [Fact]
    public void Without_Configuration_The_Session_Page_Says_It_Is_Unavailable__F006_FR012()
    {
        _sync.State = AccountState.NotConfigured;

        var cut = Render<Authentication>(parameters => parameters.Add(page => page.Action, "login"));

        Assert.Equal("Sesión", cut.Find("h1").TextContent);
        Assert.Contains("no está disponible", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Returning_From_Sign_Out_Goes_To_The_Signed_Out_Page__F006_FR001()
    {
        // Al cerrar sesión sin cuenta indicada, MSAL vacía el almacenamiento de la sesión y se lleva
        // el estado que la vuelta necesita; la página se quedaba en «Terminando de cerrar sesión…».
        _sync.State = AccountState.SignedOut;
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();

        var cut = Render<Authentication>(parameters => parameters.Add(page => page.Action, "logout-callback"));

        Assert.EndsWith("authentication/logged-out", navigation.Uri, StringComparison.Ordinal);
        Assert.Empty(cut.FindComponents<Microsoft.AspNetCore.Components.WebAssembly.Authentication.RemoteAuthenticatorView>());
    }

    [Fact]
    public void A_Deleted_Account_Says_Nothing_Is_Uploaded_And_Can_Be_Used_Again__F006_FR011()
    {
        _sync.State = AccountState.SignedIn;
        _sync.AccountWasDeleted = true;
        var cut = Render<AccountNotices>();

        Assert.Contains("no se sube a la nube", cut.Find("[data-testid=account-was-deleted]").TextContent, StringComparison.Ordinal);
        Assert.Contains("La cuenta está borrada", Render<AccountPage>().Find("[data-testid=account-summary]").TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=account-restore]").Click();

        Assert.Equal(1, _sync.Restores);
        Assert.Empty(cut.FindAll("[data-testid=account-was-deleted]"));
    }

    [Fact]
    public void Without_Configuration_Returning_From_Sign_Out_Stays_Put__F006_FR012()
    {
        _sync.State = AccountState.NotConfigured;
        var navigation = Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
        var before = navigation.Uri;

        var cut = Render<Authentication>(parameters => parameters.Add(page => page.Action, "logout-callback"));

        Assert.Equal(before, navigation.Uri);
        Assert.Contains("no está disponible", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Signed_Out_Shows_Sign_In__F006_FR001()
    {
        _sync.State = AccountState.SignedOut;
        var cut = Render<LoginDisplay>();

        cut.Find("[data-testid=sign-in]").Click();

        Assert.Equal(1, _sync.SignIns);
    }

    [Fact]
    public void Signed_In_Shows_The_Name_And_Sign_Out__F006_FR001()
    {
        _sync.SignIn("Ana");
        var cut = Render<LoginDisplay>();

        Assert.Contains("Ana", cut.Find("[data-testid=account-name]").TextContent);
        Assert.Equal("Sincronizado", cut.Find("[data-testid=account-name]").GetAttribute("title"));
        cut.Find("[data-testid=sign-out]").Click();
        Assert.Equal(1, _sync.SignOuts);
    }

    [Fact]
    public void Header_Follows_State_Changes__F006_FR001()
    {
        _sync.State = AccountState.SignedOut;
        var cut = Render<LoginDisplay>();

        _sync.SignIn("Ana");
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.Contains("Ana", cut.Find("[data-testid=account-name]").TextContent));
    }

    [Fact]
    public void Not_Invited_Shows_The_Notice__F006_FR003()
    {
        _sync.State = AccountState.NotInvited;
        _sync.AccountId = "oid-de-prueba";

        var cut = Render<AccountNotices>();

        Assert.Contains("no está invitada", cut.Find("[data-testid=not-invited]").TextContent);
        Assert.Contains("oid-de-prueba", cut.Find("[data-testid=not-invited]").TextContent);
        Assert.Equal(1, _sync.Initializations);
    }

    [Fact]
    public async Task Returning_To_The_App_Asks_The_Account_For_Changes__F006_FR006()
    {
        var watch = JSInterop.Setup<int>("hackmasterPwa.watchReturn", _ => true).SetResult(7);
        _sync.SignIn("Ana");
        var cut = Render<AccountNotices>();
        cut.WaitForAssertion(() => Assert.Single(watch.Invocations));

        await cut.InvokeAsync(() => cut.Instance.OnReturned());

        Assert.Equal(1, _sync.ReturnSyncs);
    }

    [Fact]
    public void Closing_Stops_Watching_The_Return__F006_FR006()
    {
        JSInterop.Setup<int>("hackmasterPwa.watchReturn", _ => true).SetResult(7);
        var unwatch = JSInterop.SetupVoid("hackmasterPwa.unwatchReturn", _ => true);
        _sync.SignIn("Ana");
        var cut = Render<AccountNotices>();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Instance));

        cut.Instance.Dispose();

        cut.WaitForAssertion(() => Assert.Equal(7, Assert.Single(unwatch.Invocations).Arguments[0]));
    }

    [Theory]
    [InlineData(SyncStatus.Pending, "sync-pending")]
    [InlineData(SyncStatus.Failed, "sync-failed")]
    public void Sync_Problems_Are_Shown__F006_FR005(SyncStatus status, string testId)
    {
        _sync.SignIn("Ana");
        _sync.Status = status;

        var cut = Render<AccountNotices>();

        Assert.Single(cut.FindAll($"[data-testid={testId}]"));
    }

    [Fact]
    public void Conflict_Warnings_Are_Shown_And_Can_Be_Closed__F006_FR007()
    {
        _sync.SignIn("Ana");
        var cut = Render<AccountNotices>();

        _sync.RaiseWarning("Se ha quedado la versión más reciente de «Brunilda».");
        cut.WaitForAssertion(() => Assert.Contains("Brunilda", cut.Find("[data-testid=sync-warning]").TextContent));
        cut.Find("[data-testid=sync-warning] button").Click();

        Assert.Empty(cut.FindAll("[data-testid=sync-warning]"));
    }

    [Theory]
    [InlineData(false, "subes a tu cuenta")]
    [InlineData(true, "ya tiene datos")]
    public void First_Session_Asks_What_To_Do_With_Device_Data__F006_US4(bool accountHasData, string text)
    {
        _sync.SignIn("Ana");
        _sync.NeedsDeviceChoice = true;
        _sync.AccountHasData = accountHasData;

        var cut = Render<AccountNotices>();

        Assert.Contains(text, cut.Find("[data-testid=device-choice]").TextContent);
        cut.Find("[data-testid=device-upload]").Click();
        Assert.Equal(1, _sync.Uploads);
    }

    [Fact]
    public void Keeping_Device_Data_Apart_Is_An_Option__F006_FR010()
    {
        _sync.SignIn("Ana");
        _sync.NeedsDeviceChoice = true;
        var cut = Render<AccountNotices>();

        cut.Find("[data-testid=device-keep]").Click();

        Assert.Equal(1, _sync.Keeps);
        Assert.Equal(0, _sync.Uploads);
    }

    [Fact]
    public void Account_Page_Without_Session_Invites_To_Sign_In__F006_US5()
    {
        _sync.State = AccountState.SignedOut;

        var cut = Render<AccountPage>();

        Assert.Single(cut.FindAll("[data-testid=account-signed-out]"));
    }

    [Fact]
    public void Account_Page_Downloads_The_Data__F006_FR011()
    {
        _sync.SignIn("Ana");
        var cut = Render<AccountPage>();

        cut.Find("[data-testid=account-download]").Click();

        Assert.Equal(1, _sync.Downloads);
        Assert.Equal("Descargado.", cut.Find("[data-testid=account-message]").TextContent);
    }

    [Fact]
    public void Account_Is_Deleted_Only_After_Typing_BORRAR__F006_FR011()
    {
        _sync.SignIn("Ana");
        var cut = Render<AccountPage>();
        Assert.True(cut.Find("[data-testid=account-delete]").HasAttribute("disabled"));

        cut.Find("[data-testid=account-delete-confirm]").Input("borrar");
        Assert.True(cut.Find("[data-testid=account-delete]").HasAttribute("disabled"));

        cut.Find("[data-testid=account-delete-confirm]").Input("BORRAR");
        cut.Find("[data-testid=account-delete]").Click();

        Assert.Equal(1, _sync.Deletions);
        Assert.Contains("se quedan", cut.Find("[data-testid=account-message]").TextContent);
    }

    [Fact]
    public void Invitations_Link_Only_For_Admins__F006_FR003()
    {
        _sync.SignIn("Ana");
        Assert.Empty(Render<AccountPage>().FindAll("[data-testid=account-invitations]"));

        _sync.IsAdmin = true;
        Assert.Single(Render<AccountPage>().FindAll("[data-testid=account-invitations]"));
    }

    [Fact]
    public void Invitations_Page_Is_Only_For_Admins__F006_FR003()
    {
        _sync.SignIn("Ana");

        var cut = Render<Invitations>();

        Assert.Single(cut.FindAll("[data-testid=invitations-denied]"));
        Assert.Equal(0, _sync.InvitationLists);
    }

    [Fact]
    public void Admin_Invites_And_Removes__F006_FR003()
    {
        _sync.SignIn("Admin");
        _sync.IsAdmin = true;
        _sync.InvitationList.Add(new InvitationInfo("bo@pruebas.example", DateTimeOffset.UnixEpoch));
        var cut = Render<Invitations>();
        Assert.Contains("bo@pruebas.example", cut.Find("[data-testid=invitation-list]").TextContent);

        cut.Find("[data-testid=invite-email]").Input("cid@pruebas.example");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Contains("cid@pruebas.example", cut.Find("[data-testid=invitation-list]").TextContent));

        cut.FindAll("[data-testid=uninvite]")[0].Click();
        cut.WaitForAssertion(() => Assert.DoesNotContain("bo@pruebas.example", cut.Find("[data-testid=invitation-list]").TextContent));
    }

    [Fact]
    public void Invalid_Invitation_Shows_Why__F006_FR003()
    {
        _sync.SignIn("Admin");
        _sync.IsAdmin = true;
        var cut = Render<Invitations>();

        cut.Find("[data-testid=invite-email]").Input("no-es-un-correo");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Equal("Ese correo no es válido.", cut.Find("[data-testid=invitations-message]").TextContent));
    }
}

/// <summary>Servicio de cuentas falso para probar las pantallas.</summary>
public sealed class FakeAccountSync : IAccountSync
{
    public AccountState State { get; set; } = AccountState.SignedOut;

    public SyncStatus Status { get; set; } = SyncStatus.Synced;

    public string? Name { get; set; }

    public string? AccountId { get; set; }

    public AccountRole Role { get; set; }

    public bool RoleKnown { get; set; } = true;

    public bool IsAdmin
    {
        get => Role == AccountRole.Admin;
        set => Role = value ? AccountRole.Admin : AccountRole.Player;
    }

    public bool CanSuggest { get; set; } = true;

    public List<Suggestion> Suggestions { get; } = [];

    /// <summary>Lo que falla al enviar una sugerencia; nulo si llega.</summary>
    public string? SuggestionError { get; set; }

    /// <summary>Fichas que le comparten; nulo, como si no hubiera conexión.</summary>
    public IReadOnlyList<SharedCharacter>? Shared { get; set; } = [];

    /// <summary>Respuesta retenida, para ver la página mientras espera.</summary>
    public Queue<TaskCompletionSource<IReadOnlyList<SharedCharacter>?>> HeldShared { get; } = new();

    public int SharedLists { get; private set; }

    public bool NeedsDeviceChoice { get; set; }

    public bool AccountHasData { get; set; }

    public List<InvitationInfo> InvitationList { get; } = [];

    public int SignIns { get; private set; }

    public int SignOuts { get; private set; }

    public int Initializations { get; private set; }

    public int Uploads { get; private set; }

    public int Keeps { get; private set; }

    public int Downloads { get; private set; }

    public int Deletions { get; private set; }

    public int ReturnSyncs { get; private set; }

    public int InvitationLists { get; private set; }

    public event Action? Changed;

    public event Action<string>? Warning;

    /// <summary>Con la sesión del administrador, que es quien ve las dudas (F016).</summary>
    public static FakeAccountSync Admin() => new() { State = AccountState.SignedIn, Name = "Admin", Role = AccountRole.Admin };

    public void SignIn(string name)
    {
        State = AccountState.SignedIn;
        Name = name;
    }

    public void RaiseChanged() => Changed?.Invoke();

    public void RaiseWarning(string text) => Warning?.Invoke(text);

    public Task InitializeAsync()
    {
        Initializations++;
        return Task.CompletedTask;
    }

    public void StartRetries()
    {
    }

    public Task SignInAsync()
    {
        SignIns++;
        return Task.CompletedTask;
    }

    public Task SignOutAsync()
    {
        SignOuts++;
        State = AccountState.SignedOut;
        return Task.CompletedTask;
    }

    public Task SyncNowAsync() => Task.CompletedTask;

    public Task SyncOnReturnAsync()
    {
        ReturnSyncs++;
        return Task.CompletedTask;
    }

    public Task ThemeChangedAsync(string mode) => Task.CompletedTask;

    public Task UploadDeviceDataAsync()
    {
        Uploads++;
        NeedsDeviceChoice = false;
        return Task.CompletedTask;
    }

    public Task KeepDeviceDataAsync()
    {
        Keeps++;
        NeedsDeviceChoice = false;
        return Task.CompletedTask;
    }

    public Task<string?> DownloadAccountDataAsync()
    {
        Downloads++;
        return Task.FromResult<string?>(null);
    }

    public bool AccountWasDeleted { get; set; }

    public bool JustDeleted { get; set; }

    public int Restores { get; private set; }

    public Task RestoreAccountAsync()
    {
        Restores++;
        AccountWasDeleted = false;
        RaiseChanged();
        return Task.CompletedTask;
    }

    public Task<bool> TakeAccountDeletedAsync() => Task.FromResult(JustDeleted);

    public Task<string?> DeleteAccountAsync()
    {
        Deletions++;
        return Task.FromResult<string?>(null);
    }

    public Task<IReadOnlyList<InvitationInfo>?> ListInvitationsAsync()
    {
        InvitationLists++;
        return Task.FromResult<IReadOnlyList<InvitationInfo>?>([.. InvitationList]);
    }

    public Task<IReadOnlyList<SharedCharacter>?> ListSharedCharactersAsync()
    {
        SharedLists++;
        return HeldShared.TryDequeue(out var held) ? held.Task : Task.FromResult(Shared);
    }

    public Task<string?> InviteAsync(string email, AccountRole role)
    {
        if (!email.Contains('@', StringComparison.Ordinal))
        {
            return Task.FromResult<string?>("Ese correo no es válido.");
        }

        InvitationList.RemoveAll(i => i.Email == email);
        InvitationList.Add(new InvitationInfo(email, DateTimeOffset.UnixEpoch, AccountRoles.Id(role)));
        return Task.FromResult<string?>(null);
    }

    public Task<string?> SuggestAsync(Suggestion suggestion)
    {
        Suggestions.Add(suggestion);
        return Task.FromResult(SuggestionError);
    }

    /// <summary>La crónica que se trae; nula, como si no hubiera conexión ni copia.</summary>
    public ChronicleList? Chronicle { get; set; } = new([], FromDevice: false);

    public Queue<TaskCompletionSource<ChronicleList?>> HeldChronicle { get; } = new();

    /// <summary>Lo que se pide a la crónica, en orden: adjuntos, entradas y borrados.</summary>
    public List<string> ChronicleCalls { get; } = [];

    public List<(ChronicleEntry Entry, string? ETag)> SavedEntries { get; } = [];

    public Dictionary<string, byte[]> ChronicleFiles { get; } = [];

    public string? ChronicleError { get; set; }

    public Task<ChronicleList?> ListChronicleAsync() => HeldChronicle.TryDequeue(out var held) ? held.Task : Task.FromResult(Chronicle);

    public Task<string?> SaveChronicleAsync(ChronicleEntry entry, string? etag)
    {
        ChronicleCalls.Add("guardar");
        SavedEntries.Add((entry, etag));
        return Task.FromResult(ChronicleError);
    }

    public Task<string?> DeleteChronicleAsync(string id)
    {
        ChronicleCalls.Add("borrar " + id);
        if (ChronicleError is null)
        {
            Chronicle = Chronicle! with { Items = [.. Chronicle.Items.Where(item => item.Id != id)] };
        }

        return Task.FromResult(ChronicleError);
    }

    public Task<string?> UploadChronicleFileAsync(string id, ChronicleUpload upload)
    {
        ChronicleCalls.Add("subir " + upload.Name);
        ChronicleFiles[id] = upload.Content;
        return Task.FromResult<string?>(null);
    }

    public Task<byte[]?> ReadChronicleFileAsync(string id)
    {
        ChronicleCalls.Add("leer " + id);
        return Task.FromResult(ChronicleFiles.GetValueOrDefault(id));
    }

    /// <summary>Los documentos de la compañía que se traen; nulo, como si no hubiera conexión ni copia.</summary>
    public CompanyList? Company { get; set; } = new([], FromDevice: false);

    public Queue<TaskCompletionSource<CompanyList?>> HeldCompany { get; } = new();

    public List<(CompanyDocument Document, string? ETag)> SavedDocuments { get; } = [];

    public string? CompanyError { get; set; }

    public Task<CompanyList?> ListCompanyAsync() => HeldCompany.TryDequeue(out var held) ? held.Task : Task.FromResult(Company);

    public Task<string?> SaveCompanyAsync(CompanyDocument document, string? etag)
    {
        SavedDocuments.Add((document, etag));
        return Task.FromResult(CompanyError);
    }

    public AccessState Access { get; set; }

    public List<AccessRequestInfo> AccessRequests { get; } = [];

    public int PendingAccessRequests => AccessRequests.Count;

    /// <summary>Lo que falla con las solicitudes de acceso; nulo si va bien.</summary>
    public string? AccessError { get; set; }

    /// <summary>Cómo queda la solicitud al preguntar por ella.</summary>
    public AccessState? AccessAfterCheck { get; set; }

    public List<string> AccessCalls { get; } = [];

    public Task<string?> RequestAccessAsync() => AccessAsync("pedir", AccessState.Pending);

    public Task<string?> WithdrawAccessAsync() => AccessAsync("retirar", AccessState.None);

    public string? PasswordHint { get; set; }

    public Task<string?> EnterWithPasswordAsync(string password)
    {
        AccessCalls.Add("contraseña " + password);
        State = AccessError is null ? AccountState.SignedIn : State;
        RaiseChanged();
        return Task.FromResult(AccessError);
    }

    public Task<string?> CheckAccessAsync() => AccessAsync("comprobar", AccessAfterCheck ?? Access);

    public Task<IReadOnlyList<AccessRequestInfo>?> ListAccessRequestsAsync() => Task.FromResult<IReadOnlyList<AccessRequestInfo>?>([.. AccessRequests]);

    public Task<string?> AcceptAccessAsync(string id) => DecideAsync("aceptar " + id, id);

    public Task<string?> RejectAccessAsync(string id) => DecideAsync("rechazar " + id, id);

    private Task<string?> AccessAsync(string call, AccessState after)
    {
        AccessCalls.Add(call);
        Access = AccessError is null ? after : Access;
        return Task.FromResult(AccessError);
    }

    private Task<string?> DecideAsync(string call, string id)
    {
        AccessCalls.Add(call);
        if (AccessError is null)
        {
            AccessRequests.RemoveAll(request => request.Id == id);
        }

        return Task.FromResult(AccessError);
    }

    public Task<string?> UninviteAsync(string email)
    {
        InvitationList.RemoveAll(i => i.Email == email);
        return Task.FromResult<string?>(null);
    }
}
