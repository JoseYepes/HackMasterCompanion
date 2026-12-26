using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Reglas de los libros de conjuros propios (F024; SSG 82–86 y MJ 18).</summary>
public class BookRulesTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private static SpellBook Book(BookKind kind = BookKind.Standard, int? pages = 64, params BookSpell[] spells) =>
        new() { Id = "b1", Name = "Libro", Kind = kind, Pages = pages, Spells = spells, CreatedAt = At, UpdatedAt = At };

    private static BookSpell Spell(string slug, int level, int? pages = null) => new(slug, slug, level, pages);

    private static Character Mage(int? intelligence, int? fraction = null, int? level = null) => new()
    {
        Id = "c1",
        Name = "Elminster",
        Level = level,
        Abilities = CharacterAbilities.Empty.With(Ability.INT, new AbilityScore(intelligence, fraction)),
        CreatedAt = At,
        UpdatedAt = At,
    };

    [Theory]
    [InlineData(BookKind.Standard, 3, false, 1, 3, 1, 6)]
    [InlineData(BookKind.Standard, 3, false, 6, 8, 1, 6)]
    [InlineData(BookKind.Travel, 1, false, 1, 1, 1, 6)]
    [InlineData(BookKind.Standard, 0, false, 3, 3, 1, 3)]
    [InlineData(BookKind.NonStandard, 3, false, 1, 4, 1, 6)]
    [InlineData(BookKind.Standard, 3, true, 6, 7, 1, 6)]
    [InlineData(BookKind.Standard, 3, true, 1, 3, 1, 6)]
    [InlineData(BookKind.Standard, 0, true, 1, 1, 1, 3)]
    public void Spell_Pages_Are_Level_Plus_1d6_Minus_1__SSG84(BookKind kind, int level, bool extraFine, int roll, int expected, int min, int max)
    {
        var random = new SequenceRandom(roll);

        Assert.Equal(expected, BookRules.RollPages(kind, level, extraFine, random));
        Assert.Equal((min, max), Assert.Single(random.Requests));
    }

    [Fact]
    public void A_Learning_Roll_Of_01_To_10_Uses_The_Minimum__SSG83()
    {
        Assert.Equal(5, BookRules.MinimumPages(5));
        Assert.Equal(1, BookRules.MinimumPages(0));
    }

    [Theory]
    [InlineData(BookKind.Standard, 0, 36)]
    [InlineData(BookKind.Standard, 1, 24)]
    [InlineData(BookKind.Standard, 3, 24)]
    [InlineData(BookKind.Standard, 4, 16)]
    [InlineData(BookKind.Standard, 6, 16)]
    [InlineData(BookKind.Standard, 7, 8)]
    [InlineData(BookKind.Standard, 9, 8)]
    [InlineData(BookKind.Travel, 0, 9)]
    [InlineData(BookKind.Travel, 2, 6)]
    [InlineData(BookKind.Travel, 5, 4)]
    [InlineData(BookKind.Travel, 8, 2)]
    public void A_Book_Holds_A_Limited_Number_Of_Spells__SSG82_83(BookKind kind, int level, int limit)
    {
        var full = Book(kind, null, [.. Enumerable.Range(0, limit).Select(i => Spell($"s{i}", level))]);

        Assert.Equal(limit, BookRules.SpellLimit(kind, level));
        Assert.Equal(100, BookRules.CapacityPercent(full));
        Assert.DoesNotContain(BookRules.Warnings(full, null, []), w => w.Code == "capacity");
        var over = full with { Spells = [.. full.Spells, Spell("otro", level)] };
        Assert.Contains(BookRules.Warnings(over, null, []), w => w.Code == "capacity");
    }

    [Fact]
    public void Mixed_Levels_Share_The_Limit_And_A_Non_Standard_Book_Has_None__SSG82()
    {
        var mixed = Book(spells: [.. Enumerable.Range(0, 12).Select(i => Spell($"a{i}", 1)), .. Enumerable.Range(0, 4).Select(i => Spell($"b{i}", 9))]);

        Assert.Equal(100, BookRules.CapacityPercent(mixed));
        Assert.Null(BookRules.CapacityPercent(mixed with { Kind = BookKind.NonStandard }));
        Assert.Null(BookRules.SpellLimit(BookKind.NonStandard, 1));
    }

    [Theory]
    [InlineData(BookKind.Standard, 44, true)]
    [InlineData(BookKind.Standard, 48, false)]
    [InlineData(BookKind.Standard, 66, true)]
    [InlineData(BookKind.Standard, 112, false)]
    [InlineData(BookKind.Standard, 116, true)]
    [InlineData(BookKind.Travel, 12, true)]
    [InlineData(BookKind.Travel, 16, false)]
    [InlineData(BookKind.Travel, 52, false)]
    [InlineData(BookKind.Travel, 56, true)]
    [InlineData(BookKind.NonStandard, 7, false)]
    public void Pages_Go_In_Fours_Within_The_Range__SSG82_85(BookKind kind, int pages, bool warns) =>
        Assert.Equal(warns, BookRules.Warnings(Book(kind, pages), null, []).Any(w => w.Code == "pages"));

    [Fact]
    public void Used_And_Free_Pages_Add_Up_And_Overflow_Warns_With_Its_Source__SSG84()
    {
        var book = Book(pages: 48, spells: [Spell("a", 1, 40), Spell("b", 2, 6), Spell("c", 1)]);

        Assert.Equal(46, BookRules.UsedPages(book));
        Assert.Equal(1, BookRules.SpellsWithoutPages(book));
        Assert.DoesNotContain(BookRules.Warnings(book, null, []), w => w.Code == "used");
        var full = book with { Spells = [.. book.Spells, Spell("d", 1, 3)] };
        var warning = Assert.Single(BookRules.Warnings(full, null, []), w => w.Code == "used");
        Assert.Equal("SSG 84", warning.Source);
        Assert.Contains("1 página", warning.Text, StringComparison.Ordinal);
    }

    // Tabla 1D: INT, fracción, nivel máximo (nulo si no puede), probabilidad y máximo por nivel (nulo si todos).
    public static TheoryData<int, int?, int?, int?, int?> Table1D => new()
    {
        { 1, null, null, null, null },
        { 2, null, null, null, null },
        { 6, null, null, null, null },
        { 7, null, null, null, null },
        { 8, null, 0, 30, 5 },
        { 9, null, 4, 35, 6 },
        { 10, null, 5, 40, 7 },
        { 11, null, 5, 45, 7 },
        { 12, null, 6, 50, 7 },
        { 13, null, 6, 55, 9 },
        { 14, null, 7, 60, 9 },
        { 15, null, 7, 65, 11 },
        { 16, null, 8, 70, 11 },
        { 17, null, 8, 75, 14 },
        { 18, 1, 9, 85, 18 },
        { 18, 50, 9, 85, 18 },
        { 18, null, 9, 85, 18 },
        { 18, 51, 9, 90, 20 },
        { 18, 0, 9, 90, 20 },
        { 19, null, 9, 95, null },
        { 20, null, 9, 96, null },
        { 21, null, 9, 97, null },
        { 22, null, 9, 98, null },
        { 23, null, 9, 99, null },
        { 24, null, 9, 100, null },
        { 25, null, 9, 100, null },
    };

    [Theory]
    [MemberData(nameof(Table1D))]
    public void Intelligence_Limits_A_Mage__MJ18(int score, int? fraction, int? maxLevel, int? learn, int? perLevel)
    {
        var limits = BookRules.LimitsFor(new AbilityScore(score, fraction))!;

        Assert.Equal((maxLevel, learn, perLevel), (limits.MaxSpellLevel, limits.LearnPercent, limits.MaxPerLevel));
        Assert.Equal(maxLevel is not null, limits.CanCast);
    }

    [Fact]
    public void Without_Intelligence_Nothing_Is_Warned__F024_US2()
    {
        Assert.Null(BookRules.LimitsFor(AbilityScore.Empty));
        Assert.Empty(BookRules.Warnings(Book(spells: Spell("a", 9, 9)), Mage(null), []));
    }

    [Fact]
    public void A_Spell_Above_The_Maximum_Level_Warns__MJ18()
    {
        var warning = Assert.Single(BookRules.Warnings(Book(spells: [Spell("a", 8, 8), Spell("b", 7, 7)]), Mage(14), []));

        Assert.Equal(("level", "MJ 18"), (warning.Code, warning.Source));
        Assert.Contains("«a»", warning.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("«b»", warning.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Too_Little_Intelligence_Warns__MJ18() =>
        Assert.Equal("intelligence", Assert.Single(BookRules.Warnings(Book(), Mage(7), [])).Code);

    [Fact]
    public void Spells_Per_Level_Count_Once_Across_All_The_Characters_Books__MJ18()
    {
        // INT 9: 6 conjuros por nivel.
        var home = Book(spells: [.. Enumerable.Range(0, 4).Select(i => Spell($"s{i}", 1, 1))]);
        var copies = home with { Id = "b2" };
        var other = home with { Id = "b3", Spells = [.. Enumerable.Range(3, 4).Select(i => Spell($"s{i}", 1, 1))] };

        Assert.Empty(BookRules.Warnings(home, Mage(9), [copies]));
        Assert.Equal(4, BookRules.KnownPerLevel([home, copies])[1]);
        Assert.Equal("known", Assert.Single(BookRules.Warnings(home, Mage(9), [copies, other])).Code);
    }

    [Fact]
    public void Economy_Ink_Is_Only_For_Levels_1_To_3__SSG86()
    {
        var making = BookMaking.Basic(BookKind.Standard) with { Ink = InkType.Economy };
        var book = Book(spells: [Spell("a", 3, 3)]) with { Making = making };

        Assert.Empty(BookRules.Warnings(book, null, []));
        Assert.Equal("ink", Assert.Single(BookRules.Warnings(book with { Spells = [Spell("b", 4, 4)] }, null, [])).Code);
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(3, 40)]
    [InlineData(20, 125)]
    public void Bookbinding_Is_25_Plus_5_Per_Level__SSG85(int level, int percent) =>
        Assert.Equal(percent, BookRules.BookbindingPercent(level));

    [Fact]
    public void A_Book_Needs_A_Name_And_Sensible_Numbers__FR002()
    {
        Assert.Empty(Book().Problems());
        Assert.Single((Book() with { Name = " " }).Problems());
        Assert.Single((Book() with { Pages = 0 }).Problems());
        Assert.Single(Book(spells: Spell("a", 1, 0)).Problems());
    }

    [Fact]
    public void A_Copy_Has_Another_Id_And_Name_And_No_Character__FR001()
    {
        var copy = (Book() with { CharacterId = "c1" }).Duplicate("b9", At.AddDays(1));

        Assert.Equal(("b9", "Libro (copia)", null, At.AddDays(1)), (copy.Id, copy.Name, copy.CharacterId, copy.CreatedAt));
    }
}
