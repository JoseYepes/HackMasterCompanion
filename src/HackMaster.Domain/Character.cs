using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HackMaster.Domain;

/// <summary>
/// Valor de una característica: la puntuación y, si el jugador la escribe, su parte fraccionaria
/// (por ejemplo, 15/47). F004 solo guarda lo que escribe el jugador; los rangos de las reglas
/// quedan para F005.
/// </summary>
public sealed record AbilityScore(int? Score = null, int? Fraction = null)
{
    public static AbilityScore Empty { get; } = new();

    /// <summary>La característica como se escribe en la ficha: «15/47», «12/05», «11» o vacío.</summary>
    public override string ToString() => Score is null
        ? string.Empty
        : Fraction is null
            ? Score.Value.ToString(CultureInfo.InvariantCulture)
            : $"{Score.Value.ToString(CultureInfo.InvariantCulture)}/{Fraction.Value.ToString("00", CultureInfo.InvariantCulture)}";
}

/// <summary>Las siete características de una ficha, con las siglas de los manuales en castellano.</summary>
public sealed record CharacterAbilities
{
    public static CharacterAbilities Empty { get; } = new();

    [JsonPropertyName("FUE")]
    public AbilityScore FUE { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("DES")]
    public AbilityScore DES { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("CON")]
    public AbilityScore CON { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("INT")]
    public AbilityScore INT { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("SAB")]
    public AbilityScore SAB { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("CAR")]
    public AbilityScore CAR { get; init; } = AbilityScore.Empty;

    [JsonPropertyName("ASP")]
    public AbilityScore ASP { get; init; } = AbilityScore.Empty;

    public AbilityScore this[Ability ability] => ability switch
    {
        Ability.FUE => FUE,
        Ability.DES => DES,
        Ability.CON => CON,
        Ability.INT => INT,
        Ability.SAB => SAB,
        Ability.CAR => CAR,
        Ability.ASP => ASP,
        _ => throw new ArgumentOutOfRangeException(nameof(ability)),
    };

    /// <summary>Las mismas características con una cambiada.</summary>
    public CharacterAbilities With(Ability ability, AbilityScore score) => ability switch
    {
        Ability.FUE => this with { FUE = score },
        Ability.DES => this with { DES = score },
        Ability.CON => this with { CON = score },
        Ability.INT => this with { INT = score },
        Ability.SAB => this with { SAB = score },
        Ability.CAR => this with { CAR = score },
        Ability.ASP => this with { ASP = score },
        _ => throw new ArgumentOutOfRangeException(nameof(ability)),
    };
}

/// <summary>
/// Una habilidad de la ficha: el slug de la habilidad de los datos, su nombre cuando se añadió (para
/// mostrarla si desaparece de los datos), la maestría escrita a mano (porcentaje; desde F005 solo si
/// el jugador la escribe, y manda sobre la calculada), los puntos y las mejoras tiradas (F005).
/// </summary>
public sealed record CharacterSkill(string Slug, string Name, int? Mastery = null, int? Points = null)
{
    private static readonly IReadOnlyList<SkillImprovement> NoImprovements = [];

    /// <summary>Tiradas del dado de maestría y del Dado de Honor sumadas a la maestría (MJ p. 100–101).</summary>
    public IReadOnlyList<SkillImprovement> Improvements { get; init; } = NoImprovements;

    /// <summary>Lo que contiene, si es un conjunto de habilidades (F011); nulo si es una habilidad.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SheetSuite? Suite { get; init; }

    /// <summary>Habilidad o tipo de conjunto.</summary>
    [JsonIgnore]
    public ElementKind Kind => Suite?.Kind ?? ElementKind.Skill;

    /// <summary>Verdadero si es ese elemento: una habilidad y un conjunto pueden llamarse igual.</summary>
    public bool IsSame(ElementKind kind, string slug) => Kind == kind && Slug == slug;

    /// <summary>Compara también las mejoras una a una (la igualdad del registro compararía la lista como objeto).</summary>
    public bool Equals(CharacterSkill? other) =>
        other is not null && Slug == other.Slug && Name == other.Name && Mastery == other.Mastery && Points == other.Points
        && Improvements.SequenceEqual(other.Improvements) && Equals(Suite, other.Suite);

    public override int GetHashCode() => HashCode.Combine(Slug, Name, Mastery, Points, Improvements.Count);
}

/// <summary>Escribe el Dado de Honor como «d12+1»; uno que no esté en la Tabla 5C se lee como vacío.</summary>
public sealed class HonorDieJsonConverter : JsonConverter<HonorDie>
{
    public override bool HandleNull => false;

    public override HonorDie? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            reader.Skip();
            return null;
        }

        return HonorDie.TryParse(reader.GetString(), out var die) ? die : null;
    }

    public override void Write(Utf8JsonWriter writer, HonorDie value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}

/// <summary>Ficha de un personaje jugador (F004). Guarda lo que escribe el jugador, sin aplicar reglas.</summary>
public sealed record Character
{
    /// <summary>Identificador que no cambia al editar; los nombres se pueden repetir.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Race { get; init; }

