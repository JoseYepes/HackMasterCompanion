using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using HackMaster.Domain;

namespace HackMaster.DataImport;

/// <summary>Pestañas de la hoja de creación de personajes (<c>Hackpersonajes.xlsx</c>, F010).</summary>
public static class CreationSheetNames
{
    public const string Races = "Razas";
    public const string Classes = "Clases";
    public const string Talents = "Talentos";
    public const string Doubts = "Dudas";
}

/// <summary>Filas de la hoja de creación.</summary>
public sealed record CreationRows(IReadOnlyList<RawRow> Races, IReadOnlyList<RawRow> Classes, IReadOnlyList<RawRow> Talents, IReadOnlyList<RawRow> Doubts);

/// <summary>Resultado de importar los datos de creación: el archivo, o los errores.</summary>
public sealed record CreationImportResult(CreationFile? File, IReadOnlyList<ImportMessage> Errors);

/// <summary>Importa razas, clases y talentos para crear personajes (F010, FR-003 y FR-006).</summary>
public static partial class CreationImporter
{
    public const string CreationFileName = "creation.json";

    private const string PendingMark = "?";
    private const string AllMark = "todas";
    private const string AnyMark = "cualquiera";
    private const string NoneMark = "ninguna";
    private const string ExceptMark = "menos ";

    private static readonly (string Column, Ability Ability)[] LimitColumns =
    [
        ("D", Ability.FUE), ("E", Ability.DES), ("F", Ability.CON), ("G", Ability.INT), ("H", Ability.SAB), ("I", Ability.CAR), ("J", Ability.ASP),
    ];

    private static readonly WorkbookReader.ExpectedColumn[] RaceColumns =
    [
        new("A", "raza", "Raza"),
        new("B", "grupo", "Grupo"),
        new("C", "pc", "PC"),
        .. LimitColumns.Select(limit => new WorkbookReader.ExpectedColumn(limit.Column, limit.Ability.ToString().ToLowerInvariant(), limit.Ability.ToString())),
        new("K", "ajustes", "Ajustes"),
        new("L", "clases", "Clases permitidas y nivel máximo"),
        new("M", "multiclase", "Multiclase"),
        new("N", "libro", "Libro"),
    ];

    private static readonly WorkbookReader.ExpectedColumn[] ClassColumns =
    [
        new("A", "clase", "Clase"),
        new("B", "grupo", "Grupo"),
        new("C", "pc", "PC"),
        new("D", "dado", "Dado de golpe"),
        new("E", "requisitos", "Requisitos"),
        new("F", "alineamientos", "Alineamientos"),
        new("G", "libro", "Libro"),
        new("H", "razas", "Razas permitidas"),
    ];

    private static readonly WorkbookReader.ExpectedColumn[] TalentColumns =
    [
        new("A", "talento", "Talento"),
        new("B", "coste", "Coste en PC"),
        new("C", "razas", "Razas que lo pueden comprar"),
        new("D", "gratis", "Gratis para"),
        new("E", "resumen", "Resumen propio"),
        new("F", "libro", "Libro"),
    ];

    private static readonly WorkbookReader.ExpectedColumn[] DoubtColumns =
    [
        new("A", "asunto", "Asunto"),
        new("B", "fuente", "Fuente"),
        new("C", "duda", "Duda"),
        new("D", "decision", "Decisión provisional"),
    ];

    /// <summary>Lee las cuatro pestañas; nulo con los errores si falta alguna o una columna.</summary>
    public static (CreationRows? Rows, IReadOnlyList<ImportMessage> Errors) Read(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var errors = new List<ImportMessage>();
        IReadOnlyList<RawRow>? Sheet(string name, WorkbookReader.ExpectedColumn[] columns) =>
            WorkbookReader.WithoutHeader(WorkbookReader.ReadSheet(workbook, name, columns.Length, errors), name, columns, errors);

        var races = Sheet(CreationSheetNames.Races, RaceColumns);
        var classes = Sheet(CreationSheetNames.Classes, ClassColumns);
        var talents = Sheet(CreationSheetNames.Talents, TalentColumns);
        var doubts = Sheet(CreationSheetNames.Doubts, DoubtColumns);
        return errors.Count > 0 ? (null, errors) : (new CreationRows(races!, classes!, talents!, doubts!), errors);
    }

