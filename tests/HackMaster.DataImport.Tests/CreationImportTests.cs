using ClosedXML.Excel;
using HackMaster.Domain;

namespace HackMaster.DataImport.Tests;

/// <summary>Importación de razas, clases y talentos desde Hackpersonajes.xlsx (F010, FR-003 y FR-006).</summary>
public sealed class CreationImportTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "hackmaster-creation-" + Guid.NewGuid().ToString("N"));
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public CreationImportTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        Directory.Delete(_directory, recursive: true);
    }

    private static RawRow Race(int row, string name = "Elfo gris", string group = "Elfo", string points = "12", string strength = "3-18 / 3-17",
        string adjustments = "CON -1, INT +1", string classes = "Guerrero 12, Mago", string combinations = "Guerrero/Mago", string book = "MJ 25") =>
        Sheet.Row(CreationSheetNames.Races, row, ("A", name), ("B", group), ("C", points), ("D", strength), ("K", adjustments), ("L", classes), ("M", combinations), ("N", book));

    private static RawRow Class(int row, string name, string group = "Guerreros", string points = "10", string die = "d10", string requirements = "FUE 9",
        string alignments = "Cualquiera", string book = "MJ 42", string races = "") =>
        Sheet.Row(CreationSheetNames.Classes, row, ("A", name), ("B", group), ("C", points), ("D", die), ("E", requirements), ("F", alignments), ("G", book), ("H", races));

    private static RawRow Talent(int row, string name = "Sigilo", string cost = "10", string races = "Elfo", string free = "", string summary = "Resumen propio.", string book = "MJ 340") =>
        Sheet.Row(CreationSheetNames.Talents, row, ("A", name), ("B", cost), ("C", races), ("D", free), ("E", summary), ("F", book));

    private static RawRow Doubt(int row, string subject = "Enano", string source = "MJ 30", string question = "¿Guerrero?", string decision = "Sí.") =>
        Sheet.Row(CreationSheetNames.Doubts, row, ("A", subject), ("B", source), ("C", question), ("D", decision));

    private static readonly RawRow[] Classes = [Class(2, "Guerrero"), Class(3, "Mago", "Magos", "9", "d4", "INT 9")];

    private static CreationImportResult Import(RawRow race, RawRow? talent = null, params RawRow[] doubts) =>
        CreationImporter.Import([race], Classes, talent is null ? [] : [talent], doubts);

    [Fact]
    public void A_Race_Keeps_Limits_Adjustments_Classes_And_Combinations__FR003()
    {
        var result = Import(Race(2));

        Assert.Empty(result.Errors);
        var race = Assert.Single(result.File!.Races);
        Assert.Equal(("elfo-gris", "Elfo gris", "Elfo", 12), (race.Slug, race.Name, race.Group, race.Points));
        var limits = Assert.Single(race.Limits);
        Assert.Equal((Ability.FUE, new ScoreLimits(3, 18), new ScoreLimits(3, 17)), (limits.Key, limits.Value.Male, limits.Value.Female));
        Assert.Equal([(Ability.CON, -1), (Ability.INT, 1)], race.Adjustments.Select(pair => (pair.Key, pair.Value)));
        Assert.Equal([new RaceClass("guerrero", 12), new RaceClass("mago", null)], race.Classes);
        Assert.Equal(["guerrero", "mago"], Assert.Single(race.Combinations));
        Assert.Equal([new BookRef("MJ", "25")], race.Books);
    }

    [Theory]
    [InlineData("7-19", 7, 19)]
    [InlineData("-12", null, 12)]
    [InlineData("7-", 7, null)]
    public void One_Range_Is_For_Both_Sexes_And_May_Lack_An_End__MJ23(string text, int? min, int? max)
    {
        var limits = Assert.Single(Assert.Single(Import(Race(2, strength: text)).File!.Races).Limits).Value;

        Assert.Equal(new AbilityLimits(new ScoreLimits(min, max), new ScoreLimits(min, max)), limits);
    }

    [Fact]
    public void All_Classes_And_No_Combination_Are_Words__MJ36()
    {
        var race = Assert.Single(Import(Race(2, "Humano", "Humano", strength: "", adjustments: "", classes: "Todas", combinations: "Ninguna")).File!.Races);

        Assert.Equal([new RaceClass("guerrero", null), new RaceClass("mago", null)], race.Classes);
        Assert.Empty(race.Combinations);
        Assert.Empty(race.Limits);
    }

    [Fact]
    public void A_Class_Keeps_Its_Requirements_And_An_Unread_Alignment_Is_Pending__FR003()
    {
        var result = CreationImporter.Import([], [Class(2, "Bárbaro", points: "7", die: "d12", requirements: "FUE 15, SAB hasta 16", alignments: "?")], [], []);

        var barbarian = Assert.Single(result.File!.Classes);
        Assert.Equal(("barbaro", ClassGroup.Warriors, 7, 12), (barbarian.Slug, barbarian.Group, barbarian.Points, barbarian.HitDie));
        Assert.Equal(new ScoreLimits(15, null), barbarian.Requirements[Ability.FUE]);
        Assert.Equal(new ScoreLimits(null, 16), barbarian.Requirements[Ability.SAB]);
        Assert.Null(barbarian.Alignments);
        Assert.Equal(["alignments"], barbarian.Pending);
    }

    [Theory]
    [InlineData("Elfo", "", 1, 0)]
    [InlineData("Todas", "Elfo", 0, 1)]
    [InlineData("Elfo gris", "", 1, 0)]
    public void A_Talent_Names_Races_Groups_Or_All_And_Free_Wins__MJ337(string races, string free, int buyers, int owners)
    {
        var talent = Assert.Single(Import(Race(2), Talent(2, races: races, free: free)).File!.Talents);

        Assert.Equal((10, buyers, owners), (talent.Cost, talent.Races.Count, talent.FreeFor.Count));
    }

    public static TheoryData<string, RawRow, RawRow?> BadRows => new()
    {
        { "PC", Race(2, points: "muchos"), null },
        { "FUE", Race(2, strength: "tres"), null },
        { "FUE", Race(2, strength: "18-3"), null },
        { "ajuste", Race(2, adjustments: "SUE +1"), null },
        { "ajuste", Race(2, adjustments: "CON -1, CON +1"), null },
        { "Hechicero", Race(2, classes: "Hechicero 3"), null },
        { "Hechicero", Race(2, combinations: "Guerrero/Hechicero"), null },
        { "libro", Race(2, book: "MJ"), null },
        { "coste", Race(2), Talent(2, cost: "-1") },
        { "Orco", Race(2), Talent(2, races: "Orco") },
        { "resumen", Race(2), Talent(2, summary: "") },
    };

    [Theory]
    [MemberData(nameof(BadRows))]
    public void A_Wrong_Cell_Stops_The_Import_With_Its_Row__FR003(string expected, RawRow race, RawRow? talent)
    {
        var result = Import(race, talent);

        Assert.Null(result.File);
        Assert.Contains(result.Errors, error => error.ToString().Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Repeated_Names_Are_An_Error__FR003()
    {
        var result = CreationImporter.Import([Race(2), Race(3)], Classes, [], []);

        Assert.Null(result.File);
        Assert.Contains(result.Errors, error => error.ToString().Contains("Elfo gris", StringComparison.Ordinal));
    }

    private static readonly RawRow[] SeveralRaces =
    [
        Race(2), Race(3, "Elfo oscuro (drow)"), Race(4, "Enano", "Enano"), Race(5, "Humano", "Humano", strength: "", adjustments: "", classes: "Todas", combinations: "Ninguna"),
    ];

    private static CreationImportResult ImportClass(string races, string requirements = "SAB 13") =>
        CreationImporter.Import(SeveralRaces, [.. Classes, Class(4, "Chamán", "Clérigos", requirements: requirements, book: "ZG 8", races: races)], [], []);

    [Theory]
    [InlineData("Cualquiera", "elfo-gris elfo-oscuro-drow enano humano")]
    [InlineData("Cualquiera, menos Elfo", "enano humano")]
    [InlineData("Elfo, menos Elfo oscuro (drow), Enano 12", "elfo-gris enano:12")]
    [InlineData("Cualquiera, Elfo oscuro (drow) 9", "elfo-gris elfo-oscuro-drow:9 enano humano")]
    [InlineData("Humano", "humano")]
    public void A_Class_May_Say_Which_Races_Admit_It_And_Their_Level__FR003(string races, string expected)
    {
        var result = ImportClass(races);

        Assert.Empty(result.Errors);
        Assert.Equal(expected, string.Join(' ', result.File!.Races
            .SelectMany(race => race.Classes.Where(item => item.Class == "chaman").Select(item => item.MaxLevel is { } level ? $"{race.Slug}:{level}" : race.Slug))));
    }

    [Theory]
    [InlineData("Orco")]
    [InlineData("Cualquiera, menos Orco")]
    public void A_Class_For_An_Unknown_Race_Stops_The_Import__FR003(string races)
    {
        var result = ImportClass(races);

        Assert.Null(result.File);
        Assert.Contains(result.Errors, error => error.ToString().Contains("Orco", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Class_Cannot_Be_In_Both_Sheets__FR003()
    {
        var result = CreationImporter.Import([Race(2)], [Classes[0], Class(3, "Mago", "Magos", races: "Elfo")], [], []);

        Assert.Contains(result.Errors, error => error.ToString().Contains("solo en un sitio", StringComparison.Ordinal));
    }

    [Fact]
    public void A_Requirement_May_Have_A_Fraction__SSG8()
    {
        var item = ImportClass("Humano", "INT 9, SAB 13/76").File!.Classes[^1];

        Assert.Equal([new ScoreLimits(9, null), new ScoreLimits(13, null, 76)], item.Requirements.Values);
        Assert.Null(ImportClass("Humano", "SAB hasta 8/50").File);
    }

    [Fact]
    public void A_Talent_May_Leave_Out_Some_Races__PFG9()
    {
        var result = CreationImporter.Import(SeveralRaces, Classes, [Talent(2, races: "Todas, menos Elfo")], []);

        Assert.Equal(["enano", "humano"], Assert.Single(result.File!.Talents).Races);
    }

    private string WriteWorkbook(bool withDoubts = true)
    {
        using var workbook = new XLWorkbook();
        Fill(workbook, CreationSheetNames.Races, "Raza|Grupo|PC|FUE|DES|CON|INT|SAB|CAR|ASP|Ajustes|Clases permitidas|Multiclase|Libro", "Humano|Humano|10||||||||||Ninguna|MJ 36".Replace("||||||||||", "|||||||||Todas|", StringComparison.Ordinal));
        Fill(workbook, CreationSheetNames.Classes, "Clase|Grupo|PC|Dado de golpe|Requisitos|Alineamientos|Libro|Razas permitidas", "Guerrero|Guerreros|10|d10|FUE 9|Cualquiera|MJ 42|", "Ninja|Ladrones|4|d6|DES 15|Legal malvado|GrG 20|Humano");
        Fill(workbook, CreationSheetNames.Talents, "Talento|Coste en PC|Razas|Gratis para|Resumen propio|Libro", "Aguante|5|Humano||Aguanta más.|MJ 337");
        if (withDoubts)
        {
            Fill(workbook, CreationSheetNames.Doubts, "Asunto|Fuente|Duda|Decisión provisional", "Honor inicial|MJ 22|¿Cómo se redondea?|Al más cercano.");
        }

        var path = Path.Combine(_directory, "hoja.xlsx");
        workbook.SaveAs(path);
        return path;
    }

    private static void Fill(XLWorkbook workbook, string name, params string[] lines)
    {
        var sheet = workbook.AddWorksheet(name);
        for (var row = 0; row < lines.Length; row++)
        {
            var cells = lines[row].Split('|');
            for (var column = 0; column < cells.Length; column++)
            {
                sheet.Cell(row + 1, column + 1).SetValue(cells[column]);
            }
        }
    }

    [Fact]
    public void The_Command_Writes_Only_Its_File_And_Its_Doubts__FR003()
    {
        var data = Path.Combine(_directory, "data");
        var doubts = Path.Combine(_directory, "dudas.md");

        var code = Cli.Run([Cli.CreationCommand, WriteWorkbook(), data, doubts], _output, _error);

        Assert.Equal((Cli.Success, string.Empty), (code, _error.ToString()));
        Assert.Equal(["creation.json"], Directory.GetFiles(data).Select(Path.GetFileName));
        Assert.Contains("- **Decisión provisional**: Al más cercano.", File.ReadAllText(doubts), StringComparison.Ordinal);
        Assert.Contains("Razas: 1", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Without_A_Sheet_Or_With_A_Missing_Tab_Nothing_Is_Written__FR003()
    {
        var data = Path.Combine(_directory, "data");

        Assert.Equal(Cli.UsageError, Cli.Run([Cli.CreationCommand, Path.Combine(_directory, "no.xlsx"), data], _output, _error));
        Assert.Equal(Cli.UsageError, Cli.Run([Cli.CreationCommand, WriteWorkbook(withDoubts: false), data, Path.Combine(_directory, "d.md")], _output, _error));
        Assert.False(Directory.Exists(data));
    }
}
