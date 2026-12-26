using HackMaster.Domain;

namespace HackMaster.DataImport;

/// <summary>Línea de comandos de la importación (contrato en specs/002-consulta-habilidades/contracts).</summary>
public static class Cli
{
    public const int Success = 0;
    public const int DataErrors = 1;
    public const int UsageError = 2;

    private const string DefaultDoubtsDocument = "docs/dudas.md";
    private const string DefaultSpellDoubtsDocument = "docs/dudas-conjuros.md";
    private const string DefaultCreationDoubtsDocument = "docs/dudas-personajes.md";

    /// <summary>Primer argumento que pide importar los conjuros (F009) en vez de las habilidades.</summary>
    public const string SpellsCommand = "conjuros";

    /// <summary>Primer argumento que pide importar razas, clases y talentos (F010).</summary>
    public const string CreationCommand = "personajes";

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length > 0 && args[0] == SpellsCommand)
        {
            return RunSpells(args, output, error);
        }

        if (args.Length > 0 && args[0] == CreationCommand)
        {
            return RunCreation(args, output, error);
        }

        if (args.Length is < 2 or > 3)
        {
            error.WriteLine("Uso: DataImport <hoja.xlsx> <carpeta-datos> [<archivo-dudas>]");
            error.WriteLine("Ejemplo (PowerShell): dotnet run --project tools/DataImport -- \"$env:HACKMASTER_EXCEL\" data/");
            return UsageError;
        }

        var workbookPath = args[0];
        var dataDirectory = args[1];
        var doubtsDocument = args.Length == 3 ? args[2] : DefaultDoubtsDocument;

        if (!File.Exists(workbookPath))
        {
            error.WriteLine($"No se encuentra la hoja de cálculo: {workbookPath}");
            error.WriteLine("Indica su ruta como primer argumento; lo habitual es guardarla en la variable de entorno HACKMASTER_EXCEL.");
            return UsageError;
        }

        WorkbookReadResult read;
        try
        {
            // FileShare.ReadWrite permite importar con la hoja abierta en Excel.
            using var stream = new FileStream(workbookPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            read = WorkbookReader.Read(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or FormatException)
        {
            error.WriteLine($"No se puede leer la hoja de cálculo: {exception.Message}");
            return UsageError;
        }

        if (read.Workbook is null)
        {
            error.WriteLine($"La hoja no tiene la estructura esperada: {Count(read.Errors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
            WriteMessages(error, read.Errors);
            return UsageError;
        }

        var result = Importer.Import(read.Workbook);
        if (result.Model is null)
        {
            error.WriteLine($"La importación ha fallado: {Count(result.Errors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
            WriteMessages(error, result.Errors);
            return DataErrors;
        }

        DataWriter.Write(result.Model, dataDirectory, doubtsDocument);

        var model = result.Model;
        output.WriteLine("Importación correcta.");
        output.WriteLine($"  Habilidades: {model.Skills.Count}");
        output.WriteLine($"  Conjuntos de habilidades: {model.Suites.Count(suite => suite.Kind == SuiteKind.Custom)}");
        output.WriteLine($"  Conjuntos oficiales: {model.Suites.Count(suite => suite.Kind == SuiteKind.Official)}");
        output.WriteLine($"  Estilos de combate: {model.Styles.Count}");
        output.WriteLine(
            $"  Dudas: {model.Doubts.Count(doubt => doubt.Origin == DoubtOrigin.Sheet)} de la hoja, " +
            $"{model.Doubts.Count(doubt => doubt.Origin == DoubtOrigin.Import)} detectadas");

        if (result.Warnings.Count == 0)
        {
            output.WriteLine("Sin avisos.");
        }
        else
        {
            output.WriteLine($"Avisos ({result.Warnings.Count}):");
            WriteMessages(output, result.Warnings);
        }

        return Success;
    }

    /// <summary>
    /// <c>DataImport conjuros &lt;Hackconjuros.xlsx&gt; &lt;carpeta-datos&gt;</c>: escribe solo
    /// <c>spells.json</c>; los demás archivos de datos no se tocan.
    /// </summary>
    private static int RunSpells(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length is < 3 or > 4)
        {
            error.WriteLine("Uso: DataImport conjuros <Hackconjuros.xlsx> <carpeta-datos> [<archivo-dudas>]");
            error.WriteLine("Ejemplo (PowerShell): dotnet run --project tools/DataImport -- conjuros \"$env:HACKMASTER_SPELLS_EXCEL\" data/");
            return UsageError;
        }

        var doubtsDocument = args.Length == 4 ? args[3] : DefaultSpellDoubtsDocument;
        if (doubtsDocument.Trim().Length == 0 || Directory.Exists(doubtsDocument))
        {
            error.WriteLine($"El listado de dudas no puede escribirse en «{doubtsDocument}»: está vacío o es una carpeta.");
            return UsageError;
        }

        var workbookPath = args[1];
        if (!File.Exists(workbookPath))
        {
            error.WriteLine($"No se encuentra la hoja de conjuros: {workbookPath}");
            error.WriteLine("Lo habitual es guardar su ruta en la variable de entorno HACKMASTER_SPELLS_EXCEL.");
            return UsageError;
        }

        (IReadOnlyList<RawRow>? Spells, IReadOnlyList<RawRow>? Rules, IReadOnlyList<RawRow> Doubts, IReadOnlyList<ImportMessage> Errors) read;
        try
        {
            using var stream = new FileStream(workbookPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            read = SpellImporter.Read(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or FormatException)
        {
            error.WriteLine($"No se puede leer la hoja de conjuros: {exception.Message}");
            return UsageError;
        }

        if (read.Spells is null || read.Rules is null)
        {
            error.WriteLine($"La hoja de conjuros no tiene la estructura esperada: {Count(read.Errors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
            WriteMessages(error, read.Errors);
            return UsageError;
        }

        var result = SpellImporter.Import(read.Spells, read.Rules, read.Doubts);
        if (result.File is null)
        {
            error.WriteLine($"La importación de conjuros ha fallado: {Count(result.Errors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
            WriteMessages(error, result.Errors);
            return DataErrors;
        }

        try
        {
            SpellImporter.Write(result.File, args[2], doubtsDocument);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"No se pudieron escribir los datos de conjuros: {exception.Message}");
            return UsageError;
        }

        output.WriteLine("Importación de conjuros correcta.");
        output.WriteLine($"  Conjuros: {result.File.Spells.Count}");
        output.WriteLine($"  Descripciones del documento: {result.File.Spells.Count(spell => spell.Description is not null)}");
        output.WriteLine($"  Reglas del Grimorio: {result.File.Rules.Count}");
        output.WriteLine($"  Dudas: {result.File.Doubts?.Count ?? 0}");
        if (result.Warnings.Count > 0)
        {
            output.WriteLine($"Avisos ({result.Warnings.Count}):");
            WriteMessages(output, result.Warnings);
        }

        return Success;
    }

    /// <summary>
    /// <c>DataImport personajes &lt;Hackpersonajes.xlsx&gt; &lt;carpeta-datos&gt;</c>: escribe solo
    /// <c>creation.json</c> y su listado de dudas.
    /// </summary>
    private static int RunCreation(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length is < 3 or > 4)
        {
            error.WriteLine("Uso: DataImport personajes <Hackpersonajes.xlsx> <carpeta-datos> [<archivo-dudas>]");
            error.WriteLine("Ejemplo (PowerShell): dotnet run --project tools/DataImport -- personajes \"$env:HACKMASTER_CHARACTERS_EXCEL\" data/");
            return UsageError;
        }

        if (!File.Exists(args[1]))
        {
            error.WriteLine($"No se encuentra la hoja de personajes: {args[1]}");
            error.WriteLine("Lo habitual es guardar su ruta en la variable de entorno HACKMASTER_CHARACTERS_EXCEL.");
            return UsageError;
        }

        try
        {
            using var stream = new FileStream(args[1], FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var (rows, readErrors) = CreationImporter.Read(stream);
            if (rows is null)
            {
                error.WriteLine($"La hoja de personajes no tiene la estructura esperada: {Count(readErrors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
                WriteMessages(error, readErrors);
                return UsageError;
            }

            var result = CreationImporter.Import(rows.Races, rows.Classes, rows.Talents, rows.Doubts);
            if (result.File is null)
            {
                error.WriteLine($"La importación de personajes ha fallado: {Count(result.Errors.Count, "error", "errores")}. No se ha modificado ningún archivo.");
                WriteMessages(error, result.Errors);
                return DataErrors;
            }

            CreationImporter.Write(result.File, args[2], args.Length == 4 ? args[3] : DefaultCreationDoubtsDocument);
            output.WriteLine("Importación de personajes correcta.");
            output.WriteLine($"  Razas: {result.File.Races.Count}");
            output.WriteLine($"  Clases: {result.File.Classes.Count}");
            output.WriteLine($"  Talentos: {result.File.Talents.Count}");
            output.WriteLine($"  Dudas: {result.File.Doubts.Count}");
            return Success;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or FormatException)
        {
            error.WriteLine($"No se puede leer la hoja de personajes o escribir sus datos: {exception.Message}");
            return UsageError;
        }
    }

    private static void WriteMessages(TextWriter writer, IEnumerable<ImportMessage> messages)
    {
        foreach (var message in messages)
        {
            writer.WriteLine($"  {message}");
        }
    }

    private static string Count(int count, string singular, string plural) => count == 1 ? $"1 {singular}" : $"{count} {plural}";
}