    public string? Class { get; init; }

    public int? Level { get; init; }

    public string? Alignment { get; init; }

    public CharacterAbilities Abilities { get; init; } = CharacterAbilities.Empty;

    public int? HitPoints { get; init; }

    public int? Honor { get; init; }

    /// <summary>Dado de Honor que elige el jugador a mano; nulo si sale solo de la tabla 5C (F032).</summary>
    [JsonConverter(typeof(HonorDieJsonConverter))]
    public HonorDie? HonorDie { get; init; }

    public IReadOnlyList<CharacterSkill> Skills { get; init; } = [];

    public string? Equipment { get; init; }

    public string? Notes { get; init; }

    /// <summary>Apartados del libro de registro que no están en la ficha normal (F020); nulo si no hay nada escrito.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdvancedSheet? Advanced { get; init; }

    /// <summary>
    /// Su dueño la comparte con el máster, que la ve sin poder cambiarla (F015). Solo se escribe si es
    /// verdadero: las fichas de antes no cambian.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SharedWithMaster { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// El dado de la tabla 5C para su nivel y su Honor; nulo si falta alguno. Un multiclase de nivel 1 usa la columna
    /// del nivel 2, como al crearlo (guía de creación).
    /// </summary>
    [JsonIgnore]
    public HonorDie? TableHonorDie => Level is { } level && Honor is { } honor
        ? HonorDieTable.For(level == 1 && Class?.Contains('/', StringComparison.Ordinal) == true ? 2 : level, honor)
        : null;

    /// <summary>El Dado de Honor que se tira: el elegido a mano o, si no, el de la tabla (F032).</summary>
    [JsonIgnore]
    public HonorDie? CurrentHonorDie => HonorDie ?? TableHonorDie;

    /// <summary>
    /// Las características que valen ahora (F032): la puntuación temporal, si la hay, sustituye a la escrita sin borrarla.
    /// Si cambia CAR, el Aspecto se mueve con ella punto por punto (MJ p. 21), salvo que tenga su propia temporal.
    /// </summary>
    [JsonIgnore]
    public CharacterAbilities EffectiveAbilities
    {
        get
        {
            var all = Enum.GetValues<Ability>().Aggregate(Abilities, (scores, ability) => (Temporary(ability), TemporaryFraction(ability)) switch
            {
                ({ } score, var fraction) => scores.With(ability, new AbilityScore(score, fraction)),
                (null, { } fraction) => scores.With(ability, scores[ability] with { Fraction = fraction }),
                _ => scores,
            });
            return Temporary(Ability.ASP) is null && all.ASP.Score is { } comeliness && all.CAR.Score - Abilities.CAR.Score is { } change
                ? all.With(Ability.ASP, all.ASP with { Score = comeliness + change })
                : all;
        }
    }

    /// <summary>Puntuación temporal de una característica; nula si no tiene o no vale.</summary>
    public int? Temporary(Ability ability) => TemporaryNumber(SheetLayout.TemporaryKey(ability));

    /// <summary>Porcentaje de la puntuación temporal.</summary>
    public int? TemporaryFraction(Ability ability) => TemporaryNumber(SheetLayout.TemporaryFractionKey(ability));

    private int? TemporaryNumber(string key) =>
        int.TryParse(Advanced?.Get(key), NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value <= MaxTemporary ? value : null;

    /// <summary>Límite de una puntuación temporal. No es una regla del manual: evita números sin sentido.</summary>
    public const int MaxTemporary = 99;

    /// <summary>
    /// La ficha sin lo escrito que coincide con lo que se calcula solo (F032, FR-011): así sigue a la tabla cuando cambian
    /// el nivel, el Honor o las características. Es para abrir la ficha, no para guardarla: después, solo deja de contar lo que
    /// el jugador borra o iguala en el propio campo. No mira las temporales, porque coincidir con ellas es casualidad.
    /// </summary>
    public Character WithoutRepeatedValues() => this with
    {
        HonorDie = HonorDie == TableHonorDie ? null : HonorDie,
        Advanced = AbilityTables.All(Abilities)
            .Aggregate(Advanced, (sheet, effect) => sheet?.Get(effect.Key) == effect.Value ? sheet.With(effect.Key, null) : sheet)?.Clean(),
    };

    /// <summary>Lo que impide guardar la ficha, en castellano; vacío si se puede guardar (FR-002).</summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(Name))
        {
            problems.Add("Escribe un nombre para la ficha.");
        }

        if (Level < 0)
        {
            problems.Add("El nivel no puede ser negativo.");
        }

        foreach (var ability in Enum.GetValues<Ability>())
        {
            var score = Abilities[ability];
            if (score.Score < 0)
            {
                problems.Add($"{ability} no puede ser negativa.");
            }

            if (score.Fraction is < 0 or > 99)
            {
                problems.Add($"La fracción de {ability} va de 0 a 99.");
            }

            if (!string.IsNullOrWhiteSpace(Advanced?.Get(SheetLayout.TemporaryKey(ability))) && Temporary(ability) is null)
            {
                problems.Add($"La puntuación temporal de {ability} va de 0 a {MaxTemporary}.");
            }

            if (!string.IsNullOrWhiteSpace(Advanced?.Get(SheetLayout.TemporaryFractionKey(ability))) && TemporaryFraction(ability) is null)
            {
                problems.Add($"El porcentaje temporal de {ability} va de 0 a {MaxTemporary}.");
            }
        }

        foreach (var skill in Skills)
        {
            if (skill.Mastery < 0)
            {
                problems.Add($"La maestría de {skill.Name} no puede ser negativa.");
            }

            if (skill.Mastery > SkillRules.MaxMastery)
            {
                problems.Add($"La maestría de {skill.Name} no puede pasar de {SkillRules.MaxMastery} %.");
            }

            if (skill.Points < 0)
            {
                problems.Add($"Los puntos de {skill.Name} no pueden ser negativos.");
            }

            if (skill.Improvements.Any(improvement => improvement.Mastery < 0 || improvement.Honor < 0))
            {
                problems.Add($"Las mejoras de {skill.Name} no pueden ser negativas.");
            }
        }

        return problems;
    }

