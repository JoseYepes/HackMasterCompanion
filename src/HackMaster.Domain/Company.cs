using System.Text.Json;
using static HackMaster.Domain.SheetLayout;

namespace HackMaster.Domain;

/// <summary>
/// Documentos de la compañía (F026): los apartados salen del Manual del Jugador (specs/029-documentos-compania/campos.md)
/// y usan los mismos bloques que la ficha avanzada. Las claves se guardan: no se cambian aunque cambie el nombre visible.
/// El testamento es de cada personaje y está en <see cref="Sections"/> de <see cref="SheetLayout"/>.
/// </summary>
public static class CompanyLayout
{
    public static IReadOnlyList<SheetSection> Documents { get; } =
    [
        new("charter", "Carta del grupo",
        [
            new SheetFields("El grupo",
            [
                Text("charter.name", "Nombre del grupo", 3), Text("charter.blazon", "Blasón", 3), Text("charter.leader", "Líder", 2), Text("charter.keeper", "Quién guarda la carta", 2),
                Text("charter.patron", "Patrocinador", 2), Text("charter.license", "Licencia de registro (dónde y cuándo)", 3),
            ]),
            new SheetFields("Estatutos", [Long("charter.oaths", "Juramentos"), Long("charter.rules", "Normas y castigos"), Long("charter.duties", "Derechos y tareas")]),
            Signatures("Miembros y firmas"),
        ]),
        new("contract", "Contrato de división del botín",
        [
            new SheetList("Reparto", "shares", "Añadir reparto", [Column("who", "Miembro o motivo", 4), Column("shares", "Partes", 2), Column("notes", "Notas", 3)], 10),
            new SheetFields("Acuerdos",
            [
                Long("contract.experience", "Reparto de la experiencia"), Long("contract.death", "Muerte de un miembro"), Long("contract.newMembers", "Miembros nuevos"),
                Long("contract.levels", "Cambios de nivel"), Long("contract.penalties", "Pérdida de partes como castigo"), Long("contract.treasury", "Tesorería del grupo"),
                Long("contract.patron", "Parte del patrocinador e impuestos"), Long("contract.other", "Otros acuerdos"),
            ]),
            Signatures("Firmas"),
        ]),
        new("procedures", "Manual de procedimiento",
        [
            new SheetFields(null,
            [
                Long("procedures.marching", "Orden de marcha"), Long("procedures.watches", "Régimen de guardias"), Long("procedures.traps", "Búsqueda de trampas"),
                Long("procedures.locks", "Apertura de cerraduras"), Long("procedures.healing", "Conjuros de curación"), Long("procedures.resurrection", "Resurrecciones"),
                Long("procedures.ambush", "Si nos emboscan"), Long("procedures.other", "Otras normas"),
            ]),
        ]),
        new("treasure", "Tesoro del grupo",
        [
            new SheetList(null, "treasure", "Añadir objeto",
                [Column("item", "Objeto", 4), Column("count", "Cantidad", 2), Column("value", "Valor (po)", 2), Column("holder", "Quién lo lleva", 3), Column("notes", "Notas", 3)], 24),
        ]),
    ];

    public static SheetSection? Find(string? id) => Documents.FirstOrDefault(document => document.Id == id);

    private static SheetList Signatures(string title) =>
        new(title, "signatures", "Añadir firma", [Column("name", "Nombre", 3), Column("signature", "Firma", 3), Column("date", "Fecha", 2)], 8);
}

/// <summary>Lo escrito en un documento de la compañía. Quién lo cambió lo sabe el servicio por la sesión.</summary>
public sealed record CompanyDocument(string Id, AdvancedSheet Content)
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>Máximo de caracteres de un documento, con los nombres de sus campos.</summary>
    public const int MaxLength = 100_000;

    /// <summary>Lo primero que impide guardarlo, o nulo.</summary>
    public string? Problem() =>
        CompanyLayout.Find(Id) is null ? "Este documento no existe."
        : Content is not { IsComplete: true } ? "El documento está incompleto."
        : Length > MaxLength ? $"El documento no puede pasar de {MaxLength} caracteres."
        : null;

    public string Write() => JsonSerializer.Serialize(Content, JsonSerializerOptions.Web);

    /// <summary>El documento guardado, o nulo si no se puede leer (por ejemplo, lo escribió una versión más nueva).</summary>
    public static CompanyDocument? Read(string id, int schemaVersion, string? payload)
    {
        if (schemaVersion != CurrentSchemaVersion || payload is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AdvancedSheet>(payload, JsonSerializerOptions.Web) is { } content && new CompanyDocument(id, content) is var document && document.Problem() is null
                ? document
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private long Length => Size(Content.Fields) + Content.Lists.Sum(list => list.Key.Length + list.Value.Sum(row => 1 + Size(row)));

    private static long Size(IReadOnlyDictionary<string, string> texts) => texts.Sum(text => (long)text.Key.Length + text.Value.Length);
}
