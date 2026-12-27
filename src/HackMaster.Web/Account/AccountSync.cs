using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using HackMaster.Domain;
using HackMaster.Domain.Sync;
using Microsoft.JSInterop;

namespace HackMaster.Web.Account;

/// <summary>Cuenta con la que se ha iniciado sesión: su identificador (<c>oid</c>) y su nombre.</summary>
public sealed record AccountUser(string AccountId, string Name);

/// <summary>
/// Lo que la sincronización necesita del inicio de sesión (MSAL en la aplicación, un falso en los
/// tests): si está configurado, quién ha iniciado sesión, el token de acceso y entrar o salir.
/// </summary>
public sealed record AccountAuth(
    bool IsConfigured,
    Func<Task<AccountUser?>> CurrentUserAsync,
    Func<Task<string?>> AccessTokenAsync,
    Action SignIn,
    Action SignOut,
    Action<Action>? OnUserChanged = null)
{
    public static AccountAuth NotConfigured { get; } =
        new(false, () => Task.FromResult<AccountUser?>(null), () => Task.FromResult<string?>(null), () => { }, () => { });
}

/// <summary>Estado de la sesión (contracts/ui.md).</summary>
public enum AccountState
{
    /// <summary>La aplicación no tiene configurado el inicio de sesión: funciona como antes de F006.</summary>
    NotConfigured,
    SignedOut,
    Connecting,
    SignedIn,

    /// <summary>La cuenta no está invitada (FR-003): se sigue sin sesión.</summary>
    NotInvited,
}

/// <summary>Cómo va la solicitud de acceso de una cuenta sin invitación (F029).</summary>
public enum AccessState
{
    /// <summary>El servicio no lo dice: es anterior a las solicitudes.</summary>
    Unknown,
    None,
    Pending,
    Rejected,

    /// <summary>Aceptada con la aplicación abierta: falta entrar.</summary>
    Accepted,
}

/// <summary>Una solicitud de acceso, para la página de administración (F029).</summary>
public sealed record AccessRequestInfo(string Id, string? Name, string Email, DateTimeOffset RequestedAt);

/// <summary>Estado de la sincronización (contracts/ui.md).</summary>
public enum SyncStatus
{
    Synced,

    /// <summary>Hay cambios guardados en el dispositivo que aún no han llegado a la cuenta (sin conexión).</summary>
    Pending,

    /// <summary>El servicio no responde o la sesión ha caducado; nada se pierde.</summary>
    Failed,
}

/// <summary>Una invitación, para la página de administración.</summary>
public sealed record InvitationInfo(string Email, DateTimeOffset InvitedAt, string? Role = null, bool ByPassword = false)
{
    /// <summary>Rol de la persona invitada; sin él (invitaciones de antes de F015), jugador.</summary>
    [JsonIgnore]
    public AccountRole AccountRole => AccountRoles.Parse(Role);
}

/// <summary>Ficha que otra persona comparte con el máster (F015); sin ficha si no se puede leer.</summary>
public sealed record SharedCharacter(string? Owner, DateTimeOffset UpdatedAt, Character? Character);

/// <summary>Una entrada de la crónica del grupo (F025); sin entrada si no se puede leer.</summary>
public sealed record ChronicleItem(string Id, string? Author, bool Mine, DateTimeOffset CreatedAt, string? ETag, ChronicleEntry? Entry);

/// <summary>La crónica traída del servicio o, si no responde, la última que se vio en este dispositivo.</summary>
public sealed record ChronicleList(IReadOnlyList<ChronicleItem> Items, bool FromDevice);

/// <summary>Un documento de la compañía (F026) y quién lo cambió por última vez; sin documento si no se puede leer.</summary>
public sealed record CompanyItem(string Id, string? Author, DateTimeOffset UpdatedAt, string? ETag, CompanyDocument? Document);

/// <summary>Los documentos escritos, traídos del servicio o, si no responde, los últimos que se vieron en este dispositivo.</summary>
public sealed record CompanyList(IReadOnlyList<CompanyItem> Items, bool FromDevice);

/// <summary>Sesión y sincronización con la cuenta (F006; ADR 0001). La usa la interfaz; los tests usan un falso.</summary>
public interface IAccountSync
{
    AccountState State { get; }

    SyncStatus Status { get; }

    string? Name { get; }

    /// <summary>Identificador de la cuenta con la que se ha entrado (también sin invitación, para dárselo al administrador).</summary>
    string? AccountId { get; }

    /// <summary>Rol que ha dicho el servicio; mientras no lo diga, jugador (F015).</summary>
    AccountRole Role { get; }

    /// <summary>
    /// Si el rol es firme: lo ha dicho el servicio, o no hay sesión. Es falso al arrancar y mientras el
    /// servicio no responda; entonces no se puede decir a nadie que no tiene permiso (F015).
    /// </summary>
    bool RoleKnown { get; }

    bool IsAdmin { get; }

    /// <summary>El servicio tiene abierto el buzón de sugerencias (F021).</summary>
    bool CanSuggest { get; }

    /// <summary>Sin invitación, cómo va la solicitud de acceso (F029).</summary>
    AccessState Access { get; }

    /// <summary>Sin invitación, la pista de la contraseña del grupo; vacía si no tiene y nulo si no se puede entrar con contraseña (F031).</summary>
    string? PasswordHint { get; }

    /// <summary>Solicitudes de acceso pendientes la última vez que se miró; solo las ve el administrador (F029).</summary>
    int PendingAccessRequests { get; }

    /// <summary>Primera sesión en este dispositivo con datos sin sesión: hay que preguntar qué hacer (US4).</summary>
    bool NeedsDeviceChoice { get; }

    /// <summary>La cuenta se borró, aquí o desde otro dispositivo: no se sube nada hasta que el jugador lo pida.</summary>
    bool AccountWasDeleted { get; }

    /// <summary>La cuenta ya tenía datos al iniciar sesión.</summary>
    bool AccountHasData { get; }

    event Action? Changed;

    event Action<string>? Warning;

    Task InitializeAsync();

    /// <summary>Reintenta cada poco lo pendiente mientras no esté todo sincronizado (FR-005).</summary>
    void StartRetries();

    Task SignInAsync();

    Task SignOutAsync();

    Task SyncNowAsync();

    /// <summary>Al volver a la aplicación: trae los cambios de la cuenta, como mucho una vez cada 10 s (FR-006).</summary>
    Task SyncOnReturnAsync();

    Task ThemeChangedAsync(string mode);

    Task UploadDeviceDataAsync();

    Task KeepDeviceDataAsync();

    Task<string?> DownloadAccountDataAsync();

    Task<string?> DeleteAccountAsync();

    /// <summary>Tras borrar la cuenta, vuelve a usarla y sube lo que hay de ella en este dispositivo.</summary>
    Task RestoreAccountAsync();

    /// <summary>Si se acaba de cerrar la sesión por borrar la cuenta; solo lo dice una vez.</summary>
    Task<bool> TakeAccountDeletedAsync();

    Task<IReadOnlyList<InvitationInfo>?> ListInvitationsAsync();

    /// <summary>Fichas que comparten con el máster, o nulo si no se han podido traer (F015).</summary>
    Task<IReadOnlyList<SharedCharacter>?> ListSharedCharactersAsync();

    /// <summary>Invita un correo con un rol o, si ya estaba invitado, le cambia el rol.</summary>
    Task<string?> InviteAsync(string email, AccountRole role);

    Task<string?> UninviteAsync(string email);

