using System.Globalization;

namespace HackMaster.Domain;

/// <summary>Una entrada (positiva) o un gasto (negativo) de Puntos de Construcción.</summary>
public sealed record PointMovement(int Step, string Text, int Points);

/// <summary>Algo que no cumple las reglas. Con permiso del máster se puede seguir si <see cref="CanAllow"/> (FR-007). Con <see cref="IsMissing"/>, solo es algo por hacer.</summary>
public sealed record CreationIssue(int Step, string Key, string Text, bool CanAllow = true, bool IsMissing = false);

/// <summary>Una raza o una clase y lo que le falta al personaje para elegirla; vacío si puede.</summary>
public sealed record CreationOption<T>(T Value, IReadOnlyList<string> Problems)
{
    public bool IsAvailable => Problems.Count == 0;
}

/// <summary>Si las habilidades compradas cumplen el requisito de otra.</summary>
public enum PrerequisiteStatus
{
    Met,
    Missing,

    /// <summary>El requisito tiene condiciones o mezcla «y» con «o»: lo comprueba el jugador.</summary>
    Unknown,
}

/// <summary>Lo que sale de las decisiones del jugador.</summary>
public sealed record CreationResult
{
    /// <summary>Puntuaciones antes de los ajustes de la raza: con ellas se miran sus límites (MJ p. 23).</summary>
    public required CharacterAbilities BeforeRace { get; init; }

    /// <summary>Puntuaciones con la raza y el ajuste del Aspecto: con ellas se miran los mínimos de la clase.</summary>
    public required CharacterAbilities BeforeClass { get; init; }

    /// <summary>Puntuaciones definitivas, con los puntos fraccionales comprados.</summary>
    public required CharacterAbilities Final { get; init; }

    public Race? Race { get; init; }

    public required IReadOnlyList<CharacterClass> Classes { get; init; }

    public required IReadOnlyList<PointMovement> Movements { get; init; }

    public int PointsLeft => Movements.Sum(movement => movement.Points);

    /// <summary>Oro por los PC que sobran.</summary>
    public int Gold => Math.Max(0, PointsLeft) * CreationRules.GoldPerPoint;

    /// <summary>Honor inicial; nulo mientras falte alguna característica.</summary>
    public int? Honor { get; init; }

    public HonorDie? HonorDie { get; init; }

    public required IReadOnlyList<CreationIssue> Issues { get; init; }
}

/// <summary>
/// Reglas para crear un personaje (F010): MJ cap. 1 a 4 y sus erratas oficiales. No guarda nada: de lo que
/// decidió el jugador y de los datos del juego sale todo lo demás.
/// </summary>
public sealed class CreationRules(CreationFile data, IReadOnlyList<Skill> skills)
{
    /// <summary>PC por cada punto de característica sacrificado (MJ p. 16).</summary>
    public const int PointsPerSacrifice = 2;

    /// <summary>Puntos fraccionales que da cada PC (MJ p. 80).</summary>
    public const int FractionPerPoint = 25;

    /// <summary>Piezas de oro por cada PC sin gastar (MJ p. 80 y su errata).</summary>
    public const int GoldPerPoint = 25;

    /// <summary>PC de una peculiaridad o defecto elegido (MJ p. 75).</summary>
    public const int MinorQuirkPoints = 2;

    public const int MajorQuirkPoints = 4;

    public const int MaxDeclaredQuirks = 9;

    private const int MinScore = 3;
    private const string PixieFairy = "hada-duende";
    private const string TitanGnome = "gnomo-titan";
    private const string BattleMage = "mago-de-batalla";

    private static readonly Ability[] AllAbilities = Enum.GetValues<Ability>();
    private static readonly string[] CombatTypes = ["Procedimiento de combate", "Artes marciales"];
    private const string AcademicType = "Académicas";

    private readonly Dictionary<string, Skill> _skills = skills.ToDictionary(skill => skill.Slug, StringComparer.Ordinal);
    private readonly Dictionary<string, Talent> _talents = data.Talents.ToDictionary(talent => talent.Slug, StringComparer.Ordinal);

    public CreationFile Data => data;

    // ---- Tiradas ----

    /// <summary>3d6 y un d100 fraccional (MJ p. 15). Lo que ya esté en <paramref name="known"/> se conserva.</summary>
    public static AbilityScore RollAbility(IRandom random, AbilityScore? known = null) =>
        new(known?.Score ?? (random.Next(1, 6) + random.Next(1, 6) + random.Next(1, 6)), known?.Fraction ?? random.Next(1, 100));

    /// <summary>
    /// Mejora de una habilidad al crear el personaje: dado de maestría y Dado de Honor, que penetran (errata
    /// general: al sacar el máximo se vuelve a tirar y se suma con −1; los dados de menos de tres caras, no).
    /// </summary>
    public static SkillImprovement RollImprovement(int masterySides, HonorDie honorDie, IRandom random) =>
        new(RollPenetrating(masterySides, random), RollPenetrating(honorDie.Sides, random) + honorDie.Bonus);

    private static int RollPenetrating(int sides, IRandom random)
    {
        if (sides <= 1)
        {
            return 1;
        }

        var value = random.Next(1, sides);
        var total = value;
        while (sides > 2 && value == sides)
        {
            value = random.Next(1, sides);
            total += value - 1;
        }

        return total;
    }

