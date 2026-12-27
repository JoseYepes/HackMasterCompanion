using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HackMaster.Api;
using HackMaster.Api.Tests;
using HackMaster.Domain;
using HackMaster.Domain.Sync;
using HackMaster.Web.Tests.E2E;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.Accounts;

/// <summary>Recorrido con cuenta: necesita la aplicación en marcha y el emulador de Cosmos DB (tests/README.md).</summary>
public sealed class AccountsFactAttribute : FactAttribute
{
    public AccountsFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(E2EFactAttribute.UrlVariable)) || string.IsNullOrEmpty(EmulatorFixture.Endpoint))
        {
            Skip = $"Recorrido con cuenta: define {E2EFactAttribute.UrlVariable} y COSMOS_EMULATOR_ENDPOINT (ver tests/README.md).";
        }
    }
}

/// <summary>
/// Los siete recorridos con cuenta que antes se comprobaban a mano (F017, historia 1;
/// specs/010-cuentas-sincronizacion/quickstart.md), a 390 px.
/// </summary>
[Trait("Category", "Accounts")]
public sealed class AccountJourneyTests(BrowserFixture browser, EmulatorFixture cloud)
    : IClassFixture<BrowserFixture>, IClassFixture<EmulatorFixture>, IAsyncLifetime
{
    private readonly List<TestDevice> _devices = [];
    private readonly FakeGitHub _gitHub = new();

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Ninguna prueba puede haber intentado salir a un sitio real.</summary>
    public Task DisposeAsync()
    {
        Assert.Empty(_devices.SelectMany(device => device.Blocked));
        return Task.CompletedTask;
    }

    private async Task<TestDevice> DeviceAsync([CallerMemberName] string test = "")
    {
        var device = await TestDevice.OpenAsync(browser, cloud.Tokens, cloud.Api(_gitHub.Box()), test);
        _devices.Add(device);
        await BrowserFixture.GoToAsync(device.Page, "");
        return device;
    }

    private async Task<TestAccount> InvitedAsync(string name, AccountRole role = AccountRole.Player)
    {
        var account = TestAccount.New(name);
        await cloud.Store.InviteAsync(account.Email, EmulatorFixture.AdminOid, role);
        return account;
    }

    private static async Task SignedInAsync(TestDevice device, TestAccount account)
    {
        await device.SignInAsync(account);
        await Assertions.Expect(device.Page.Locator("[data-testid=account-name]")).ToContainTextAsync(account.Name);
    }

    /// <summary>Sin desbordamiento horizontal a 390 y 820 px.</summary>
    private static async Task NoOverflowAsync(IPage page)
    {
        foreach (var viewport in new[] { Viewports.Tablet, Viewports.Phone })
        {
            await page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= document.documentElement.clientWidth"), $"Desbordamiento a {viewport.Width} px");
        }
    }

    private static async Task CreateCharacterAsync(IPage page, string name)
    {
        await page.Locator(".site-nav a[href=fichas]").ClickAsync();
        await page.Locator("[data-testid=character-new]").ClickAsync();
        await page.Locator("[data-testid=character-name]").FillAsync(name);
        await page.Locator("[data-testid=character-save]").ClickAsync();
        await Assertions.Expect(Character(page, name)).ToBeVisibleAsync();
    }

    private static ILocator Character(IPage page, string name) =>
        page.Locator("[data-testid=character-row]", new PageLocatorOptions { HasText = name });

    private static async Task OpenCharactersAsync(IPage page) => await BrowserFixture.GoToAsync(page, "fichas");

    /// <summary>Espera a que la cuenta tenga la ficha: el guardado en la nube va después del local.</summary>
    private async Task InCloudAsync(TestAccount account, string text)
    {
        for (var i = 0; i < 80; i++)
        {
            if ((await cloud.Store.ListAsync(account.Oid, null)).Any(doc => doc.Payload?.Contains(text, StringComparison.Ordinal) == true))
            {
                return;
            }

            await Task.Delay(250);
        }

        Assert.Fail($"«{text}» no llegó a la cuenta en 20 s.");
    }

    [AccountsFact]
    public async Task A_Character_Reaches_The_Other_Device__F017_US1_1_F006_SC001()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await SignedInAsync(phone, ana);
        await CreateCharacterAsync(phone.Page, "Brunilda");
        await InCloudAsync(ana, "Brunilda");

        var computer = await DeviceAsync();
        await SignedInAsync(computer, ana);
        await OpenCharactersAsync(computer.Page);

        await Assertions.Expect(Character(computer.Page, "Brunilda")).ToBeVisibleAsync();
    }

    [AccountsFact]
    public async Task The_Advanced_Sheet_Reaches_The_Other_Device__F020_FR006()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await SignedInAsync(phone, ana);
        await CreateCharacterAsync(phone.Page, "Brunilda");
        await Character(phone.Page, "Brunilda").Locator("a").First.ClickAsync();
        await phone.Page.Locator("[data-testid=character-advanced]").ClickAsync();
        await phone.Page.Locator("[data-testid='sheet-identity.player']").FillAsync("Ana la de Burgos");
        await phone.Page.Locator("[data-testid=sheet-save]").ClickAsync();
        await InCloudAsync(ana, "Ana la de Burgos");

        var computer = await DeviceAsync();
        await SignedInAsync(computer, ana);
        await OpenCharactersAsync(computer.Page);
        await Character(computer.Page, "Brunilda").Locator("a").First.ClickAsync();
        await computer.Page.Locator("[data-testid=character-advanced]").ClickAsync();

        await Assertions.Expect(computer.Page.Locator("[data-testid='sheet-identity.player']")).ToHaveValueAsync("Ana la de Burgos");
        await computer.Page.ReloadAsync();
        await Assertions.Expect(computer.Page.Locator("[data-testid='sheet-identity.player']")).ToHaveValueAsync("Ana la de Burgos");
    }

    [AccountsFact]
    public async Task A_Suggestion_Arrives_With_Its_Reduced_Image__F021_US1_1()
    {
        var ana = await InvitedAsync("Ana");
        var device = await DeviceAsync();
        await SignedInAsync(device, ana);
        var page = device.Page;
        var screenshot = await page.ScreenshotAsync();
        await page.Locator(".site-nav a[href=dados]").ClickAsync();
        await page.Locator("[data-testid=suggestion-link]").ClickAsync();
        await page.Locator("[data-testid=suggestion-text]").FillAsync("Falta un dado");
        await page.Locator("[data-testid=suggestion-image]").SetInputFilesAsync(new FilePayload { Name = "captura.png", MimeType = "image/png", Buffer = screenshot });
        await Assertions.Expect(page.Locator("[data-testid=suggestion-preview]")).ToBeVisibleAsync();

        await page.Locator("[data-testid=suggestion-send]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=suggestion-sent]")).ToBeVisibleAsync();

        Assert.Equal(2, _gitHub.Requests.Count);
        var issue = _gitHub.Requests[1].Body.GetProperty("body").GetString()!;
        Assert.Contains("Falta un dado", issue, StringComparison.Ordinal);
        Assert.Contains("`/dados`", issue, StringComparison.Ordinal);
        Assert.DoesNotContain(ana.Email, issue, StringComparison.OrdinalIgnoreCase);
    }

    [AccountsFact]
    public async Task The_Chronicle_Is_Shared_By_The_Group__F025_US1_US2_SC001_SC003()
    {
        var phone = await DeviceAsync();
        await SignedInAsync(phone, await InvitedAsync("Ana"));
        var page = phone.Page;
        var title = "La cripta " + Guid.NewGuid().ToString("N")[..6];
        byte[] treasure = [0x50, 0x4B, 0x03, 0x04, .. Enumerable.Range(0, 5000).Select(i => (byte)i)];
        await page.Locator(".site-nav a[href=cronica]").ClickAsync();
        await page.Locator("[data-testid=chronicle-new]").ClickAsync();
        await page.Locator("[data-testid=chronicle-date]").FillAsync("2026-12-20");
        await page.Locator("[data-testid=chronicle-title]").FillAsync(title);
        await page.Locator("[data-testid=chronicle-text]").FillAsync("Entramos de noche.");
        await page.Locator("[data-testid=chronicle-files]").SetInputFilesAsync(
        [
            new FilePayload { Name = "mapa.png", MimeType = "image/png", Buffer = await page.ScreenshotAsync() },
            new FilePayload { Name = "tesoro.xlsx", MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Buffer = treasure },
        ]);
        await Assertions.Expect(page.Locator("[data-testid=chronicle-file]")).ToHaveCountAsync(2);
        await page.Locator("[data-testid=chronicle-save]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=chronicle-entry]", new() { HasText = title })).ToBeVisibleAsync();

        var other = await DeviceAsync();
        await SignedInAsync(other, await InvitedAsync("Bo"));
        await other.Page.Locator(".site-nav a[href=cronica]").ClickAsync();
        var entry = other.Page.Locator("[data-testid=chronicle-entry]", new() { HasText = title });
        await Assertions.Expect(entry).ToContainTextAsync("De Ana");
        await entry.Locator("summary").ClickAsync();
        await Assertions.Expect(entry.Locator("[data-testid=chronicle-image]")).ToBeVisibleAsync();
        await Assertions.Expect(entry.Locator("[data-testid=chronicle-delete]")).ToHaveCountAsync(0);
        var download = await other.Page.RunAndWaitForDownloadAsync(() => entry.Locator("[data-testid=chronicle-download]").ClickAsync());
        Assert.Equal("tesoro.xlsx", download.SuggestedFilename);
        Assert.Equal(treasure, await File.ReadAllBytesAsync(await download.PathAsync()));

        // Sin conexión se lee la última copia.
        await other.SetOfflineAsync(true);
        await other.Page.Locator(".site-nav a[href=dados]").ClickAsync();
        await other.Page.Locator(".site-nav a[href=cronica]").ClickAsync();
        await Assertions.Expect(other.Page.Locator("[data-testid=chronicle-offline]")).ToBeVisibleAsync();
        await Assertions.Expect(entry).ToBeVisibleAsync();
    }

    [AccountsFact]
    public async Task The_Company_Documents_Are_Shared_And_Not_Overwritten__F026_US1_SC001_SC002()
    {
        var phone = await DeviceAsync();
        await SignedInAsync(phone, await InvitedAsync("Ana"));
        var other = await DeviceAsync();
        await SignedInAsync(other, await InvitedAsync("Bo"));
        var name = "Lucero " + Guid.NewGuid().ToString("N")[..6];
        foreach (var page in new[] { phone.Page, other.Page })
        {
            await page.Locator(".site-nav a[href=compania]").ClickAsync();
            await page.Locator("[data-testid=company-charter] summary").ClickAsync();
            await page.Locator("[data-testid=company-edit-charter]").ClickAsync();
            await Assertions.Expect(page.Locator("[data-testid='sheet-charter.name']")).ToBeVisibleAsync();
        }

        await phone.Page.Locator("[data-testid='sheet-charter.name']").FillAsync(name);
        await phone.Page.Locator("[data-testid=company-save]").ClickAsync();
        await Assertions.Expect(phone.Page.Locator("[data-testid=company-charter]")).ToContainTextAsync("Ana");

        // Bo la había abierto antes: no la pisa, y lo suyo sigue en pantalla.
        await other.Page.Locator("[data-testid='sheet-charter.name']").FillAsync("De Bo");
        await other.Page.Locator("[data-testid=company-save]").ClickAsync();
        await Assertions.Expect(other.Page.Locator("[data-testid=company-problem]")).ToContainTextAsync("Alguien ha cambiado");
        await Assertions.Expect(other.Page.Locator("[data-testid='sheet-charter.name']")).ToHaveValueAsync("De Bo");

        other.Page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        await other.Page.Locator(".site-nav a[href=compania]").ClickAsync();
        await other.Page.Locator("[data-testid=company-charter] summary").ClickAsync();
        await Assertions.Expect(other.Page.Locator("[data-testid=company-charter]")).ToContainTextAsync(name);

        // Sin conexión se lee la última copia.
        await other.SetOfflineAsync(true);
        await other.Page.Locator(".site-nav a[href=dados]").ClickAsync();
        await other.Page.Locator(".site-nav a[href=compania]").ClickAsync();
        await Assertions.Expect(other.Page.Locator("[data-testid=company-offline]")).ToBeVisibleAsync();
        await Assertions.Expect(other.Page.Locator("[data-testid=company-charter]")).ToContainTextAsync(name);
    }

    [AccountsFact]
    public async Task A_Spell_Book_Reaches_The_Other_Device__F024_US3_2()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await SignedInAsync(phone, ana);
        await phone.Page.Locator(".site-nav a[href=magia]").ClickAsync();
        await phone.Page.Locator("[data-testid=grimoire-books-link]").ClickAsync();
        await phone.Page.Locator("[data-testid=book-new]").ClickAsync();
        await phone.Page.Locator("[data-testid=book-name]").FillAsync("Tomo rojo");
        await phone.Page.Locator("[data-testid=book-save]").ClickAsync();
        await InCloudAsync(ana, "Tomo rojo");

        var computer = await DeviceAsync();
        await SignedInAsync(computer, ana);
        await BrowserFixture.GoToAsync(computer.Page, "magia/mi-grimorio");

        var book = computer.Page.Locator("[data-testid=book-row]", new PageLocatorOptions { HasText = "Tomo rojo" });
        await Assertions.Expect(book).ToBeVisibleAsync();

        // Al recargar la página del libro, sigue ahí.
        await book.Locator("a").ClickAsync();
        await Assertions.Expect(computer.Page.Locator("[data-testid=book-name]")).ToHaveValueAsync("Tomo rojo");
        await computer.Page.ReloadAsync();
        await Assertions.Expect(computer.Page.Locator("[data-testid=book-name]")).ToHaveValueAsync("Tomo rojo");
    }

    [AccountsFact]
    public async Task An_Offline_Change_Goes_Up_When_The_Connection_Returns__F017_US1_2_F006_FR005()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await SignedInAsync(phone, ana);
        await CreateCharacterAsync(phone.Page, "Antes");
        await InCloudAsync(ana, "Antes");

        await Character(phone.Page, "Antes").Locator("a").First.ClickAsync();
        await phone.SetOfflineAsync(true);
        await phone.Page.Locator("[data-testid=character-name]").FillAsync("Despues");
        await phone.Page.Locator("[data-testid=character-save]").ClickAsync();
        await Assertions.Expect(phone.Page.Locator("[data-testid=sync-pending]")).ToBeVisibleAsync();
        Assert.DoesNotContain(await cloud.Store.ListAsync(ana.Oid, null), doc => doc.Payload?.Contains("Despues", StringComparison.Ordinal) == true);

        await phone.SetOfflineAsync(false);
        // Vuelve a intentarlo al recuperar la conexión o, como mucho, cada 30 s.
        await Assertions.Expect(phone.Page.Locator("[data-testid=sync-pending]")).ToBeHiddenAsync(new() { Timeout = 45_000 });
        await InCloudAsync(ana, "Despues");

        var computer = await DeviceAsync();
        await SignedInAsync(computer, ana);
        await OpenCharactersAsync(computer.Page);
        await Assertions.Expect(Character(computer.Page, "Despues")).ToBeVisibleAsync();
        await Assertions.Expect(Character(computer.Page, "Antes")).ToHaveCountAsync(0);
    }

    [AccountsFact]
    public async Task Two_Accounts_On_One_Device_Never_See_Each_Other__F017_US1_3_F006_US3()
    {
        var ana = await InvitedAsync("Ana");
        var luis = await InvitedAsync("Luis");
        var device = await DeviceAsync();
        await SignedInAsync(device, ana);
        await CreateCharacterAsync(device.Page, "Ficha de Ana");
        await InCloudAsync(ana, "Ficha de Ana");
        await device.SignOutAsync();

        await SignedInAsync(device, luis);
        await CreateCharacterAsync(device.Page, "Ficha de Luis");
        await InCloudAsync(luis, "Ficha de Luis");
        await Assertions.Expect(Character(device.Page, "Ficha de Ana")).ToHaveCountAsync(0);
        await device.SignOutAsync();

        await SignedInAsync(device, ana);
        await OpenCharactersAsync(device.Page);
        await Assertions.Expect(Character(device.Page, "Ficha de Ana")).ToBeVisibleAsync();
        await Assertions.Expect(Character(device.Page, "Ficha de Luis")).ToHaveCountAsync(0);
        Assert.DoesNotContain(await cloud.Store.ListAsync(ana.Oid, null), doc => doc.Payload?.Contains("Ficha de Luis", StringComparison.Ordinal) == true);
    }

    [AccountsFact]
    public async Task An_Account_Without_Invitation_Is_Told_And_Keeps_Working__F017_US1_4_F006_FR003()
    {
        var eva = TestAccount.New("Eva");
        var device = await DeviceAsync();
        await CreateCharacterAsync(device.Page, "De antes");

        await device.SignInAsync(eva);

        await Assertions.Expect(device.Page.Locator("[data-testid=not-invited]")).ToContainTextAsync(eva.Oid);
        await CreateCharacterAsync(device.Page, "Solo aqui");
        await Assertions.Expect(Character(device.Page, "De antes")).ToBeVisibleAsync();
        Assert.Empty(await cloud.Store.ListAsync(eva.Oid, null));
    }

    [AccountsFact]
    public async Task Someone_New_Asks_And_The_Admin_Lets_Them_In_With_One_Tap__F029_SC001_SC003()
    {
        var eva = TestAccount.New("Eva");
        var guest = await DeviceAsync();
        await guest.SignInAsync(eva);
        await guest.Page.Locator("[data-testid=access-request]").ClickAsync();
        await Assertions.Expect(guest.Page.Locator("[data-testid=access-withdraw]")).ToBeVisibleAsync();
        await guest.Page.Locator("[data-testid=access-check]").ClickAsync();
        await Assertions.Expect(guest.Page.Locator("[data-testid=access-message]")).ToContainTextAsync("Todavía no");
        await NoOverflowAsync(guest.Page);

        var admin = await DeviceAsync();
        await SignedInAsync(admin, new TestAccount(EmulatorFixture.AdminOid, EmulatorFixture.AdminEmail, "Admin"));
        await admin.Page.Locator("[data-testid=access-count]").ClickAsync();
        var request = admin.Page.Locator("[data-testid=request]", new PageLocatorOptions { HasText = eva.Email });
        await Assertions.Expect(request).ToContainTextAsync("Eva");
        await NoOverflowAsync(admin.Page);
        await request.Locator("[data-testid=request-accept]").ClickAsync();
        await Assertions.Expect(request).ToHaveCountAsync(0);

        await guest.Page.Locator("[data-testid=access-check]").ClickAsync();
        await Assertions.Expect(guest.Page.Locator("[data-testid=account-name]")).ToContainTextAsync("Eva");
        await CreateCharacterAsync(guest.Page, "Ficha de Eva");
        await InCloudAsync(eva, "Ficha de Eva");
    }

    [AccountsFact]
    public async Task Someone_New_Enters_With_The_Group_Password__F031_SC001_SC003()
    {
        var eva = TestAccount.New("Eva");
        var phone = await TestDevice.OpenAsync(browser, cloud.Tokens, cloud.Api(password: AccessPassword.Create("Ábrete Sésamo", "Lo dice Alí")), nameof(Someone_New_Enters_With_The_Group_Password__F031_SC001_SC003));
        _devices.Add(phone);
        await BrowserFixture.GoToAsync(phone.Page, "");
        await phone.SignInAsync(eva);
        var hint = phone.Page.Locator("[data-testid=access-hint]");
        await Assertions.Expect(hint.Locator("summary")).ToBeVisibleAsync();
        await Assertions.Expect(hint.Locator("p")).ToBeHiddenAsync();
        await hint.Locator("summary").ClickAsync();
        await Assertions.Expect(hint.Locator("p")).ToHaveTextAsync("Lo dice Alí");
        await NoOverflowAsync(phone.Page);

        await phone.Page.Locator("[data-testid=access-password]").FillAsync("otra");
        await phone.Page.Locator("[data-testid=access-password-enter]").ClickAsync();
        await Assertions.Expect(phone.Page.Locator("[data-testid=access-message]")).ToContainTextAsync("Esa no es la contraseña");
        await phone.Page.Locator("[data-testid=access-password]").FillAsync("ÁBRETE sésamo");
        await phone.Page.Locator("[data-testid=access-password]").PressAsync("Enter");

        await Assertions.Expect(phone.Page.Locator("[data-testid=account-name]")).ToContainTextAsync("Eva");
        await CreateCharacterAsync(phone.Page, "Ficha de Eva");
        await InCloudAsync(eva, "Ficha de Eva");
    }

    [AccountsFact]
    public async Task Device_Data_Is_Uploaded_If_Accepted__F017_US1_5_F006_US4()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await CreateCharacterAsync(phone.Page, "De antes");
        await SignedInAsync(phone, ana);
        await phone.Page.Locator("[data-testid=device-upload]").ClickAsync();
        await InCloudAsync(ana, "De antes");

        var computer = await DeviceAsync();
        await SignedInAsync(computer, ana);
        await OpenCharactersAsync(computer.Page);
        await Assertions.Expect(Character(computer.Page, "De antes")).ToBeVisibleAsync();

        // La copia del dispositivo sigue donde estaba.
        await phone.SignOutAsync();
        await OpenCharactersAsync(phone.Page);
        await Assertions.Expect(Character(phone.Page, "De antes")).ToBeVisibleAsync();
    }

    [AccountsFact]
    public async Task Device_Data_Is_Kept_Apart_If_Chosen__F017_US1_5_F006_FR010()
    {
        var ana = await InvitedAsync("Ana");
        var device = await DeviceAsync();
        await CreateCharacterAsync(device.Page, "De antes");
        await SignedInAsync(device, ana);
        await device.Page.Locator("[data-testid=device-keep]").ClickAsync();
        await Assertions.Expect(device.Page.Locator("[data-testid=device-choice]")).ToHaveCountAsync(0);

        await OpenCharactersAsync(device.Page);
        await Assertions.Expect(device.Page.Locator("[data-testid=characters-empty]")).ToBeVisibleAsync();
        // Que un cambio llegue a la nube indica que la sincronización ha arrancado: no vuelve a preguntar.
        await CreateCharacterAsync(device.Page, "Nueva");
        await InCloudAsync(ana, "Nueva");
        await Assertions.Expect(device.Page.Locator("[data-testid=device-choice]")).ToHaveCountAsync(0);
        Assert.DoesNotContain(await cloud.Store.ListAsync(ana.Oid, null), doc => doc.Payload?.Contains("De antes", StringComparison.Ordinal) == true);

        await device.SignOutAsync();
        await OpenCharactersAsync(device.Page);
        await Assertions.Expect(Character(device.Page, "De antes")).ToBeVisibleAsync();
    }

    [AccountsFact]
    public async Task An_Invitation_Gives_And_Removes_Access__F017_US1_6_F006_FR003()
    {
        var eva = TestAccount.New("Eva");
        var admin = await DeviceAsync();
        await SignedInAsync(admin, new TestAccount(EmulatorFixture.AdminOid, EmulatorFixture.AdminEmail, "Admin"));
        await BrowserFixture.GoToAsync(admin.Page, "invitaciones");
        await admin.Page.Locator("[data-testid=invite-email]").FillAsync(eva.Email);
        await admin.Page.Locator("[data-testid=invite]").ClickAsync();
        var row = admin.Page.Locator("[data-testid=invitation-list] li", new PageLocatorOptions { HasText = eva.Email });
        await Assertions.Expect(row).ToBeVisibleAsync();

        var guest = await DeviceAsync();
        await SignedInAsync(guest, eva);
        await CreateCharacterAsync(guest.Page, "Ficha de Eva");
        await InCloudAsync(eva, "Ficha de Eva");

        await row.Locator("[data-testid=uninvite]").ClickAsync();
        await Assertions.Expect(row).ToHaveCountAsync(0);
        await guest.Page.ReloadAsync();
        await Assertions.Expect(guest.Page.Locator("[data-testid=not-invited]")).ToBeVisibleAsync();
    }

    [AccountsFact]
    public async Task Data_Is_Downloaded_And_The_Account_Is_Emptied__F017_US1_7_F006_US5()
    {
        var ana = await InvitedAsync("Ana");
        var device = await DeviceAsync();
        await SignedInAsync(device, ana);
        await CreateCharacterAsync(device.Page, "Brunilda");
        await InCloudAsync(ana, "Brunilda");

        await device.Page.Locator("[data-testid=account-name]").ClickAsync();
        var download = await device.Page.RunAndWaitForDownloadAsync(() => device.Page.Locator("[data-testid=account-download]").ClickAsync());
        Assert.Contains("Brunilda", await File.ReadAllTextAsync(await download.PathAsync()));

        await device.Page.Locator("[data-testid=account-delete-confirm]").FillAsync("BORRAR");
        await device.Page.Locator("[data-testid=account-delete]").ClickAsync();
        // Al borrar la cuenta se cierra la sesión; la copia del dispositivo se queda.
        await device.SignedOutAsync();
        await Assertions.Expect(device.Page.Locator("[data-testid=account-deleted]")).ToContainTextAsync("Cuenta borrada");
        Assert.Empty(await cloud.Store.ListAsync(ana.Oid, null));
    }

    [AccountsFact]
    public async Task Another_Open_Device_Does_Not_Bring_A_Deleted_Account_Back__F006_FR011()
    {
        var ana = await InvitedAsync("Ana");
        var phone = await DeviceAsync();
        await SignedInAsync(phone, ana);
        await CreateCharacterAsync(phone.Page, "Brunilda");
        await InCloudAsync(ana, "Brunilda");

        Assert.Equal(204, (await cloud.Api().DeleteAccountAsync(cloud.Tokens.Bearer(ana.Oid, ana.Email))).Status);
        await CreateCharacterAsync(phone.Page, "Cid");

        await Assertions.Expect(phone.Page.Locator("[data-testid=account-was-deleted]")).ToBeVisibleAsync();
        await NoOverflowAsync(phone.Page);
        Assert.Empty(await cloud.Store.ListAsync(ana.Oid, null));

        await phone.Page.Locator("[data-testid=account-restore]").ClickAsync();
        await InCloudAsync(ana, "Brunilda");
        await InCloudAsync(ana, "Cid");
    }
}