    public static CreationImportResult Import(
        IReadOnlyList<RawRow> raceRows, IReadOnlyList<RawRow> classRows, IReadOnlyList<RawRow> talentRows, IReadOnlyList<RawRow> doubtRows)
    {
        var errors = new List<ImportMessage>();
        var classes = classRows.Select(row => ReadClass(new RowReader(CreationSheetNames.Classes, row, errors))).ToList();
        var inRaceSheet = classRows.Zip(classes).Where(pair => pair.First["H"].Length == 0).Select(pair => pair.Second.Slug).ToHashSet(StringComparer.Ordinal);
        var races = raceRows.Select(row => ReadRace(new RowReader(CreationSheetNames.Races, row, errors), classes, inRaceSheet)).ToList();
        races = AddClassesByRace(classRows, classes, races, errors);
        var talents = talentRows.Select(row => ReadTalent(new RowReader(CreationSheetNames.Talents, row, errors), races)).ToList();
        var doubts = doubtRows.Select(row => ReadDoubt(new RowReader(CreationSheetNames.Doubts, row, errors))).ToList();

        FindRepeated(CreationSheetNames.Classes, classes.Select(item => item.Name), errors);
        FindRepeated(CreationSheetNames.Races, races.Select(item => item.Name), errors);
        FindRepeated(CreationSheetNames.Talents, talents.Select(item => item.Name), errors);

        return errors.Count > 0
            ? new CreationImportResult(null, errors)
            : new CreationImportResult(new CreationFile(GameDataJson.CurrentSchemaVersion, races, classes, talents, doubts), errors);
    }

    /// <summary>
    /// Las clases de los libros de clase dicen ellas mismas qué razas las admiten (columna H de «Clases»); las
    /// del manual, que la tienen vacía, vienen en la pestaña de las razas, como en la tabla 2C.
    /// </summary>
    private static List<Race> AddClassesByRace(IReadOnlyList<RawRow> classRows, List<CharacterClass> classes, List<Race> races, List<ImportMessage> errors)
    {
        var added = races.ToDictionary<Race, Race, List<RaceClass>>(race => race, _ => [], ReferenceEqualityComparer.Instance);
        foreach (var (raw, item) in classRows.Zip(classes).Where(pair => pair.First["H"].Length > 0))
        {
            var row = new RowReader(CreationSheetNames.Classes, raw, errors);
            foreach (var (race, level) in SelectRaces(row, "H", races, withLevels: true))
            {
                if (race.Classes.Any(allowed => allowed.Class == item.Slug))
                {
                    row.Fail($"la raza «{race.Name}» ya la tiene en la pestaña «{CreationSheetNames.Races}»; déjala solo en un sitio.");
                }

                added[race].Add(new RaceClass(item.Slug, level));
            }
        }

        return [.. races.Select(race => race with { Classes = [.. race.Classes, .. added[race]] })];
    }

