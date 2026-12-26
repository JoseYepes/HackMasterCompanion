using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Components;
using HackMaster.Web.Pages;
using HackMaster.Web.Tests.Account;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Buzón de sugerencias (F021).</summary>
public class SuggestionPageTests : BunitContext
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0];

    private readonly FakeAccountSync _sync = new();

    public SuggestionPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _sync.SignIn("Ana");
        Services.AddSingleton<IAccountSync>(_sync);
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<SuggestionPage> Open(Func<IBrowserFile, Task<byte[]>>? read = null)
    {
        Navigation.NavigateTo("sugerencias?desde=fichas%2Fc1");
        return Render<SuggestionPage>(parameters => parameters.Add(page => page.ReadImageAsync, read ?? (_ => Task.FromResult(Jpeg))));
    }

    private static void Choose(IRenderedComponent<SuggestionPage> cut, string type = "image/png") =>
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary([1, 2, 3], "captura", null, type));

    [Fact]
    public void Sends_Text_Image_Screen_And_Version_Without_The_Name__F021_US1()
    {
        var cut = Open();
        cut.Find("[data-testid=suggestion-text]").Input("  Falta un botón  ");
        Choose(cut);
        Assert.NotNull(cut.Find("[data-testid=suggestion-preview]"));
        Assert.Contains("fichas/c1", cut.Find("[data-testid=suggestion-details]").TextContent, StringComparison.Ordinal);

        cut.Find("[data-testid=suggestion-send]").Click();

        var sent = Assert.Single(_sync.Suggestions);
        Assert.Equal(("Falta un botón", "fichas/c1", false), (sent.Text, sent.Screen, sent.WithName));
        Assert.Equal(Jpeg, sent.Image);
        Assert.Null(sent.Problem());
        Assert.NotNull(cut.Find("[data-testid=suggestion-sent]"));
    }

    [Fact]
    public void The_Name_Goes_Only_If_Chosen_And_The_Image_Can_Be_Removed__F021_US1_2_FR003()
    {
        var cut = Open();
        cut.Find("[data-testid=suggestion-text]").Input("Idea");
        Choose(cut);
        cut.Find("[data-testid=suggestion-image-remove]").Click();
        cut.Find("[data-testid=suggestion-name]").Change(true);

        cut.Find("[data-testid=suggestion-send]").Click();

        var sent = Assert.Single(_sync.Suggestions);
        Assert.True(sent.WithName);
        Assert.Null(sent.Image);
    }

    [Fact]
    public void A_Failure_Keeps_What_Was_Written_And_Retries_The_Same_One__F021_US1_4_FR006()
    {
        _sync.SuggestionError = "No se ha podido enviar.";
        var cut = Open();
        cut.Find("[data-testid=suggestion-text]").Input("Idea");
        cut.Find("[data-testid=suggestion-send]").Click();

        Assert.Equal("No se ha podido enviar.", cut.Find("[data-testid=suggestion-problem]").TextContent);
        Assert.Equal("Idea", cut.Find("[data-testid=suggestion-text]").GetAttribute("value"));

        _sync.SuggestionError = null;
        cut.Find("[data-testid=suggestion-send]").Click();
        Assert.Equal(_sync.Suggestions[0].Id, _sync.Suggestions[1].Id);
        Assert.NotNull(cut.Find("[data-testid=suggestion-sent]"));
    }

    [Fact]
    public void Changing_The_Image_Text_Or_Name_After_A_Failure_Is_Another_Send__F021_FR002()
    {
        _sync.SuggestionError = "No se ha podido enviar.";
        var images = new Queue<byte[]>([Jpeg, [.. Jpeg, 1]]);
        var cut = Open(_ => Task.FromResult(images.Dequeue()));
        void Send() => cut.Find("[data-testid=suggestion-send]").Click();
        cut.Find("[data-testid=suggestion-text]").Input("Idea");
        Choose(cut);
        Send();
        Choose(cut);
        Send();
        cut.Find("[data-testid=suggestion-text]").Input("Idea mejor");
        Send();
        cut.Find("[data-testid=suggestion-name]").Change(true);
        Send();

        Assert.Equal(4, _sync.Suggestions.Select(sent => sent.Id).Distinct().Count());
        Assert.Equal(5, _sync.Suggestions[1].Image!.Length);
    }

    [Fact]
    public void Another_Account_Has_To_Choose_Again_To_Give_Its_Name__F021_FR003()
    {
        _sync.AccountId = "a";
        var cut = Open();
        cut.Find("[data-testid=suggestion-text]").Input("Idea");
        cut.Find("[data-testid=suggestion-name]").Change(true);

        _sync.AccountId = "b";
        cut.InvokeAsync(_sync.RaiseChanged);
        cut.Find("[data-testid=suggestion-send]").Click();

        Assert.False(Assert.Single(_sync.Suggestions).WithName);
    }

    [Fact]
    public void An_Account_Named_As_Its_Email_Is_Not_Offered_To_Give_It__F021_FR003()
    {
        _sync.Name = "ana@pruebas.example";

        var cut = Open();

        Assert.Empty(cut.FindAll("[data-testid=suggestion-name]"));
        Assert.DoesNotContain("ana@", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_Text_And_Files_That_Are_Not_Images_Are_Explained__F021_EdgeCases()
    {
        var cut = Open();
        cut.Find("[data-testid=suggestion-send]").Click();
        Assert.Contains("Escribe", cut.Find("[data-testid=suggestion-problem]").TextContent, StringComparison.Ordinal);

        cut.Find("[data-testid=suggestion-text]").Input("Idea");
        Choose(cut, "application/pdf");
        Assert.Contains("no es una imagen", cut.Find("[data-testid=suggestion-problem]").TextContent, StringComparison.Ordinal);
        Assert.Equal("Idea", cut.Find("[data-testid=suggestion-text]").GetAttribute("value"));
        Assert.Empty(_sync.Suggestions);
    }

    [Fact]
    public void An_Image_That_Cannot_Be_Read_Is_Explained__F021_EdgeCases()
    {
        var cut = Open(_ => throw new TimeoutException());

        Choose(cut);

        Assert.Contains("No se ha podido leer", cut.Find("[data-testid=suggestion-problem]").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=suggestion-preview]"));
        Assert.False(cut.Find("[data-testid=suggestion-send]").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(AccountState.SignedOut, true, "suggestion-sign-in")]
    [InlineData(AccountState.NotInvited, true, "suggestion-not-invited")]
    [InlineData(AccountState.NotConfigured, true, "suggestion-closed")]
    [InlineData(AccountState.SignedIn, false, "suggestion-closed")]
    public void Without_Permission_Or_Box_There_Is_No_Form__F021_US1_5(AccountState state, bool open, string shown)
    {
        _sync.State = state;
        _sync.CanSuggest = open;

        var cut = Open();

        Assert.NotNull(cut.Find($"[data-testid={shown}]"));
        Assert.Empty(cut.FindAll("[data-testid=suggestion-send]"));
    }

    [Fact]
    public void The_Link_Remembers_The_Screen__F021_US2_1()
    {
        Navigation.NavigateTo("dados?f=2d6");
        var cut = Render<SuggestionLink>();
        Assert.Equal("sugerencias?desde=dados", cut.Find("a").GetAttribute("href"));

        Navigation.NavigateTo("magia/mago/x");
        cut.WaitForAssertion(() => Assert.Equal("sugerencias?desde=magia%2Fmago%2Fx", cut.Find("a").GetAttribute("href")));
    }
}
