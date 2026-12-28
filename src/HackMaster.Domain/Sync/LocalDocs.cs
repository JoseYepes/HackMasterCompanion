using System.Text.Json;
using System.Text.Json.Nodes;

namespace HackMaster.Domain.Sync;

/// <summary>
/// Paso entre los archivos que se guardan en el dispositivo y los documentos de la cuenta
/// (research.md R4): una ficha, un conjunto o un libro por documento; el historial y el modo de pantalla,
/// enteros. Los documentos antiguos se migran con <see cref="StoredData"/> al aplicarlos.
/// </summary>
public static class LocalDocs
{
    public const string CharactersKey = "hackmaster.characters";
    public const string SuitesKey = "hackmaster.suites";
    public const string BooksKey = "hackmaster.books";
    public const string RollsKey = "hackmaster.rolls";
    public const string ThemeKey = "hackmaster.theme";

    /// <summary>Claves del dispositivo que se guardan en la cuenta.</summary>
    public static IReadOnlyList<string> SyncedKeys { get; } = [CharactersKey, SuitesKey, BooksKey, RollsKey, ThemeKey];

    /// <summary>Las que guardan una lista de elementos del jugador, cada uno en su documento.</summary>
    public static IReadOnlyList<string> ListKeys { get; } = [CharactersKey, SuitesKey, BooksKey];

    /// <summary>Las que se guardan en IndexedDB; el resto, en localStorage.</summary>
    public static bool IsIndexed(string baseKey) => baseKey is CharactersKey or BooksKey;

    public static string? KindForKey(string baseKey) => baseKey switch
    {
        CharactersKey => SyncKinds.Character,
        SuitesKey => SyncKinds.Suite,
        BooksKey => SyncKinds.Book,
        RollsKey => SyncKinds.Rolls,
        ThemeKey => SyncKinds.Theme,
        _ => null,
    };

    public static string? KeyForKind(string kind) => kind switch
    {
        SyncKinds.Character => CharactersKey,
        SyncKinds.Suite => SuitesKey,
        SyncKinds.Book => BooksKey,
        SyncKinds.Rolls => RollsKey,
        SyncKinds.Theme => ThemeKey,
        _ => null,
    };

    /// <summary>
    /// Los documentos de un archivo del dispositivo. Sin nada guardado, ninguno; si no se puede
    /// leer, null (no se sube nada para no estropear la cuenta).
    /// </summary>
    public static IReadOnlyList<SyncDoc>? Split(string baseKey, string? json, DateTimeOffset now)
    {
        if (KindForKey(baseKey) is not { } kind)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        switch (kind)
        {
            case SyncKinds.Character:
                return StoredData.ReadCharacters(json).Value is { } characters
                    ? [.. characters.Characters.Select(c => Doc(kind, c.Id, StoredData.CharactersVersion, c.UpdatedAt, Serialize(c)))]
                    : null;
            case SyncKinds.Suite:
                return StoredData.ReadSuites(json).Value is { } suites
                    ? [.. suites.Suites.Select(s => Doc(kind, s.Slug, StoredData.SuitesVersion, s.UpdatedAt, Serialize(s)))]
                    : null;
            case SyncKinds.Book:
                return StoredData.ReadBooks(json).Value is { } books
                    ? [.. books.Books.Select(b => Doc(kind, b.Id, StoredData.BooksVersion, b.UpdatedAt, Serialize(b)))]
                    : null;
            case SyncKinds.Rolls:
                return StoredData.ReadRolls(json).Value is { } rolls
                    ? [Doc(kind, SyncKinds.SingleItem, StoredData.RollsVersion, now, StoredData.Write(rolls))]
                    : null;
            default:
                return IsTheme(json) ? [Doc(kind, SyncKinds.SingleItem, SyncKinds.ThemeVersion, now, json)] : null;
        }
    }