    /// <summary>Caras del dado de maestría, o nulo si la habilidad no lleva un dado normal.</summary>
    public static int? MasteryDieSides(Skill skill) => MasteryDieSides(skill.MasteryDie);

    /// <summary>Caras de un dado de maestría («d8» → 8), o nulo si no es un dado.</summary>
    public static int? MasteryDieSides(string? masteryDie) =>
        masteryDie is { Length: > 1 } die && die[0] == 'd'
        && int.TryParse(die.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var sides) && sides >= 2
            ? sides
            : null;

    /// <summary>Verdadero si la habilidad no tiene maestría (dado «NA»): se compra una vez y no se tira.</summary>
    public static bool HasNoMastery(Skill skill) => skill.MasteryDie == "NA";

    // ---- Tablas ----

    /// <summary>Ajuste del Honor inicial por Carisma (tabla 1F, MJ p. 20).</summary>
    public static int HonorByCharisma(int charisma) => charisma switch
    {
        <= 9 => Math.Max(charisma, 1) - 10,
        <= 11 => 0,
        <= 24 => charisma - 11,
        _ => 14,
    };

    /// <summary>Ajuste del Aspecto por Carisma (tabla 1F, MJ p. 20).</summary>
    public static int LooksByCharisma(int charisma) => charisma switch
    {
        <= 2 => -8,
        3 => -5,
        <= 5 => -3,
        <= 8 => -1,
        <= 12 => 0,
        <= 15 => 1,
        <= 17 => 2,
        18 => 3,
        <= 20 => 4,
        <= 22 => 5,
        23 => 6,
        24 => 7,
        _ => 8,
    };

    /// <summary>PC por el Honor inicial (tabla 1H, MJ p. 22).</summary>
    public static int PointsByHonor(int honor) => Math.Clamp(honor, 1, 25) switch
    {
        var low and <= 9 => low - 10,
        <= 13 => 0,
        var high => high - 13,
    };

    /// <summary>
    /// Dado de Honor al empezar (tabla 5C, MJ p. 85). Cada fila vale hasta su número. Los multiclase usan la
    /// columna del nivel 2 (guía de creación).
    /// </summary>
    public static HonorDie InitialHonorDie(int honor, bool multiclass) => (honor, multiclass) switch
    {
        ( < 10, _) => new HonorDie(1),
        ( <= 15, _) => new HonorDie(3),
        ( <= 20, _) => new HonorDie(4),
        ( <= 30, false) => new HonorDie(3),
        (_, false) => new HonorDie(1),
        ( <= 25, true) => new HonorDie(4, 1),
        ( <= 30, true) => new HonorDie(6),
        ( <= 35, true) => new HonorDie(4, 1),
        ( <= 40, true) => new HonorDie(4),
        ( <= 50, true) => new HonorDie(3),
        _ => new HonorDie(1),
    };

    // ---- Resultado ----

    public CreationResult Evaluate(CharacterCreation creation)
    {
        var race = data.Races.FirstOrDefault(item => item.Slug == creation.Race);
        var classes = creation.Classes.Select(slug => data.Classes.FirstOrDefault(item => item.Slug == slug)).OfType<CharacterClass>().ToList();
        var beforeRace = BeforeRace(creation);
        var raced = race is null ? beforeRace : Change(beforeRace, ability => race.Adjustments.GetValueOrDefault(ability));
        var beforeClass = race is null ? raced : WithLooks(raced);
        var final = Fractional(raced, creation);
        final = race is null ? final : WithLooks(final);

        var scores = AllAbilities.Select(ability => final[ability].Score).ToList();
        int? honor = scores.All(score => score is not null)
            ? InitialHonor(scores.Select(score => score!.Value).ToList(), final.CAR.Score!.Value) + creation.Entries.Sum(entry => entry.Honor)
            : null;

        var result = new CreationResult
        {
            BeforeRace = beforeRace,
            BeforeClass = beforeClass,
            Final = final,
            Race = race,
            Classes = classes,
            Movements = Movements(creation, race, classes, honor),
            Honor = honor,
            HonorDie = honor is { } value ? InitialHonorDie(value, classes.Count > 1) : null,
            Issues = [],
        };
        return result with { Issues = [.. FindIssues(creation, result)] };
    }

    /// <summary>Media de las siete, al entero más cercano, más el ajuste por Carisma (MJ p. 22).</summary>
    public static int InitialHonor(IReadOnlyList<int> scores, int charisma) =>
        (int)Math.Round(scores.Average(), MidpointRounding.AwayFromZero) + HonorByCharisma(charisma);

    private static CharacterAbilities BeforeRace(CharacterCreation creation) => Change(creation.Rolls, ability =>
        creation.Trades.Count(trade => trade.To == ability)
        - (2 * creation.Trades.Count(trade => trade.From == ability))
        - creation.Sacrifices.GetValueOrDefault(ability)
        - creation.Lowered.GetValueOrDefault(ability));

    private static CharacterAbilities WithLooks(CharacterAbilities scores) =>
        scores.CAR.Score is { } charisma && scores.ASP.Score is { } looks
            ? scores with { ASP = scores.ASP with { Score = Math.Max(1, looks + LooksByCharisma(charisma)) } }
            : scores;