    /// <summary>
    /// Razas de una celda, en orden: «Todas» o «Cualquiera», un grupo o una raza, «menos …» para quitar y, si
    /// <paramref name="withLevels"/>, un nivel máximo detrás del nombre. Lo último que se dice de una raza es lo que vale.
    /// </summary>
    private static List<(Race Race, int? Level)> SelectRaces(RowReader row, string column, IReadOnlyList<Race> races, bool withLevels)
    {
        var levels = new Dictionary<Race, int?>(ReferenceEqualityComparer.Instance);
        foreach (var part in Split(row[column], ','))
        {
            if (TextNormalizer.Normalize(part) is AllMark or AnyMark)
            {
                foreach (var race in races)
                {
                    levels[race] = null;
                }

                continue;
            }

            var isExcluded = part.StartsWith(ExceptMark, StringComparison.OrdinalIgnoreCase);
            var match = withLevels && !isExcluded ? ClassLevelPattern().Match(part) : null;
            var name = isExcluded ? part[ExceptMark.Length..] : match?.Groups[1].Value ?? part;
            int? level = match is { } found && found.Groups[2].Success ? Number(found.Groups[2]) : null;

            // El nombre exacto de una raza manda sobre el del grupo: «Gnomo» es las dos cosas, y como
            // las subrazas tienen los talentos de la principal (MJ p. 337), ahí cuenta el grupo.
            var slug = TextNormalizer.ToSlug(name);
            var matches = races.Where(race => TextNormalizer.ToSlug(race.Group) == slug).DefaultIfEmpty(races.FirstOrDefault(race => race.Slug == slug)).OfType<Race>().ToList();
            if (matches.Count == 0)
            {
                row.Fail($"la raza «{name}» no está en la pestaña «{CreationSheetNames.Races}».");
            }

            foreach (var race in matches)
            {
                if (isExcluded)
                {
                    levels.Remove(race);
                }
                else
                {
                    levels[race] = level;
                }
            }
        }

        return [.. races.Where(levels.ContainsKey).Select(race => (race, levels[race]))];
    }

    private static void FindRepeated(string sheet, IEnumerable<string> names, List<ImportMessage> errors) =>
        errors.AddRange(names
            .Where(name => name.Length > 0)
            .GroupBy(TextNormalizer.ToSlug)
            .Where(group => group.Count() > 1)
            .Select(group => new ImportMessage(sheet, [], group.First(), "el nombre está repetido.")));

    private static CharacterClass ReadClass(RowReader row)
    {
        var name = row.Name();
        ClassGroup? group = TextNormalizer.Normalize(row["B"]) switch
        {
            "guerreros" => ClassGroup.Warriors,
            "magos" => ClassGroup.Mages,
            "clerigos" => ClassGroup.Clerics,
            "ladrones" => ClassGroup.Thieves,
            _ => null,
        };
        if (group is null)
        {
            row.Fail($"el grupo «{row["B"]}» no es Guerreros, Magos, Clérigos ni Ladrones.");
        }

        var die = DiePattern().Match(row["D"]);
        if (!die.Success)
        {
            row.Fail($"el dado de golpe «{row["D"]}» no tiene la forma «d10».");
        }

        var requirements = new SortedDictionary<Ability, ScoreLimits>();
        foreach (var part in Split(row["E"], ','))
        {
            var match = RequirementPattern().Match(part);
            if (!match.Success || !TryAbility(match.Groups[1].Value, out var ability)
                || !requirements.TryAdd(ability, match.Groups[2].Success ? new ScoreLimits(null, Number(match.Groups[3])) : new ScoreLimits(Number(match.Groups[3]), null, match.Groups[4].Success ? Number(match.Groups[4]) : null))
                || (match.Groups[2].Success && match.Groups[4].Success))
            {
                row.Fail($"el requisito «{part}» no tiene la forma «FUE 9», «SAB 13/76» o «SAB hasta 16», o está repetido.");
            }
        }

        var pending = row["F"] == PendingMark;
        if (row["F"].Length == 0)
        {
            row.Fail("faltan los alineamientos; escribe «?» si no se conocen.");
        }

        return new CharacterClass
        {
            Slug = TextNormalizer.ToSlug(name),
            Name = name,
            Group = group ?? default,
            Points = row.Points("C", "los PC"),
            HitDie = die.Success ? Number(die.Groups[1]) : 0,
            Requirements = requirements,
            Alignments = pending ? null : row["F"],
            Books = row.Books("G"),
            Pending = pending ? ["alignments"] : [],
        };
    }