    /// <summary>
    /// Lo que cambió en un archivo al guardarlo: elementos nuevos o cambiados, y marcas de borrado de
    /// los que ya no están, todos con la hora <paramref name="now"/>.
    /// </summary>
    public static IReadOnlyList<SyncDoc> Changes(string baseKey, string? oldJson, string? newJson, DateTimeOffset now)
    {
        if (Split(baseKey, newJson, now) is not { } after)
        {
            return [];
        }

        var before = (Split(baseKey, oldJson, now) ?? []).ToDictionary(d => d.Id, d => d.Payload, StringComparer.Ordinal);
        var changed = after
            .Where(d => !before.TryGetValue(d.Id, out var payload) || payload != d.Payload)
            .Select(d => d with { UpdatedAt = now });
        var afterIds = after.Select(d => d.Id).ToHashSet(StringComparer.Ordinal);
        var removed = before.Keys
            .Where(id => !afterIds.Contains(id))
            .Select(id => new SyncDoc(id, KindForKey(baseKey)!, SyncKinds.CurrentVersion(KindForKey(baseKey)!)!.Value, now, true, null));
        return [.. changed, .. removed];
    }

    /// <summary>
    /// Aplica los documentos de la nube al archivo del dispositivo y devuelve el archivo nuevo. Los
    /// documentos que no se pueden leer se saltan; si el archivo del dispositivo no se puede leer,
    /// se devuelve tal cual, para no perderlo.
    /// </summary>
    public static string? Apply(string baseKey, string? json, IEnumerable<SyncDoc> docs)
    {
        var kind = KindForKey(baseKey);
        var mine = docs.Where(d => d.Kind == kind).ToList();
        if (kind is null || mine.Count == 0)
        {
            return json;
        }

        switch (kind)
        {
            case SyncKinds.Character:
                {
                    if ((string.IsNullOrWhiteSpace(json) ? CharactersFile.Empty : StoredData.ReadCharacters(json).Value) is not { } file)
                    {
                        return json;
                    }

                    var items = file.Characters.ToList();
                    foreach (var doc in mine)
                    {
                        var item = ReadCharacter(doc);
                        Merge(items, doc, item, c => c.Id);
                    }

                    return StoredData.Write(file with { Characters = items });
                }

            case SyncKinds.Suite:
                {
                    if ((string.IsNullOrWhiteSpace(json) ? PlayerSuitesFile.Empty : StoredData.ReadSuites(json).Value) is not { } file)
                    {
                        return json;
                    }

                    var items = file.Suites.ToList();
                    foreach (var doc in mine)
                    {
                        var item = doc.Deleted ? null : StoredData.ReadSuites(Wrap(doc, "suites")).Value?.Suites.SingleOrDefault();
                        Merge(items, doc, item, s => s.Slug);
                    }

                    return StoredData.Write(file with { Suites = items });
                }

            case SyncKinds.Book:
                {
                    if ((string.IsNullOrWhiteSpace(json) ? BooksFile.Empty : StoredData.ReadBooks(json).Value) is not { } file)
                    {
                        return json;
                    }

                    var items = file.Books.ToList();
                    foreach (var doc in mine)
                    {
                        var item = doc.Deleted ? null : StoredData.ReadBooks(Wrap(doc, "books")).Value?.Books.SingleOrDefault();
                        Merge(items, doc, item, b => b.Id);
                    }

                    return StoredData.Write(file with { Books = items });
                }

            case SyncKinds.Rolls:
                {
                    var last = mine[^1];
                    return !last.Deleted && StoredData.ReadRolls(last.Payload).Value is { } rolls ? StoredData.Write(rolls) : json;
                }

            default:
                {
                    var last = mine[^1];
                    return !last.Deleted && IsTheme(last.Payload) ? last.Payload : json;
                }
        }
    }

    private static void Merge<T>(List<T> items, SyncDoc doc, T? item, Func<T, string> id)
        where T : class
    {
        var index = items.FindIndex(i => id(i) == doc.ItemId);
        if (doc.Deleted)
        {
            if (index >= 0)
            {
                items.RemoveAt(index);
            }
        }
        else if (item is not null && id(item) == doc.ItemId)
        {
            if (index >= 0)
            {
                items[index] = item;
            }
            else
            {
                items.Add(item);
            }
        }
    }