    /// <summary>Suma los puntos fraccionales comprados; por encima de 100 sube un punto y se conserva lo que sobra (MJ p. 15).</summary>
    private static CharacterAbilities Fractional(CharacterAbilities scores, CharacterCreation creation) =>
        AllAbilities.Aggregate(scores, (all, ability) =>
        {
            var bought = creation.Fractions.GetValueOrDefault(ability);
            if (bought <= 0 || all[ability].Score is not { } score)
            {
                return all;
            }

            var fraction = (all[ability].Fraction ?? 0) + (bought * FractionPerPoint);
            var raised = fraction <= 100 ? 0 : (fraction - 1) / 100;
            return all.With(ability, new AbilityScore(score + raised, fraction - (raised * 100)));
        });

    /// <summary>Suma un ajuste a cada puntuación. Ninguna baja de 1 (duda provisional: el MJ no lo dice).</summary>
    private static CharacterAbilities Change(CharacterAbilities scores, Func<Ability, int> adjustment) =>
        AllAbilities.Aggregate(scores, (all, ability) => all[ability].Score is { } score
            ? all.With(ability, all[ability] with { Score = Math.Max(1, score + adjustment(ability)) })
            : all);

    private List<PointMovement> Movements(CharacterCreation creation, Race? race, List<CharacterClass> classes, int? honor)
    {
        var movements = new List<PointMovement>();
        foreach (var (ability, points) in creation.Sacrifices.Where(pair => pair.Value > 0).OrderBy(pair => pair.Key))
        {
            movements.Add(new(CharacterCreation.AdjustmentsStep, $"Sacrificio de {points} de {ability}", points * PointsPerSacrifice));
        }

        if (race is not null)
        {
            movements.Add(new(CharacterCreation.RaceStep, $"Raza: {race.Name}", race.Points));
        }

        if (classes.Count > 0)
        {
            var name = string.Join("/", classes.Select(item => item.Name));
            movements.Add(new(CharacterCreation.ClassStep, classes.Count > 1 ? $"Clases: {name} (la que más da)" : $"Clase: {name}", classes.Max(item => item.Points)));
        }

        movements.AddRange(creation.Quirks.Select(quirk => new PointMovement(CharacterCreation.QuirksStep, quirk.Name, QuirkPoints(creation, quirk))));
        foreach (var (ability, points) in creation.Fractions.Where(pair => pair.Value > 0).OrderBy(pair => pair.Key))
        {
            movements.Add(new(CharacterCreation.FractionsStep, $"{points * FractionPerPoint} puntos fraccionales de {ability}", -points));
        }

        if (honor is { } value && PointsByHonor(value) is var byHonor and not 0)
        {
            movements.Add(new(CharacterCreation.HonorStep, $"Honor inicial {value}", byHonor));
        }

        foreach (var bought in creation.Skills)
        {
            if (CostOf(bought, race, classes) is { } cost)
            {
                movements.Add(new(CharacterCreation.PurchasesStep, bought.Rolls.Count > 1 ? $"{bought.Name} (×{bought.Rolls.Count})" : bought.Name, -cost * bought.Rolls.Count));
            }
        }

        foreach (var talent in creation.Talents.Select(slug => _talents.GetValueOrDefault(slug)).OfType<Talent>())
        {
            var free = race is not null && talent.FreeFor.Contains(race.Slug);
            movements.Add(new(CharacterCreation.PurchasesStep, $"Talento: {talent.Name}", free ? 0 : -talent.Cost));
        }

        movements.AddRange(creation.Entries.Where(entry => entry.Points != 0).Select(entry => new PointMovement(entry.Step, entry.Text, entry.Points)));
        return [.. movements.OrderBy(movement => movement.Step)];
    }

    public static int QuirkPoints(CharacterCreation creation, CreationQuirk quirk) =>
        creation.QuirksRolled ? quirk.Points : quirk.Major ? MajorQuirkPoints : MinorQuirkPoints;

    // ---- Opciones ----

    /// <summary>Todas las razas, con lo que falta para cada una. Los límites se miran antes de los ajustes (MJ p. 23).</summary>
    public IReadOnlyList<CreationOption<Race>> RaceOptions(CharacterCreation creation)
    {
        var scores = BeforeRace(creation);
        return [.. data.Races.Select(race => new CreationOption<Race>(race, RaceProblems(race, creation.Sex, scores)))];
    }

    private static List<string> RaceProblems(Race race, CharacterSex? sex, CharacterAbilities scores)
    {
        var problems = new List<string>();
        foreach (var (ability, limits) in race.Limits.OrderBy(pair => pair.Key))
        {
            if (scores[ability].Score is not { } score)
            {
                problems.Add($"falta {ability}");
                continue;
            }

            // Sin sexo elegido solo cuenta lo que no cumple ninguno de los dos.
            ScoreLimits[] applied = sex switch
            {
                CharacterSex.Male => [limits.Male],
                CharacterSex.Female => [limits.Female],
                _ => [limits.Male, limits.Female],
            };
            if (applied.Any(limit => limit.Allows(score)))
            {
                continue;
            }

            problems.Add(score < applied[0].Min
                ? $"{ability} {score}: necesita {applied.Min(limit => limit.Min)}"
                : $"{ability} {score}: máximo {applied.Max(limit => limit.Max)}");
        }

        return problems;
    }

    /// <summary>Todas las clases, con lo que falta para cada una según la raza y las puntuaciones ya ajustadas.</summary>
    public IReadOnlyList<CreationOption<CharacterClass>> ClassOptions(CharacterCreation creation)
    {
        var result = Evaluate(creation);
        return [.. data.Classes.Select(item => new CreationOption<CharacterClass>(item, ClassProblems(item, result)))];
    }

