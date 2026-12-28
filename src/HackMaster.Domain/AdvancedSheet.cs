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
            .Select(list => (list.Key, Rows: (IReadOnlyList<IReadOnlyDictionary<string, string>>)[.. list.Value.Select(Written).Where(HasText)]))
            .Where(list => list.Rows.Count > 0)
            .ToDictionary(list => list.Key, list => list.Rows);
        return fields.Count == 0 && lists.Count == 0 ? null : new() { Fields = fields, Lists = lists };
    }

    /// <summary>Compara el contenido (la igualdad del registro compararía los diccionarios como objetos).</summary>
    public bool Equals(AdvancedSheet? other) =>
        other is not null && Same(Fields, other.Fields) && Lists.Count == other.Lists.Count
        && Lists.All(list => other.Lists.TryGetValue(list.Key, out var rows) && SameRows(list.Value, rows));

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

    /// <summary>
    /// Lo que se guarda cuando otra ficha abierta ha guardado antes (F032): cada cosa cambiada en <paramref name="mine"/>
    /// respecto a <paramref name="opened"/> sale de ella, y lo demás, de la guardada. Nulo si no queda nada.
    /// </summary>
    public static AdvancedSheet? Merge(AdvancedSheet? mine, AdvancedSheet? opened, AdvancedSheet? saved)
    {
        var (own, old, other) = (mine?.Clean() ?? Empty, opened?.Clean() ?? Empty, saved?.Clean() ?? Empty);
        return new AdvancedSheet
        {
            Fields = MergeTexts(own.Fields, old.Fields, other.Fields),
            Lists = own.Lists.Keys.Union(other.Lists.Keys).ToDictionary(list => list, list => MergeRows(own.Rows(list), old.Rows(list), other.Rows(list))),
        }.Clean();
    }

    /// <summary>
    /// Verdadero si solo lleva lo que también se escribe en la ficha normal: no dice que este dispositivo conozca el resto
    /// de los apartados avanzados.
    /// </summary>
    [JsonIgnore]
    public bool HasOnlyBasicPart => Fields.Keys.All(SheetLayout.TemporaryKeys.Contains) && Lists.Keys.All(SheetLayout.WeightLists.Contains);

    /// <summary>Esta ficha con lo que tenga la otra y aquí falte.</summary>
    public AdvancedSheet CompletedWith(AdvancedSheet other) => Merge(this, null, other) ?? Empty;

    private static Dictionary<string, string> MergeTexts(IReadOnlyDictionary<string, string> mine, IReadOnlyDictionary<string, string> opened, IReadOnlyDictionary<string, string> saved)
    {
        var merged = new Dictionary<string, string>();
        foreach (var key in mine.Keys.Union(saved.Keys))
        {
            if ((mine.GetValueOrDefault(key) == opened.GetValueOrDefault(key) ? saved : mine).TryGetValue(key, out var value))
            {
                merged[key] = value;
            }
        }

        return merged;
    }

    /// <summary>
    /// Si las dos partes cambiaron la lista: casilla a casilla mientras las filas de antes sigan siendo las mismas; si no,
    /// las de aquí y las que la otra haya añadido o cambiado. Puede repetir una fila, pero no perderla; la misma fila añadida en las dos partes cuenta una vez.
    /// </summary>
    private static IReadOnlyList<IReadOnlyDictionary<string, string>> MergeRows(
        IReadOnlyList<IReadOnlyDictionary<string, string>> mine, IReadOnlyList<IReadOnlyDictionary<string, string>> opened, IReadOnlyList<IReadOnlyDictionary<string, string>> saved)
    {
        if (SameRows(mine, opened))
        {
            return saved;
        }

        if (SameRows(saved, opened))
        {
            return mine;
        }

        var same = mine.Count >= opened.Count && saved.Count >= opened.Count
            && opened.Select((row, index) => Name(row) is { } name && Name(mine[index]) == name && Name(saved[index]) == name).All(isSame => isSame);
        return same
            ? [.. opened.Select((row, index) => MergeTexts(mine[index], row, saved[index])), .. mine.Skip(opened.Count), .. New(saved.Skip(opened.Count), mine.Skip(opened.Count))]
            : [.. mine, .. New(saved, [.. opened, .. New(mine, opened)])];

        static string? Name(IReadOnlyDictionary<string, string> row) => row.GetValueOrDefault("item") ?? row.GetValueOrDefault("name");
        // Cada fila conocida solo tapa una igual: la segunda antorcha también es nueva.
        static List<IReadOnlyDictionary<string, string>> New(IEnumerable<IReadOnlyDictionary<string, string>> rows, IEnumerable<IReadOnlyDictionary<string, string>> known)
        {
            var left = known.ToList();
            var added = new List<IReadOnlyDictionary<string, string>>();
            foreach (var row in rows)
            {
                if (left.FindIndex(other => Same(row, other)) is >= 0 and var index)
                {
                    left.RemoveAt(index);
                }
                else
                {
                    added.Add(row);
                }
            }

            return added;
        }
    }

    /// <summary>Una fila nueva trae marcado «Lo llevo encima»: eso solo no es haber escrito algo.</summary>
    private static bool HasText(Dictionary<string, string> row) => row.Keys.Any(column => column != SheetLayout.Carried);

    private static bool SameRows(IReadOnlyList<IReadOnlyDictionary<string, string>> one, IReadOnlyList<IReadOnlyDictionary<string, string>> other) =>
        one.Count == other.Count && one.Zip(other).All(pair => Same(pair.First, pair.Second));

    private static Dictionary<string, string> Written(IReadOnlyDictionary<string, string> texts) =>
        texts.Where(text => !string.IsNullOrWhiteSpace(text.Value)).ToDictionary(text => text.Key, text => text.Value);

    private static bool Same(IReadOnlyDictionary<string, string> one, IReadOnlyDictionary<string, string> other) =>
        one.Count == other.Count && one.All(text => other.TryGetValue(text.Key, out var value) && value == text.Value);
}
