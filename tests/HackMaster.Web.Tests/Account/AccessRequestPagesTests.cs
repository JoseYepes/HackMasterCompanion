using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests.Account;

/// <summary>Pedir acceso y decidirlo, en pantalla (F029).</summary>
public class AccessRequestPagesTests : BunitContext
{
    private readonly FakeAccountSync _sync = new() { State = AccountState.NotInvited, Access = AccessState.None };

    public AccessRequestPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IAccountSync>(_sync);
    }

    private static AccessRequestInfo Request(string id, string? name = "Eva") => new(id, name, $"{id}@pruebas.example", DateTimeOffset.UnixEpoch);

    private void AsAdmin()
    {
        _sync.State = AccountState.SignedIn;
        _sync.Role = AccountRole.Admin;
    }

    [Fact]
    public void Asking_Says_What_Will_Be_Seen_And_Then_That_It_Is_Pending__F029_US1_1_US1_2()
    {
        var cut = Render<AccountNotices>();
        Assert.Contains("verá tu nombre y tu correo", cut.Find("[data-testid=not-invited]").TextContent, StringComparison.Ordinal);

        cut.Find("[data-testid=access-request]").Click();

        Assert.Equal(["pedir"], _sync.AccessCalls);
        Assert.Contains("falta que te acepten", cut.Find("[data-testid=not-invited]").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=access-request]"));

        cut.Find("[data-testid=access-check]").Click();
        Assert.Equal("Todavía no te han aceptado.", cut.Find("[data-testid=access-message]").TextContent);

        cut.Find("[data-testid=access-withdraw]").Click();
        Assert.Single(cut.FindAll("[data-testid=access-request]"));
    }

    [Fact]
    public void The_Password_Is_Written_And_The_Hint_Waits_To_Be_Asked__F031_US1_1_US1_3_US1_4()
    {
        (_sync.PasswordHint, _sync.AccessError) = ("Lo dice Alí", "Esa no es");
        var cut = Render<AccountNotices>();
        Assert.False(cut.Find("[data-testid=access-hint]").HasAttribute("open"));
        Assert.Contains("Lo dice Alí", cut.Find("[data-testid=access-hint]").TextContent, StringComparison.Ordinal);
        Assert.True(cut.Find("[data-testid=access-password-enter]").HasAttribute("disabled"));

        cut.Find("[data-testid=access-password]").Input("sésamo");
        cut.Find(".access-password").Submit();

        Assert.Equal(["contraseña sésamo"], _sync.AccessCalls);
        cut.WaitForAssertion(() => Assert.Equal("Esa no es", cut.Find("[data-testid=access-message]").TextContent));
        Assert.Single(cut.FindAll("[data-testid=access-request]"));

        _sync.AccessError = null;
        cut.Find(".access-password").Submit();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid=not-invited]")));
    }

    [Fact]
    public void A_Written_Password_Is_Not_Kept_For_Another_Account__F031_US1_1()
    {
        _sync.PasswordHint = "";
        var cut = Render<AccountNotices>();
        cut.Find("[data-testid=access-password]").Input("sésamo");

        _sync.State = AccountState.SignedOut;
        _sync.RaiseChanged();
        _sync.State = AccountState.NotInvited;
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.True(string.IsNullOrEmpty(cut.Find("[data-testid=access-password]").GetAttribute("value"))));
    }

    [Fact]
    public void The_Admin_Sees_Who_Used_The_Password__F031_US2_1_FR006()
    {
        AsAdmin();
        _sync.InvitationList.Add(new InvitationInfo("bo@pruebas.example", DateTimeOffset.UnixEpoch));
        _sync.InvitationList.Add(new InvitationInfo("eva@pruebas.example", DateTimeOffset.UnixEpoch, ByPassword: true));

        var marked = Render<Invitations>().FindAll("[data-testid=by-password]");

        Assert.Contains("eva@pruebas.example", Assert.Single(marked).ParentElement!.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, AccessState.None, 0, 0)]
    [InlineData("", AccessState.None, 1, 0)]
    [InlineData("Lo dice Alí", AccessState.Pending, 1, 1)]
    [InlineData("Lo dice Alí", AccessState.Rejected, 0, 0)]
    [InlineData("Lo dice Alí", AccessState.Accepted, 0, 0)]
    public void The_Password_Is_Offered_Only_When_It_Can_Help__F031_US2_3_EdgeCases(string? hint, AccessState access, int fields, int hints)
    {
        (_sync.PasswordHint, _sync.Access) = (hint, access);
        var cut = Render<AccountNotices>();
        Assert.Equal((fields, hints), (cut.FindAll("[data-testid=access-password]").Count, cut.FindAll("[data-testid=access-hint]").Count));
    }

    [Fact]
    public void A_Failure_Is_Said_And_Can_Be_Retried__F029_EdgeCases()
    {
        _sync.AccessError = "Sin conexión";
        var cut = Render<AccountNotices>();

        cut.Find("[data-testid=access-request]").Click();

        Assert.Equal("Sin conexión", cut.Find("[data-testid=access-message]").TextContent);
        Assert.False(cut.Find("[data-testid=access-request]").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(AccessState.Rejected, "no se ha aceptado tu solicitud", null)]
    [InlineData(AccessState.Accepted, "Han aceptado tu solicitud", "access-enter")]
    [InlineData(AccessState.Unknown, "Pide acceso a quien administra la aplicación", null)]
    public void Each_State_Has_Its_Notice__F029_US1_3_US1_4_EdgeCases(AccessState access, string text, string? button)
    {
        _sync.Access = access;

        var cut = Render<AccountNotices>();

        Assert.Contains(text, cut.Find("[data-testid=not-invited]").TextContent, StringComparison.Ordinal);
        Assert.Equal(button is null ? [] : [button], cut.FindAll("[data-testid=not-invited] button[data-testid]").Select(b => b.GetAttribute("data-testid")));
    }

    [Fact]
    public void The_Header_Counts_The_Requests_Only_For_The_Admin__F029_US2_1()
    {
        _sync.AccessRequests.AddRange([Request("eva"), Request("bo")]);
        _sync.State = AccountState.SignedIn;
        Assert.Empty(Render<LoginDisplay>().FindAll("[data-testid=access-count]"));

        AsAdmin();
        var count = Render<LoginDisplay>().Find("[data-testid=access-count]");

        Assert.Equal(("2", "invitaciones", "2 solicitudes de acceso"), (count.TextContent, count.GetAttribute("href"), count.GetAttribute("aria-label")));
        _sync.AccessRequests.Clear();
        Assert.Empty(Render<LoginDisplay>().FindAll("[data-testid=access-count]"));
    }

    [Fact]
    public void The_Admin_Accepts_And_Rejects_Without_Typing__F029_US2_2_US2_3_SC001()
    {
        AsAdmin();
        _sync.AccessRequests.AddRange([Request("eva"), Request("bo", name: "bo@pruebas.example")]);
        var cut = Render<Invitations>();
        Assert.Contains("Eva", cut.FindAll("[data-testid=request]")[0].TextContent, StringComparison.Ordinal);
        // Una cuenta sin nombre se llama como su correo: no se repite.
        Assert.Empty(cut.FindAll("[data-testid=request]")[1].QuerySelectorAll("strong"));

        cut.FindAll("[data-testid=request-accept]")[0].Click();
        Assert.Contains("eva@pruebas.example", cut.Find("[data-testid=invitations-message]").TextContent, StringComparison.Ordinal);

        cut.Find("[data-testid=request-reject]").Click();

        Assert.Equal(["aceptar eva", "rechazar bo"], _sync.AccessCalls);
        Assert.Empty(cut.FindAll("[data-testid=request-list]"));
        Assert.Single(cut.FindAll("[data-testid=invite-email]"));
    }

    [Fact]
    public void A_Request_That_Arrives_With_The_Page_Open_Is_Shown__F029_US2_1()
    {
        AsAdmin();
        var cut = Render<Invitations>();
        Assert.Empty(cut.FindAll("[data-testid=request]"));

        _sync.AccessRequests.Add(Request("eva"));
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=request]")));
    }

    [Fact]
    public void What_Was_Said_Goes_Away_When_The_Request_Changes__F029_US1_3()
    {
        _sync.Access = AccessState.Pending;
        var cut = Render<AccountNotices>();
        _sync.RaiseChanged();
        cut.Find("[data-testid=access-check]").Click();
        Assert.Single(cut.FindAll("[data-testid=access-message]"));

        _sync.Access = AccessState.Accepted;
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid=access-enter]")));
        Assert.Empty(cut.FindAll("[data-testid=access-message]"));
    }

    [Fact]
    public void A_Failed_Decision_Keeps_The_Request__F029_US2_2()
    {
        AsAdmin();
        _sync.AccessRequests.Add(Request("eva"));
        _sync.AccessError = "No ha ido";
        var cut = Render<Invitations>();

        cut.Find("[data-testid=request-accept]").Click();

        Assert.Equal("No ha ido", cut.Find("[data-testid=invitations-message]").TextContent);
        Assert.Single(cut.FindAll("[data-testid=request]"));
    }
}
