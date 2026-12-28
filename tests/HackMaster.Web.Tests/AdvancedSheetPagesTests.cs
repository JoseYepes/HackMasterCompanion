using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Ficha avanzada: rellenarla e imprimirla (F020).</summary>
public class AdvancedSheetPagesTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.FromHours(1));

    private readonly PlayerCharacters _characters;
    private readonly PlayerBooks _books;

    public AdvancedSheetPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        Services.AddSingleton(TestData.Create());
        var store = new IndexedStore(JSInterop.JSRuntime);
        Services.AddSingleton(store);
        _characters = new PlayerCharacters(store);
        _books = new PlayerBooks(store);
        Services.AddSingleton(_characters);
        Services.AddSingleton(_books);
        Services.AddSingleton(new BrowserStore(JSInterop.JSRuntime));
        Services.AddSingleton<PlayerSuites>();
        Services.AddSingleton<IRandom>(new SystemRandom());
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private static Character Grimbold(AdvancedSheet? advanced = null) => new()
    {
        Id = "ficha-1",
        Name = "Grimbold",
        Race = "Enano",
        Class = "Guerrero",
        Level = 3,
        Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)),
        Skills = [new CharacterSkill("rastrear", "Rastrear", 25, 2)],
        Notes = "Odia a los orcos",
        Advanced = advanced,
        CreatedAt = At,
        UpdatedAt = At,
    };

    private static Dictionary<string, string> Row(string key, string value) => new() { [key] = value };

    private void Save(Character character) => Assert.Null(_characters.SaveAsync(character).GetAwaiter().GetResult());

    private void SaveBook() => Assert.Null(_books.SaveAsync(new SpellBook
    {
        Id = "libro-1",
        Name = "Tomo gris",
        CharacterId = "ficha-1",
        Spells = [new BookSpell("agrandar", "Agrandar", 1, 2)],
        CreatedAt = At,
        UpdatedAt = At,
    }).GetAwaiter().GetResult());

    private Character Saved => Assert.Single(_characters.Characters);

    private IRenderedComponent<AdvancedSheetEditor> Edit(params string[] open)
    {
        Navigation.NavigateTo("fichas/ficha-1/avanzada");
        var cut = Render<AdvancedSheetEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));
        foreach (var section in open)
        {
            cut.Find($"[data-testid=sheet-section-{section}] h2 button").Click();
        }

        return cut;
    }

    private IRenderedComponent<SheetPrint> Print()
    {
        Navigation.NavigateTo("fichas/ficha-1/imprimir");
        return Render<SheetPrint>(parameters => parameters.Add(page => page.Id, "ficha-1"));
    }

    private static AngleSharp.Dom.IElement Field(IRenderedComponent<AdvancedSheetEditor> cut, string key) => cut.Find($"[data-testid='sheet-{key}']");

    [Fact]
    public void Common_Data_Is_Already_Written_And_Only_The_Main_Section_Is_Open__F020_US1_1()
    {
        Save(Grimbold());

        var cut = Edit();

        Assert.Equal("Grimbold", cut.Find("[data-testid=character-name]").GetAttribute("value"));
        Assert.Equal("47", cut.Find("[data-testid=character-fraction-FUE]").GetAttribute("value"));
        Assert.Equal(string.Empty, Field(cut, "identity.player").GetAttribute("value") ?? string.Empty);
        var sections = cut.FindAll(".sheet-section h2 button");
        Assert.Equal(SheetLayout.Sections.Count, sections.Count);
        Assert.Equal(["true"], sections.Select(button => button.GetAttribute("aria-expanded")!).Where(expanded => expanded == "true"));
        Assert.Empty(cut.FindAll("[data-testid='sheet-saves.spell.target']"));
    }

    [Fact]
    public void Every_Field_Of_The_Layout_Can_Be_Written_With_A_Label__F020_SC001()
    {
        Save(Grimbold());

        var cut = Edit([.. SheetLayout.Sections.Skip(1).Select(section => section.Id)]);

        foreach (var key in SheetLayout.FieldKeys)
        {
            var input = Field(cut, key);
            Assert.True(input.HasAttribute("aria-label") || input.ParentElement!.LocalName == "label", $"{key} no tiene nombre.");
        }

        Assert.Equal(SheetLayout.Lists.Count, cut.FindAll("[data-testid^=sheet-add-]").Count);
    }

    [Fact]
    public void Saving_Keeps_Common_And_Advanced_Data__F020_US1_2()
    {
        Save(Grimbold());
        var cut = Edit("saves", "defense");

        cut.Find("[data-testid=character-race]").Input("Gnomo");
        Field(cut, "identity.player").Input("Ana");
        Field(cut, "saves.spell.target").Input("15");
        Field(cut, "hp.poisoned").Change(true);
        cut.Find("[data-testid=sheet-save]").Click();

        Assert.Equal("Gnomo", Saved.Race);
        Assert.Equal(("Ana", "15", "x"), (Saved.Advanced!.Get("identity.player"), Saved.Advanced.Get("saves.spell.target"), Saved.Advanced.Get("hp.poisoned")));
        Assert.Contains("guardada", cut.Find("[data-testid=sheet-saved]").TextContent, StringComparison.Ordinal);
        Assert.EndsWith("/avanzada", Navigation.Uri, StringComparison.Ordinal);

        var normal = Render<CharacterEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));
        Assert.Equal("Gnomo", normal.Find("[data-testid=character-race]").GetAttribute("value"));
        normal.Find("[data-testid=character-race]").Input("Elfo");
        normal.Find("[data-testid=character-save]").Click();
        Assert.Equal(("Elfo", "Ana"), (Saved.Race, Saved.Advanced!.Get("identity.player")));
    }

    [Fact]
    public void Rows_Are_Added_Removed_And_Kept_In_Order__F020_US1_3()
    {
        Save(Grimbold());
        var cut = Edit("combat");

        foreach (var (name, index) in new[] { "Hacha", "Daga", "Maza" }.Select((name, index) => (name, index)))
        {
            cut.Find("[data-testid=sheet-add-weapons]").Click();
            cut.Find($"[data-testid='sheet-weapons-{index}-name']").Input(name);
        }

        cut.Find("[data-testid=sheet-add-weapons]").Click();
        cut.Find("[data-testid='sheet-remove-weapons-1']").Click();
        cut.Find("[data-testid=sheet-save]").Click();

        Assert.Equal(["Hacha", "Maza"], Saved.Advanced!.Rows("weapons").Select(row => row["name"]));
        Assert.Equal(2, cut.FindAll("[data-testid^=sheet-remove-weapons]").Count);
    }

    [Fact]
    public void Each_Editor_Keeps_What_The_Other_One_Saved_Meanwhile__F020_FR003()
    {
        Save(Grimbold() with { SharedWithMaster = true });
        var advanced = Edit();
        var normal = Render<CharacterEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));

        // En otra pestaña se guarda la avanzada; después, la normal, abierta desde antes.
        Save(Saved with { Advanced = AdvancedSheet.Empty.With("identity.player", "Ana") });
        normal.Find("[data-testid=character-hp]").Input("31");
        normal.Find("[data-testid=character-save]").Click();
        Assert.Equal((31, "Ana"), (Saved.HitPoints, Saved.Advanced?.Get("identity.player")));

        // Y al revés: se añade una habilidad y se deja de compartir mientras la avanzada está abierta.
        Save(Saved with { SharedWithMaster = false, Skills = [.. Saved.Skills, new CharacterSkill("actuar", "Actuar")] });
        Field(advanced, "identity.player").Input("Eva");
        advanced.Find("[data-testid=sheet-save]").Click();
        Assert.Equal((false, 2, "Eva"), (Saved.SharedWithMaster, Saved.Skills.Count, Saved.Advanced!.Get("identity.player")));
    }

    [Fact]
    public void An_Invalid_Number_Is_Not_Saved__F020_FR003()
    {
        Save(Grimbold());
        var cut = Edit();

        cut.Find("[data-testid=character-level]").Input("tres");
        cut.Find("[data-testid=sheet-save]").Click();

        Assert.Contains("Nivel", cut.Find("[data-testid=sheet-problem]").TextContent, StringComparison.Ordinal);
        Assert.Equal(3, Saved.Level);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Leaving_With_Unsaved_Changes_Asks_First__F020_US1_5(bool save)
    {
        Save(Grimbold());
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(false);
        var cut = Edit();
        Field(cut, "identity.player").Input("Ana");
        if (save)
        {
            cut.Find("[data-testid=sheet-save]").Click();
        }

        Navigation.NavigateTo("fichas");

        Assert.Equal(save ? 0 : 1, JSInterop.Invocations["confirm"].Count);
        Assert.EndsWith(save ? "/fichas" : "/avanzada", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void An_Empty_Row_Is_Not_An_Unsaved_Change__F020_FR002()
    {
        Save(Grimbold());
        var cut = Edit("combat");

        cut.Find("[data-testid=sheet-add-weapons]").Click();
        Navigation.NavigateTo("fichas");

        Assert.Empty(JSInterop.Invocations["confirm"]);
    }

    [Fact]
    public void Skills_And_Books_Are_Shown_Without_Writing_Them_Again__F020_FR003_FR008()
    {
        Save(Grimbold());
        SaveBook();

        var cut = Edit("talents", "books");

        Assert.Contains("Rastrear", cut.Find("[data-testid=sheet-section-talents]").TextContent, StringComparison.Ordinal);
        Assert.Equal("fichas/ficha-1", cut.Find("[data-testid=sheet-section-talents] a").GetAttribute("href"));
        Assert.Contains("Tomo gris", cut.Find("[data-testid=sheet-section-books]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Character_That_Is_Not_Here_Is_Not_Found__F020_US1()
    {
        Assert.Empty(Edit().FindAll("[data-testid=sheet-save]"));
        Assert.Empty(Print().FindAll("[data-testid=sheet-print]"));
    }

    [Fact]
    public void The_Normal_Sheet_Links_To_The_Advanced_And_To_Print__F020_US1()
    {
        Save(Grimbold());

        var cut = Render<CharacterEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));

        Assert.Equal("fichas/ficha-1/avanzada", cut.Find("[data-testid=character-advanced]").GetAttribute("href"));
        Assert.Equal("fichas/ficha-1/imprimir", cut.Find("[data-testid=character-print]").GetAttribute("href"));
    }

    [Fact]
    public void The_Main_Section_And_Those_With_Data_Are_Chosen_To_Print__F020_US2_4()
    {
        Save(Grimbold(AdvancedSheet.Empty.With("saves.spell.target", "15")));
        SaveBook();

        var cut = Print();

        Assert.Equal(["main", "saves", "talents", "notes", "books"], cut.FindAll("[data-testid^=print-choose-][checked]").Select(box => box.GetAttribute("data-testid")!["print-choose-".Length..]));
        Assert.Equal(["main", "saves", "talents", "notes", "books"], cut.FindAll(".print-section").Select(section => section.GetAttribute("data-section")!));
        cut.Find("[data-testid=print-choose-combat]").Change(true);
        cut.Find("[data-testid=print-choose-saves]").Change(false);
        Assert.Equal(["main", "combat", "talents", "notes", "books"], cut.FindAll(".print-section").Select(section => section.GetAttribute("data-section")!));
        Assert.Contains("Tomo gris", cut.Find("[data-section=books]").TextContent, StringComparison.Ordinal);
        Assert.Contains("Agrandar", cut.Find("[data-section=books]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_Sections_Leave_Room_To_Write_By_Hand__F020_US2_2()
    {
        Save(Grimbold());
        var cut = Print();

        cut.Find("[data-testid=print-all]").Click();

        Assert.Equal(SheetLayout.Sections.Count, cut.FindAll(".print-section").Count);
        Assert.Equal(20, cut.FindAll("[data-list=gear] tbody tr").Count);
        Assert.Equal(6, cut.FindAll("[data-list=weapons] .print-card").Count);
        Assert.Contains("Jugador", cut.Find("[data-section=main]").TextContent, StringComparison.Ordinal);
        Assert.Equal(2, cut.FindAll(".print-drawing").Count);
        cut.Find("[data-testid=print-written]").Click();
        Assert.Equal(["main", "talents", "notes"], cut.FindAll(".print-section").Select(section => section.GetAttribute("data-section")!));
    }

    [Fact]
    public void No_Written_Text_Is_Lost_In_Print__F020_US2_3_SC003()
    {
        var sheet = AdvancedSheet.Empty;
        foreach (var key in SheetLayout.FieldKeys)
        {
            sheet = sheet.With(key, $"<{key}>");
        }

        foreach (var list in SheetLayout.Lists)
        {
            sheet = sheet.WithRows(list.Key, [.. Enumerable.Range(0, list.BlankRows + 3).Select(i => list.Columns.ToDictionary(c => c.Key, c => $"<{list.Key}{i}{c.Key}>"))]);
        }

        Save(Grimbold(sheet));

        var text = Print().Find("[data-testid=sheet-print]").TextContent;

        var checks = SheetLayout.Sections.SelectMany(s => s.Blocks).OfType<SheetFields>().SelectMany(b => b.Fields).Where(f => f.Input == SheetInput.Check).Select(f => f.Key).ToHashSet();
        Assert.All(SheetLayout.FieldKeys.Where(key => !checks.Contains(key)), key => Assert.Contains($"<{key}>", text, StringComparison.Ordinal));
        Assert.All(SheetLayout.Lists, list => Assert.All(list.Columns.Where(c => c.Input != SheetInput.Check), column =>
            Assert.Contains($"<{list.Key}{list.BlankRows + 2}{column.Key}>", text, StringComparison.Ordinal)));
        foreach (var common in new[] { "Grimbold", "Enano", "Guerrero", "15/47", "Rastrear", "25 %", "Odia a los orcos" })
        {
            Assert.Contains(common, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_Checked_Box_Is_Seen_In_Print__F020_US2()
    {
        Save(Grimbold(AdvancedSheet.Empty.With("hp.poisoned", "x").WithRows("weapons", [Row("proficient", "x")])));

        var cut = Print();

        Assert.Contains("☒ Envenenado", cut.Find("[data-section=defense]").TextContent, StringComparison.Ordinal);
        Assert.Contains("☐ Derribado", cut.Find("[data-section=defense]").TextContent, StringComparison.Ordinal);
        Assert.Contains("☒ ¿Competente?", cut.Find("[data-section=combat]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Calculated_Values_Place_And_Carried_Are_Seen_In_Print__F032_US3()
    {
        var item = new Dictionary<string, string> { ["item"] = "Cuerda", ["place"] = "Mochila", ["carried"] = "x" };
        Save(Grimbold(AdvancedSheet.Empty.WithRows("gear", [item])) with { Honor = 40 });

        var cut = Print();
        cut.Find("[data-testid=print-all]").Click();

        Assert.Contains("86 lb", cut.Find("[data-section=abilities]").TextContent, StringComparison.Ordinal);
        Assert.Contains("d6+1", cut.Find("[data-section=main]").TextContent, StringComparison.Ordinal);
        var cells = cut.FindAll("[data-section=gear] [data-list=gear] tbody tr")[0].Children.Select(cell => cell.TextContent.Trim());
        Assert.Equal(["Cuerda", "Mochila", "", "☒"], cells);
    }

    [Fact]
    public void The_Button_Opens_The_Browser_Print_Window__F020_FR004()
    {
        Save(Grimbold());

        Print().Find("[data-testid=print-now]").Click();

        Assert.Single(JSInterop.Invocations["print"]);
    }
}