/// <summary>Roles y fichas compartidas (F015 y F016; specs/021-roles/spec.md).</summary>
[Trait("Category", "Accounts")]
public sealed class RoleJourneyTests(BrowserFixture browser, EmulatorFixture cloud) : IClassFixture<BrowserFixture>, IClassFixture<EmulatorFixture>
{
    private async Task<TestDevice> SignedInAsync(TestAccount account, [CallerMemberName] string test = "")
    {
        var device = await TestDevice.OpenAsync(browser, cloud.Tokens, cloud.Api(), test);
        await BrowserFixture.GoToAsync(device.Page, "");
        await device.SignInAsync(account);
        await Assertions.Expect(device.Page.Locator("[data-testid=account-name]")).ToContainTextAsync(account.Name);
        return device;
    }

    private async Task<TestAccount> InvitedAsync(string name, AccountRole role)
    {
        var account = TestAccount.New(name);
        await cloud.Store.InviteAsync(account.Email, EmulatorFixture.AdminOid, role);
        return account;
    }

    private static async Task SaveAsync(IPage page, bool share)
    {
        await page.Locator("[data-testid=character-share]").SetCheckedAsync(share);
        await page.Locator("[data-testid=character-save]").ClickAsync();
        await Assertions.Expect(page.Locator("[data-testid=character-new]")).ToBeVisibleAsync();
    }

