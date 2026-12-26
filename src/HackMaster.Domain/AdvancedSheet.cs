using System.Text.Json.Serialization;

namespace HackMaster.Domain;

/// <summary>
/// Apartados avanzados de una ficha (F020): textos tal como los escribe el jugador, sin aplicar reglas.
/// Qué campos hay y cómo se llaman lo dice <see cref="SheetLayout"/>; las claves que esta aplicación no
/// conoce se conservan.
/// </summary>
public sealed record AdvancedSheet
{
    private static readonly IReadOnlyList<IReadOnlyDictionary<string, string>> NoRows = [];

    public static AdvancedSheet Empty { get; } = new();

    /// <summary>Campo → texto; en las tablas, <c>tabla.fila.columna</c>.</summary>
    public IReadOnlyDictionary<string, string> Fields { get; init; } = new Dictionary<string, string>();

    /// <summary>Lista → filas en su orden; cada fila, columna → texto.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> Lists { get; init; } =
        new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>();

    /// <summary>Si no falta nada por dentro (un archivo estropeado puede traer nulos).</summary>
    [JsonIgnore]
    public bool IsComplete =>
        Fields is not null && Fields.Values.All(value => value is not null)
        && Lists is not null && Lists.Values.All(rows => rows is not null && rows.All(row => row is not null && row.Values.All(value => value is not null)));

    public string? Get(string key) => Fields.GetValueOrDefault(key);

    public IReadOnlyList<IReadOnlyDictionary<string, string>> Rows(string list) => Lists.GetValueOrDefault(list) ?? NoRows;

    public AdvancedSheet With(string key, string? value)
    {
        var fields = new Dictionary<string, string>(Fields);
        if (value is null)
        {
            fields.Remove(key);
        }
        else
        {
            fields[key] = value;
        }

        return this with { Fields = fields };
    }

    public AdvancedSheet WithRows(string list, IReadOnlyList<IReadOnlyDictionary<string, string>> rows) =>
        this with { Lists = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>(Lists) { [list] = rows } };

    /// <summary>Lo que se guarda: sin textos en blanco, filas enteras en blanco ni listas vacías; nulo si no queda nada.</summary>
    public AdvancedSheet? Clean()
    {
        var fields = Written(Fields);
        var lists = Lists
            .Select(list => (list.Key, Rows: (IReadOnlyList<IReadOnlyDictionary<string, string>>)[.. list.Value.Select(Written).Where(row => row.Count > 0)]))
            .Where(list => list.Rows.Count > 0)
            .ToDictionary(list => list.Key, list => list.Rows);
        return fields.Count == 0 && lists.Count == 0 ? null : new() { Fields = fields, Lists = lists };
    }

    /// <summary>Compara el contenido (la igualdad del registro compararía los diccionarios como objetos).</summary>
    public bool Equals(AdvancedSheet? other) =>
        other is not null && Same(Fields, other.Fields) && Lists.Count == other.Lists.Count
        && Lists.All(list => other.Lists.TryGetValue(list.Key, out var rows) && rows.Count == list.Value.Count && list.Value.Zip(rows).All(pair => Same(pair.First, pair.Second)));

    public override int GetHashCode()
    {
        // Sumar no depende del orden de los diccionarios, que no cuenta para la igualdad.
        var hash = 0;
        foreach (var (key, value) in Fields)
        {
            hash = unchecked(hash + HashCode.Combine(key, value));
        }

        foreach (var (key, rows) in Lists)
        {
            hash = unchecked(hash + HashCode.Combine(key, rows.Count));
        }

        return hash;
    }

    private static Dictionary<string, string> Written(IReadOnlyDictionary<string, string> texts) =>
        texts.Where(text => !string.IsNullOrWhiteSpace(text.Value)).ToDictionary(text => text.Key, text => text.Value);

    private static bool Same(IReadOnlyDictionary<string, string> one, IReadOnlyDictionary<string, string> other) =>
        one.Count == other.Count && one.All(text => other.TryGetValue(text.Key, out var value) && value == text.Value);
}