    /// <summary>Pide acceso para esta cuenta (F029). Como las demás, devuelve qué ha fallado, o nulo.</summary>
    Task<string?> RequestAccessAsync();

    Task<string?> WithdrawAccessAsync();

    /// <summary>Mira si ya han aceptado la solicitud y, si es así, entra.</summary>
    Task<string?> CheckAccessAsync();

    /// <summary>Entra con la contraseña del grupo (F031); devuelve qué ha fallado, o nulo.</summary>
    Task<string?> EnterWithPasswordAsync(string password);

    Task<IReadOnlyList<AccessRequestInfo>?> ListAccessRequestsAsync();

    Task<string?> AcceptAccessAsync(string id);

    Task<string?> RejectAccessAsync(string id);

    /// <summary>Manda una sugerencia (F021); devuelve qué ha fallado, o nulo si ha llegado.</summary>
    Task<string?> SuggestAsync(Suggestion suggestion);

    /// <summary>La crónica del grupo (F025), o nulo si no se ha podido traer y tampoco está en el dispositivo.</summary>
    Task<ChronicleList?> ListChronicleAsync();

    /// <summary>Crea la entrada, o la cambia si se da su versión; devuelve qué ha fallado, o nulo.</summary>
    Task<string?> SaveChronicleAsync(ChronicleEntry entry, string? etag);

    Task<string?> DeleteChronicleAsync(string id);

    /// <summary>Sube un adjunto; hay que hacerlo antes de guardar la entrada que lo cita.</summary>
    Task<string?> UploadChronicleFileAsync(string id, ChronicleUpload upload);

    /// <summary>El contenido de un adjunto, o nulo si no se ha podido traer.</summary>
    Task<byte[]?> ReadChronicleFileAsync(string id);

    /// <summary>Los documentos de la compañía (F026), o nulo si no se han podido traer y tampoco están en el dispositivo.</summary>
    Task<CompanyList?> ListCompanyAsync();

    /// <summary>Crea el documento, o lo cambia si se da su versión; devuelve qué ha fallado, o nulo.</summary>
    Task<string?> SaveCompanyAsync(CompanyDocument document, string? etag);
}

/// <summary>
/// Sincroniza los datos del dispositivo con la cuenta (research.md R4): cada cambio se guarda
/// primero en el dispositivo, queda pendiente y se sube; al abrir se traen los cambios de la nube.
/// Las reglas de fusión están en <see cref="SyncMerge"/> y <see cref="LocalDocs"/>.
/// </summary>
public sealed class AccountSync : IAccountSync, IDisposable
{
    private const string SyncKey = "hackmaster.sync";
    private const string ChronicleKey = "hackmaster.chronicle";
    private const string CompanyKey = "hackmaster.company";
    private const string DeletedKey = "hackmaster.account-deleted";
    private const string Unreachable = "No se ha podido conectar con la cuenta. Inténtalo más tarde.";

    /// <summary>Al volver a la aplicación, como mucho una petición cada 10 s (FR-006).</summary>
    private static readonly TimeSpan ReturnInterval = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AccountAuth _auth;
    private readonly HttpClient _http;
    private readonly AccountSession _session;
    private readonly BrowserStore _browser;
    private readonly IndexedStore _indexed;
    private readonly PlayerSuites _suites;
    private readonly IJSRuntime _js;
    private readonly Func<DateTimeOffset> _now;
    private readonly Dictionary<string, string?> _snapshot = new(StringComparer.Ordinal);

    /// <summary>
    /// Tiradas o modo de pantalla guardados con la cuenta ya fijada pero antes de haber leído lo que había en el
    /// dispositivo. Las fichas, los conjuntos y los libros no llegan aquí: esperan su turno.
    /// </summary>
    private readonly Dictionary<string, string> _early = new(StringComparer.Ordinal);

    private SyncState _state = SyncState.Empty;

    /// <summary>Cuenta cuyo estado y archivos ya están leídos; mientras no sea la actual, los cambios esperan en <see cref="_early"/>.</summary>
    private string? _loadedFor;
    private Task _tail = Task.CompletedTask;
    private bool _online;
    private DateTimeOffset _lastReturnSync = DateTimeOffset.MinValue;
    private int _pullsOk;
    private CancellationTokenSource? _retries;

    public AccountSync(
        AccountAuth auth,
        HttpClient http,
        AccountSession session,
        BrowserStore browser,
        IndexedStore indexed,
        PlayerSuites suites,
        IJSRuntime js,
        Func<DateTimeOffset>? now = null)
    {
        _auth = auth;
        _http = http;
        _session = session;
        _browser = browser;
        _indexed = indexed;
        _suites = suites;
        _js = js;
        _now = now ?? (() => DateTimeOffset.UtcNow);
        State = auth.IsConfigured ? AccountState.SignedOut : AccountState.NotConfigured;
        RoleKnown = !auth.IsConfigured;
        _browser.Written += OnWrittenAsync;
        _indexed.Written += OnWrittenAsync;
        auth.OnUserChanged?.Invoke(() => _ = InitializeAsync());
    }

    public AccountState State { get; private set; } = AccountState.SignedOut;

    public SyncStatus Status { get; private set; } = SyncStatus.Synced;

    public string? Name { get; private set; }

    public string? AccountId { get; private set; }

    public AccountRole Role { get; private set; }

    public bool RoleKnown { get; private set; }

    public bool IsAdmin => Role == AccountRole.Admin;

    public bool CanSuggest { get; private set; }

    public AccessState Access { get; private set; }

    public string? PasswordHint { get; private set; }

    public int PendingAccessRequests { get; private set; }

    public bool NeedsDeviceChoice { get; private set; }

    public bool AccountHasData { get; private set; }

    public bool AccountWasDeleted => State == AccountState.SignedIn && _state.AccountDeleted;

    public event Action? Changed;

    public event Action<string>? Warning;

    public async Task InitializeAsync()
    {
        if (!_auth.IsConfigured)
        {
            State = AccountState.NotConfigured;
            _loadedFor = null;
            _session.SetAccount(null);
            RaiseChanged();
            return;
        }

        var user = await _auth.CurrentUserAsync();
        if (user is null || !AccountKeys.IsValidAccountId(user.AccountId))
        {
            State = AccountState.SignedOut;
            Name = null;
            AccountId = null;
            Role = AccountRole.Player;
            RoleKnown = true;
            _loadedFor = null;
            _session.SetAccount(null);
            RaiseChanged();
            return;
        }

        // La cuenta se fija antes de preguntar a la nube: así no se ven un instante los datos sin sesión.
        State = AccountState.Connecting;
        Name = user.Name;
        if (AccountId != user.AccountId)
        {
            Role = AccountRole.Player;
            RoleKnown = false;
        }

        AccountId = user.AccountId;

        // Antes de preguntar: así lo que se guarde mientras tanto queda pendiente y sube al conectar.
        await Enqueue(() => EnterAccountAsync(user.AccountId));
        if (AccountId != user.AccountId)
        {
            return;
        }

        var status = await AskAccountAsync();
        if (status == HttpStatusCode.Forbidden || AccountId != user.AccountId)
        {
            return;
        }

        State = AccountState.SignedIn;
        _online = status == HttpStatusCode.OK;
        if (!_online)
        {
            SetStatus(status is null ? SyncStatus.Pending : SyncStatus.Failed);
            RaiseChanged();
            return;
        }

        await Enqueue(PullAsync);
        NeedsDeviceChoice = !_state.DeviceChoiceMade && await DeviceHasDataAsync();
        AccountHasData = _state.Known.Count > 0;
        await Enqueue(PushAsync);
        RaiseChanged();
        await CountAccessRequestsAsync();
    }