    private async Task SharedInCloudAsync(TestAccount account, int count)
    {
        for (var i = 0; i < 80; i++)
        {
            if ((await cloud.Store.ListAsync(account.Oid, null)).Count(doc => doc.Shared == true) == count)
            {
                return;
            }

            await Task.Delay(250);
        }

        Assert.Fail($"No hay {count} fichas compartidas en la nube tras 20 s.");
    }

    [AccountsFact]
    public async Task A_Sheet_Is_Shared_With_The_Master_And_Stops_Being_Shared__F015_US4()
    {
        // Un nombre propio: el máster de otra prueba también vería esta ficha.
        var ana = await InvitedAsync("Ana " + Guid.NewGuid().ToString("N")[..8], AccountRole.Player);
        var player = await SignedInAsync(ana);
        foreach (var name in new[] { "Privada", "Brunilda" })
        {
            await player.Page.Locator(".site-nav a[href=fichas]").ClickAsync();
            await player.Page.Locator("[data-testid=character-new]").ClickAsync();
            await player.Page.Locator("[data-testid=character-name]").FillAsync(name);
            await SaveAsync(player.Page, share: name == "Brunilda");
        }

        await SharedInCloudAsync(ana, 1);
        var master = await SignedInAsync(await InvitedAsync("Marta", AccountRole.Master));
        await master.Page.Locator(".site-nav a[href=fichas]").ClickAsync();
        await master.Page.Locator("a[href='fichas/compartidas']").ClickAsync();
        var sheets = master.Page.Locator("[data-testid=shared-character]", new PageLocatorOptions { HasText = ana.Name });
        await Assertions.Expect(sheets).ToHaveCountAsync(1);
        await Assertions.Expect(sheets).ToContainTextAsync("Brunilda");

        await player.Page.Locator("[data-testid=character-row]", new PageLocatorOptions { HasText = "Brunilda" }).Locator("a").ClickAsync();
        await SaveAsync(player.Page, share: false);
        await SharedInCloudAsync(ana, 0);
        await BrowserFixture.GoToAsync(master.Page, "fichas/compartidas");
        await Assertions.Expect(master.Page.Locator("[data-testid=shared-character], [data-testid=shared-empty]").First).ToBeVisibleAsync();
        await Assertions.Expect(sheets).ToHaveCountAsync(0);

        Assert.Empty(player.Blocked.Concat(master.Blocked));
    }

