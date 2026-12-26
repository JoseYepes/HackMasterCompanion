namespace HackMaster.Domain;

/// <summary>Aviso de que algo se sale de las reglas, con su libro y página. No impide guardar (FR-006 de F024).</summary>
public sealed record BookWarning(string Code, string Text, string Source);

/// <summary>
/// Lo que permite la Inteligencia a un mago (Tabla 1D, MJ 18). <see cref="MaxSpellLevel"/> es 0 si solo
/// puede con trucos y nulo si no puede con ninguno; <see cref="MaxPerLevel"/> es nulo si no hay máximo.
/// </summary>
public sealed record MageLimits(int? MaxSpellLevel, int? LearnPercent, int? MaxPerLevel)
{
    public bool CanCast => MaxSpellLevel is not null;
}

/// <summary>Reglas de los libros de conjuros (F024): páginas, tope de conjuros y límites por Inteligencia.</summary>
public static class BookRules
{
    /// <summary>Número mayor que se admite al escribir páginas o precios.</summary>
    public const int MaxNumber = 1_000_000;

    private const int StandardCapacity = 144;
    private const int TravelCapacity = 36;

    /// <summary>Páginas mínimas y máximas de un libro (SSG 82–83 y Tabla 7J1); nulo en los no normales.</summary>
    public static (int Min, int Max)? PageRange(BookKind kind) => kind switch
    {
        BookKind.Standard => (48, 112),
        BookKind.Travel => (16, 52),
        _ => null,
    };

    /// <summary>Páginas del libro más corriente de su tipo, para empezar uno (SSG 85).</summary>
    public static int? BasicPages(BookKind kind) => kind switch
    {
        BookKind.Standard => 64,
        BookKind.Travel => 24,
        _ => null,
    };

    /// <summary>Cuántos conjuros de ese nivel caben en un libro lleno solo de ellos (SSG 82–83); nulo si no hay tope.</summary>
    public static int? SpellLimit(BookKind kind, int level) => Capacity(kind) / Share(level);

    /// <summary>Parte ocupada del tope de conjuros, en tanto por ciento redondeado hacia arriba; nulo si no hay tope.</summary>
    public static int? CapacityPercent(SpellBook book) =>
        Capacity(book.Kind) is { } capacity ? ((book.Spells.Sum(spell => Share(spell.Level)) * 100) + capacity - 1) / capacity : null;

    public static int UsedPages(SpellBook book) => book.Spells.Sum(spell => spell.Pages ?? 0);

    /// <summary>Conjuros a los que aún no se les han puesto páginas.</summary>
    public static int SpellsWithoutPages(SpellBook book) => book.Spells.Count(spell => spell.Pages is null);

    /// <summary>Páginas mínimas de un conjuro: tantas como su nivel (SSG 83); un truco, una.</summary>
    public static int MinimumPages(int level) => Math.Max(1, level);

    /// <summary>
    /// Tira las páginas de un conjuro (SSG 84): nivel + 1d6 − 1; en un libro no normal, nivel + 1d6; un
    /// truco, 1d3. La tinta extrafina quita una, sin bajar del mínimo (SSG 87).
    /// </summary>
    public static int RollPages(BookKind kind, int level, bool extraFineInk, IRandom random)
    {
        var pages = level == 0 ? random.Next(1, 3) : level + random.Next(1, 6) - (kind == BookKind.NonStandard ? 0 : 1);
        return extraFineInk ? Math.Max(MinimumPages(level), pages - 1) : pages;
    }

    /// <summary>Porcentaje de encuadernar libros de conjuros de un mago (SSG 85).</summary>
    public static int BookbindingPercent(int mageLevel) => 25 + (5 * mageLevel);

    /// <summary>Límites de la Tabla 1D (MJ 18); nulo si la ficha no tiene Inteligencia apuntada.</summary>
    public static MageLimits? LimitsFor(AbilityScore intelligence) => intelligence.Score switch
    {
        null => null,
        < 8 => new(null, null, null),
        8 => new(0, 30, 5),
        9 => new(4, 35, 6),
        10 => new(5, 40, 7),
        11 => new(5, 45, 7),
        12 => new(6, 50, 7),
        13 => new(6, 55, 9),
        14 => new(7, 60, 9),
        15 => new(7, 65, 11),
        16 => new(8, 70, 11),
        17 => new(8, 75, 14),
        // La fracción 00 es la más alta (100); sin fracción se toma la fila baja.
        18 => intelligence.Fraction is 0 or > 50 ? new(9, 90, 20) : new(9, 85, 18),
        19 => new(9, 95, null),
        20 => new(9, 96, null),
        21 => new(9, 97, null),
        22 => new(9, 98, null),
        23 => new(9, 99, null),
        _ => new(9, 100, null),
    };