    /// <summary>
    /// La puntuación entera se mira al elegir la clase; la fracción que piden las escuelas (SSG p. 8 a 30), con
    /// los puntos fraccionales comprados después (duda provisional).
    /// </summary>
    private static List<string> ClassProblems(CharacterClass item, CreationResult result)
    {
        var (race, scores) = (result.Race, result.BeforeClass);
        var problems = new List<string>();
        if (race is not null && race.Classes.All(allowed => allowed.Class != item.Slug))
        {
            problems.Add($"no la admite la raza ({race.Name})");
        }

        foreach (var (ability, limits) in item.Requirements.OrderBy(pair => pair.Key))
        {
            // Al gnomo titán le basta INT 8 para ser mago de batalla (MJ p. 33).
            var min = race?.Slug == TitanGnome && item.Slug == BattleMage && ability == Ability.INT ? 8 : limits.Min;
            if (scores[ability].Score is not { } score)
            {
                problems.Add($"falta {ability}");
            }
            else if (score < min)
            {
                problems.Add($"{ability} {score}: necesita {min}{(limits.MinFraction is { } part ? $"/{part:00}" : null)}");
            }
            else if (score == min && limits.MinFraction is { } needed && result.Final[ability].Score == score && (result.Final[ability].Fraction ?? 0) < needed)
            {
                problems.Add($"{ability} {score}/{result.Final[ability].Fraction ?? 0:00}: necesita {min}/{needed:00}");
            }
            else if (score > limits.Max)
            {
                problems.Add($"{ability} {score}: máximo {limits.Max}");
            }
        }

        return problems;
    }

    /// <summary>Verdadero si la raza admite esa combinación de clases, en cualquier orden (MJ p. 73).</summary>
    public static bool AllowsCombination(Race race, IReadOnlyCollection<string> classes) =>
        race.Combinations.Any(combination => combination.Count == classes.Count && combination.All(classes.Contains));

    /// <summary>
    /// Nivel máximo de la raza en la clase; nulo si no tiene o no se sabe. Las tablas del MJ (p. 24) y de la guía de
    /// ladrones (GrG p. 6) suben 2 si el personaje no es multiclase; las de las hadas (PFG) no lo dicen (duda provisional).
    /// </summary>
    public static int? MaxLevel(Race race, CharacterClass item, bool multiclass)
    {
        var level = race.Classes.FirstOrDefault(allowed => allowed.Class == item.Slug)?.MaxLevel;
        var isRaised = !multiclass && race.Books[0].Acronym == "MJ" && item.Books[0].Acronym is "MJ" or "GrG";
        return isRaised ? level + 2 : level;
    }

    /// <summary>
    /// PC que cuesta una habilidad, o nulo si no se conoce. Los magos, salvo los de batalla, pagan el doble por
    /// las de combate y la mitad por las académicas (MJ p. 100); el gnomo titán, la mitad por las de combate
    /// (MJ p. 33). Las mitades se redondean hacia arriba y a un multiclase no se le dobla el coste (dudas provisionales).
    /// </summary>
    public static int? SkillCost(Skill skill, Race? race, IReadOnlyList<CharacterClass> classes)
    {
        if (skill.Cost is not { } cost)
        {
            return null;
        }

        static bool IsStudious(CharacterClass item) => item.Group == ClassGroup.Mages && item.Slug != BattleMage;
        var combat = CombatTypes.Contains(skill.Type);
        var doubled = combat && classes.Count > 0 && classes.All(IsStudious);
        var halved = (combat && race?.Slug == TitanGnome) || (skill.Type == AcademicType && classes.Any(IsStudious));
        return (doubled, halved) switch
        {
            (true, false) => cost * 2,
            (false, true) => (cost + 1) / 2,
            _ => cost,
        };
    }

    /// <summary>Lo que cuesta una habilidad al personaje.</summary>
    public int? SkillCost(Skill skill, CreationResult result) => SkillCost(skill, result.Race, result.Classes);

    /// <summary>
    /// Lo que cuesta un conjunto al personaje: su coste más lo que cambie el de cada habilidad por la clase o la raza
    /// (duda provisional: HJ 4.05 p. 10 no lo dice). Nulo si no se conoce.
    /// </summary>
    public int? SuiteCost(SheetSuite suite, Race? race, IReadOnlyList<CharacterClass> classes) =>
        suite.Cost + suite.Components
            .Where(part => part.Kind == ElementKind.Skill)
            .Select(part => _skills.GetValueOrDefault(part.Slug))
            .OfType<Skill>()
            .Sum(skill => SkillCost(skill, race, classes) - skill.Cost ?? 0);

    /// <summary>Lo que cuesta cada pago de una habilidad o de un conjunto comprado; nulo si no se conoce.</summary>
    public int? CostOf(CreationSkill bought, Race? race, IReadOnlyList<CharacterClass> classes) =>
        bought.Suite is { } suite ? SuiteCost(suite, race, classes)
        : _skills.TryGetValue(bought.Slug, out var skill) ? SkillCost(skill, race, classes)
        : null;