    [AccountsFact]
    public async Task Only_The_Admin_Sees_The_Doubts_And_Gives_Roles__F015_US2_F016_US1()
    {
        var bo = await InvitedAsync("Bo", AccountRole.Player);
        var guest = await SignedInAsync(bo);
        await Assertions.Expect(guest.Page.Locator(".site-nav a[href=dudas]")).ToHaveCountAsync(0);
        await BrowserFixture.GoToAsync(guest.Page, "dudas");
        await Assertions.Expect(guest.Page.Locator("[data-testid=doubts-denied]")).ToBeVisibleAsync();

        var admin = await SignedInAsync(new TestAccount(EmulatorFixture.AdminOid, EmulatorFixture.AdminEmail, "Admin"));
        await admin.Page.Locator(".site-nav a[href=dudas]").ClickAsync();
        await Assertions.Expect(admin.Page.Locator("[data-testid=sheet-doubts]")).ToBeVisibleAsync();
        await BrowserFixture.GoToAsync(admin.Page, "invitaciones");
        await admin.Page.Locator("[data-testid=invitation-list] li", new PageLocatorOptions { HasText = bo.Email }).Locator("select").SelectOptionAsync("master");
        await Assertions.Expect(admin.Page.Locator("[data-testid=invitations-message]")).ToContainTextAsync("máster");

        await BrowserFixture.GoToAsync(guest.Page, "cuenta");
        await Assertions.Expect(guest.Page.Locator("[data-testid=account-role]")).ToHaveTextAsync("Máster");

        // Una ficha compartida con textos largos, para medir también esa página.
        var sheet = new Character
        {
            Id = "larga",
            Name = "Brunilda " + new string('a', 80),
            Equipment = new string('e', 120),
            Notes = new string('n', 120),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            SharedWithMaster = true,
        };
        var doc = LocalDocs.Split(LocalDocs.CharactersKey, StoredData.Write(CharactersFile.Empty with { Characters = [sheet] }), sheet.UpdatedAt)!.Single();
        var body = JsonSerializer.Serialize(new { id = doc.Id, kind = doc.Kind, schemaVersion = doc.SchemaVersion, updatedAt = doc.UpdatedAt, deleted = false, payload = doc.Payload });
        Assert.Equal(200, (await cloud.Api().PutAsync(cloud.Tokens.Bearer(bo.Oid, bo.Email), doc.Id, null, "*", body)).Status);

        foreach (var (viewport, mode) in Viewports.All.SelectMany(viewport => new[] { (viewport, "light"), (viewport, "dark") }))
        {
            await admin.Page.SetViewportSizeAsync(viewport.Width, viewport.Height);
            await admin.Page.EvaluateAsync("mode => localStorage.setItem('hackmaster.theme', JSON.stringify({ schemaVersion: 1, mode }))", mode);
            foreach (var (path, ready) in new[] { ("fichas/compartidas", "[data-testid=shared-character]:has-text('Brunilda aaa')"), ("", ".sections a[href=dudas]"), ("dudas", "[data-testid=sheet-doubts]"), ("invitaciones", "[data-testid=invitation-list] li"), ("cuenta", "[data-testid=account-role]"), ("fichas/nueva", "[data-testid=character-share]") })
            {
                await BrowserFixture.GoToAsync(admin.Page, path);
                await admin.Page.Locator(ready).First.WaitForAsync();
                if (path == "fichas/compartidas")
                {
                    await admin.Page.Locator(ready).First.Locator("summary").ClickAsync();
                    await admin.Page.Locator(ready).First.Locator(".shared-text").First.WaitForAsync();
                }

                var widths = await admin.Page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
                Assert.True(widths[0] <= widths[1], $"/{path} a {viewport.Width} px ({mode}): el contenido mide {widths[0]} px y la pantalla {widths[1]} px.");
            }
        }

        Assert.Empty(guest.Blocked.Concat(admin.Blocked));
    }
}