    private static Race ReadRace(RowReader row, IReadOnlyList<CharacterClass> classes, HashSet<string> inRaceSheet)
    {
        var name = row.Name();
        if (row["B"].Length == 0)
        {
            row.Fail("falta el grupo.");
        }

        var limits = new SortedDictionary<Ability, AbilityLimits>();
        foreach (var (column, ability) in LimitColumns)
        {
            if (row[column].Length == 0)
            {
                continue;
            }

            var parts = row[column].Split('/', StringSplitOptions.TrimEntries).Select(ReadLimits).ToList();
            if (parts.Count > 2 || parts.Any(part => part is null))
            {
                row.Fail($"los límites de {ability} «{row[column]}» no tienen la forma «3-18» o «3-18 / 3-17».");
                continue;
            }

            limits[ability] = new AbilityLimits(parts[0]!, parts[^1]!);
        }

        var adjustments = new SortedDictionary<Ability, int>();
        foreach (var part in Split(row["K"], ','))
        {
            var match = AdjustmentPattern().Match(part);
            if (!match.Success || !TryAbility(match.Groups[1].Value, out var ability)
                || !adjustments.TryAdd(ability, int.Parse(match.Groups[2].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)))
            {
                row.Fail($"el ajuste «{part}» no tiene la forma «DES +1», o está repetido.");
            }
        }

        string? ClassSlug(string className)
        {
            var slug = TextNormalizer.ToSlug(className);
            if (classes.Any(item => item.Slug == slug))
            {
                return slug;
            }

            row.Fail($"la clase «{className}» no está en la pestaña «{CreationSheetNames.Classes}».");
            return null;
        }

        List<RaceClass> allowed = [];
        if (TextNormalizer.Normalize(row["L"]) == AllMark)
        {
            allowed = [.. classes.Where(item => inRaceSheet.Contains(item.Slug)).Select(item => new RaceClass(item.Slug, null))];
        }
        else
        {
            foreach (var part in Split(row["L"], ','))
            {
                var match = ClassLevelPattern().Match(part);
                if (ClassSlug(match.Groups[1].Value) is { } slug)
                {
                    allowed.Add(new RaceClass(slug, match.Groups[2].Success ? Number(match.Groups[2]) : null));
                }
            }

            if (allowed.Count == 0)
            {
                row.Fail("faltan las clases permitidas.");
            }
        }

        var combinations = TextNormalizer.Normalize(row["M"]) == NoneMark
            ? []
            : Split(row["M"], ',').Select(part => (IReadOnlyList<string>)[.. Split(part, '/').Select(ClassSlug).OfType<string>()]).ToList();

        return new Race
        {
            Slug = TextNormalizer.ToSlug(name),
            Name = name,
            Group = row["B"],
            Points = row.Points("C", "los PC"),
            Limits = limits,
            Adjustments = adjustments,
            Classes = allowed,
            Combinations = combinations,
            Books = row.Books("N"),
        };
    }

    private static Talent ReadTalent(RowReader row, IReadOnlyList<Race> races)
    {
        var name = row.Name();
        List<string> Races(string column) => [.. SelectRaces(row, column, races, withLevels: false).Select(item => item.Race.Slug)];

        var free = Races("D");
        var buyers = Races("C").Except(free).ToList();
        if (row["C"].Length == 0 && row["D"].Length == 0)
        {
            row.Fail("no dice qué razas lo pueden tener.");
        }

        if (row["E"].Length == 0)
        {
            row.Fail("falta el resumen propio.");
        }

        return new Talent
        {
            Slug = TextNormalizer.ToSlug(name),
            Name = name,
            Cost = row.Points("B", "el coste"),
            Races = buyers,
            FreeFor = free,
            Summary = row["E"],
            Books = row.Books("F"),
        };
    }

    private static CreationDoubt ReadDoubt(RowReader row)
    {
        var subject = row.Name();
        if (row["C"].Length == 0)
        {
            row.Fail("falta el texto de la duda.");
        }

        return new CreationDoubt(subject, row["B"].Length == 0 ? null : row["B"], row["C"], row["D"].Length == 0 ? null : row["D"]);
    }

    private static ScoreLimits? ReadLimits(string text)
    {
        var match = LimitsPattern().Match(text);
        if (!match.Success)
        {
            return null;
        }

        int? min = match.Groups[1].Length == 0 ? null : Number(match.Groups[1]);
        int? max = match.Groups[2].Length == 0 ? null : Number(match.Groups[2]);
        return (min is null && max is null) || min > max ? null : new ScoreLimits(min, max);
    }