    /// <summary>Slugs de las habilidades que se tienen, sueltas o dentro de un conjunto (HJ 4.05 p. 10).</summary>
    public static IReadOnlySet<string> OwnedSkills(CharacterCreation creation) =>
        creation.Skills
            .SelectMany(bought => bought.Suite is { } suite ? suite.Components.Where(part => part.Kind == ElementKind.Skill).Select(part => part.Slug) : [bought.Slug])
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Si las habilidades compradas cumplen el requisito. Solo se resuelve lo que no admite dudas: todas con
    /// «,» o «y», o una cualquiera con «o». Lo demás lo comprueba el jugador.
    /// </summary>
    public static PrerequisiteStatus CheckPrerequisite(Skill skill, IReadOnlyCollection<string> bought)
    {
        var segments = skill.Prerequisite.Segments;
        if (segments.Count == 0)
        {
            return PrerequisiteStatus.Met;
        }

        var separators = segments.Where(segment => segment.Kind == PrerequisiteSegmentKind.Text).Select(segment => segment.Text.Trim()).Distinct().ToList();
        var needed = segments.Where(segment => segment.Kind != PrerequisiteSegmentKind.Text).ToList();
        if (needed.Any(segment => segment.Kind != PrerequisiteSegmentKind.Skill) || separators.Any(text => text is not ("," or "y" or "o")))
        {
            return PrerequisiteStatus.Unknown;
        }

        var has = needed.Select(segment => bought.Contains(segment.Target!)).ToList();
        if (has.All(yes => yes))
        {
            return PrerequisiteStatus.Met;
        }

        var any = separators.Contains("o");
        if (!any)
        {
            return PrerequisiteStatus.Missing;
        }

        return has.All(yes => !yes) ? PrerequisiteStatus.Missing
            : separators.Count == 1 ? PrerequisiteStatus.Met
            : PrerequisiteStatus.Unknown;
    }

    /// <summary>Verdadero si alguna de las clases puede aprender la habilidad.</summary>
    public static bool AllowsClass(Skill skill, IReadOnlyList<CharacterClass> classes) =>
        skill.Classes.Count == 0 || AllowsClass(skill.Classes, classes);

    /// <summary>
    /// Verdadero si alguna de las clases puede aprender el conjunto. Sin clases, sus habilidades no tienen ninguna en
    /// común o no se sabe: decide el Máster (HJ 4.05 p. 10).
    /// </summary>
    public static bool AllowsClass(SheetSuite suite, IReadOnlyList<CharacterClass> classes) => AllowsClass(suite.Classes, classes);

    private static bool AllowsClass(IReadOnlyList<string> allowed, IReadOnlyList<CharacterClass> classes) =>
        classes.Count == 0 || AllowsPlainly(allowed, classes) || ClassCondition(allowed, classes) is not null;

    private static bool AllowsPlainly(IReadOnlyList<string> names, IReadOnlyList<CharacterClass> classes) =>
        names.Any(allowed => allowed == "Todas" || classes.Any(item => allowed == $"{item.Name} (clase)" || allowed == GroupName(item.Group)));

    /// <summary>
    /// Lo que pide además la habilidad a quien solo la tiene con una condición, como «Grupo de magos (Sindicato de
    /// Adivinos)»; nulo si no pide nada. Lo comprueba el jugador.
    /// </summary>
    public static string? ClassCondition(Skill skill, IReadOnlyList<CharacterClass> classes) => ClassCondition(skill.Classes, classes);

    private static string? ClassCondition(IReadOnlyList<string> names, IReadOnlyList<CharacterClass> classes) =>
        AllowsPlainly(names, classes) ? null : names.FirstOrDefault(allowed => classes.Any(item => allowed.StartsWith($"{GroupName(item.Group)} (", StringComparison.Ordinal)));

    private static string GroupName(ClassGroup group) => group switch
    {
        ClassGroup.Warriors => "Grupo de guerreros",
        ClassGroup.Mages => "Grupo de magos",
        ClassGroup.Clerics => "Grupo de clérigos",
        _ => "Grupo de ladrones",
    };

    /// <summary>Maestría de una habilidad o de un conjunto comprado, con su tope de 125 %; nula si no la tiene o falta algo.</summary>
    public int? Mastery(CreationSkill bought, CreationResult result) =>
        bought.Suite is { } suite
            ? SkillRules.Mastery(suite.Abilities, result.Final, [.. bought.Rolls.OfType<SkillImprovement>()])
            : _skills.TryGetValue(bought.Slug, out var skill) && !HasNoMastery(skill)
            ? SkillRules.Mastery(skill.Abilities, result.Final, [.. bought.Rolls.OfType<SkillImprovement>()])
            : null;

    /// <summary>Talentos que la raza puede comprar o tiene gratis, por nombre.</summary>
    public IReadOnlyList<Talent> TalentsFor(Race? race) =>
        race is null ? [] : [.. data.Talents.Where(talent => talent.Races.Contains(race.Slug) || talent.FreeFor.Contains(race.Slug)).OrderBy(talent => TextNormalizer.Normalize(talent.Name), StringComparer.Ordinal)];

    /// <summary>
    /// PC que se pueden gastar en un paso: los ganados en los anteriores (errata general), menos lo ya gastado
    /// en él. Así no se gastan antes los que el Honor dará después.
    /// </summary>
    public static int PointsFromBefore(CreationResult result, int step) =>
        result.Movements.Where(movement => movement.Step < step || (movement.Step == step && movement.Points < 0)).Sum(movement => movement.Points);