    /// <summary>
    /// Pregunta al servicio por la cuenta: nombre y rol. Si ya no está invitada, cierra el paso a sus
    /// datos. Si no responde, todo se queda como estaba.
    /// </summary>
    private async Task<HttpStatusCode?> AskAccountAsync()
    {
        var asked = AccountId;
        var me = await SendAsync(HttpMethod.Get, "api/me");
        if (AccountId != asked)
        {
            // Entretanto se ha cambiado de cuenta: la respuesta no es de esta.
            return me.Status;
        }

        if (me.Status == HttpStatusCode.Forbidden)
        {
            // Las claves se calculan al empezar, antes de dejar la cuenta.
            var forgotten = ForgetGroupAsync();
            State = AccountState.NotInvited;
            Access = ReadAccess(me.Json);
            PasswordHint = ReadPasswordHint(me.Json);
            Role = AccountRole.Player;
            RoleKnown = true;
            _loadedFor = null;
            _session.SetAccount(null);
            RaiseChanged();
            await forgotten;
        }
        else if (me.Status == HttpStatusCode.OK && me.Json is { } info)
        {
            Name = info.TryGetProperty("name", out var name) ? name.GetString() ?? Name : Name;
            CanSuggest = info.TryGetProperty("suggestions", out var suggestions) && suggestions.ValueKind == JsonValueKind.True;
            // Una API anterior a los roles solo dice si es el administrador.
            Role = info.TryGetProperty("role", out var role) && role.ValueKind == JsonValueKind.String
                ? AccountRoles.Parse(role.GetString())
                : info.TryGetProperty("isAdmin", out var admin) && admin.ValueKind == JsonValueKind.True ? AccountRole.Admin : AccountRole.Player;
            RoleKnown = true;
        }

        return me.Status;
    }

    public void StartRetries()
    {
        if (_retries is not null)
        {
            return;
        }

        _retries = new CancellationTokenSource();
        _ = RetryLoopAsync(_retries.Token);
    }

