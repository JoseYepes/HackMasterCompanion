using System.Text.Json;
using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>
/// Reglas para crear personajes con <c>data/creation.json</c> incrustado (F010). Se lee al abrir la página, no al
/// arrancar; si el archivo falta o está dañado, <see cref="LoadError"/> lo explica y el resto funciona (constitución V).
/// </summary>
public sealed class CreationGameData
{
    private const string ResourceName = "HackMaster.Data.creation.json";

    public CreationGameData(CreationRules rules) => Rules = rules;

    private CreationGameData(string error) => LoadError = error;

    public CreationRules? Rules { get; }

    public string? LoadError { get; }

    public static CreationGameData LoadEmbedded(IReadOnlyList<Skill> skills)
    {
        using var stream = typeof(CreationGameData).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return new CreationGameData("Faltan los datos de razas y clases.");
        }

        using var reader = new StreamReader(stream);
        return FromJson(reader.ReadToEnd(), skills);
    }

    public static CreationGameData FromJson(string json, IReadOnlyList<Skill> skills)
    {
        try
        {
            var file = JsonSerializer.Deserialize<CreationFile>(json, GameDataJson.Options);
            return file switch
            {
                { SchemaVersion: not GameDataJson.CurrentSchemaVersion } => new CreationGameData($"Los datos de razas y clases son de la versión {file.SchemaVersion}; la aplicación entiende la {GameDataJson.CurrentSchemaVersion}."),
                { Races.Count: > 0, Classes.Count: > 0, Talents: not null } => new CreationGameData(new CreationRules(file, skills)),
                _ => new CreationGameData("Los datos de razas y clases están incompletos."),
            };
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            return new CreationGameData($"Los datos de razas y clases están dañados: {exception.Message}");
        }
    }
}