    // ---- Avisos ----

    private IEnumerable<CreationIssue> FindIssues(CharacterCreation creation, CreationResult result)
    {
        foreach (var ability in AllAbilities)
        {
            var roll = creation.Rolls[ability];
            if (roll.Score is null)
            {
                yield return new(CharacterCreation.AbilitiesStep, $"roll:{ability}", $"Falta la tirada de {ability}.", CanAllow: false, IsMissing: true);
            }
            else if (roll.Score is < 3 or > 18)
            {
                yield return new(CharacterCreation.AbilitiesStep, $"roll:{ability}:{roll.Score}", $"{ability} {roll.Score}: 3d6 da de 3 a 18.");
            }

            if (roll.Score is not null && roll.Fraction is null)
            {
                yield return new(CharacterCreation.AbilitiesStep, $"fraction:{ability}", $"Falta la fracción de {ability}.", CanAllow: false, IsMissing: true);
            }
            else if (roll.Fraction is < 1 or > 100)
            {
                yield return new(CharacterCreation.AbilitiesStep, $"fraction:{ability}", $"La fracción de {ability} va de 1 a 100.", CanAllow: false);
            }

            var spent = (2 * creation.Trades.Count(trade => trade.From == ability)) + creation.Sacrifices.GetValueOrDefault(ability);
            var received = creation.Trades.Count(trade => trade.To == ability);
            var min = ability == Ability.FUE && creation.Race == PixieFairy ? 1 : MinScore;
            if (spent > 0 && roll.Score + received - spent < min)
            {
                yield return new(CharacterCreation.AdjustmentsStep, $"min:{ability}", $"{ability} no puede bajar de {min} (MJ p. 16).", CanAllow: false);
            }
        }

        if (creation.Trades.Any(trade => trade.From == Ability.ASP || trade.To == Ability.ASP))
        {
            yield return new(CharacterCreation.AdjustmentsStep, "trade:ASP", "El Aspecto no se cambia por otras características (MJ p. 16).");
        }

        if (creation.Trades.Any(trade => trade.From == trade.To))
        {
            yield return new(CharacterCreation.AdjustmentsStep, "trade:same", "Los puntos tienen que ir a otra característica (MJ p. 16).", CanAllow: false);
        }

        if (result.Race is null)
        {
            yield return new(CharacterCreation.RaceStep, "race:none", "Falta elegir la raza.", CanAllow: false, IsMissing: true);
        }
        else
        {
            if (creation.Sex is null)
            {
                yield return new(CharacterCreation.RaceStep, "sex:none", "Falta elegir el sexo, que cambia los límites de la raza.", CanAllow: false, IsMissing: true);
            }

            foreach (var problem in RaceProblems(result.Race, creation.Sex, result.BeforeRace))
            {
                yield return new(CharacterCreation.RaceStep, $"race:{result.Race.Slug}:{problem}", $"{result.Race.Name}: {problem}.");
            }

            // Al cambiar de raza o de sexo, lo que se bajó para la anterior puede sobrar.
            foreach (var (ability, points) in creation.Lowered.Where(pair => pair.Value > 0 && creation.Sex is not null).OrderBy(pair => pair.Key))
            {
                var limits = result.Race.Limits.GetValueOrDefault(ability);
                var max = (creation.Sex == CharacterSex.Female ? limits?.Female : limits?.Male)?.Max;
                if (max is null || result.BeforeRace[ability].Score < max)
                {
                    yield return new(CharacterCreation.RaceStep, $"lowered:{result.Race.Slug}:{ability}:{points}", $"{ability}: {result.Race.Name} no pide bajarla tanto. Los puntos bajados se pierden; devuélvelos abajo.");
                }
            }
        }

        foreach (var step in creation.Entries.Where(entry => entry.Reroll).Select(entry => entry.Step).Distinct().Order())
        {
            if (PointsFromBefore(result, step) < 0)
            {
                yield return new(step, $"reroll:{step}", "No hay PC de pasos anteriores para tantas repeticiones.", CanAllow: false);
            }
        }

        if (creation.Fractions.Values.Any(points => points > 0) && PointsFromBefore(result, CharacterCreation.FractionsStep) < 0)
        {
            yield return new(CharacterCreation.FractionsStep, "fractions:points", "No hay PC de pasos anteriores para tantos puntos fraccionales: los del Honor llegan después.", CanAllow: false);
        }

        if (result.Classes.Count == 0)
        {
            yield return new(CharacterCreation.ClassStep, "class:none", "Falta elegir la clase.", CanAllow: false, IsMissing: true);
        }

        foreach (var item in result.Classes)
        {
            foreach (var problem in ClassProblems(item, result))
            {
                yield return new(CharacterCreation.ClassStep, $"class:{item.Slug}:{problem}", $"{item.Name}: {problem}.");
            }
        }

        if (result.Classes.Count > 1 && result.Race is { } race && !AllowsCombination(race, creation.Classes))
        {
            yield return new(CharacterCreation.ClassStep, $"multiclass:{race.Slug}:{string.Join('/', creation.Classes)}", $"{race.Name}: no admite esa combinación de clases (MJ p. 73).");
        }

        foreach (var issue in QuirkIssues(creation))
        {
            yield return issue;
        }

        foreach (var issue in PurchaseIssues(creation, result))
        {
            yield return issue;
        }

        if (string.IsNullOrWhiteSpace(creation.Name))
        {
            yield return new(CharacterCreation.SummaryStep, "name", "Escribe el nombre del personaje.", CanAllow: false, IsMissing: true);
        }

        if (result.PointsLeft < 0)
        {
            yield return new(CharacterCreation.SummaryStep, "points", $"Faltan {-result.PointsLeft} PC: quita algún gasto.", CanAllow: false);
        }
    }