    /// <summary>
    /// Copia independiente con otro identificador y «(copia)» al final del nombre (FR-005). No se
    /// comparte hasta que lo elija su dueño (F015).
    /// </summary>
    public Character Duplicate(string newId, DateTimeOffset now) => this with
    {
        Id = newId,
        Name = $"{Name} (copia)",
        Skills = [.. Skills],
        SharedWithMaster = false,
        CreatedAt = now,
        UpdatedAt = now,
    };

    /// <summary>
    /// Verdadero si las dos fichas tienen los mismos datos, comparando las habilidades una a una (la
    /// igualdad del registro compara la lista como objeto). Sirve para comprobar que exportar e
    /// importar deja la ficha idéntica (SC-001).
    /// </summary>
    private static readonly IReadOnlyList<CharacterSkill> NoSkills = [];

    /// <summary>
    /// Lo que se guarda si la ficha cambió mientras se editaba (F032, FR-010): lo cambiado en <paramref name="mine"/> respecto
    /// a <paramref name="opened"/>, y lo demás como esté en <paramref name="saved"/>.
    /// </summary>
    public static Character Merge(Character mine, Character opened, Character saved)
    {
        T Pick<T>(Func<Character, T> value) => EqualityComparer<T>.Default.Equals(value(mine), value(opened)) ? value(saved) : value(mine);

        return mine with
        {
            Name = Pick(sheet => sheet.Name),
            Race = Pick(sheet => sheet.Race),
            Class = Pick(sheet => sheet.Class),
            Level = Pick(sheet => sheet.Level),
            Alignment = Pick(sheet => sheet.Alignment),
            Abilities = Enum.GetValues<Ability>().Aggregate(mine.Abilities, (all, ability) => all.With(ability, Pick(sheet => sheet.Abilities[ability]))),
            HitPoints = Pick(sheet => sheet.HitPoints),
            Honor = Pick(sheet => sheet.Honor),
            HonorDie = Pick(sheet => sheet.HonorDie),
            Equipment = Pick(sheet => sheet.Equipment),
            Notes = Pick(sheet => sheet.Notes),
            SharedWithMaster = Pick(sheet => sheet.SharedWithMaster),
            Skills = MergeSkills(mine.Skills, opened.Skills, saved.Skills),
            Advanced = AdvancedSheet.Merge(mine.Advanced, opened.Advanced, saved.Advanced),
        };
    }

    private static IReadOnlyList<CharacterSkill> MergeSkills(IReadOnlyList<CharacterSkill> mine, IReadOnlyList<CharacterSkill> opened, IReadOnlyList<CharacterSkill> saved)
    {
        if (mine.SequenceEqual(opened))
        {
            return saved;
        }

        // Una que aquí no se tocó sale como esté guardada, también si allí se quitó; si un archivo trajo dos iguales, no se sabe
        // cuál es cuál.
        IEnumerable<CharacterSkill> Current(CharacterSkill skill) =>
            !opened.Contains(skill) ? [skill]
            : saved.Where(other => other.IsSame(skill.Kind, skill.Slug)).ToList() is { Count: <= 1 } found ? found
            : [skill];
        var added = saved.Where(skill => !mine.Concat(opened).Any(other => other.IsSame(skill.Kind, skill.Slug)));
        return [.. mine.SelectMany(Current), .. added];
    }

    /// <summary>La ficha como se guarda: sin textos ni filas en blanco en los apartados avanzados.</summary>
    public Character Clean() => this with { Advanced = Advanced?.Clean() };

    public bool HasSameData(Character other) =>
        this with { Skills = NoSkills } == other with { Skills = NoSkills } && Skills.SequenceEqual(other.Skills);
}
