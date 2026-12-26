using System.Text.Json.Serialization;

namespace HackMaster.Domain;

/// <summary>Sexo del personaje: cambia los límites de las razas (tabla 2A, MJ p. 23).</summary>
public enum CharacterSex
{
    Male,
    Female,
}

/// <summary>Dos puntos de una característica que se cambian por uno de otra (MJ p. 16).</summary>
public sealed record AbilityTrade(Ability From, Ability To);

/// <summary>
/// Apunte escrito por el jugador en un paso: un resultado de trasfondo, un kit, una competencia… con los PC
/// (positivos o negativos) y el Honor que da. <see cref="Reroll"/> marca los que repiten una tirada (1 PC, MJ p. 75).
/// </summary>
public sealed record CreationEntry(int Step, string Text, int Points = 0, int Honor = 0, bool Reroll = false);

/// <summary>Peculiaridad o defecto. Los PC solo cuentan si salió en la tabla; elegido, los da la regla (MJ p. 75).</summary>
public sealed record CreationQuirk(string Name, bool Major, int Points = 0);

/// <summary>Habilidad o conjunto comprado: una tirada por cada vez que se paga; nula si está pagada y sin tirar.</summary>
public sealed record CreationSkill(string Slug, string Name, IReadOnlyList<SkillImprovement?> Rolls)
{
    /// <summary>Lo que contiene, si es un conjunto (F011); nulo si es una habilidad.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SheetSuite? Suite { get; init; }

    [JsonIgnore]
    public ElementKind Kind => Suite?.Kind ?? ElementKind.Skill;

    /// <summary>Distingue una habilidad de un conjunto con el mismo nombre.</summary>
    [JsonIgnore]
    public string Key => Suite is null ? Slug : $"{Suite.Kind}:{Slug}";
}

/// <summary>
/// Personaje a medio crear (F010): solo lo que decide el jugador. Características, PC, Honor y avisos los
/// calcula <see cref="CreationRules"/>, así que al cambiar un paso anterior todo se recalcula (US2.6).
/// </summary>
public sealed record CharacterCreation
{
    public const int AbilitiesStep = 1;
    public const int AdjustmentsStep = 2;
    public const int RaceStep = 3;
    public const int BackgroundStep = 4;
    public const int ClassStep = 5;
    public const int QuirksStep = 6;
    public const int FractionsStep = 7;
    public const int HonorStep = 8;
    public const int PurchasesStep = 9;
    public const int SummaryStep = 10;

    public required string Id { get; init; }

    /// <summary>Paso en el que está el jugador, de 1 a 10.</summary>
    public int Step { get; init; } = AbilitiesStep;

    public string? Name { get; init; }

    public string? Alignment { get; init; }

    public CharacterSex? Sex { get; init; }

    /// <summary>Lo que salió en los dados: 3d6 y, en la fracción, d100 (de 1 a 100).</summary>
    public CharacterAbilities Rolls { get; init; } = CharacterAbilities.Empty;

    public IReadOnlyList<AbilityTrade> Trades { get; init; } = [];

    /// <summary>Puntos cambiados por PC, por característica.</summary>
    public IReadOnlyDictionary<Ability, int> Sacrifices { get; init; } = new Dictionary<Ability, int>();

    /// <summary>Puntos perdidos a propósito para no pasar del máximo de la raza (MJ p. 23).</summary>
    public IReadOnlyDictionary<Ability, int> Lowered { get; init; } = new Dictionary<Ability, int>();

    /// <summary>PC gastados en puntos fraccionales, por característica.</summary>
    public IReadOnlyDictionary<Ability, int> Fractions { get; init; } = new Dictionary<Ability, int>();

    /// <summary>Slug de la raza.</summary>
    public string? Race { get; init; }

    /// <summary>Slugs de las clases; más de una si es multiclase.</summary>
    public IReadOnlyList<string> Classes { get; init; } = [];

    public IReadOnlyList<CreationEntry> Entries { get; init; } = [];

    /// <summary>Peculiaridades y defectos tirados en la tabla, y no elegidos.</summary>
    public bool QuirksRolled { get; init; }

    /// <summary>Tiradas de peculiaridades declaradas antes de empezar (hasta nueve).</summary>
    public int DeclaredQuirks { get; init; }

    public IReadOnlyList<CreationQuirk> Quirks { get; init; } = [];

    public IReadOnlyList<CreationSkill> Skills { get; init; } = [];

    /// <summary>Slugs de los talentos comprados.</summary>
    public IReadOnlyList<string> Talents { get; init; } = [];

    /// <summary>Claves de los avisos que el máster permite saltarse (FR-007).</summary>
    public IReadOnlyList<string> Allowed { get; init; } = [];

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