    private static IEnumerable<CreationIssue> QuirkIssues(CharacterCreation creation)
    {
        const int step = CharacterCreation.QuirksStep;
        if (creation.QuirksRolled)
        {
            if (creation.DeclaredQuirks is < 0 or > MaxDeclaredQuirks)
            {
                yield return new(step, $"quirks:declared:{creation.DeclaredQuirks}", $"Se declaran hasta {MaxDeclaredQuirks} tiradas (MJ p. 75).");
            }

            if (creation.Quirks.Count != creation.DeclaredQuirks)
            {
                yield return new(step, $"quirks:count:{creation.DeclaredQuirks}:{creation.Quirks.Count}", $"Hay {creation.Quirks.Count} resultados y {creation.DeclaredQuirks} tiradas declaradas.");
            }
        }
        else
        {
            if (creation.Quirks.Count(quirk => !quirk.Major) is > 2 and var minor)
            {
                yield return new(step, $"quirks:minor:{minor}", "Se eligen hasta dos menores (MJ p. 75).");
            }

            if (creation.Quirks.Count(quirk => quirk.Major) is > 1 and var major)
            {
                yield return new(step, $"quirks:major:{major}", "Se elige hasta uno mayor (MJ p. 75).");
            }
        }
    }

    private IEnumerable<CreationIssue> PurchaseIssues(CharacterCreation creation, CreationResult result)
    {
        const int step = CharacterCreation.PurchasesStep;
        var bought = OwnedSkills(creation);
        foreach (var item in creation.Skills)
        {
            if (item.Suite is not null)
            {
                foreach (var issue in SuiteIssues(creation, item, item.Suite, result))
                {
                    yield return issue;
                }

                continue;
            }

            if (!_skills.TryGetValue(item.Slug, out var skill))
            {
                yield return new(step, $"skill:{item.Slug}:gone", $"{item.Name}: ya no está en los datos; quítala o apúntala a mano.", CanAllow: false);
                continue;
            }

            if (skill.Cost is null)
            {
                yield return new(step, $"skill:{item.Slug}:cost", $"{item.Name}: su coste está pendiente de verificar; apúntalo a mano.");
            }

            if (!AllowsClass(skill, result.Classes))
            {
                yield return new(step, $"skill:{item.Slug}:class:{string.Join('+', creation.Classes)}", $"{item.Name}: solo para {string.Join(", ", skill.Classes)}.");
            }
            else if (ClassCondition(skill, result.Classes) is { } condition)
            {
                yield return new(step, $"skill:{item.Slug}:condition", $"{item.Name}: comprueba que cumples lo que pide: {condition}.");
            }

            var requirement = string.Concat(skill.Prerequisite.Segments.Select(segment => segment.Text));
            switch (CheckPrerequisite(skill, bought))
            {
                case PrerequisiteStatus.Missing:
                    yield return new(step, $"skill:{item.Slug}:missing", $"{item.Name}: necesita {requirement}.");
                    break;
                case PrerequisiteStatus.Unknown:
                    yield return new(step, $"skill:{item.Slug}:check", $"{item.Name}: comprueba que cumples su requisito: {requirement}.");
                    break;
                default:
                    break;
            }

            if (HasNoMastery(skill) ? item.Rolls.Count > 1 : item.Rolls.Any(roll => roll is null))
            {
                yield return HasNoMastery(skill)
                    ? new(step, $"skill:{item.Slug}:once", $"{item.Name}: no tiene maestría, así que basta pagarla una vez.")
                    : new(step, $"skill:{item.Slug}:roll", $"{item.Name}: falta tirar su maestría.", CanAllow: false, IsMissing: true);
            }

            // Pagar otra vez cuando ya se llega al 125 % tira los PC.
            if (item.Rolls.Count > 1 && Mastery(item with { Rolls = [.. item.Rolls.SkipLast(1)] }, result) == SkillRules.MaxMastery)
            {
                yield return new(step, $"skill:{item.Slug}:max", $"{item.Name}: ya estaba en {SkillRules.MaxMastery} %; el último pago no sirve (MJ p. 101).");
            }
        }

        foreach (var slug in creation.Talents)
        {
            if (!_talents.TryGetValue(slug, out var talent))
            {
                yield return new(step, $"talent:{slug}:gone", $"El talento «{slug}» ya no está en los datos; quítalo o apúntalo a mano.", CanAllow: false);
            }
            else if (result.Race is { } race && !talent.Races.Contains(race.Slug) && !talent.FreeFor.Contains(race.Slug))
            {
                yield return new(step, $"talent:{slug}:{race.Slug}", $"{talent.Name}: no es para la raza elegida ({race.Name}).");
            }
        }
    }

