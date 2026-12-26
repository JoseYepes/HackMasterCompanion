using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Pages;
using HackMaster.Web.Tests.Account;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Las pantallas de la crónica (F025; specs/028-cronica/spec.md).</summary>
public class ChroniclePagesTests : BunitContext
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 1];
    private static readonly byte[] Xlsx = [0x50, 0x4B, 0x03, 0x04, 1];
    private static readonly DateTimeOffset At = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountSync _sync = new();
    private readonly BunitJSModuleInterop _module;

    public ChroniclePagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _module = JSInterop.SetupModule(IndexedStore.ModulePath);
        _module.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<IAccountSync>(_sync);
        Services.AddSingleton(new IndexedStore(JSInterop.JSRuntime));
        _sync.SignIn("Ana");
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private static string Id(int number) => number.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);

    private static ChronicleItem Item(int number, string title, int day, bool mine = false, string? author = "Bo", params ChronicleFile[] files) => new(
        Id(number), author, mine, At.AddMinutes(number), "etag-" + number, new ChronicleEntry(Id(number), title, new DateOnly(2026, 12, day), null, "Texto de " + title, files));

    private void Has(params ChronicleItem[] items) => _sync.Chronicle = new(items, FromDevice: false);

    private static string[] Titles(IRenderedComponent<Chronicle> cut) => [.. cut.FindAll("[data-testid=chronicle-entry] .character-name").Select(name => name.TextContent)];

    private IRenderedComponent<ChronicleEditor> Editor(string? id = null) => Render<ChronicleEditor>(parameters => parameters
        .Add(page => page.Id, id)
        .Add(page => page.ReadImageAsync, _ => Task.FromResult(Jpeg)));

    private static void Choose(IRenderedComponent<ChronicleEditor> cut, params (string Name, string Type, byte[] Content)[] files) =>
        cut.FindComponent<InputFile>().UploadFiles([.. files.Select(file => InputFileContent.CreateFromBinary(file.Content, file.Name, null, file.Type))]);

    [Fact]
    public void Entries_Go_By_Day_Played_And_The_Order_Can_Be_Turned__F025_US1_2_FR004()
    {
        Has(Item(1, "Segunda", 10), Item(2, "Primera", 5), Item(3, "Tercera", 10));

        var cut = Render<Chronicle>();

        Assert.Equal(["Tercera", "Segunda", "Primera"], Titles(cut));
        cut.Find("[data-testid=chronicle-order]").Click();
        Assert.Equal(["Primera", "Segunda", "Tercera"], Titles(cut));
    }

    [Theory]
    [InlineData(AccountRole.Player, false, 0, 0)]
    [InlineData(AccountRole.Master, false, 0, 0)]
    [InlineData(AccountRole.Admin, false, 0, 1)]
    [InlineData(AccountRole.Player, true, 1, 1)]
    public void Only_The_Author_Changes_And_The_Admin_Also_Deletes__F025_US1_3_US1_4_FR003(AccountRole role, bool mine, int edits, int deletes)
    {
        _sync.Role = role;
        Has(Item(1, "La cripta", 10, mine));

        var cut = Render<Chronicle>();

        Assert.Equal(edits, cut.FindAll("[data-testid=chronicle-edit]").Count);
        Assert.Equal(deletes, cut.FindAll("[data-testid=chronicle-delete]").Count);
        Assert.Contains(mine ? "De ti" : "De Bo", cut.Find("summary").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AccountState.SignedOut, "chronicle-sign-in")]
    [InlineData(AccountState.NotInvited, "chronicle-not-invited")]
    [InlineData(AccountState.NotConfigured, "chronicle-closed")]
    public void Without_An_Invited_Account_Nothing_Is_Seen__F025_US1_5(AccountState state, string notice)
    {
        _sync.State = state;
        Has(Item(1, "La cripta", 10));

        foreach (var markup in new[] { Render<Chronicle>().Markup, Editor().Markup })
        {
            Assert.Contains(notice, markup, StringComparison.Ordinal);
            Assert.DoesNotContain("La cripta", markup, StringComparison.Ordinal);
            Assert.DoesNotContain("chronicle-save", markup, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_Copy_Of_The_Device_Is_Only_Read__F025_EdgeCases()
    {
        _sync.Chronicle = new([Item(1, "La cripta", 10, mine: true)], FromDevice: true);

        var cut = Render<Chronicle>();

        Assert.NotNull(cut.Find("[data-testid=chronicle-offline]"));
        Assert.Contains("Texto de La cripta", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=chronicle-new], [data-testid=chronicle-edit], [data-testid=chronicle-delete]"));
        Assert.NotNull(Editor(Id(1)).Find("[data-testid=chronicle-unavailable]"));

        Has(Item(1, "La cripta", 10, mine: true));
        cut.Find("[data-testid=chronicle-retry]").Click();
        Assert.NotNull(cut.Find("[data-testid=chronicle-edit]"));
    }

    [Fact]
    public void A_Failure_Can_Be_Retried_And_An_Unknown_Entry_Is_Told__F025_EdgeCases()
    {
        _sync.Chronicle = null;
        var cut = Render<Chronicle>();
        Assert.NotNull(cut.Find("[data-testid=chronicle-error]"));

        Has(Item(1, "La cripta", 10) with { Entry = null, Mine = true });
        cut.Find("[data-testid=chronicle-retry]").Click();

        Assert.Equal(["Entrada que no se puede leer"], Titles(cut));
        Assert.Empty(cut.FindAll("[data-testid=chronicle-edit]"));
    }

    [Fact]
    public void An_Answer_For_Another_Account_Is_Dropped__F025_FR001()
    {
        var held = new TaskCompletionSource<ChronicleList?>();
        _sync.HeldChronicle.Enqueue(held);
        _sync.AccountId = "cuenta-a";
        var cut = Render<Chronicle>();
        _sync.State = AccountState.SignedOut;
        _sync.RaiseChanged();

        held.SetResult(new([Item(1, "La cripta", 10)], FromDevice: false));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=chronicle-sign-in]")));
        Assert.DoesNotContain("La cripta", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Images_Are_Read_On_Opening_And_Excel_Is_Downloaded_As_Is__F025_US2_1_US2_2()
    {
        var (image, sheet) = (new ChronicleFile(Id(8), "mapa.jpg"), new ChronicleFile(Id(9), "tesoro.xlsx"));
        _sync.ChronicleFiles[image.Id] = Jpeg;
        _sync.ChronicleFiles[sheet.Id] = Xlsx;
        Has(Item(1, "La cripta", 10, files: [image, sheet]));
        var cut = Render<Chronicle>();
        Assert.Empty(_sync.ChronicleCalls);

        cut.Find("details").TriggerEvent("ontoggle", EventArgs.Empty);
        Assert.Contains(Convert.ToBase64String(Jpeg), cut.Find("[data-testid=chronicle-image]").GetAttribute("src"), StringComparison.Ordinal);

        // Al cerrarla y volver a abrirla no se pide otra vez.
        cut.Find("details").TriggerEvent("ontoggle", EventArgs.Empty);
        cut.Find("[data-testid=chronicle-download]").Click();

        Assert.Equal(["leer " + image.Id, "leer " + sheet.Id], _sync.ChronicleCalls);
        var download = _module.Invocations.Single(call => call.Identifier == "downloadBytes");
        Assert.Equal("tesoro.xlsx", download.Arguments[0]);
        Assert.Equal(Xlsx, download.Arguments[1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Deleting_Asks_First__F025_US1_3(bool accepted)
    {
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(accepted);
        Has(Item(1, "La cripta", 10, mine: true));
        var cut = Render<Chronicle>();

        cut.Find("[data-testid=chronicle-delete]").Click();

        Assert.Equal(accepted ? [] : new[] { "La cripta" }, Titles(cut));
        Assert.Equal(accepted ? 1 : 0, _sync.ChronicleCalls.Count);
    }

    [Fact]
    public void A_New_Entry_Uploads_Its_Files_First__F025_US1_1_US2_1()
    {
        var cut = Editor();
        Assert.Equal(DateTime.Today.ToString("yyyy-MM-dd"), cut.Find("[data-testid=chronicle-date]").GetAttribute("value"));
        cut.Find("[data-testid=chronicle-date]").Change("2026-12-20");
        cut.Find("[data-testid=chronicle-title]").Input(" La cripta ");
        cut.Find("[data-testid=chronicle-world]").Input("3 de Marpenoth");
        cut.Find("[data-testid=chronicle-text]").Input("Entramos.");
        // La foto, sin tipo: algunos selectores no lo dicen, y tampoco puede subirse tal cual.
        Choose(cut, ("mapa.final.png", "image/png", [1]), ("tesoro.xlsx", "", Xlsx), ("foto.JPG", "", [0xFF, 0xD8, 0xFF, 9, 9]));

        cut.Find("[data-testid=chronicle-save]").Click();

        Assert.Equal(["subir mapa.final.jpg", "subir tesoro.xlsx", "subir foto.jpg", "guardar"], _sync.ChronicleCalls);
        var (entry, etag) = Assert.Single(_sync.SavedEntries);
        Assert.Null(etag);
        Assert.Null(entry.Problem());
        Assert.Equal(("La cripta", new DateOnly(2026, 12, 20), "3 de Marpenoth", "Entramos."), (entry.Title, entry.PlayedOn, entry.WorldDate, entry.Text));
        Assert.Equal([Jpeg, Xlsx, Jpeg], entry.Files.Select(file => _sync.ChronicleFiles[file.Id]));
        Assert.EndsWith("/cronica", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Failure_Keeps_What_Was_Written_And_Retries_The_Same_Entry__F025_EdgeCases()
    {
        _sync.ChronicleError = "Sin conexión.";
        var cut = Editor();
        cut.Find("[data-testid=chronicle-title]").Input("La cripta");
        Choose(cut, ("tesoro.xlsx", "", Xlsx));
        cut.Find("[data-testid=chronicle-save]").Click();
        Assert.Equal("Sin conexión.", cut.Find("[data-testid=chronicle-problem]").TextContent);
        Assert.Equal("La cripta", cut.Find("[data-testid=chronicle-title]").GetAttribute("value"));

        _sync.ChronicleError = null;
        cut.Find("[data-testid=chronicle-save]").Click();

        Assert.Equal(["subir tesoro.xlsx", "guardar", "guardar"], _sync.ChronicleCalls);
        Assert.Equal(_sync.SavedEntries[0].Entry.Id, _sync.SavedEntries[1].Entry.Id);
    }

    [Fact]
    public void Changing_An_Entry_Sends_The_Version_It_Is_Based_On__F025_US1_3_FR007()
    {
        var file = new ChronicleFile(Id(9), "tesoro.xlsx");
        Has(Item(1, "La cripta", 10, mine: true, files: [file, new ChronicleFile(Id(8), "mapa.jpg")]));
        var cut = Editor(Id(1));
        cut.Find("[data-testid=chronicle-title]").Input("La torre");
        cut.FindAll("[data-testid=chronicle-file-remove]")[1].Click();

        cut.Find("[data-testid=chronicle-save]").Click();

        var (entry, etag) = Assert.Single(_sync.SavedEntries);
        Assert.Equal(("etag-1", Id(1), "La torre", "Texto de La cripta"), (etag, entry.Id, entry.Title, entry.Text));
        Assert.Equal([file], entry.Files);
        Assert.Equal(["guardar"], _sync.ChronicleCalls);
    }

    [Fact]
    public void The_Entry_Of_Someone_Else_Is_Not_Edited__F025_FR003()
    {
        Has(Item(1, "La cripta", 10));

        var cut = Editor(Id(1));

        Assert.NotNull(cut.Find("[data-testid=chronicle-unavailable]"));
        Assert.Empty(cut.FindAll("[data-testid=chronicle-save]"));
    }

    [Fact]
    public void A_Draft_Is_Not_Published_With_Another_Account__F025_FR003()
    {
        _sync.AccountId = "cuenta-a";
        var cut = Editor();
        cut.Find("[data-testid=chronicle-text]").Input("De Ana.");

        _sync.AccountId = "cuenta-b";
        _sync.RaiseChanged();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-testid=chronicle-unavailable]")));
        Assert.DoesNotContain("De Ana.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Wrong_Files_Are_Explained_And_The_Rest_Stays__F025_US2_3_FR006()
    {
        var cut = Editor();
        cut.Find("[data-testid=chronicle-text]").Input("Entramos.");

        Choose(cut, ("macros.xlsm", "", Xlsx), ("falso.xlsx", "", [1, 2, 3, 4]), ("enorme.xlsx", "", new byte[ChronicleUpload.MaxBytes + 1]), ("tesoro.xlsx", "", Xlsx));

        var problem = cut.Find("[data-testid=chronicle-problem]").TextContent;
        Assert.All(new[] { "macros.xlsm", "falso.xlsx", "enorme.xlsx", "1 MB" }, word => Assert.Contains(word, problem, StringComparison.Ordinal));
        Assert.Contains("tesoro.xlsx", Assert.Single(cut.FindAll("[data-testid=chronicle-file]")).TextContent, StringComparison.Ordinal);
        Assert.Equal("Entramos.", cut.Find("[data-testid=chronicle-text]").GetAttribute("value"));

        Choose(cut, [.. Enumerable.Range(0, ChronicleEntry.MaxFiles).Select(i => ($"{i}.xlsx", "", Xlsx))]);
        Assert.Contains("más de 10", cut.Find("[data-testid=chronicle-problem]").TextContent, StringComparison.Ordinal);
        Assert.Single(cut.FindAll("[data-testid=chronicle-file]"));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Leaving_With_Changes_Asks__F025_EdgeCases(bool written, int questions)
    {
        var confirm = JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = Editor();
        if (written)
        {
            cut.Find("[data-testid=chronicle-text]").Input("Entramos.");
        }

        Navigation.NavigateTo("dados");

        Assert.Equal(questions, confirm.Invocations.Count);
    }
}