    /// <summary>La ficha de un documento, migrada si es antigua; nulo si no es una ficha o no se puede leer.</summary>
    public static Character? ReadCharacter(SyncDoc doc) =>
        doc.Kind == SyncKinds.Character && !doc.Deleted
            ? StoredData.ReadCharacters(Wrap(doc, "characters")).Value?.Characters.SingleOrDefault()
            : null;

    /// <summary>
    /// Si el documento es una ficha que su dueño comparte con el máster (F015). Ante la duda, no: solo
    /// vale la marca escrita como verdadera.
    /// </summary>
    public static bool IsSharedCharacter(SyncDoc doc)
    {
        if (doc.Kind != SyncKinds.Character || doc.Deleted || doc.Payload is null)
        {
            return false;
        }

        try
        {
            using var payload = JsonDocument.Parse(doc.Payload);
            return payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("sharedWithMaster", out var shared)
                && shared.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// La ficha del dispositivo con la marca de compartir que tiene en la nube y sin tocar nada más (F015);
    /// nulo si no hay nada que recuperar.
    /// </summary>
    public static SyncDoc? RestoreSharing(SyncDoc cloud, string? charactersJson)
    {
        if (!IsSharedCharacter(cloud) || StoredData.ReadCharacters(charactersJson).Value is not { } file
            || file.Characters.FirstOrDefault(c => c.Id == cloud.ItemId) is not { SharedWithMaster: false } local)
        {
            return null;
        }

        var shared = StoredData.Write(CharactersFile.Empty with { Characters = [local with { SharedWithMaster = true }] });
        return Split(CharactersKey, shared, cloud.UpdatedAt)?.SingleOrDefault() is { } doc ? doc with { ETag = cloud.ETag } : null;
    }

    /// <summary>Primer formato de las fichas con apartados avanzados (F020).</summary>
    private const int AdvancedVersion = 4;

    /// <summary>Primer formato de las fichas con conjuntos de habilidades (F011).</summary>
    private const int SheetSuitesVersion = 5;

    /// <summary>
    /// El documento que se queda, con los apartados avanzados (F020, FR-009) y los conjuntos (F011, FR-005) del otro
    /// si viene de un formato que no los conocía; si no, el mismo documento.
    /// </summary>
    public static SyncDoc KeepAdvanced(SyncDoc winner, SyncDoc other)
    {
        if (winner.SchemaVersion >= StoredData.CharactersVersion || other.SchemaVersion < AdvancedVersion || other.SchemaVersion <= winner.SchemaVersion
            || ReadCharacter(winner) is not { } mine || ReadCharacter(other) is not { } theirs)
        {
            return winner;
        }

        var kept = winner.SchemaVersion < AdvancedVersion ? mine with { Advanced = WithAdvancedOf(mine, theirs) } : mine;
        kept = WithSuitesOf(kept, theirs);
        return winner with { SchemaVersion = HasSuites(kept) ? SheetSuitesVersion : other.SchemaVersion, Payload = Serialize(kept) };
    }

    /// <summary>
    /// Los apartados avanzados de la otra si aquí no se conocían; con armas, equipo o temporales escritos en la ficha
    /// normal, esos se añaden (F032, FR-010).
    /// </summary>
    private static AdvancedSheet? WithAdvancedOf(Character character, Character other) =>
        character.Advanced is null ? other.Advanced
        : other.Advanced is not null && character.Advanced.HasOnlyBasicPart ? character.Advanced.CompletedWith(other.Advanced)
        : character.Advanced;

    private static bool HasSuites(Character character) => character.Skills.Any(skill => skill.Suite is not null);

    /// <summary>
    /// El documento como se manda a la nube: una ficha con conjuntos va siempre en el formato que los tiene, porque
    /// una aplicación sin actualizar aceptaría uno anterior y los borraría (F011, FR-005). En la cola puede ir como
    /// anterior (<see cref="UnawareOfNewer"/>) hasta que se lee la nube.
    /// </summary>
    public static SyncDoc ToSend(SyncDoc doc) =>
        doc.SchemaVersion < SheetSuitesVersion && ReadCharacter(doc) is { } character && HasSuites(character) ? doc with { SchemaVersion = SheetSuitesVersion } : doc;

    /// <summary>La ficha con los conjuntos de la otra que le falten, al final de sus habilidades.</summary>
    private static Character WithSuitesOf(Character character, Character other)
    {
        var missing = other.Skills.Where(theirs => theirs.Suite is not null && !character.Skills.Any(mine => mine.IsSame(theirs.Kind, theirs.Slug))).ToList();
        return missing.Count == 0 ? character : character with { Skills = [.. character.Skills, .. missing] };
    }

    /// <summary>
    /// Una ficha de la nube que una versión anterior no supo leer aunque apuntara que la conocía: se queda la más
    /// reciente de las dos, con los apartados avanzados de la nube si aquí no hay (F020, FR-009). Nulo si ya son iguales.
    /// </summary>
    public static SyncDoc? RestoreAdvanced(SyncDoc cloud, string? charactersJson, bool restoreSharing)
    {
        if (cloud.SchemaVersion < AdvancedVersion || ReadCharacter(cloud) is not { } theirs
            || StoredData.ReadCharacters(charactersJson).Value is not { } file)
        {
            return null;
        }

        if (file.Characters.FirstOrDefault(c => c.Id == cloud.ItemId) is not { } local)
        {
            return cloud;
        }

        var merged = local with
        {
            Advanced = WithAdvancedOf(local, theirs),
            SharedWithMaster = local.SharedWithMaster || (restoreSharing && theirs.SharedWithMaster),
        };
        merged = WithSuitesOf(merged, theirs);
        if (local.HasSameData(theirs))
        {
            return null;
        }

        return cloud.UpdatedAt >= local.UpdatedAt || merged.HasSameData(theirs)
            ? cloud
            : cloud with { SchemaVersion = StoredData.CharactersVersion, UpdatedAt = local.UpdatedAt, Payload = Serialize(merged) };
    }

    /// <summary>
    /// Un cambio hecho antes de releer la nube con esta versión: si no lleva apartados avanzados o conjuntos, no se
    /// sabe si la nube los tiene, así que se manda como del formato anterior a ellos, que nunca los borra (F020,
    /// FR-009; F011, FR-005).
    /// </summary>
    /// <param name="advancedRead">Ya se leyó la nube con una versión que conocía los apartados avanzados.</param>
    public static SyncDoc UnawareOfNewer(SyncDoc doc, bool advancedRead)
    {
        if (doc.SchemaVersion < AdvancedVersion || ReadCharacter(doc) is not { } character)
        {
            return doc;
        }

        return character.Advanced is null or { HasOnlyBasicPart: true } && !advancedRead ? doc with { SchemaVersion = AdvancedVersion - 1 }
            : doc.SchemaVersion >= SheetSuitesVersion && !HasSuites(character) ? doc with { SchemaVersion = SheetSuitesVersion - 1 }
            : doc;
    }

    /// <summary>Un elemento suelto dentro de un archivo de su versión, para leerlo y migrarlo como siempre.</summary>
    private static string Wrap(SyncDoc doc, string listName)
    {
        try
        {
            var item = JsonNode.Parse(doc.Payload ?? "");
            return new JsonObject { ["schemaVersion"] = doc.SchemaVersion, [listName] = new JsonArray(item) }.ToJsonString();
        }
        catch (JsonException)
        {
            return "";
        }
    }

    private static bool IsTheme(string? json)
    {
        try
        {
            var node = JsonNode.Parse(json ?? "");
            return node?["schemaVersion"]?.GetValue<int>() == SyncKinds.ThemeVersion
                && node["mode"]?.GetValue<string>() is "light" or "dark";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    private static SyncDoc Doc(string kind, string itemId, int version, DateTimeOffset updatedAt, string payload) =>
        new(SyncDoc.MakeId(kind, itemId), kind, version, updatedAt, false, payload);

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, GameDataJson.Options);
}
