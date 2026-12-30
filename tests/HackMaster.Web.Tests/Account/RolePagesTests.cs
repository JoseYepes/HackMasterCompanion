using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Layout;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests.Account;

/// <summary>Lo que ve cada rol: dudas, invitaciones y fichas compartidas (F015 y F016).</summary>
public class RolePagesTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountSync _sync = new();
    private readonly PlayerCharacters _characters;

    public RolePagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath).Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IAccountSync>(_sync);
        Services.AddSingleton(TestData.Create());
        Services.AddSingleton(new GrimoireData(
            [new Spell { Slug = "agrandar", Name = "Agrandar", SearchName = "agrandar", Class = SpellClass.Mage, Level = 1 }],
            [],
            [new SpellDoubt { Id = "conjuro-1", Subject = "Agrandar", Class = SpellClass.Mage, Slug = "agrandar", Question = "Prueba: ¿qué escuela?" }]));
        var store = new IndexedStore(JSInterop.JSRuntime);
        Services.AddSingleton(store);
        _characters = new PlayerCharacters(store);
        Services.AddSingleton(new PlayerBooks(store));
        Services.AddSingleton(new PendingCreation(store));
        Services.AddSingleton(_characters);
        Services.AddSingleton(new BrowserStore(JSInterop.JSRuntime));
        Services.AddSingleton<PlayerSuites>();
        Services.AddSingleton<IRandom>(new SystemRandom());
    }

    private void SignIn(AccountRole role)
    {
        _sync.SignIn("Ana");
        _sync.Role = role;
    }

    private static Character Pj(string name, bool shared = false) => new()
    {
        Id = "ficha-1",
        Name = name,
        Race = "Enano",
        Class = "Guerrero",
        Level = 3,
        Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)).With(Ability.INT, new AbilityScore(12)),
        Skills = [new CharacterSkill("herbalismo", "Herbalismo") { Improvements = [new SkillImprovement(5, 3)] }, new CharacterSkill("rastrear", "Rastrear", 25, 2)],
        Equipment = "Hacha",
        Notes = "Teme al agua",
        CreatedAt = At,
        UpdatedAt = At,
        SharedWithMaster = shared,
    };

    private string[] Doubts() =>
    [
        .. Render<MainLayout>().FindAll(".site-nav a[href=dudas]").Select(_ => "menú"),
        .. Render<Home>().FindAll("a[href=dudas]").Select(_ => "inicio"),
        .. Render<SkillDetail>(p => p.Add(page => page.Slug, "cerrajeria")).FindAll("[data-testid=doubt-notice]").Select(_ => "habilidad"),
        .. Render<SpellDetail>(p => p.Add(page => page.Class, "mago").Add(page => page.Slug, "agrandar")).FindAll("[data-testid=spell-doubts-notice]").Select(_ => "conjuro"),
        .. Render<Doubts>().FindAll("[data-testid=sheet-doubts], [data-testid=spell-doubts]").Select(_ => "página"),
    ];

    [Fact]
    public void Without_Session_There_Are_No_Doubts__F016_FR007_FR008_FR009_SC001()
    {
        Assert.Empty(Doubts());
        Assert.Contains("administra", Render<Doubts>().Find("[data-testid=doubts-denied]").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AccountRole.Player)]
    [InlineData(AccountRole.Master)]
    public void Players_And_Masters_See_No_Doubts__F016_FR007_FR008_FR009_SC001(AccountRole role)
    {
        SignIn(role);

        Assert.Empty(Doubts());
        Assert.Single(Render<Doubts>().FindAll("[data-testid=doubts-denied]"));
    }

    [Fact]
    public void The_Admin_Sees_The_Doubts_Everywhere__F016_US1_3()
    {
        SignIn(AccountRole.Admin);

        Assert.Equal(["menú", "inicio", "habilidad", "conjuro", "página", "página"], Doubts());
        Assert.Empty(Render<Doubts>().FindAll("[data-testid=doubts-denied]"));
    }

    [Fact]
    public void Doubts_Leave_The_Menu_On_Sign_Out_Without_Reloading__F016_US1_4()
    {
        SignIn(AccountRole.Admin);
        var cut = Render<MainLayout>();
        Assert.Single(cut.FindAll(".site-nav a[href=dudas]"));

        _sync.State = AccountState.SignedOut;
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".site-nav a[href=dudas]")));
    }

    [Fact]
    public void While_Connecting_Nobody_Is_Told_Off__F016_US1()
    {
        _sync.State = AccountState.Connecting;

        var cut = Render<Doubts>();

        Assert.Empty(cut.FindAll("[data-testid=doubts-denied]"));
        Assert.Empty(cut.FindAll("[data-testid=sheet-doubts]"));
    }

    [Theory]
    [InlineData(AccountRole.Player, "Jugador")]
    [InlineData(AccountRole.Master, "Máster")]
    [InlineData(AccountRole.Admin, "Administrador")]
    public void The_Account_Page_Says_The_Role__F015_FR005(AccountRole role, string name)
    {
        SignIn(role);

        Assert.Equal(name, Render<AccountPage>().Find("[data-testid=account-role]").TextContent.Trim());
    }

    [Fact]
    public void Inviting_Chooses_The_Role_And_Starts_As_Player__F015_US2_1()
    {
        SignIn(AccountRole.Admin);
        var cut = Render<Invitations>();
        Assert.Equal("player", cut.Find("[data-testid=invite-role]").GetAttribute("value"));

        cut.Find("[data-testid=invite-email]").Input("bo@pruebas.example");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Equal(AccountRole.Player, Assert.Single(_sync.InvitationList).AccountRole));

        cut.Find("[data-testid=invite-email]").Input("cid@pruebas.example");
        cut.Find("[data-testid=invite-role]").Change("master");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Assert.Equal(AccountRole.Master, _sync.InvitationList.Single(i => i.Email == "cid@pruebas.example").AccountRole));
        // La siguiente invitación vuelve a empezar como jugador.
        Assert.Equal("player", cut.Find("[data-testid=invite-role]").GetAttribute("value"));
    }

    [Fact]
    public void The_Role_Of_An_Invited_Person_Can_Be_Changed__F015_US2_2_US2_3()
    {
        SignIn(AccountRole.Admin);
        _sync.InvitationList.Add(new InvitationInfo("bo@pruebas.example", At));
        var cut = Render<Invitations>();
        Assert.Equal("player", cut.Find("[data-testid=invitation-role]").GetAttribute("value"));

        cut.Find("[data-testid=invitation-role]").Change("master");

        cut.WaitForAssertion(() => Assert.Equal(AccountRole.Master, Assert.Single(_sync.InvitationList).AccountRole));
        Assert.Contains("bo@pruebas.example", cut.Find("[data-testid=invitations-message]").TextContent, StringComparison.Ordinal);
    }

    private IRenderedComponent<CharacterEditor> Edit()
    {
        Assert.Null(_characters.SaveAsync(Pj("Grimbold")).GetAwaiter().GetResult());
        Services.GetRequiredService<NavigationManager>().NavigateTo("fichas/ficha-1");
        return Render<CharacterEditor>(p => p.Add(page => page.Id, "ficha-1"));
    }

    [Fact]
    public void Without_Session_A_Sheet_Cannot_Be_Shared__F015_US4() => Assert.Empty(Edit().FindAll("[data-testid=character-share]"));

    [Fact]
    public void The_Owner_Shares_And_Stops_Sharing_A_Sheet__F015_FR013()
    {
        SignIn(AccountRole.Player);
        var cut = Edit();
        Assert.False(cut.Find("[data-testid=character-share]").HasAttribute("checked"));

        cut.Find("[data-testid=character-share]").Change(true);
        cut.Find("[data-testid=character-save]").Click();
        Assert.True(_characters.Find("ficha-1")!.SharedWithMaster);

        cut = Render<CharacterEditor>(p => p.Add(page => page.Id, "ficha-1"));
        cut.Find("[data-testid=character-share]").Change(false);
        cut.Find("[data-testid=character-save]").Click();
        Assert.False(_characters.Find("ficha-1")!.SharedWithMaster);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_Imported_Sheet_Is_Not_Shared__F015_FR014(bool asCopy)
    {
        Assert.Null(await _characters.ImportAsync(Pj("Grimbold", shared: true), asCopy, "ficha-2", At, replace: false));

        Assert.False(Assert.Single(_characters.Characters).SharedWithMaster);
    }

    [Theory]
    [InlineData(AccountRole.Player, 0)]
    [InlineData(AccountRole.Master, 1)]
    [InlineData(AccountRole.Admin, 1)]
    public void Only_Masters_And_The_Admin_Have_The_Link_To_Shared_Sheets__F015_FR006(AccountRole role, int links)
    {
        SignIn(role);

        Assert.Equal(links, Render<Characters>().FindAll("a[href='fichas/compartidas']").Count);
    }

    [Fact]
    public void A_Player_Is_Not_Shown_Shared_Sheets__F015_FR006()
    {
        SignIn(AccountRole.Player);
        _sync.Shared = [new SharedCharacter("Bo", At, Pj("Grimbold"))];

        var cut = Render<SharedCharacters>();

        Assert.Single(cut.FindAll("[data-testid=shared-denied]"));
        Assert.Equal(0, _sync.SharedLists);
        Assert.DoesNotContain("Grimbold", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Master_Reads_The_Whole_Sheet_And_Cannot_Change_It__F015_US4_1_US4_6()
    {
        SignIn(AccountRole.Master);
        _sync.Shared = [new SharedCharacter("Bo", At, Pj("Grimbold", shared: true)), new SharedCharacter("Cid", At, null)];

        var cut = Render<SharedCharacters>();

        var sheet = cut.Find("[data-testid=shared-character]");
        foreach (var text in new[] { "Grimbold", "Bo", "Enano · Guerrero · nivel 3", "15/47", "Herbalismo", "20 %", "Rastrear", "25 %", "Hacha", "Teme al agua" })
        {
            Assert.Contains(text, sheet.TextContent, StringComparison.Ordinal);
        }

        Assert.Empty(cut.FindAll("main input, input, textarea, select, button"));
        Assert.Contains("Cid", cut.Find("[data-testid=shared-unreadable]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Master_Reads_The_Calculated_Values_And_The_Weight__F032_FR004_FR007()
    {
        SignIn(AccountRole.Master);
        var advanced = AdvancedSheet.Empty.With("current.FUE", "18").With("current.FUE.fraction", "47")
            .WithRows("gear", [new Dictionary<string, string> { ["item"] = "Yunque", ["weight"] = "200", ["carried"] = "x" }]);
        _sync.Shared = [new SharedCharacter("Bo", At, Pj("Grimbold", shared: true) with { Honor = 40, Advanced = advanced })];

        var sheet = Render<SharedCharacters>().Find("[data-testid=shared-character]").TextContent;

        foreach (var part in new[] { "d6+1", "18/47", "Ajuste al daño: +6", "Lleva 205 lb", "Estorbo pesado" })
        {
            Assert.Contains(part, sheet, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_Master_Reads_Only_What_Is_Written_In_The_Advanced_Sheet__F020_FR010()
    {
        SignIn(AccountRole.Master);
        var advanced = AdvancedSheet.Empty.With("saves.spell.target", "15").WithRows("weapons", [new Dictionary<string, string> { ["name"] = "Hacha enana" }]);
        _sync.Shared = [new SharedCharacter("Bo", At, Pj("Grimbold", shared: true) with { Advanced = advanced })];

        var cut = Render<SharedCharacters>();

        var sheet = cut.Find("[data-testid=shared-character]").TextContent;
        Assert.Contains("Tiradas de salvación", sheet, StringComparison.Ordinal);
        Assert.Contains("15", sheet, StringComparison.Ordinal);
        Assert.Contains("Hacha enana", sheet, StringComparison.Ordinal);
        foreach (var empty in new[] { "Disculpas", "Velocidad", "Artes marciales", "Fortaleza", "Jugador" })
        {
            Assert.DoesNotContain(empty, sheet, StringComparison.Ordinal);
        }

        Assert.Empty(cut.FindAll("input, textarea, select, button"));
    }

    [Fact]
    public void While_The_Sheets_Arrive_It_Says_Loading_And_No_Error__F015_US4()
    {
        SignIn(AccountRole.Master);
        var held = new TaskCompletionSource<IReadOnlyList<SharedCharacter>?>();
        _sync.HeldShared.Enqueue(held);

        var cut = Render<SharedCharacters>();

        Assert.Empty(cut.FindAll("[data-testid=shared-error], [role=alert]"));
        Assert.Contains("Cargando", cut.Markup, StringComparison.Ordinal);
        held.SetResult([new SharedCharacter("Bo", At, Pj("Grimbold"))]);
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=shared-character]")));
        Assert.DoesNotContain("Cargando", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Late_Answer_For_Another_Account_Is_Dropped__F015_FR006()
    {
        SignIn(AccountRole.Master);
        _sync.AccountId = "a";
        var late = new TaskCompletionSource<IReadOnlyList<SharedCharacter>?>();
        _sync.HeldShared.Enqueue(late);
        var cut = Render<SharedCharacters>();

        _sync.AccountId = "b";
        _sync.Shared = [new SharedCharacter("Bo", At, Pj("De la cuenta B"))];
        _sync.RaiseChanged();
        cut.WaitForAssertion(() => Assert.Contains("De la cuenta B", cut.Markup, StringComparison.Ordinal));
        late.SetResult([new SharedCharacter("Bo", At, Pj("De la cuenta A"))]);
        cut.Render();

        Assert.DoesNotContain("De la cuenta A", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("De la cuenta B", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void With_The_Role_Unknown_Nobody_Is_Told_Off_Or_Called_Player__F015_FR005()
    {
        SignIn(AccountRole.Player);
        _sync.RoleKnown = false;

        Assert.Contains("sin comprobar", Render<AccountPage>().Find("[data-testid=account-role]").TextContent, StringComparison.Ordinal);
        foreach (var cut in new IRenderedComponent<IComponent>[] { Render<Doubts>(), Render<SharedCharacters>(), Render<Invitations>() })
        {
            Assert.Single(cut.FindAll("[data-testid=role-unknown]"));
            Assert.Empty(cut.FindAll("[data-testid=doubts-denied], [data-testid=shared-denied], [data-testid=invitations-denied]"));
        }

        Assert.Empty(Doubts());
    }

    [Fact]
    public void Before_Checking_The_Session_Nobody_Is_Told_Off__F016_US1()
    {
        _sync.RoleKnown = false;

        Assert.Empty(Render<Doubts>().FindAll("[data-testid=doubts-denied], [data-testid=role-unknown]"));
    }

    [Fact]
    public void Without_Shared_Sheets_Or_Connection_It_Says_So__F015_US4()
    {
        SignIn(AccountRole.Master);
        Assert.Single(Render<SharedCharacters>().FindAll("[data-testid=shared-empty]"));

        _sync.Shared = null;
        Assert.Single(Render<SharedCharacters>().FindAll("[data-testid=shared-error]"));
    }
}