    private async Task RetryLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(token))
        {
            if (State == AccountState.SignedIn && (Status != SyncStatus.Synced || !RoleKnown))
            {
                await SyncNowAsync();
            }
        }
    }

    public Task SignInAsync()
    {
        _auth.SignIn();
        return Task.CompletedTask;
    }

    public Task SignOutAsync() => SignOutAsync(deleted: false);

    private async Task SignOutAsync(bool deleted)
    {
        await WhenIdleAsync();
        _loadedFor = null;
        _session.SetAccount(null);
        State = AccountState.SignedOut;
        Name = null;
        AccountId = null;
        Role = AccountRole.Player;
        RoleKnown = true;
        NeedsDeviceChoice = false;
        _snapshot.Clear();
        // Al salir se va a la página de Entra y se vuelve: el mensaje espera en el dispositivo. Se escribe siempre, para
        // que no salga el de un borrado anterior del que no se volvió.
        await _browser.SetLocalAsync(DeletedKey, deleted ? "1" : "");

        RaiseChanged();
        _auth.SignOut();
    }

    public async Task SyncOnReturnAsync()
    {
        var now = _now();
        if (now - _lastReturnSync < ReturnInterval)
        {
            return;
        }

        if (State == AccountState.NotInvited && Access == AccessState.Pending)
        {
            if (await AskAccessAsync(enter: false) is null)
            {
                _lastReturnSync = now;
            }

            return;
        }

        if (State != AccountState.SignedIn)
        {
            return;
        }

        var before = _pullsOk;
        await SyncNowAsync();

        // Solo cuenta si la lectura llegó: sin red, el `online` que suele llegar justo después debe
        // poder pedir. No vale mirar LastSync: la API no lo adelanta si no hay nada nuevo.
        if (_pullsOk != before)
        {
            _lastReturnSync = now;
            await CountAccessRequestsAsync();
        }
    }

    public async Task SyncNowAsync()
    {
        if (State != AccountState.SignedIn)
        {
            return;
        }

        if (!RoleKnown)
        {
            // Al abrir no había conexión o el servicio fallaba: el rol se pide al recuperarla.
            await AskAccountAsync();
            if (State != AccountState.SignedIn)
            {
                return;
            }

            if (RoleKnown)
            {
                RaiseChanged();
                await CountAccessRequestsAsync();
            }
        }

        await Enqueue(PullAsync);
        await Enqueue(PushAsync);
    }

    /// <summary>Espera a que terminen las subidas y lecturas en curso (para los tests y al cerrar sesión).</summary>
    public async Task WhenIdleAsync()
    {
        Task tail;
        do
        {
            tail = _tail;
            await tail;
        }
        while (tail != _tail);
    }

    public Task ThemeChangedAsync(string mode) =>
        _session.IsSynced(LocalDocs.ThemeKey) ? OnWrittenAsync(LocalDocs.ThemeKey, ThemeJson(mode)) : Task.CompletedTask;

    public async Task UploadDeviceDataAsync()
    {
        await WhenIdleAsync();
        foreach (var key in LocalDocs.ListKeys)
        {
            await _session.DataGate.WaitAsync();
            try
            {
                var now = _now();
                var device = LocalDocs.Split(key, await ReadDeviceAsync(key), now);
                var accountJson = await ReadLocalAsync(key);
                var account = LocalDocs.Split(key, accountJson, now);
                if (device is null || account is null)
                {
                    RaiseWarning("Algunos datos no se han podido leer y no se han subido.");
                    continue;
                }

                var existing = account.ToDictionary(d => d.Id, StringComparer.Ordinal);
                var include = device.Where(d => !existing.TryGetValue(d.Id, out var mine) || d.UpdatedAt > mine.UpdatedAt).ToList();
                if (include.Count > 0)
                {
                    await WriteSyncedAsync(key, LocalDocs.Apply(key, accountJson, include)!);
                }
            }
            finally
            {
                _session.DataGate.Release();
            }
        }

        _suites.Invalidate();

        if (await ReadLocalAsync(LocalDocs.RollsKey) is null && await ReadDeviceAsync(LocalDocs.RollsKey) is { } rolls)
        {
            await WriteSyncedAsync(LocalDocs.RollsKey, rolls);
        }

        await KeepDeviceDataAsync();
    }

    public async Task KeepDeviceDataAsync()
    {
        await Enqueue(async () =>
        {
            _state = _state with { DeviceChoiceMade = true };
            await SaveStateAsync();
        });
        NeedsDeviceChoice = false;
        RaiseChanged();
    }

    public async Task<string?> DownloadAccountDataAsync()
    {
        var result = await SendAsync(HttpMethod.Get, "api/export");
        if (result.Status != HttpStatusCode.OK || result.Body is null)
        {
            return Unreachable;
        }

        await _indexed.DownloadAsync("hackmaster-cuenta.json", result.Body);
        return null;
    }

    public async Task<string?> DeleteAccountAsync()
    {
        await WhenIdleAsync();
        var result = await SendAsync(HttpMethod.Delete, "api/account");
        if (result.Status != HttpStatusCode.NoContent)
        {
            return Unreachable;
        }

        // La nube ya no tiene nada: se olvidan sus versiones. La copia del dispositivo se queda.
        await Enqueue(async () =>
        {
            _state = Forgotten;
            await SaveStateAsync();
        });
        await SignOutAsync(deleted: true);
        return null;
    }

    public async Task<bool> TakeAccountDeletedAsync()
    {
        if (await _browser.GetDeviceAsync(DeletedKey) is not "1")
        {
            return false;
        }

        await _browser.SetLocalAsync(DeletedKey, "");
        return true;
    }

    /// <summary>Estado de un dispositivo cuya cuenta se ha borrado: no recuerda nada de la nube y no sube nada.</summary>
    private static SyncState Forgotten => SyncState.Empty with { DeviceChoiceMade = true, AccountDeleted = true };

    /// <summary>La cuenta se borró desde otro dispositivo. La copia de este se queda.</summary>
    private async Task ForgetAccountAsync()
    {
        _state = Forgotten;
        await SaveStateAsync();
        SetStatus(SyncStatus.Synced);
        RaiseChanged();
    }

    public async Task RestoreAccountAsync()
    {
        await Enqueue(async () =>
        {
            if (!_state.AccountDeleted)
            {
                return;
            }

            _state = SyncState.Empty with { DeviceChoiceMade = true };
            // Las tiradas no llevan fecha: si otro dispositivo ya ha vuelto a usar la cuenta, valen las suyas.
            AddAllPending(rollsAt: DateTimeOffset.UnixEpoch);
            await SaveStateAsync();
            RaiseChanged();
        });
        await SyncNowAsync();
    }

    /// <summary>Todo lo del dispositivo pasa a pendiente; al leer la nube, cada elemento se resuelve como un conflicto.</summary>
    private void AddAllPending(DateTimeOffset? rollsAt = null)
    {
        foreach (var key in LocalDocs.ListKeys.Append(LocalDocs.RollsKey))
        {
            foreach (var doc in LocalDocs.Split(key, _snapshot.GetValueOrDefault(key), rollsAt ?? _now()) ?? [])
            {
                _state = _state.WithPending(LocalDocs.UnawareOfNewer(doc, advancedRead: false));
            }
        }
    }

    public async Task<IReadOnlyList<InvitationInfo>?> ListInvitationsAsync()
    {
        var result = await SendAsync(HttpMethod.Get, "api/invitations");
        return result.Status == HttpStatusCode.OK && result.Body is not null
            ? JsonSerializer.Deserialize<List<InvitationInfo>>(result.Body, JsonOptions)
            : null;
    }

    public async Task<IReadOnlyList<SharedCharacter>?> ListSharedCharactersAsync()
    {
        var result = await SendAsync(HttpMethod.Get, "api/shared-characters");
        return result.Status == HttpStatusCode.OK && result.Body is not null
            ? [.. JsonSerializer.Deserialize<List<SharedWire>>(result.Body, JsonOptions)!.Select(s => new SharedCharacter(
                s.Owner, s.UpdatedAt, LocalDocs.ReadCharacter(new SyncDoc(s.Id, SyncKinds.Character, s.SchemaVersion, s.UpdatedAt, false, s.Payload))))]
            : null;
    }

    public async Task<string?> InviteAsync(string email, AccountRole role)
    {
        var result = await SendAsync(HttpMethod.Put, $"api/invitations/{Uri.EscapeDataString(email.Trim())}?role={AccountRoles.Id(role)}");
        return result.Status switch
        {
            HttpStatusCode.NoContent => null,
            HttpStatusCode.BadRequest => "Ese correo no es válido.",
            _ => Unreachable,
        };
    }

    public async Task<string?> UninviteAsync(string email)
    {
        var result = await SendAsync(HttpMethod.Delete, "api/invitations/" + Uri.EscapeDataString(email));
        return result.Status == HttpStatusCode.NoContent ? null : Unreachable;
    }

    public async Task<string?> RequestAccessAsync()
    {
        var asked = AccountId;
        var result = await SendAsync(HttpMethod.Post, "api/access-request");
        if (AccountId != asked || State != AccountState.NotInvited)
        {
            return null;
        }

        switch (result.Status)
        {
            case HttpStatusCode.NoContent:
                SetAccess(AccessState.Pending);
                return null;
            case HttpStatusCode.Forbidden:
                SetAccess(AccessState.Rejected);
                return null;
            case HttpStatusCode.Conflict:
                // La han invitado mientras tanto.
                return await CheckAccessAsync();
            case HttpStatusCode.TooManyRequests:
                return "Ahora mismo hay demasiadas solicitudes. Prueba otro día o habla con quien administra la aplicación.";
            default:
                return AccessProblem(result.Status);
        }
    }

    public async Task<string?> WithdrawAccessAsync()
    {
        var asked = AccountId;
        var result = await SendAsync(HttpMethod.Delete, "api/access-request");
        if (AccountId != asked || State != AccountState.NotInvited)
        {
            return null;
        }

        if (result.Status == HttpStatusCode.NoContent)
        {
            // Se vuelve a preguntar: podían haberla rechazado antes.
            SetAccess(AccessState.None);
            await AskAccessAsync(enter: false);
            return null;
        }

        // Si ya la habían aceptado, se dice, pero no se entra: ha pedido lo contrario.
        return result.Status == HttpStatusCode.Conflict ? await AskAccessAsync(enter: false) : AccessProblem(result.Status);
    }

    public async Task<string?> EnterWithPasswordAsync(string password)
    {
        var asked = AccountId;
        var result = await SendAsync(HttpMethod.Post, "api/access-password", content: new { password });
        if (AccountId != asked || State != AccountState.NotInvited)
        {
            return null;
        }

        var error = result.Json is { ValueKind: JsonValueKind.Object } json && json.TryGetProperty("error", out var code) ? code.GetString() : null;
        switch (result.Status, error)
        {
            case (HttpStatusCode.NoContent, _):
                return await CheckAccessAsync();
            case (HttpStatusCode.Forbidden, "wrong-password"):
                return "Esa no es la contraseña. Prueba otra vez.";
            case (HttpStatusCode.Forbidden, "rejected"):
                PasswordHint = null;
                SetAccess(AccessState.Rejected);
                return null;
            case (HttpStatusCode.Forbidden, "removed"):
                return "A esta cuenta se le quitó el acceso, así que no puede entrar con la contraseña. Pide acceso o habla con quien administra la aplicación.";
            case (HttpStatusCode.TooManyRequests, _):
                return "Ha habido demasiados intentos. Prueba dentro de una hora o pide acceso.";
            case (HttpStatusCode.NotFound, _):
                PasswordHint = null;
                RaiseChanged();
                return "Ya no se puede entrar con contraseña. Pide acceso.";
            default:
                return AccessProblem(result.Status);
        }
    }

    public Task<string?> CheckAccessAsync() => AskAccessAsync(enter: true);

    /// <summary>
    /// Pregunta por la solicitud. Al volver a la aplicación no entra sola (<paramref name="enter"/>): cambiaría
    /// de cuenta a mitad de lo que se esté escribiendo.
    /// </summary>
    private async Task<string?> AskAccessAsync(bool enter)
    {
        var asked = AccountId;
        var me = await SendAsync(HttpMethod.Get, "api/me");
        if (AccountId != asked || State != AccountState.NotInvited)
        {
            return null;
        }

        if (me.Status == HttpStatusCode.OK && enter)
        {
            await InitializeAsync();
            return null;
        }

        if (me.Status is HttpStatusCode.OK or HttpStatusCode.Forbidden)
        {
            PasswordHint = me.Status == HttpStatusCode.OK ? null : ReadPasswordHint(me.Json);
            SetAccess(me.Status == HttpStatusCode.OK ? AccessState.Accepted : ReadAccess(me.Json));
            return null;
        }

        return AccessProblem(me.Status);
    }

    private void SetAccess(AccessState access)
    {
        Access = access;
        RaiseChanged();
    }

    private static AccessState ReadAccess(JsonElement? json) =>
        json is { ValueKind: JsonValueKind.Object } body && body.TryGetProperty("request", out var request) && request.ValueKind == JsonValueKind.String
            ? request.GetString() switch
            {
                "none" => AccessState.None,
                "pending" => AccessState.Pending,
                "rejected" => AccessState.Rejected,
                _ => AccessState.Unknown,
            }
            : AccessState.Unknown;

    private static string? ReadPasswordHint(JsonElement? json) =>
        json is { ValueKind: JsonValueKind.Object } body && body.TryGetProperty("passwordHint", out var hint) && hint.ValueKind == JsonValueKind.String
            ? hint.GetString()
            : null;

    private static string AccessProblem(HttpStatusCode? status) => status == HttpStatusCode.Unauthorized
        ? "Tu sesión ha caducado. Ciérrala y vuelve a entrar."
        : "No se ha podido hacer. Comprueba la conexión y prueba otra vez.";

    public async Task<IReadOnlyList<AccessRequestInfo>?> ListAccessRequestsAsync()
    {
        var asked = AccountId;
        var result = await SendAsync(HttpMethod.Get, "api/access-requests");
        if (result.Status != HttpStatusCode.OK || result.Body is null)
        {
            return null;
        }

        var requests = JsonSerializer.Deserialize<List<AccessRequestInfo>>(result.Body, JsonOptions)!;
        if (AccountId == asked && PendingAccessRequests != requests.Count)
        {
            PendingAccessRequests = requests.Count;
            RaiseChanged();
        }

        return requests;
    }

    private Task CountAccessRequestsAsync() => State == AccountState.SignedIn && IsAdmin ? ListAccessRequestsAsync() : Task.CompletedTask;

    public async Task<string?> AcceptAccessAsync(string id)
    {
        var result = await SendAsync(HttpMethod.Put, "api/access-requests/" + Uri.EscapeDataString(id));
        return result.Status switch
        {
            HttpStatusCode.NoContent => null,
            HttpStatusCode.NotFound => "Esa solicitud ya no está: la han retirado o ya se había decidido.",
            _ => Unreachable,
        };
    }

    public async Task<string?> RejectAccessAsync(string id)
    {
        var result = await SendAsync(HttpMethod.Delete, "api/access-requests/" + Uri.EscapeDataString(id));
        return result.Status == HttpStatusCode.NoContent ? null : Unreachable;
    }

    public async Task<string?> SuggestAsync(Suggestion suggestion)
    {
        var result = await SendAsync(HttpMethod.Post, "api/suggestions", content: suggestion);
        var error = result.Json is { } json && json.TryGetProperty("error", out var code) ? code.GetString() : null;
        return (result.Status, error) switch
        {
            (HttpStatusCode.NoContent, _) => null,
            (HttpStatusCode.Conflict, _) => "El envío anterior sigue en marcha. Espera un momento y prueba otra vez.",
            (HttpStatusCode.Unauthorized, _) => "Tu sesión ha caducado. Copia el texto, vuelve a iniciar sesión y envíalo de nuevo.",
            (HttpStatusCode.Forbidden, _) => "Tu cuenta ya no está invitada, así que no puede enviar sugerencias.",
            (HttpStatusCode.TooManyRequests, _) => $"Has enviado {Suggestion.MaxPerHour} sugerencias en la última hora. Prueba más tarde.",
            (HttpStatusCode.RequestEntityTooLarge, _) => "La captura es demasiado grande.",
            (HttpStatusCode.BadRequest, _) => "El servicio no ha aceptado la sugerencia. Revisa el texto y la captura.",
            (_, "suggestions-closed") => "El buzón no funciona ahora mismo. Avisa a quien te invitó.",
            _ => "No se ha podido enviar. Comprueba la conexión y prueba otra vez.",
        };
    }

    public async Task<ChronicleList?> ListChronicleAsync() =>
        await ListGroupAsync<ChronicleWire>("api/chronicle", ChronicleKey) is var (items, fromDevice) ? new([.. items.Select(item => item.ToItem())], fromDevice) : null;

    /// <summary>Sin invitación, lo del grupo ya no es para esta cuenta: tampoco las copias del dispositivo.</summary>
    private Task ForgetGroupAsync() => Task.WhenAll(_indexed.SetLocalAsync(ChronicleKey, string.Empty), _indexed.SetLocalAsync(CompanyKey, string.Empty));

    /// <summary>Lo que comparte todo el grupo, del servicio o de la última copia de esta cuenta en el dispositivo.</summary>
    private async Task<(List<TWire> Items, bool FromDevice)?> ListGroupAsync<TWire>(string path, string key)
    {
        var asked = AccountId;
        var result = await SendAsync(HttpMethod.Get, path);
        if (asked is null || AccountId != asked)
        {
            return null;
        }

        if (result.Status == HttpStatusCode.Forbidden)
        {
            await ForgetGroupAsync();
            await AskAccountAsync();
            return null;
        }

        if (result.Status == HttpStatusCode.OK && result.Body is not null)
        {
            var items = JsonSerializer.Deserialize<List<TWire>>(result.Body, JsonOptions)!;
            // Para leerla sin conexión. No pasa por la sincronización: es de todo el grupo.
            await _indexed.SetLocalAsync(key, JsonSerializer.Serialize(new GroupCopy<TWire>(1, items), JsonOptions));
            return (items, false);
        }

        try
        {
            return (await _indexed.GetAsync(key)).Value is { } saved && AccountId == asked
                && JsonSerializer.Deserialize<GroupCopy<TWire>>(saved, JsonOptions) is { SchemaVersion: 1, Items: { } copy }
                ? (copy, true)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public async Task<string?> SaveChronicleAsync(ChronicleEntry entry, string? etag)
    {
        var result = await SendAsync(HttpMethod.Put, "api/chronicle/" + entry.Id, etag: etag, content: new { schemaVersion = ChronicleEntry.CurrentSchemaVersion, entry }, versioned: true);
        return result.Status switch
        {
            HttpStatusCode.OK => null,
            HttpStatusCode.Conflict => "Esta entrada se ha cambiado o borrado desde otro sitio. Copia lo que has escrito y vuelve a abrirla desde la crónica.",
            HttpStatusCode.BadRequest => "El servicio no ha aceptado la entrada. Revisa los datos y los adjuntos.",
            _ => ChronicleProblem(result.Status),
        };
    }

    public async Task<string?> DeleteChronicleAsync(string id)
    {
        var result = await SendAsync(HttpMethod.Delete, "api/chronicle/" + id);
        return result.Status == HttpStatusCode.NoContent ? null : ChronicleProblem(result.Status);
    }

    public async Task<string?> UploadChronicleFileAsync(string id, ChronicleUpload upload)
    {
        var result = await SendAsync(HttpMethod.Put, "api/chronicle-files/" + id, content: upload);
        return result.Status switch
        {
            HttpStatusCode.NoContent => null,
            HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge => $"El servicio no ha aceptado «{upload.Name}».",
            _ => ChronicleProblem(result.Status),
        };
    }

    public async Task<byte[]?> ReadChronicleFileAsync(string id)
    {
        var result = await SendAsync(HttpMethod.Get, "api/chronicle-files/" + id);
        return result.Status == HttpStatusCode.OK && result.Json is { } json && json.TryGetProperty("content", out var content) && content.TryGetBytesFromBase64(out var bytes) ? bytes : null;
    }

    public async Task<CompanyList?> ListCompanyAsync() =>
        await ListGroupAsync<CompanyWire>("api/company", CompanyKey) is var (items, fromDevice) ? new([.. items.Select(item => item.ToItem())], fromDevice) : null;

    public async Task<string?> SaveCompanyAsync(CompanyDocument document, string? etag)
    {
        var result = await SendAsync(HttpMethod.Put, "api/company/" + document.Id, etag: etag, content: new { schemaVersion = CompanyDocument.CurrentSchemaVersion, content = document.Content }, versioned: true);
        return result.Status switch
        {
            HttpStatusCode.OK => null,
            HttpStatusCode.Conflict => "Alguien ha cambiado este documento mientras lo escribías. No se ha guardado lo tuyo, para no borrar lo suyo: copia lo que hayas añadido y vuelve a abrirlo desde la compañía.",
            HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge => "El servicio no ha aceptado el documento. Comprueba que la aplicación está actualizada.",
            HttpStatusCode.Forbidden => "Tu cuenta ya no está invitada, y solo las invitadas pueden cambiarlo.",
            _ => ChronicleProblem(result.Status),
        };
    }

    private static string ChronicleProblem(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Unauthorized => "Tu sesión ha caducado. Copia lo que has escrito y vuelve a iniciar sesión.",
        HttpStatusCode.Forbidden => "Solo puede cambiarla quien la escribió, con una cuenta invitada.",
        _ => "No se ha podido hacer. Comprueba la conexión y prueba otra vez.",
    };

    /// <summary>Una entrada tal como la manda la API.</summary>
    private sealed record ChronicleWire(string Id, string? Author, bool Mine, DateTimeOffset CreatedAt, [property: JsonPropertyName("etag")] string? ETag, int SchemaVersion, string? Payload)
    {
        public ChronicleItem ToItem() => new(Id, Author, Mine, CreatedAt, ETag, ChronicleEntry.Read(SchemaVersion, Payload));
    }

    /// <summary>Un documento de la compañía tal como lo manda la API.</summary>
    private sealed record CompanyWire(string Id, string? Author, DateTimeOffset UpdatedAt, [property: JsonPropertyName("etag")] string? ETag, int SchemaVersion, string? Payload)
    {
        public CompanyItem ToItem() => new(Id, Author, UpdatedAt, ETag, CompanyDocument.Read(Id, SchemaVersion, Payload));
    }

    /// <summary>Lo último que se vio del grupo, para leerlo sin conexión.</summary>
    private sealed record GroupCopy<TWire>(int SchemaVersion, List<TWire> Items);

    /// <summary>Una ficha compartida tal como la manda la API.</summary>
    private sealed record SharedWire(string Id, string? Owner, int SchemaVersion, DateTimeOffset UpdatedAt, string? Payload);

    public void Dispose()
    {
        _retries?.Cancel();
        _retries?.Dispose();
        _browser.Written -= OnWrittenAsync;
        _indexed.Written -= OnWrittenAsync;
    }

    /// <summary>Un archivo del dispositivo ha cambiado: sus cambios quedan pendientes y se suben.</summary>
    /// <remarks>
    /// Los cambios se calculan en el momento, sin esperar a la cola: así no se comparan con lo que
    /// haya llegado de la nube entretanto, y guardar nunca espera a la red.
    /// </remarks>
    private Task OnWrittenAsync(string key, string json)
    {
        if (State is not (AccountState.SignedIn or AccountState.Connecting))
        {
            return Task.CompletedTask;
        }

        if (_loadedFor != _session.AccountId)
        {
            _early[key] = json;
            return Task.CompletedTask;
        }

        AddPending(key, json);
        _ = Enqueue(SaveStateAsync);
        _ = Enqueue(PushAsync);
        return Task.CompletedTask;
    }

    /// <summary>Apunta como pendiente lo que cambia en un archivo respecto a lo último que se conoce de él.</summary>
    private void AddPending(string key, string json)
    {
        foreach (var change in LocalDocs.Changes(key, _snapshot.GetValueOrDefault(key), json, _now()))
        {
            // Hasta releer la nube no se sabe si la ficha tiene allí apartados avanzados (F020) o conjuntos (F011).
            _state = _state.WithPending(_state.SheetsUpToDate ? change : LocalDocs.UnawareOfNewer(change, _state.SheetsRead));
        }

        _snapshot[key] = json;
    }

    /// <summary>Pasa a los datos de la cuenta y lee lo que ya había de ella en el dispositivo.</summary>
    /// <remarks>
    /// Todo con el turno tomado: ninguna ficha, conjunto o libro se lee con las claves de antes y se
    /// guarda con las de la cuenta, ni se guarda a mitad de la lectura.
    /// </remarks>
    private async Task EnterAccountAsync(string account)
    {
        await _session.DataGate.WaitAsync();
        try
        {
            if (AccountId != account)
            {
                // Entretanto se ha cambiado de cuenta o cerrado la sesión.
                return;
            }

            var loaded = _loadedFor == account;
            if (!loaded)
            {
                _loadedFor = null;
                _early.Clear();
            }

            _session.SetAccount(account);
            RaiseChanged();
            if (loaded)
            {
                // Se vuelve a conectar con la misma cuenta: lo que hay en memoria es lo último.
                return;
            }

            await ReadDeviceStateAsync();
            if (AccountId != account)
            {
                return;
            }

            _loadedFor = account;
            await AddEarlyAsync();
        }
        finally
        {
            _session.DataGate.Release();
        }
    }

    private async Task AddEarlyAsync()
    {
        if (_early.Count == 0)
        {
            return;
        }

        foreach (var (key, json) in _early)
        {
            if (_snapshot.GetValueOrDefault(key) != json)
            {
                AddPending(key, json);
                continue;
            }

            // Se guardó antes de leerlo y no se sabe qué había: sube entero.
            foreach (var doc in LocalDocs.Split(key, json, _now()) ?? [])
            {
                _state = _state.WithPending(doc);
            }
        }

        _early.Clear();
        await SaveStateAsync();
    }

    private async Task ReadDeviceStateAsync()
    {
        var raw = await _browser.GetAsync(SyncKey);
        var read = SyncState.Read(raw);
        _state = read.Value ?? SyncState.Empty with { DeviceChoiceMade = true };
        _snapshot.Clear();
        foreach (var key in LocalDocs.SyncedKeys)
        {
            _snapshot[key] = await ReadLocalAsync(key);
        }

        if (read.Error is not null)
        {
            // Se guarda una copia del estado estropeado y todo lo del dispositivo pasa a pendiente:
            // al leer la nube, cada elemento se resuelve como un conflicto (gana el más reciente) en
            // vez de sustituir sin más lo que se cambió aquí.
            await _browser.SetLocalAsync(SyncKey + ".roto", raw!);
            AddAllPending();
            RaiseWarning("No se ha podido leer el estado de la sincronización; se ha guardado una copia y no se ha borrado nada.");
        }
    }

    private async Task PullAsync()
    {
        if (_state.AccountDeleted)
        {
            // No hay nada que subir ni que leer, aunque se haya abierto sin conexión.
            SetStatus(SyncStatus.Synced);
            return;
        }

        // Una versión anterior a F015 pudo guardar aquí fichas compartidas sin su marca, y una anterior a F024
        // se saltó los libros de conjuros, y una anterior a F020 o a F011 las fichas con apartados avanzados o conjuntos: se lee todo una vez.
        var upToDate = _state is { SharingRead: true, BooksRead: true, SheetsUpToDate: true };
        var since = upToDate ? _state.LastSync?.ToUnixTimeSeconds() : null;
        var result = await SendAsync(HttpMethod.Get, since is null ? "api/data" : $"api/data?since={since}");
        if (result.Status != HttpStatusCode.OK || result.Json is not { } body)
        {
            Fail(result.Status);
            return;
        }

        _pullsOk++;
        // Una API anterior no lo dice.
        var generation = body.TryGetProperty("generation", out var copy) ? copy.GetString() : null;
        if (generation is not null && _state.Generation is { } mine && mine != generation)
        {
            await ForgetAccountAsync();
            return;
        }

        var incoming = body.GetProperty("items").Deserialize<List<DocWire>>(JsonOptions)!.Select(d => d.ToDoc()).ToList();
        var recovered = new List<SyncDoc>();
        if (!upToDate)
        {
            // De lo que ya se conocía solo se recupera lo que falta: aquí puede haber cambios sin subir.
            incoming = [.. incoming
                .Select(doc => doc.ETag is not null && _state.Known.GetValueOrDefault(doc.Id) == doc.ETag ? Recover(doc) : doc)
                .OfType<SyncDoc>()];
        }

        var seen = _state.Known;
        var merge = SyncMerge.ApplyIncoming(incoming, _state);
        _state = merge.State with { LastSync = DateTimeOffset.FromUnixTimeSeconds(body.GetProperty("serverTime").GetInt64()), SharingRead = true, BooksRead = true, SheetsRead = true, SheetSuitesRead = true, Generation = generation ?? _state.Generation };
        foreach (var doc in recovered)
        {
            _state = _state.WithPending(doc);
        }

        await ApplyLocalAsync(merge.Apply, seen);
        await SaveStateAsync();
        foreach (var warning in merge.Warnings)
        {
            RaiseWarning(warning);
        }

        _online = true;
        SetStatus(_state.Pending.Count > 0 ? SyncStatus.Pending : SyncStatus.Synced);
        if (merge.Apply.Count > 0)
        {
            // Las páginas vuelven a leer lo guardado aunque el estado no haya cambiado.
            RaiseChanged();
        }

        SyncDoc? Recover(SyncDoc doc)
        {
            var characters = _snapshot.GetValueOrDefault(LocalDocs.CharactersKey);
            if (!_state.SheetsUpToDate)
            {
                if (_state.Pending.Any(p => p.Id == doc.Id))
                {
                    return doc;
                }

                if (LocalDocs.RestoreAdvanced(doc, characters, restoreSharing: !_state.SharingRead) is { } sheet)
                {
                    if (sheet != doc)
                    {
                        // El cambio que la nube no admitió de la versión anterior ya se puede subir.
                        recovered.Add(sheet);
                    }

                    return sheet;
                }
            }

            return _state.SharingRead ? null : LocalDocs.RestoreSharing(doc, characters);
        }
    }

    private async Task PushAsync()
    {
        if (State != AccountState.SignedIn || _state.AccountDeleted)
        {
            return;
        }

        var attempts = 0;
        var postponed = new HashSet<string>(StringComparer.Ordinal);
        while (_state.Pending.FirstOrDefault(p => !postponed.Contains(p.Id)) is { } change && attempts++ < 3 * (_state.Pending.Count + 1))
        {
            var sent = LocalDocs.ToSend(change);
            if (sent != change && change.ETag is not null && !_state.SheetsUpToDate)
            {
                // Lleva conjuntos y va a sustituir una ficha de la nube: antes se lee, para no borrar sus apartados avanzados (F011, FR-005).
                await PullAsync();
                if (!_state.SheetsUpToDate)
                {
                    return;
                }

                continue;
            }

            var result = await SendAsync(HttpMethod.Put, "api/data/" + Uri.EscapeDataString(change.Id), DocWire.From(sent), change.ETag);
            if (result.Status == HttpStatusCode.OK && result.Json is { } saved)
            {
                _state = _state.Sent(saved.Deserialize<DocWire>(JsonOptions)!.ToDoc());
            }
            else if (result.Status == HttpStatusCode.Gone)
            {
                await ForgetAccountAsync();
                return;
            }
            else if (result.Status == HttpStatusCode.Conflict)
            {
                await ResolveConflictAsync(change, result.Json);
            }
            else if (result.Status == HttpStatusCode.BadRequest && change.Kind == SyncKinds.Book)
            {
                // Una API anterior a F024 no conoce los libros: el cambio espera a que se actualice.
                postponed.Add(change.Id);
            }
            else if (result.Status == HttpStatusCode.BadRequest && !_state.SheetsUpToDate
                && result.Json is { } reason && reason.TryGetProperty("error", out var error) && error.GetString() == "older-version")
            {
                // Aún no se ha releído la nube, que ya tiene la ficha en el formato nuevo: al leerla se completa el cambio (F020).
                await PullAsync();
                if (!_state.SheetsUpToDate)
                {
                    return;
                }

                continue;
            }
            else if (result.Status is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge)
            {
                RaiseWarning($"No se ha podido guardar «{change.Label}» en la cuenta; sigue en este dispositivo.");
                _state = _state.WithoutPending(change.Id);
            }
            else
            {
                await SaveStateAsync();
                Fail(result.Status);
                return;
            }

            await SaveStateAsync();
        }

        _online = true;
        SetStatus(_state.Pending.Count > 0 ? SyncStatus.Pending : SyncStatus.Synced);
    }

    private async Task ResolveConflictAsync(SyncDoc change, JsonElement? body)
    {
        if (body is not { } json || !json.TryGetProperty("id", out _))
        {
            // La nube no tiene ese documento (se borró la cuenta, por ejemplo): se crea de nuevo.
            _state = _state with { Pending = [.. _state.Pending.Select(p => p.Id == change.Id ? p with { ETag = null } : p)] };
            return;
        }

        var remote = json.Deserialize<DocWire>(JsonOptions)!.ToDoc();
        // Si entretanto se ha vuelto a guardar aquí, manda lo último.
        var conflict = SyncMerge.Resolve(_state.Pending.FirstOrDefault(p => p.Id == change.Id) ?? change, remote);
        RaiseWarning(conflict.Warning);
        var seen = _state.Known;
        _state = _state.WithKnown(remote.Id, remote.ETag!);
        _state = conflict.Upload ? _state.Replacing(conflict.Winner) : _state.WithoutPending(change.Id);
        if (conflict.Apply)
        {
            await ApplyLocalAsync([conflict.Winner], seen);
        }
    }

    /// <summary>Guarda en el dispositivo lo que llega de la nube, sin volver a subirlo.</summary>
    /// <param name="docs">Lo que hay que guardar.</param>
    /// <param name="seen">Versiones de la nube que ya tenía el dispositivo antes de recibirlo.</param>
    private async Task ApplyLocalAsync(IReadOnlyList<SyncDoc> docs, IReadOnlyDictionary<string, string> seen)
    {
        // Lo que ya estaba pendiente al decidir qué se guarda; lo que se añada después es más nuevo.
        var decided = _state.Pending;
        foreach (var group in docs.GroupBy(d => LocalDocs.KeyForKind(d.Kind)))
        {
            if (group.Key is not { } key)
            {
                continue;
            }

            var gated = LocalDocs.ListKeys.Contains(key);
            if (gated)
            {
                await _session.DataGate.WaitAsync();
            }

            try
            {
                await ApplyKeyAsync(key, [.. group], decided, seen);
            }
            finally
            {
                if (gated)
                {
                    _session.DataGate.Release();
                }
            }
        }

        if (docs.Count > 0)
        {
            _suites.Invalidate();
        }
    }

    /// <remarks>
    /// Mientras se esperaba el turno se ha podido guardar el mismo elemento en este dispositivo: se resuelve como
    /// cualquier conflicto, en vez de taparlo con lo que venía de la nube. El historial de tiradas y el modo no
    /// tienen turno, así que se repite si se han guardado mientras se escribía.
    /// </remarks>
    private async Task ApplyKeyAsync(string key, IReadOnlyList<SyncDoc> docs, IReadOnlyList<SyncDoc> decided, IReadOnlyDictionary<string, string> seen)
    {
        docs = SettleNewer(docs, decided, seen);
        while (docs.Count > 0)
        {
            decided = _state.Pending;
            var current = await ReadLocalAsync(key);
            var updated = LocalDocs.Apply(key, current, docs);
            if (updated is null || updated == current)
            {
                return;
            }

            if (key == LocalDocs.ThemeKey)
            {
                var mode = JsonDocument.Parse(updated).RootElement.GetProperty("mode").GetString();
                try
                {
                    await _js.InvokeVoidAsync("hackmasterTheme.set", mode);
                }
                catch (JSException)
                {
                    // Sin el script del modo, el modo no cambia; el resto sigue.
                }
            }
            else if (LocalDocs.IsIndexed(key))
            {
                await _indexed.SetLocalAsync(key, updated);
            }
            else
            {
                await _browser.SetLocalAsync(key, updated);
            }

            _snapshot[key] = updated;
            // Lo guardado aquí mientras tanto vuelve a su sitio.
            var written = docs.Select(doc => doc.Id).ToHashSet(StringComparer.Ordinal);
            docs = [.. _state.Pending.Where(p => written.Contains(p.Id) && !decided.Contains(p))];
        }
    }

    /// <summary>De lo que venía de la nube, lo que se queda después de compararlo con lo guardado aquí entretanto.</summary>
    private List<SyncDoc> SettleNewer(IReadOnlyList<SyncDoc> docs, IReadOnlyList<SyncDoc> decided, IReadOnlyDictionary<string, string> seen)
    {
        var apply = new List<SyncDoc>();
        foreach (var doc in docs)
        {
            if (_state.Pending.FirstOrDefault(p => p.Id == doc.Id) is not { } mine || decided.Contains(mine))
            {
                apply.Add(doc);
                continue;
            }

            // El cambio se hizo sobre lo que tenía el dispositivo, no sobre lo que estaba llegando.
            var merge = SyncMerge.ApplyIncoming([doc], _state.Replacing(mine with { ETag = seen.GetValueOrDefault(doc.Id) }));
            _state = merge.State;
            foreach (var warning in merge.Warnings)
            {
                RaiseWarning(warning);
            }

            apply.AddRange(merge.Apply);
        }

        return apply;
    }

    private Task WriteSyncedAsync(string key, string json) =>
        LocalDocs.IsIndexed(key) ? _indexed.SetAsync(key, json) : _browser.SetAsync(key, json);

    private async Task<string?> ReadLocalAsync(string key)
    {
        if (key == LocalDocs.ThemeKey)
        {
            try
            {
                return ThemeJson(await _js.InvokeAsync<string>("hackmasterTheme.current"));
            }
            catch (JSException)
            {
                return null;
            }
        }

        return LocalDocs.IsIndexed(key) ? (await _indexed.GetAsync(key)).Value : await _browser.GetAsync(key);
    }

    private async Task<string?> ReadDeviceAsync(string key) =>
        LocalDocs.IsIndexed(key) ? (await _indexed.GetDeviceAsync(key)).Value : await _browser.GetDeviceAsync(key);

    private async Task<bool> DeviceHasDataAsync()
    {
        var now = _now();
        foreach (var key in LocalDocs.ListKeys)
        {
            if (LocalDocs.Split(key, await ReadDeviceAsync(key), now) is { Count: > 0 })
            {
                return true;
            }
        }

        return false;
    }

    private Task SaveStateAsync() => _browser.SetLocalAsync(SyncKey, SyncState.Write(_state));

    private static string ThemeJson(string? mode) => $$"""{"schemaVersion":1,"mode":"{{(mode == "dark" ? "dark" : "light")}}"}""";

    private Task Enqueue(Func<Task> work)
    {
        _tail = ChainAsync(_tail, work);
        return _tail;
    }

    private static async Task ChainAsync(Task previous, Func<Task> work)
    {
        try
        {
            await previous;
        }
        catch (Exception)
        {
            // Un fallo anterior ya se ha avisado; no impide lo siguiente.
        }

        await work();
    }

    private void Fail(HttpStatusCode? status) => SetStatus(status is null ? SyncStatus.Pending : SyncStatus.Failed);

    private void SetStatus(SyncStatus status)
    {
        if (Status == status)
        {
            return;
        }

        Status = status;
        RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke();

    private void RaiseWarning(string text) => Warning?.Invoke(text);

    private async Task<ApiResponse> SendAsync(HttpMethod method, string path, DocWire? body = null, string? etag = null, object? content = null, bool versioned = false)
    {
        try
        {
            var token = await _auth.AccessTokenAsync();
            if (token is null)
            {
                return new(HttpStatusCode.Unauthorized, null, null);
            }

            using var request = new HttpRequestMessage(method, path);
            // Cabecera propia: la Static Web App sustituye Authorization antes de llegar a la API.
            request.Headers.TryAddWithoutValidation(ApiHeaders.Token, "Bearer " + token);
            if (body is not null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
            }

            if (content is not null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(content, JsonOptions), Encoding.UTF8, "application/json");
            }

            if (body is not null && _state.Generation is { } generation)
            {
                request.Headers.TryAddWithoutValidation(ApiHeaders.Generation, generation);
            }

            if (body is not null || versioned)
            {
                request.Headers.TryAddWithoutValidation(etag is null ? "If-None-Match" : "If-Match", etag ?? "*");
            }

            using var response = await _http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            JsonElement? json = null;
            if (text.Length > 0 && response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                try
                {
                    json = JsonDocument.Parse(text).RootElement.Clone();
                }
                catch (JsonException)
                {
                    json = null;
                }
            }

            return new(response.StatusCode, text, json);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JSException or InvalidOperationException)
        {
            // Sin conexión, o no se pudo obtener el token: se reintenta más tarde.
            return new(null, null, null);
        }
    }

    private sealed record ApiResponse(HttpStatusCode? Status, string? Body, JsonElement? Json);

    /// <summary>Documento tal como viaja por la API (contracts/api.md).</summary>
    private sealed record DocWire(
        string Id,
        string Kind,
        int SchemaVersion,
        DateTimeOffset UpdatedAt,
        bool Deleted,
        string? Payload,
        [property: JsonPropertyName("etag")] string? ETag)
    {
        public static DocWire From(SyncDoc doc) => new(doc.Id, doc.Kind, doc.SchemaVersion, doc.UpdatedAt, doc.Deleted, doc.Payload, null);

        public SyncDoc ToDoc() => new(Id, Kind, SchemaVersion, UpdatedAt, Deleted, Payload, ETag);
    }
}
