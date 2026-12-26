namespace HackMaster.Domain;

/// <summary>
/// Mínimo y máximo de una puntuación; nulo si no hay límite por ese lado. <paramref name="MinFraction"/> es la
/// parte fraccional que piden algunas escuelas con la puntuación mínima justa (13/76, SSG p. 8).
/// </summary>
public sealed record ScoreLimits(int? Min, int? Max, int? MinFraction = null)
{
    public bool Allows(int score) => !(score < Min) && !(score > Max);
}

/// <summary>Límites de una raza para una característica, que cambian con el sexo (tabla 2A, MJ p. 23).</summary>
public sealed record AbilityLimits(ScoreLimits Male, ScoreLimits Female);

/// <summary>Clase que admite una raza y su nivel máximo, o nulo si no lo tiene (tabla 2C, MJ p. 24).</summary>
public sealed record RaceClass(string Class, int? MaxLevel);

/// <summary>Raza o subraza de personaje jugador (F010).</summary>
public sealed record Race
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    /// <summary>La raza a la que pertenece una subraza («Elfo» para el elfo gris).</summary>
    public required string Group { get; init; }

    public required int Points { get; init; }

    public required IReadOnlyDictionary<Ability, AbilityLimits> Limits { get; init; }

    public required IReadOnlyDictionary<Ability, int> Adjustments { get; init; }

    public required IReadOnlyList<RaceClass> Classes { get; init; }

    /// <summary>Combinaciones multiclase permitidas, por el slug de cada clase (MJ p. 73).</summary>
    public required IReadOnlyList<IReadOnlyList<string>> Combinations { get; init; }

    public required IReadOnlyList<BookRef> Books { get; init; }
}

/// <summary>Grupos de clases (tabla 3A, MJ p. 39).</summary>
public enum ClassGroup
{
    Warriors,
    Mages,
    Clerics,
    Thieves,
}

/// <summary>Clase de personaje que se puede elegir al crearlo (F010).</summary>
public sealed record CharacterClass
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required ClassGroup Group { get; init; }

    public required int Points { get; init; }

    /// <summary>Caras del Dado de Golpe.</summary>
    public required int HitDie { get; init; }

    public required IReadOnlyDictionary<Ability, ScoreLimits> Requirements { get; init; }

    /// <summary>Alineamientos permitidos, como texto; nulo si no se pudieron leer.</summary>
    public string? Alignments { get; init; }

    public required IReadOnlyList<BookRef> Books { get; init; }

    /// <summary>Campos pendientes de verificar.</summary>
    public IReadOnlyList<string> Pending { get; init; } = [];
}

/// <summary>Talento, que solo se compra al crear el personaje (Apéndice H del MJ).</summary>
public sealed record Talent
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required int Cost { get; init; }

    /// <summary>Slugs de las razas que lo pueden comprar.</summary>
    public required IReadOnlyList<string> Races { get; init; }

    /// <summary>Slugs de las razas que lo tienen sin pagar.</summary>
    public required IReadOnlyList<string> FreeFor { get; init; }

    public required string Summary { get; init; }

    public required IReadOnlyList<BookRef> Books { get; init; }
}

/// <summary>Duda sobre las reglas de creación y lo que se ha decidido mientras tanto.</summary>
public sealed record CreationDoubt(string Subject, string? Source, string Question, string? Provisional);

/// <summary>Contenido de <c>data/creation.json</c>.</summary>
public sealed record CreationFile(
    int SchemaVersion,
    IReadOnlyList<Race> Races,
    IReadOnlyList<CharacterClass> Classes,
    IReadOnlyList<Talent> Talents,
    IReadOnlyList<CreationDoubt> Doubts);
