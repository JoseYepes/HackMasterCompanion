using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Account;
using HackMaster.Web.Components;
using HackMaster.Web.Pages;
using HackMaster.Web.Tests.Account;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Páginas de «Mi grimorio» (F024). Los conjuros son de prueba, no del manual.</summary>
public class BookPagesTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private readonly PlayerBooks _books;
    private readonly PlayerCharacters _characters;
    private readonly QueueRandom _random = new();

    public BookPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        var store = new IndexedStore(JSInterop.JSRuntime);
        _books = new PlayerBooks(store);
        _characters = new PlayerCharacters(store);
        Services.AddSingleton(store);
        Services.AddSingleton(_books);
        Services.AddSingleton(_characters);
        Services.AddSingleton<IRandom>(_random);
        Services.AddSingleton(new GrimoireData(
            [
                Spell("Agrandar", SpellClass.Mage, 1),
                Spell("Ágata de prueba", SpellClass.Mage, 8),
                Spell("Chispa", SpellClass.Mage, 0),
                Spell("Agua bendita", SpellClass.Cleric, 1),
            ],
            []));
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private static Spell Spell(string name, SpellClass spellClass, int level) => new()
    {
        Slug = TextNormalizer.ToSlug(name),
        Name = name,
        SearchName = TextNormalizer.Normalize(name),
        Class = spellClass,
        Level = level,
    };

    private static SpellBook Tome(string id = "b1", params BookSpell[] spells) =>
        new() { Id = id, Name = "Tomo", Pages = 64, Spells = spells, CreatedAt = At, UpdatedAt = At };

    private static Character Mage(int intelligence = 14, int? level = 3) => new()
    {
        Id = "c1",
        Name = "Elminster",
        Level = level,
        Abilities = CharacterAbilities.Empty.With(Ability.INT, new AbilityScore(intelligence)),
        CreatedAt = At,
        UpdatedAt = At,
    };

    private void Save(SpellBook book) => Assert.Null(_books.SaveAsync(book).GetAwaiter().GetResult());

    private void Save(Character character) => Assert.Null(_characters.SaveAsync(character).GetAwaiter().GetResult());

    private void DeleteCharacter(string id) => Assert.Null(_characters.DeleteAsync(id).GetAwaiter().GetResult());

    private IRenderedComponent<BookEditor> Edit(string? id = null)
    {
        Navigation.NavigateTo(id is null ? "magia/mi-grimorio/nuevo" : $"magia/mi-grimorio/{id}");
        return Render<BookEditor>(parameters => parameters.Add(page => page.Id, id));
    }

    [Fact]
    public void The_List_Shows_Each_Book_And_Links_To_The_Rules__US1()
    {
        var empty = Render<Books>();
        Assert.NotNull(empty.Find("[data-testid=books-empty]"));
        Assert.Equal("magia/mi-grimorio/nuevo", empty.Find("[data-testid=book-new]").GetAttribute("href"));
        Assert.NotEmpty(empty.FindAll("a[href='magia/reglas']"));

        Save(Mage());
        Save(Tome(spells: new BookSpell("agrandar", "Agrandar", 1, 4)) with { CharacterId = "c1" });
        Save(Tome("b2") with { Name = "Perdido", CharacterId = "borrada" });
        var rows = Render<Books>().FindAll("[data-testid=book-row]");

        Assert.Equal(2, rows.Count);
        Assert.Contains("Sin asignar", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Elminster", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("1 conjuro", rows[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("4 de 64 páginas", rows[1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_New_Book_Gets_Its_Spells_And_Is_Saved__US1_FR001_FR003_FR004()
    {
        var cut = Edit();
        cut.Find("[data-testid=book-name]").Input("Tomo rojo");
        Assert.Equal("64", cut.Find("[data-testid=book-pages]").GetAttribute("value"));

        // Solo conjuros de mago, sin acentos.
        cut.Find("[data-testid=book-search]").Input("aga");
        Assert.Contains("Ágata de prueba", Assert.Single(cut.FindAll("[data-testid=book-result]")).TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=book-search]").Input("ag");
        Assert.DoesNotContain(cut.FindAll("[data-testid=book-result]"), result => result.TextContent.Contains("bendita", StringComparison.Ordinal));
        cut.Find("[data-testid=book-search]").Input("agrandar");
        cut.Find("[data-testid=book-result] button").Click();
        Assert.Contains("1 conjuro sin páginas", cut.Find("[data-testid=book-space]").TextContent, StringComparison.Ordinal);

        _random.Enqueue(5);
        cut.Find("[data-testid=book-spell-roll]").Click();
        Assert.Equal("5", cut.Find("[data-testid=book-spell-pages]").GetAttribute("value"));
        cut.Find("[data-testid=book-spell-minimum]").Click();
        Assert.Equal("1", cut.Find("[data-testid=book-spell-pages]").GetAttribute("value"));
        cut.Find("[data-testid=book-spell-pages]").Input("6");
        Assert.Contains("6 de 64 páginas", cut.Find("[data-testid=book-space]").TextContent, StringComparison.Ordinal);
        Assert.Equal("magia/mago/agrandar", cut.Find("[data-testid=book-spell] a").GetAttribute("href"));

        // El que ya está no se ofrece otra vez.
        cut.Find("[data-testid=book-search]").Input("agrandar");
        Assert.True(cut.Find("[data-testid=book-result] button").HasAttribute("disabled"));

        cut.Find("[data-testid=book-save]").Click();
        var saved = Assert.Single(_books.Books);
        Assert.Equal(("Tomo rojo", 64, new BookSpell("agrandar", "Agrandar", 1, 6)), (saved.Name, saved.Pages, saved.Spells.Single()));
        Assert.EndsWith("/magia/mi-grimorio", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Spells_Can_Be_Listed_By_Level_And_Removed__FR003()
    {
        Save(Tome(spells: new BookSpell("agrandar", "Agrandar", 1, 4)));
        var cut = Edit("b1");

        cut.Find("[data-testid=book-search-level]").Change("0");
        Assert.Contains("Chispa", Assert.Single(cut.FindAll("[data-testid=book-result]")).TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=book-spell-remove]").Click();

        Assert.Empty(cut.FindAll("[data-testid=book-spell]"));
    }

    [Fact]
    public void Warnings_Name_Their_Source_And_Do_Not_Prevent_Saving__FR006()
    {
        Save(Tome(spells: new BookSpell("agrandar", "Agrandar", 1, 70)));
        var cut = Edit("b1");

        Assert.Contains("SSG 84", cut.Find("[data-testid=book-warning]").TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=book-name]").Input("Lleno");
        cut.Find("[data-testid=book-save]").Click();

        Assert.Equal("Lleno", _books.Find("b1")!.Name);
    }

    [Fact]
    public void A_Wrong_Number_Prevents_Saving_And_Says_Why__FR002()
    {
        Save(Tome());
        var cut = Edit("b1");

        cut.Find("[data-testid=book-pages]").Input("muchas");
        cut.Find("[data-testid=book-save]").Click();

        Assert.Contains("Páginas", cut.Find("[data-testid=book-problem]").TextContent, StringComparison.Ordinal);
        Assert.Equal(64, _books.Find("b1")!.Pages);
    }

    [Fact]
    public void Assigned_To_A_Character_It_Applies_Its_Intelligence__US2_FR007_FR008()
    {
        Save(Mage(14));
        Save(Tome(spells: new BookSpell("agata-de-prueba", "Ágata de prueba", 8, 8)));
        var cut = Edit("b1");
        Assert.Empty(cut.FindAll("[data-testid=book-warning]"));

        cut.Find("[data-testid=book-character]").Change("c1");

        var limits = cut.Find("[data-testid=book-limits]").TextContent;
        Assert.Contains("nivel 7", limits, StringComparison.Ordinal);
        Assert.Contains("60 %", limits, StringComparison.Ordinal);
        Assert.Contains("1 de 9", limits, StringComparison.Ordinal);
        Assert.Contains("MJ 18", cut.Find("[data-testid=book-warning]").TextContent, StringComparison.Ordinal);
        Assert.Equal("fichas/c1", cut.Find("[data-testid=book-character-link]").GetAttribute("href"));
        cut.Find("[data-testid=book-save]").Click();
        Assert.Equal("c1", _books.Find("b1")!.CharacterId);

        // La ficha enlaza a sus libros.
        var links = Render<CharacterBooks>(parameters => parameters.Add(c => c.CharacterId, "c1"));
        Assert.Equal("magia/mi-grimorio/b1", links.Find("a").GetAttribute("href"));
        Assert.Empty(Render<CharacterBooks>(parameters => parameters.Add(c => c.CharacterId, "c2")).FindAll("a"));
    }

    [Fact]
    public void Without_Intelligence_It_Says_So_And_A_Deleted_Sheet_Leaves_The_Book__US2()
    {
        Save(Mage() with { Abilities = CharacterAbilities.Empty });
        Save(Tome() with { CharacterId = "c1" });
        Assert.Contains("no tiene Inteligencia", Edit("b1").Find("[data-testid=book-limits]").TextContent, StringComparison.Ordinal);

        DeleteCharacter("c1");
        var cut = Edit("b1");

        Assert.Contains("no está en este dispositivo", cut.Find("[data-testid=book-character-missing]").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("[data-testid=book-limits]"));
        // Guardar otra cosa no borra la asignación: la ficha puede no haber llegado aún de la cuenta.
        cut.Find("[data-testid=book-name]").Input("Otro");
        cut.Find("[data-testid=book-save]").Click();
        Assert.Equal("c1", _books.Find("b1")!.CharacterId);

        // Pero se puede quitar.
        cut = Edit("b1");
        cut.Find("[data-testid=book-character]").Change("");
        cut.Find("[data-testid=book-save]").Click();
        Assert.Null(_books.Find("b1")!.CharacterId);
    }

    public static TheoryData<string, string, string, object> HiddenNumbers => new()
    {
        { "making-hide-cost", "-5", "making-cover", "Leather" },
        { "making-hide-ac", "x", "making-cover", "Leather" },
        { "making-lock-cost", "-1", "making-feature-metal-lock", false },
        { "making-hide-cost", "-5", "making-toggle", false },
        { "making-lock-cost", "-1", "making-toggle", false },
        { "making-hide-ac", "x", "book-kind", "NonStandard" },
        { "book-pages", "0", "book-kind", "Travel" },
    };

    [Theory]
    [MemberData(nameof(HiddenNumbers))]
    public void A_Wrong_Number_In_A_Field_That_Goes_Away_Does_Not_Block_Saving__FR002(string field, string text, string control, object value)
    {
        Save(Tome() with { Making = new BookMaking { Cover = CoverType.MonsterHide, Features = [BookFeatures.Lock] } });
        var cut = Edit("b1");
        cut.Find($"[data-testid={field}]").Input(text);
        cut.Find("[data-testid=book-save]").Click();
        Assert.NotNull(cut.Find("[data-testid=book-problem]"));

        cut.Find($"[data-testid={control}]").Change(value);
        cut.Find("[data-testid=book-save]").Click();

        Assert.Empty(cut.FindAll("[data-testid=book-problem]"));
        Assert.EndsWith("/magia/mi-grimorio", Navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Standard_Book_Does_Not_Keep_The_Extra_Width_Of_A_Travel_One__SSG86()
    {
        Save(Tome() with { Kind = BookKind.Travel, Pages = 24, Making = BookMaking.Basic(BookKind.Travel) with { PageWidth = 2, CoverWidth = 1 } });
        var cut = Edit("b1");

        cut.Find("[data-testid=book-kind]").Change("Standard");

        Assert.Empty(cut.FindAll("[data-testid=book-warning]"));
        cut.Find("[data-testid=book-save]").Click();
        Assert.Equal((0, 0), (_books.Find("b1")!.Making!.PageWidth, _books.Find("b1")!.Making!.CoverWidth));
    }

    [Fact]
    public void A_Reloaded_Book_Appears_When_The_Account_Is_Known__F024_FR009()
    {
        var sync = new FakeAccountSync();
        Services.AddSingleton<IAccountSync>(sync);
        var cut = Edit("b1");
        Assert.Empty(cut.FindAll("[data-testid=book-name]"));

        Save(Tome());
        cut.InvokeAsync(sync.RaiseChanged);

        cut.WaitForAssertion(() => Assert.Equal("Tomo", cut.Find("[data-testid=book-name]").GetAttribute("value")));
    }

    [Fact]
    public void Risky_Inks_Say_So__SSG86()
    {
        Save(Tome() with { Making = new BookMaking() });
        var cut = Edit("b1");
        Assert.Empty(cut.FindAll("[data-testid=making-ink-risk]"));

        cut.Find("[data-testid=making-ink]").Change("Economy");
        Assert.Contains("1 %", cut.Find("[data-testid=making-ink-risk]").TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=making-ink]").Change("Scroll");
        Assert.Contains("3 %", cut.Find("[data-testid=making-ink-risk]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Making_It_Starts_From_The_Basic_Book_And_Recalculates__US4_FR011_FR012()
    {
        Save(Mage());
        Save(Tome() with { CharacterId = "c1" });
        var cut = Edit("b1");
        Assert.Empty(cut.FindAll("[data-testid=making-result]"));

        cut.Find("[data-testid=making-toggle]").Change(true);
        string Result() => cut.Find("[data-testid=making-result]").TextContent;
        Assert.Contains("700 po", Result(), StringComparison.Ordinal);
        Assert.Contains("36 horas", Result(), StringComparison.Ordinal);
        Assert.Contains("5 libras", Result(), StringComparison.Ordinal);
        Assert.Contains("40 %", cut.Find("[data-testid=making-skill]").TextContent, StringComparison.Ordinal);

        cut.Find("[data-testid=making-feature-leather-clasp]").Change(true);
        Assert.Contains("705 po", Result(), StringComparison.Ordinal);
        Assert.Contains("36,5 horas", Result(), StringComparison.Ordinal);
        cut.Find("[data-testid=making-feature-metal-clasp]").Change(true);
        Assert.Contains("SSG 85 a 87", cut.Find("[data-testid=book-warning]").TextContent, StringComparison.Ordinal);
        cut.Find("[data-testid=making-feature-metal-clasp]").Change(false);

        cut.Find("[data-testid=making-cover]").Change("MonsterHide");
        Assert.Contains("falta el precio", Result(), StringComparison.Ordinal);
        cut.Find("[data-testid=making-hide-cost]").Input("300");
        cut.Find("[data-testid=making-hide-ac]").Input("-2");
        Assert.Contains("985 po", Result(), StringComparison.Ordinal);
        Assert.Contains("+6 a todas", Result(), StringComparison.Ordinal);
        cut.Find("[data-testid=book-save]").Click();

        var making = _books.Find("b1")!.Making!;
        Assert.Equal((CoverType.MonsterHide, 300, -2), (making.Cover, making.HideCost, making.HideArmorClass));
        Assert.Equal(["leather-clasp"], making.Features);
    }

    [Fact]
    public void A_Non_Standard_Book_Has_No_Making_And_May_Have_No_Pages__FR002_FR011()
    {
        Save(Tome() with { Making = BookMaking.Basic(BookKind.Standard) });
        var cut = Edit("b1");

        cut.Find("[data-testid=book-kind]").Change("NonStandard");
        cut.Find("[data-testid=book-pages]").Input("");

        Assert.Empty(cut.FindAll("[data-testid=making-toggle]"));
        cut.Find("[data-testid=book-save]").Click();
        Assert.Equal((BookKind.NonStandard, null, null), (_books.Find("b1")!.Kind, _books.Find("b1")!.Pages, _books.Find("b1")!.Making));
    }

    [Fact]
    public void Extra_Fine_Ink_Saves_A_Page__SSG87()
    {
        Save(Tome(spells: new BookSpell("agrandar", "Agrandar", 1)) with { Making = new BookMaking { Features = [BookFeatures.ExtraFineInk] } });
        var cut = Edit("b1");

        _random.Enqueue(5);
        cut.Find("[data-testid=book-spell-roll]").Click();

        Assert.Equal("4", cut.Find("[data-testid=book-spell-pages]").GetAttribute("value"));
    }

    [Fact]
    public void A_Spell_No_Longer_In_The_Data_Keeps_Its_Name__EdgeCases()
    {
        Save(Tome(spells: new BookSpell("perdido", "Conjuro perdido", 2, 3)));

        var spell = Edit("b1").Find("[data-testid=book-spell]");

        Assert.Contains("Conjuro perdido", spell.TextContent, StringComparison.Ordinal);
        Assert.Contains("no encontrado", spell.TextContent, StringComparison.Ordinal);
        Assert.Null(spell.QuerySelector("a"));
    }

    [Fact]
    public void It_Can_Be_Copied_And_Deleted_After_Confirming__FR001()
    {
        Save(Mage());
        Save(Tome() with { CharacterId = "c1" });
        var cut = Edit("b1");

        cut.Find("[data-testid=book-duplicate]").Click();
        var copy = Assert.Single(_books.Books, book => book.Id != "b1");
        Assert.Equal(("Tomo (copia)", null), (copy.Name, copy.CharacterId));

        cut = Edit("b1");
        cut.Find("[data-testid=book-delete]").Click();
        Assert.NotNull(_books.Find("b1"));
        cut.Find("[data-testid=book-delete-confirm]").Click();
        Assert.Null(_books.Find("b1"));
    }

    [Fact]
    public void An_Unknown_Book_Is_Not_Found__US1() => Assert.NotEmpty(Edit("no-existe").FindComponents<NotFound>());
}
