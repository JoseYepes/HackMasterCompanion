namespace HackMaster.Domain.Tests;

/// <summary>Documentos de la compañía (F026; specs/029-documentos-compania/campos.md).</summary>
public class CompanyTests
{
    private static AdvancedSheet Content(string text = "Lucero") => AdvancedSheet.Empty
        .With("charter.name", text)
        .WithRows("signatures", [new Dictionary<string, string> { ["name"] = "Kano" }]);

    [Fact]
    public void There_Are_Three_Documents_And_The_Treasure__F026_FR002()
    {
        Assert.Equal(["charter", "contract", "procedures", "treasure"], CompanyLayout.Documents.Select(document => document.Id));
        Assert.Null(CompanyLayout.Find("will"));
        Assert.Null(CompanyLayout.Find(null));
    }

    [Fact]
    public void The_Shares_And_The_Treasure_Are_Tables__F026_US2()
    {
        static IEnumerable<string> Columns(string document, string list) =>
            CompanyLayout.Find(document)!.Blocks.OfType<SheetList>().Single(block => block.Key == list).Columns.Select(column => column.Key);

        Assert.Equal(["who", "shares", "notes"], Columns("contract", "shares"));
        Assert.Equal(["item", "count", "value", "holder", "notes"], Columns("treasure", "treasure"));
    }

    [Fact]
    public void Each_Field_Has_Its_Own_Key__F026_FR002()
    {
        var keys = CompanyLayout.Documents.SelectMany(document => document.Blocks).OfType<SheetFields>().SelectMany(block => block.Fields).Select(field => field.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.All(CompanyLayout.Documents, document => Assert.Equal(document.Blocks.OfType<SheetList>().Count(), document.Blocks.OfType<SheetList>().Select(list => list.Key).Distinct().Count()));
    }

    [Fact]
    public void What_Is_Written_Is_Read_Back_Even_Unknown_Fields__F026_US1_2()
    {
        var document = new CompanyDocument("charter", Content().With("charter.futuro", "algo"));

        Assert.Equal(document, CompanyDocument.Read("charter", CompanyDocument.CurrentSchemaVersion, document.Write()));
    }

    [Theory]
    [InlineData("charter", 2, "{}")]
    [InlineData("otro", 1, "{}")]
    [InlineData("charter", 1, null)]
    [InlineData("charter", 1, "roto")]
    [InlineData("charter", 1, "null")]
    [InlineData("charter", 1, """{"fields":{"a":null}}""")]
    [InlineData("charter", 1, """{"lists":{"a":[null]}}""")]
    public void What_Cannot_Be_Read_Is_Nothing__F026_EdgeCases(string id, int version, string? payload) =>
        Assert.Null(CompanyDocument.Read(id, version, payload));

    [Fact]
    public void A_Document_Has_A_Limit_Counting_Rows_And_Names__F026_FR007()
    {
        var room = CompanyDocument.MaxLength - "charter.name".Length;
        Assert.Null(new CompanyDocument("charter", AdvancedSheet.Empty.With("charter.name", new string('a', room))).Problem());
        Assert.Contains("100000", new CompanyDocument("charter", AdvancedSheet.Empty.With("charter.name", new string('a', room + 1))).Problem(), StringComparison.Ordinal);

        IReadOnlyDictionary<string, string> empty = new Dictionary<string, string>();
        Assert.NotNull(new CompanyDocument("treasure", AdvancedSheet.Empty.WithRows("treasure", [.. Enumerable.Repeat(empty, CompanyDocument.MaxLength)])).Problem());
    }

    [Fact]
    public void The_Will_Is_A_Section_Of_The_Sheet__F026_FR005_MJ142()
    {
        var will = SheetLayout.Sections.Single(section => section.Id == "will");

        Assert.Equal(["name", "receives", "notes"], will.Blocks.OfType<SheetList>().Single().Columns.Select(column => column.Key));
        Assert.Equal(["will.date", "will.lawyer", "will.sworn", "will.funeral", "will.other"], will.Blocks.OfType<SheetFields>().Single().Fields.Select(field => field.Key));
    }
}
