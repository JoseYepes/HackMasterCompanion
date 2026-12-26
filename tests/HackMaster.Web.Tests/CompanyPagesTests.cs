using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Pages;
using HackMaster.Web.Tests.Account;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Las pantallas de los documentos de la compañía (F026; specs/029-documentos-compania/spec.md).</summary>
public class CompanyPagesTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountSync _sync = new();

    public CompanyPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IAccountSync>(_sync);
        Services.AddSingleton(TestData.Create());
        _sync.SignIn("Ana");
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private static CompanyItem Item(string id, AdvancedSheet content, string? author = "Bo") => new(id, author, At, "etag-" + id, new CompanyDocument(id, content));

    private static CompanyItem Charter(string name = "Lucero") => Item("charter", AdvancedSheet.Empty.With("charter.name", name));

    private void Has(params CompanyItem[] items) => _sync.Company = new(items, FromDevice: false);

    private IRenderedComponent<CompanyEditor> Editor(string id = "charter") => Render<CompanyEditor>(parameters => parameters.Add(page => page.Id, id));

    private IRenderedComponent<CompanyPrint> Print(string id = "charter") => Render<CompanyPrint>(parameters => parameters.Add(page => page.Id, id));

    [Fact]
    public void The_Four_Are_Listed_With_What_Is_Written_And_By_Whom__F026_US1_1_FR003()
    {
        Has(Charter());

        var cut = Render<Company>();

        Assert.Equal(CompanyLayout.Documents.Select(document => document.Title), cut.FindAll(".character-name").Select(name => name.TextContent));
        var charter = cut.Find("[data-testid=company-charter]").TextContent;
        Assert.Contains("Lucero", charter, StringComparison.Ordinal);
        Assert.Contains("Último cambio: Bo, 20/12/2026", charter, StringComparison.Ordinal);
        Assert.Contains("Sin escribir", cut.Find("[data-testid=company-treasure]").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AccountState.SignedOut, "company-sign-in")]
    [InlineData(AccountState.NotInvited, "company-not-invited")]
    [InlineData(AccountState.NotConfigured, "company-closed")]
    public void Without_An_Invited_Account_Nothing_Is_Seen__F026_US1_4(AccountState state, string notice)
    {
        _sync.State = state;
        Has(Charter());

        foreach (var markup in new[] { Render<Company>().Markup, Editor().Markup, Print().Markup })
        {
            Assert.Contains(notice, markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Lucero", markup, StringComparison.Ordinal);
            Assert.DoesNotContain("company-save", markup, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_Copy_Of_The_Device_Is_Only_Read_And_Printed__F026_EdgeCases()
    {
        _sync.Company = new([Charter()], FromDevice: true);

        var cut = Render<Company>();

        Assert.NotNull(cut.Find("[data-testid=company-offline]"));
        Assert.Contains("Lucero", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=company-edit-charter]"));
        Assert.NotNull(Editor().Find("[data-testid=company-unavailable]"));
        Assert.Contains("Lucero", Print().Find("[data-testid=company-print]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Failure_Can_Be_Retried__F026_EdgeCases()
    {
        _sync.Company = null;
        var cut = Render<Company>();
        Assert.NotNull(cut.Find("[data-testid=company-error]"));

        Has(Charter());
        cut.Find("[data-testid=company-retry]").Click();

        Assert.Contains("Lucero", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Document_Of_A_Newer_Version_Is_Told_And_Not_Changed__F026_EdgeCases()
    {
        Has(Charter() with { Document = null });

        var cut = Render<Company>();

        Assert.NotNull(cut.Find("[data-testid=company-unreadable]"));
        Assert.Empty(cut.FindAll("[data-testid=company-edit-charter]"));
        Assert.NotNull(Editor().Find("[data-testid=company-unavailable]"));
        Assert.NotNull(Print().Find("[data-testid=company-unavailable]"));
    }

    [Fact]
    public void An_Answer_For_Another_Account_Is_Dropped__F026_FR001()
    {
        _sync.AccountId = "cuenta-a";
        var (late, latePrint) = (new TaskCompletionSource<CompanyList?>(), new TaskCompletionSource<CompanyList?>());
        _sync.HeldCompany.Enqueue(late);
        _sync.HeldCompany.Enqueue(latePrint);
        var cut = Render<Company>();
        var print = Print();
        Has(Charter("De B"));
        _sync.AccountId = "cuenta-b";
        _sync.RaiseChanged();
        cut.WaitForAssertion(() => Assert.Contains("De B", cut.Markup, StringComparison.Ordinal));
        print.WaitForAssertion(() => Assert.Contains("De B", print.Markup, StringComparison.Ordinal));

        late.SetResult(new([Charter()], FromDevice: false));
        latePrint.SetResult(new([Charter()], FromDevice: false));
        cut.Render();
        print.Render();

        Assert.All(new[] { cut.Markup, print.Markup }, markup =>
        {
            Assert.Contains("De B", markup, StringComparison.Ordinal);
            Assert.DoesNotContain("Lucero", markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Going_To_Another_Document_Starts_Again__F026_FR004()
    {
        Has(Charter(), Item("contract", AdvancedSheet.Empty.With("contract.death", "Para la viuda")));
        var (editor, print) = (Editor("contract"), Print("contract"));
        editor.Find("[data-testid='sheet-contract.death']").Input("Otra cosa");

        editor.Render(parameters => parameters.Add(page => page.Id, "charter"));
        print.Render(parameters => parameters.Add(page => page.Id, "charter"));

        Assert.Contains("Lucero", print.Find("[data-testid=company-print]").TextContent, StringComparison.Ordinal);
        Assert.Equal("Lucero", editor.Find("[data-testid='sheet-charter.name']").GetAttribute("value"));
        editor.Find("[data-testid=company-save]").Click();
        Assert.Equal((Charter().Document, "etag-charter"), Assert.Single(_sync.SavedDocuments));
    }

    [Fact]
    public void An_Answer_For_Another_Document_Is_Dropped__F026_FR004()
    {
        var late = new TaskCompletionSource<CompanyList?>();
        _sync.HeldCompany.Enqueue(late);
        Has(Charter());
        var cut = Editor("contract");
        cut.Render(parameters => parameters.Add(page => page.Id, "charter"));

        late.SetResult(new([Item("contract", AdvancedSheet.Empty.With("charter.name", "Del contrato"))], FromDevice: false));
        cut.Render();

        Assert.Equal("Lucero", cut.Find("[data-testid='sheet-charter.name']").GetAttribute("value"));
    }

    [Fact]
    public void Changing_Keeps_The_Rest_And_Says_The_Version__F026_US1_2_FR004()
    {
        Has(Item("charter", AdvancedSheet.Empty.With("charter.name", "Lucero").With("charter.futuro", "algo")));
        var cut = Editor();

        cut.Find("[data-testid='sheet-charter.leader']").Input("Kano");
        cut.Find("[data-testid=sheet-add-signatures]").Click();
        cut.Find("[data-testid=company-save]").Click();

        var (document, etag) = Assert.Single(_sync.SavedDocuments);
        Assert.Equal("etag-charter", etag);
        // La fila en blanco no se guarda.
        Assert.Equal(new CompanyDocument("charter", AdvancedSheet.Empty.With("charter.name", "Lucero").With("charter.futuro", "algo").With("charter.leader", "Kano")), document);
        Assert.EndsWith("/compania", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Treasure_Is_A_Table_Of_Rows__F026_US2_1()
    {
        var cut = Editor("treasure");

        cut.Find("[data-testid=sheet-add-treasure]").Click();
        cut.Find("[data-testid=sheet-treasure-0-item]").Input("Rubí");
        cut.Find("[data-testid=sheet-treasure-0-value]").Input("500");
        cut.Find("[data-testid=company-save]").Click();

        var (document, etag) = Assert.Single(_sync.SavedDocuments);
        Assert.Null(etag);
        var row = Assert.Single(document.Content.Rows("treasure"));
        Assert.Equal(("Rubí", "500"), (row["item"], row["value"]));
    }

    [Fact]
    public void A_Document_Can_Be_Left_Blank__F026_Plan()
    {
        Has(Charter());
        var cut = Editor();

        cut.Find("[data-testid='sheet-charter.name']").Input("");
        cut.Find("[data-testid=company-save]").Click();

        Assert.Equal(AdvancedSheet.Empty, Assert.Single(_sync.SavedDocuments).Document.Content);
    }

    [Fact]
    public void A_Failure_Keeps_What_Was_Written__F026_US1_3_SC002()
    {
        Has(Charter());
        _sync.CompanyError = "Alguien ha cambiado este documento.";
        var cut = Editor();
        cut.Find("[data-testid='sheet-charter.name']").Input("De Ana");

        cut.Find("[data-testid=company-save]").Click();

        Assert.Contains("Alguien", cut.Find("[data-testid=company-problem]").TextContent, StringComparison.Ordinal);
        Assert.Equal("De Ana", cut.Find("[data-testid='sheet-charter.name']").GetAttribute("value"));
        Assert.False(cut.Find("[data-testid=company-save]").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData("De Ana", "etag-nueva")]
    [InlineData("De Bo", "etag-charter")]
    public void A_Save_Whose_Answer_Was_Lost_Is_Not_Someone_Else__F026_EdgeCases(string stored, string expected)
    {
        Has(Charter());
        _sync.CompanyError = "No se ha podido hacer.";
        var cut = Editor();
        cut.Find("[data-testid='sheet-charter.name']").Input("De Ana");
        cut.Find("[data-testid=company-save]").Click();

        // Lo de Ana llegó aunque no lo sepa, o entretanto ha guardado Bo.
        Has(Charter(stored) with { ETag = "etag-nueva" });
        cut.Find("[data-testid='sheet-charter.name']").Input("De Ana y más");
        cut.Find("[data-testid=company-save]").Click();

        // Solo se parte de lo guardado si era suyo; si es de otro, el servicio lo rechaza.
        Assert.Equal(["etag-charter", expected], _sync.SavedDocuments.Select(saved => saved.ETag));
        Assert.Equal("De Ana y más", _sync.SavedDocuments[^1].Document.Content.Get("charter.name"));
    }

    [Fact]
    public void A_Lost_Save_Is_Remembered_While_There_Is_No_Connection__F026_EdgeCases()
    {
        Has(Charter());
        _sync.CompanyError = "No se ha podido hacer.";
        var cut = Editor();
        foreach (var (text, connected) in new[] { ("Uno", true), ("Dos", false), ("Tres", true) })
        {
            if (text != "Uno")
            {
                _sync.Company = new([Charter("Uno") with { ETag = "etag-nueva" }], FromDevice: !connected);
            }

            cut.Find("[data-testid='sheet-charter.name']").Input(text);
            cut.Find("[data-testid=company-save]").Click();
        }

        Assert.Equal(["etag-charter", "etag-charter", "etag-nueva"], _sync.SavedDocuments.Select(saved => saved.ETag));
    }

    [Theory]
    [InlineData("documento")]
    [InlineData("cuenta")]
    [InlineData("salir")]
    public async Task A_Retry_Is_Dropped_When_The_Document_Or_The_Account_Changes__F026_FR003_FR004(string change)
    {
        _sync.AccountId = "cuenta-a";
        Has(Charter());
        _sync.CompanyError = "No se ha podido hacer.";
        var cut = Editor();
        cut.Find("[data-testid='sheet-charter.name']").Input("De Ana");
        cut.Find("[data-testid=company-save]").Click();
        var late = new TaskCompletionSource<CompanyList?>();
        _sync.HeldCompany.Enqueue(late);
        var saving = cut.Find("[data-testid=company-save]").ClickAsync(new());

        switch (change)
        {
            case "documento":
                cut.Render(parameters => parameters.Add(page => page.Id, "contract"));
                break;
            case "cuenta":
                // Aún sin avisar: la cuenta cambia antes de que lo sepa la página.
                _sync.AccountId = "cuenta-b";
                break;
            default:
                cut.Instance.Dispose();
                break;
        }

        late.SetResult(null);

        await saving;
        Assert.Single(_sync.SavedDocuments);
    }

    [Fact]
    public void What_Was_Tried_In_A_Document_Is_Forgotten_In_Another__F026_FR004()
    {
        _sync.CompanyError = "No se ha podido hacer.";
        var cut = Editor();
        cut.Find("[data-testid=company-save]").Click();
        cut.Render(parameters => parameters.Add(page => page.Id, "contract"));

        // Bo lo ha guardado en blanco, igual que lo que Ana intentó en la carta: no es de Ana.
        Has(Item("contract", AdvancedSheet.Empty));
        cut.Find("[data-testid='sheet-contract.other']").Input("De Ana");
        cut.Find("[data-testid=company-save]").Click();

        Assert.Equal(("contract", null), (_sync.SavedDocuments[^1].Document.Id, _sync.SavedDocuments[^1].ETag));
    }

    [Fact]
    public void A_Draft_Is_Not_Saved_With_Another_Account__F026_FR003()
    {
        _sync.AccountId = "cuenta-a";
        var cut = Editor();
        cut.Find("[data-testid='sheet-charter.name']").Input("De Ana");

        _sync.AccountId = "cuenta-b";
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=company-unavailable]")));
        Assert.DoesNotContain("De Ana", cut.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Leaving_With_Changes_Asks__F026_EdgeCases(bool written, int questions)
    {
        var confirm = JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = Editor();
        if (written)
        {
            cut.Find("[data-testid='sheet-charter.name']").Input("Lucero");
        }
        else
        {
            // Una fila en blanco no es nada que perder.
            cut.Find("[data-testid=sheet-add-signatures]").Click();
        }

        Navigation.NavigateTo("dados");

        Assert.Equal(questions, confirm.Invocations.Count);
    }

    [Fact]
    public void It_Prints_What_Is_Written_And_Room_For_The_Rest__F026_US4_1_FR006()
    {
        Has(Charter());
        var cut = Print();

        var paper = cut.Find("[data-testid=company-print]");
        Assert.Contains("Lucero", paper.TextContent, StringComparison.Ordinal);
        Assert.Contains("Juramentos", paper.TextContent, StringComparison.Ordinal);
        Assert.Equal(8, cut.FindAll("[data-list=signatures] tbody tr").Count);

        cut.Find("[data-testid=company-print-now]").Click();
        Assert.Single(JSInterop.Invocations["print"]);
    }
}