/// <summary>El propio simulador: lo que no está simulado no sale del navegador (F017, contrato).</summary>
[Trait("Category", "E2E")]
public sealed class TestDeviceTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    [E2EFact]
    public async Task Requests_To_Real_Sites_Are_Cut_And_Reported__F017_FR002()
    {
        var device = await TestDevice.OpenAsync(browser, new TestTokens(), api: null, "corte");
        var answered = new ConcurrentQueue<string>();
        var failed = new ConcurrentQueue<string>();
        device.Page.Response += (_, response) => answered.Enqueue(response.Url);
        device.Page.RequestFailed += (_, request) => failed.Enqueue(request.Url);
        await BrowserFixture.GoToAsync(device.Page, "");
        Assert.Empty(device.Blocked);

        // Sin DataApi, la API de los usuarios tampoco está simulada: se corta al iniciar sesión.
        await device.SignInAsync(TestAccount.New("Ana"));

        await Assertions.Expect(device.Page.Locator("[data-testid=sign-in], [data-testid=account-name], [data-testid=sync-failed]").First).ToBeVisibleAsync();
        await device.Page.WaitForURLAsync(url => !url.Contains("authentication/", StringComparison.Ordinal));
        for (var i = 0; i < 80 && !failed.Any(IsApi); i++)
        {
            await Task.Delay(250);
        }

        Assert.Contains(device.Blocked, IsApi);
        Assert.Contains(failed, IsApi);
        Assert.DoesNotContain(answered, IsApi);

        static bool IsApi(string request) => request.Contains("/api/me", StringComparison.Ordinal);
    }
}