    /// <summary>Conjuros distintos de cada nivel entre todos los libros: una copia no cuenta dos veces.</summary>
    public static IReadOnlyDictionary<int, int> KnownPerLevel(IEnumerable<SpellBook> books) =>
        books.SelectMany(book => book.Spells)
            .DistinctBy(spell => spell.Slug, StringComparer.Ordinal)
            .GroupBy(spell => spell.Level)
            .ToDictionary(group => group.Key, group => group.Count());

    /// <summary>
    /// Lo que se sale de las reglas en un libro. Con <paramref name="character"/>, también lo que no permite
    /// su Inteligencia, contando sus <paramref name="otherBooks"/>.
    /// </summary>
    public static IReadOnlyList<BookWarning> Warnings(SpellBook book, Character? character, IReadOnlyList<SpellBook> otherBooks)
    {
        var warnings = new List<BookWarning>();
        if (book.Pages is { } pages)
        {
            if (PageRange(book.Kind) is { } range && (pages < range.Min || pages > range.Max || pages % 4 != 0))
            {
                var kind = book.Kind == BookKind.Travel ? "de viaje" : "normal";
                warnings.Add(new("pages", $"Un libro {kind} tiene de {range.Min} a {range.Max} páginas, de cuatro en cuatro.", "SSG 82, 83 y 85"));
            }

            if (UsedPages(book) - pages is > 0 and var over)
            {
                warnings.Add(new("used", $"Los conjuros ocupan {over} {(over == 1 ? "página" : "páginas")} más de las que tiene el libro.", "SSG 82"));
            }
        }

        if (CapacityPercent(book) > 100)
        {
            warnings.Add(new(
                "capacity",
                book.Kind == BookKind.Travel
                    ? "Hay demasiados conjuros: en un libro de viaje caben 9 trucos, 6 conjuros de nivel 1 a 3, 4 de nivel 4 a 6 o 2 de nivel 7 a 9, aunque sobren páginas."
                    : "Hay demasiados conjuros: en un libro normal caben 36 trucos, 24 conjuros de nivel 1 a 3, 16 de nivel 4 a 6 u 8 de nivel 7 a 9, aunque sobren páginas.",
                book.Kind == BookKind.Travel ? "SSG 83" : "SSG 82"));
        }

        if (book.Kind != BookKind.NonStandard && book.Making is { } making)
        {
            if (making.Ink == InkType.Economy && book.Spells.Where(spell => spell.Level > 3).ToList() is { Count: > 0 } tooHigh)
            {
                warnings.Add(new("ink", $"La tinta económica solo sirve para conjuros de nivel 1 a 3: no vale para {Names(tooHigh)}.", "SSG 86"));
            }

            warnings.AddRange(making.Warnings(book.Kind));
        }

        if (character is not null && LimitsFor(character.Abilities.INT) is { } limits)
        {
            AddLimits(warnings, book, character, otherBooks, limits);
        }

        return warnings;
    }

    private static void AddLimits(List<BookWarning> warnings, SpellBook book, Character character, IReadOnlyList<SpellBook> otherBooks, MageLimits limits)
    {
        const string source = "MJ 18";
        var score = character.Abilities.INT;
        if (limits.MaxSpellLevel is not { } maxLevel)
        {
            warnings.Add(new("intelligence", $"Con Inteligencia {score}, {character.Name} no puede aprender conjuros de mago.", source));
            return;
        }

        if (book.Spells.Where(spell => spell.Level > maxLevel).ToList() is { Count: > 0 } above)
        {
            var most = maxLevel == 0 ? "solo puede con trucos" : $"llega como mucho a conjuros de nivel {maxLevel}";
            warnings.Add(new("level", $"Con Inteligencia {score}, {character.Name} {most}: no puede con {Names(above)}.", source));
        }

        foreach (var (level, count) in KnownPerLevel([book, .. otherBooks]).Where(known => known.Value > limits.MaxPerLevel).OrderBy(known => known.Key))
        {
            var what = level == 0 ? "trucos" : $"conjuros de nivel {level}";
            warnings.Add(new("known", $"Entre todos sus libros, {character.Name} tiene {count} {what}, y con Inteligencia {score} puede conocer {limits.MaxPerLevel}.", source));
        }
    }

    private static string Names(IEnumerable<BookSpell> spells) => string.Join(", ", spells.Select(spell => $"«{spell.Name}»"));

    private static int? Capacity(BookKind kind) => kind switch
    {
        BookKind.Standard => StandardCapacity,
        BookKind.Travel => TravelCapacity,
        _ => null,
    };

    /// <summary>Parte del tope que ocupa un conjuro: 1/36, 1/24, 1/16 o 1/8 de un libro normal, en 144.ᵃˢ partes.</summary>
    private static int Share(int level) => level switch
    {
        <= 0 => 4,
        <= 3 => 6,
        <= 6 => 9,
        _ => 18,
    };
}
