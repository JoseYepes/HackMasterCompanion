using System.Text.Json.Serialization;

namespace HackMaster.Domain;

/// <summary>Tipo de libro de conjuros (SSG 82–83).</summary>
public enum BookKind
{
    Standard,
    Travel,

    /// <summary>Tablillas, cintas, rollos sueltos…: sin tope de páginas ni de conjuros.</summary>
    NonStandard,
}

/// <summary>
/// Un conjuro copiado en un libro. El nombre y el nivel se guardan también aquí, para poder mostrarlo si
/// deja de estar en los datos. <see cref="Pages"/> es nulo mientras no se tiren o se escriban.
/// </summary>
public sealed record BookSpell(string Slug, string Name, int Level, int? Pages = null);

/// <summary>Libro de conjuros de un mago (F024).</summary>
public sealed record SpellBook
{
    /// <summary>Identificador que no cambia al editar; los nombres se pueden repetir.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public BookKind Kind { get; init; }

    /// <summary>Páginas del libro; un libro no normal puede no decirlas.</summary>
    public int? Pages { get; init; }

    /// <summary>Ficha a la que está asignado; si la ficha ya no está, se muestra sin asignar.</summary>
    public string? CharacterId { get; init; }

    public IReadOnlyList<BookSpell> Spells { get; init; } = [];

    /// <summary>Cómo se fabrica; nulo si no se ha calculado (un libro comprado o encontrado).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BookMaking? Making { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Lo que impide guardar el libro; los límites de las reglas solo avisan (<see cref="BookRules.Warnings"/>).</summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(Name))
        {
            problems.Add("El libro necesita un nombre.");
        }

        if (Pages is < 1 or > BookRules.MaxNumber)
        {
            problems.Add($"Las páginas del libro deben estar entre 1 y {BookRules.MaxNumber}.");
        }

        if (Spells.FirstOrDefault(spell => spell.Pages is < 1 or > BookRules.MaxNumber) is { } wrong)
        {
            problems.Add($"Las páginas de «{wrong.Name}» deben estar entre 1 y {BookRules.MaxNumber}.");
        }

        return problems;
    }

    /// <summary>Copia con otro identificador y sin asignar: el mismo libro no está en dos sitios.</summary>
    public SpellBook Duplicate(string newId, DateTimeOffset now) =>
        this with { Id = newId, Name = $"{Name} (copia)", CharacterId = null, CreatedAt = now, UpdatedAt = now };
}