    private static string[] Split(string text, char separator) => text.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static int Number(Group group) => int.Parse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture);

    private static bool TryAbility(string text, out Ability ability) => Enum.TryParse(text, out ability) && Enum.IsDefined(ability);

    /// <summary>Escribe <c>creation.json</c> y el listado de dudas, en UTF-8 sin BOM y con LF.</summary>
    public static void Write(CreationFile file, string dataDirectory, string doubtsDocument)
    {
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var json = JsonSerializer.Serialize(file, GameDataJson.Options) + "\n";
        var document = RenderDoubts(file.Doubts);
        Directory.CreateDirectory(dataDirectory);
        if (Path.GetDirectoryName(Path.GetFullPath(doubtsDocument)) is { } folder)
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(Path.Combine(dataDirectory, CreationFileName), json, encoding);
        File.WriteAllText(doubtsDocument, document, encoding);
    }

    private static string RenderDoubts(IReadOnlyList<CreationDoubt> doubts)
    {
        var text = new StringBuilder();
        text.Append("# Dudas de la creación de personajes\n\n");
        text.Append("> Archivo generado por `tools/DataImport personajes` a partir de la pestaña \"Dudas\" de la hoja de\n");
        text.Append("> personajes. No lo edites a mano: cambia la hoja y vuelve a importar.\n");
        foreach (var doubt in doubts)
        {
            text.Append($"\n## {doubt.Subject}\n\n");
            if (doubt.Source is not null)
            {
                text.Append($"- **Fuente**: {doubt.Source}\n");
            }

            text.Append($"- **Duda**: {doubt.Question}\n");
            if (doubt.Provisional is not null)
            {
                text.Append($"- **Decisión provisional**: {doubt.Provisional}\n");
            }
        }

        return text.ToString();
    }

    /// <summary>Una fila con su lista de errores: cada fallo dice la pestaña, la fila y el nombre.</summary>
    private sealed class RowReader(string sheet, RawRow row, List<ImportMessage> errors)
    {
        public string this[string column] => row[column];

        public void Fail(string problem) => errors.Add(new ImportMessage(sheet, row.RowNumber, row["A"].Length == 0 ? null : row["A"], problem));

        public string Name()
        {
            if (TextNormalizer.ToSlug(row["A"]).Length == 0)
            {
                Fail("falta el nombre.");
            }

            return row["A"];
        }

        public int Points(string column, string field)
        {
            if (int.TryParse(row[column], NumberStyles.None, CultureInfo.InvariantCulture, out var points))
            {
                return points;
            }

            Fail($"{field} «{row[column]}» no es un número.");
            return 0;
        }

        public IReadOnlyList<BookRef> Books(string column)
        {
            var books = Split(row[column], ';').Select(part => BookPattern().Match(part)).ToList();
            if (books.Count == 0 || books.Any(match => !match.Success))
            {
                Fail($"el libro «{row[column]}» no tiene la forma «MJ 25».");
                return [];
            }

            return [.. books.Select(match => new BookRef(match.Groups[1].Value, match.Groups[2].Value))];
        }
    }

    [GeneratedRegex(@"^(\S+)\s+(\S.*)$")]
    private static partial Regex BookPattern();

    [GeneratedRegex(@"^d(\d{1,2})$")]
    private static partial Regex DiePattern();

    [GeneratedRegex(@"^([A-Z]{3}) (hasta )?(\d{1,2})(?:/(\d{2}))?$")]
    private static partial Regex RequirementPattern();

    [GeneratedRegex(@"^([A-Z]{3}) ([+-]\d{1,2})$")]
    private static partial Regex AdjustmentPattern();

    [GeneratedRegex(@"^(\d{0,2})-(\d{0,2})$")]
    private static partial Regex LimitsPattern();

    [GeneratedRegex(@"^(.*?)(?: (\d{1,2}))?$")]
    private static partial Regex ClassLevelPattern();
}