    /// <summary>Avisos de un conjunto. No se piden los requisitos de sus habilidades (HJ 4.05 p. 10).</summary>
    private IEnumerable<CreationIssue> SuiteIssues(CharacterCreation creation, CreationSkill item, SheetSuite suite, CreationResult result)
    {
        const int step = CharacterCreation.PurchasesStep;
        if (suite.Cost is null)
        {
            yield return new(step, $"skill:{item.Key}:cost", $"{item.Name}: su coste está pendiente de verificar; apúntalo a mano.");
        }

        if (!AllowsClass(suite, result.Classes))
        {
            yield return new(step, $"skill:{item.Key}:class:{string.Join('+', creation.Classes)}", suite.Classes.Count == 0
                ? $"{item.Name}: no consta qué clases pueden aprender el conjunto entero."
                : $"{item.Name}: solo para {string.Join(", ", suite.Classes)}.");
        }
        else if (ClassCondition(suite.Classes, result.Classes) is { } condition)
        {
            yield return new(step, $"skill:{item.Key}:condition", $"{item.Name}: comprueba que cumples lo que pide: {condition}.");
        }

        if (item.Rolls.Any(roll => roll is null))
        {
            yield return new(step, $"skill:{item.Key}:roll", $"{item.Name}: falta tirar su maestría.", CanAllow: false, IsMissing: true);
        }

        if (item.Rolls.Count > 1 && Mastery(item with { Rolls = [.. item.Rolls.SkipLast(1)] }, result) == SkillRules.MaxMastery)
        {
            yield return new(step, $"skill:{item.Key}:max", $"{item.Name}: ya estaba en {SkillRules.MaxMastery} %; el último pago no sirve (MJ p. 101).");
        }
    }

    /// <summary>Avisos que impiden terminar: los que el máster no ha permitido o no se pueden permitir.</summary>
    public static IReadOnlyList<CreationIssue> Blocking(CharacterCreation creation, CreationResult result) =>
        [.. result.Issues.Where(issue => !issue.CanAllow || !creation.Allowed.Contains(issue.Key))];

    // ---- Terminar ----

    /// <summary>Crea la ficha normal, o nulo si queda algo por resolver (FR-008).</summary>
    public Character? Finish(CharacterCreation creation, string id, DateTimeOffset now)
    {
        var result = Evaluate(creation);
        if (Blocking(creation, result).Count > 0)
        {
            return null;
        }

        var race = result.Race!;
        var talents = data.Talents
            .Where(talent => creation.Talents.Contains(talent.Slug) || talent.FreeFor.Contains(race.Slug))
            .Select(talent => talent.FreeFor.Contains(race.Slug) ? $"{talent.Name} (por su raza)" : talent.Name);
        var advanced = AdvancedSheet.Empty
            .With("identity.sex", creation.Sex == CharacterSex.Female ? "Femenino" : "Masculino")
            .With("talents.talents", string.Join("\n", talents))
            .With("talents.quirks", string.Join("\n", creation.Quirks.Select(quirk => $"{quirk.Name} ({(quirk.Major ? "mayor" : "menor")})")))
            .Clean();

        return new Character
        {
            Id = id,
            Name = creation.Name!.Trim(),
            Race = race.Name,
            Class = string.Join("/", result.Classes.Select(item => item.Name)),
            Level = 1,
            Alignment = string.IsNullOrWhiteSpace(creation.Alignment) ? null : creation.Alignment.Trim(),
            Abilities = AllAbilities.Aggregate(CharacterAbilities.Empty, (all, ability) => all.With(ability, ForSheet(result.Final[ability]))),
            Honor = result.Honor,
            HonorDie = result.HonorDie,
            Skills = [.. creation.Skills.Select(bought => ToSheet(bought, result))],
            Equipment = result.Gold > 0 ? $"{result.Gold} po de los PC que sobraron" : null,
            Notes = Summary(creation, result),
            Advanced = advanced,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>En la ficha la fracción va de 0 a 99, y 100 se escribe «00», como en los dados.</summary>
    private static AbilityScore ForSheet(AbilityScore score) => score.Fraction == 100 ? score with { Fraction = 0 } : score;

    private CharacterSkill ToSheet(CreationSkill bought, CreationResult result) =>
        new(bought.Slug, bought.Name, Points: CostOf(bought, result.Race, result.Classes) * bought.Rolls.Count)
        {
            Suite = bought.Suite,
            Improvements = [.. bought.Rolls.OfType<SkillImprovement>()],
        };

    private static string Summary(CharacterCreation creation, CreationResult result)
    {
        var lines = new List<string> { "Creación del personaje" };
        lines.AddRange(creation.Entries.Where(entry => entry.Points == 0 || entry.Honor != 0).Select(entry => entry.Honor == 0 ? $"- {entry.Text}" : $"- {entry.Text}: {Signed(entry.Honor)} de Honor"));
        lines.Add("Puntos de Construcción:");
        lines.AddRange(result.Movements.Select(movement => $"- {movement.Text}: {Signed(movement.Points)}"));
        lines.Add($"- Sobran {result.PointsLeft}: {result.Gold} po");
        var allowed = result.Issues.Where(issue => creation.Allowed.Contains(issue.Key)).ToList();
        if (allowed.Count > 0)
        {
            lines.Add("Permitido por el Máster:");
            lines.AddRange(allowed.Select(issue => $"- {issue.Text}"));
        }

        return string.Join("\n", lines);
    }

    private static string Signed(int value) => value > 0 ? $"+{value.ToString(CultureInfo.InvariantCulture)}" : value.ToString(CultureInfo.InvariantCulture).Replace('-', '−');
}
