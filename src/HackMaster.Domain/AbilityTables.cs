using System.Globalization;

namespace HackMaster.Domain;

/// <summary>Un valor que sale de una característica. La clave es la del mismo ajuste en la ficha avanzada.</summary>
public sealed record AbilityEffect(string Key, string Label, string Value);

/// <summary>
/// Tablas 1A a 1G (MJ pp. 16 a 21, con las erratas): lo que da cada puntuación de una característica. Cada
/// puntuación tiene dos filas: hasta la fracción 50 y desde la 51. Sin fracción se usa la primera; «00» vale 100.
/// </summary>
public static class AbilityTables
{
    public const int Min = 1;

    public const int Max = 25;

    private const string Dash = "—";

    private static readonly IReadOnlyDictionary<string, string> Labels = SheetLayout.Sections
        .Single(section => section.Id == "abilities").Blocks.OfType<SheetFields>().SelectMany(block => block.Fields)
        .ToDictionary(field => field.Key, field => field.Label);

    /// <summary>Tabla 1A (MJ p. 16): dar, daño, transportado, máximo, abrir puertas (y atrancadas) y DB/LV. Dos filas por puntuación.</summary>
    private static readonly string[] Strength =
    [
        "-3 -8 1 3 1 0", "-3 -8 2 4 1 0", "-3 -7 3 5 1 0", "-3 -7 4 7 1 0", "-3 -6 5 10 2 0", "-3 -6 7 20 2 0",
        "-2 -5 9 25 3 0", "-2 -5 11 30 3 0", "-2 -4 13 35 3 0", "-2 -4 15 40 4 0", "-2 -3 18 55 4 0", "-2 -3 21 60 4 0",
        "-1 -2 24 70 4 0", "-1 -2 27 80 5 0", "-1 -1 30 90 5 1", "-1 -1 33 95 5 1", "0 -1 36 100 5 1", "0 -1 39 110 6 1",
        "0 0 43 115 6 2", "0 0 47 125 6 3", "0 0 51 130 6 4", "0 0 55 135 7 4", "0 +1 59 140 7 5", "0 +1 63 145 7 5",
        "+1 +1 67 150 7 6", "+1 +1 71 160 8 6", "+1 +2 76 170 8 7", "+1 +2 81 175 8 8", "+1 +3 86 185 9 9", "+1 +3 91 190 9 10",
        "+2 +4 97 195 10 11", "+2 +4 103 220 10 12", "+2 +5 109 255 11 15", "+2 +5 115 290 11 20", "+3 +6 130 350 12(3) 25", "+3 +6 160 480 14(6) 35",
        "+3 +7 200 640 15(8) 50", "+3 +7 300 660 16(9) 55", "+3 +8 400 700 17(10) 60", "+3 +8 500 725 17(11) 65", "+4 +9 600 810 17(12) 70", "+4 +9 700 865 18(13) 75",
        "+4 +10 800 970 18(14) 80", "+4 +10 900 1050 18(15) 85", "+5 +11 1000 1130 18(16) 90", "+5 +11 1100 1320 19(16) 95", "+6 +12 1200 1440 19(16) 97", "+6 +14 1300 1540 19(17) 98",
        "+7 +14 1500 1750 19(18) 99", "+7 +14 1500 1750 19(18) 99",
    ];

    /// <summary>Tabla 1B (MJ p. 17): defensa, reacción y ataque a distancia. Dos filas por puntuación.</summary>
    private static readonly string[] Dexterity =
    [
        "+5 -5 -6", "+5 -5 -5", "+4 -5 -5", "+4 -4 -5", "+4 -4 -4", "+3 -4 -4", "+3 -3 -4", "+3 -3 -3", "+2 -3 -3", "+2 -2 -3",
        "+2 -2 -2", "+1 -2 -2", "+1 -1 -2", "+1 -1 -1", "0 -1 -1", "0 0 -1", "0 0 0", "0 0 0", "0 0 0", "0 0 0",
        "0 0 0", "0 0 0", "0 0 0", "0 0 +1", "0 +1 +1", "-1 +1 +1", "-1 +1 +2", "-1 +2 +2", "-2 +2 +2", "-2 +2 +3",
        "-2 +3 +3", "-3 +3 +3", "-3 +3 +4", "-3 +4 +4", "-4 +4 +4", "-4 +4 +5", "-4 +5 +5", "-5 +5 +5", "-5 +5 +6", "-5 +6 +6",
        "-6 +6 +6", "-6 +6 +7", "-6 +7 +7", "-7 +7 +7", "-7 +7 +8", "-7 +8 +8", "-8 +8 +8", "-8 +8 +9", "-8 +9 +9", "-8 +9 +9",
    ];

    /// <summary>Tabla 1C (MJ p. 18): PG, shock, resurrección, venenos y enfermedad. La curación va aparte.</summary>
    private static readonly string[] Constitution =
    [
        "-5 25 30 -2 +30", "-4 30 35 -1 +25", "-4 35 40 0 +20", "-3 40 45 0 +15", "-3 45 50 0 +10", "-2 50 55 0 +5", "-2 55 60 0 0", "-1 60 65 0 -5", "-1 65 70 0 -10",
        "0 70 75 0 -20", "0 75 80 0 -25", "+1 80 85 0 -30", "+1 85 90 0 -35", "+2 88 92 0 -40", "+2 90 94 0 -45", "+3 95 96 0 -50", "+3 97 98 0 -55", "+4 99 100 0 -60",
        "+4 99 100 +1 -65", "+5 99 100 +1 -70", "+5 99 100 +2 -75", "+6 99 100 +2 -85", "+6 99 100 +3 -90", "+7 99 100 +3 -95", "+7 100 100 +4 -99",
    ];

    /// <summary>Tabla 1D (MJ p. 18): idiomas, nivel de conjuros, aprendizaje, conjuros por nivel, ilusiones y fallo. INT 18 tiene dos filas.</summary>
    private static readonly string[] Intelligence =
    [
        "0|—|1|—|—|—", "1|—|5|—|—|—", "1|—|10|—|—|—", "1|—|15|—|—|—", "1|—|20|—|—|—", "1|—|25|—|—|—", "1|—|30|—|—|—", "1|Trucos|30|5|—|35 %", "2|4.º|35|6|—|20 %",
        "2|5.º|40|7|—|15 %", "2|5.º|45|7|—|10 %", "3|6.º|50|7|—|5 %", "3|6.º|55|9|—|0 %", "4|7.º|60|9|—|0 %", "4|7.º|65|11|—|0 %", "5|8.º|70|11|—|0 %", "6|8.º|75|14|—|0 %",
        "7|9.º|85|18|—|0 %", "7|9.º|90|20|Trucos|0 %", "8|9.º|95|Todos|1.er nivel|0 %", "9|9.º|96|Todos|2.º nivel|0 %", "10|9.º|97|Todos|3.er nivel|0 %",
        "11|9.º|98|Todos|4.º nivel|0 %", "12|9.º|99|Todos|5.º nivel|0 %", "15|9.º|100|Todos|6.º nivel|0 %", "20|9.º|100|Todos|7.º nivel|0 %",
    ];

    /// <summary>
    /// Tabla 1E (MJ p. 19): defensa mágica, niveles de los conjuros de bonificación que añade la fila, fallo, inmunidades
    /// que añade y mejora. SAB 18 tiene dos filas.
    /// </summary>
    private static readonly string[] Wisdom =
    [
        "-6||80||0", "-4||60||0", "-3||50||1", "-2||45||2", "-1||40||3", "-1||35||3", "-1||30||4", "0||25||4", "0||20||5", "0||15||5", "0||10||5", "0||5||5",
        "0|1|0||5", "0|1|0||6", "+1|2|0||7", "+2|2|0||8", "+3|3|0||9", "+4|4|0||10", "+4|5|0|hacer amigos|11",
        "+4|1 3|0|hechizar persona, hipnotismo, orden imperiosa, provocar miedo|12", "+4|2 4|0|dar zut-to, olvidar, rayo de debilitamiento, retener persona|13", "+4|3 5|0|miedo|14",
        "+4|4 5|0|confusión, emoción, hechizar monstruo, pifia, sugestión|15", "+4|1 6|0|búsqueda, caos, debilidad mental, retener monstruo, urna mágica|16",
        "+4|5 6|0|geas, sugestionar a las masas, cetro de soberanía|18", "+4|6 7|0|antipatía/simpatía, conjuro de muerte, hechizar a las masas|20",
    ];

    /// <summary>Tabla 1F (MJ p. 20): allegados, lealtad y reacción.</summary>
    private static readonly string[] Charisma =
    [
        "0 -8 -7", "1 -7 -6", "1 -6 -5", "1 -5 -4", "2 -4 -3", "2 -3 -2", "3 -2 -1", "3 -1 0", "4 0 0", "4 0 0", "4 0 0", "5 0 0", "5 0 +1", "6 +1 +2", "7 +3 +3", "8 +4 +5",
        "10 +6 +6", "15 +8 +7", "18 +10 +8", "20 +12 +9", "25 +14 +10", "30 +16 +11", "35 +18 +12", "40 +20 +13", "45 +20 +14",
    ];

    /// <summary>Los valores de una puntuación, en el orden de la ficha; vacío si no se ha escrito o no está en la tabla.</summary>
    public static IReadOnlyList<AbilityEffect> For(Ability ability, AbilityScore value)
    {
        if (value.Score is not { } score)
        {
            return [];
        }

        // La tabla 1G empieza por debajo de cero: el Aspecto puede ser negativo.
        if (ability != Ability.ASP && score is < Min or > Max)
        {
            return [];
        }

        var upper = IsUpperHalf(value);
        return ability switch
        {
            Ability.FUE => ForStrength(Strength[Row(score, upper)].Split(' ')),
            Ability.DES => Effects("dex", ("defense", 0), ("reaction", 1), ("missile", 2))(Dexterity[Row(score, upper)].Split(' ')),
            Ability.CON => ForConstitution(score, Constitution[score - 1].Split(' ')),
            Ability.INT => ForIntelligence(score, Intelligence[SplitAt18(score, upper)].Split('|')),
            Ability.SAB => ForWisdom(SplitAt18(score, upper)),
            Ability.CAR when score == 1 => [Effect("cha.henchmen", "0 (siempre puede tener un compinche)"), Effect("cha.loyalty", "-8"), Effect("cha.reaction", "-7")],
            Ability.CAR => Effects("cha", ("henchmen", 0), ("loyalty", 1), ("reaction", 2))(Charisma[score - 1].Split(' ')),
            Ability.ASP => [Effect("com.effect", Comeliness(score))],
            _ => throw new ArgumentOutOfRangeException(nameof(ability)),
        };
    }

    /// <summary>Todos los valores de una ficha, con sus modificadores temporales; clave de la ficha avanzada → valor.</summary>
    public static IReadOnlyDictionary<string, string> All(CharacterAbilities abilities) =>
        Enum.GetValues<Ability>().SelectMany(ability => For(ability, abilities[ability])).ToDictionary(effect => effect.Key, effect => effect.Value);

    /// <summary>Peso que transporta sin estorbo, en libras (tabla 1A); nulo si la FUE no está en la tabla.</summary>
    public static int? CarriedWeight(AbilityScore strength) => strength.Score is { } score and >= Min and <= Max
        ? int.Parse(Strength[Row(score, IsUpperHalf(strength))].Split(' ')[2], CultureInfo.InvariantCulture)
        : null;

    private static bool IsUpperHalf(AbilityScore value) => value.Fraction is 0 or > 50;

    private static int Row(int score, bool upper) => ((score - 1) * 2) + (upper ? 1 : 0);

    /// <summary>Fila de las tablas 1D y 1E, en las que solo el 18 está partido en dos.</summary>
    private static int SplitAt18(int score, bool upper) => score - 1 + (score > 18 || (score == 18 && upper) ? 1 : 0);

    private static AbilityEffect Effect(string key, string value) => new($"abilities.{key}", Labels[$"abilities.{key}"], value);

    private static Func<string[], IReadOnlyList<AbilityEffect>> Effects(string group, params (string Key, int Column)[] columns) =>
        row => [.. columns.Select(column => Effect($"{group}.{column.Key}", row[column.Column]))];

    private static IReadOnlyList<AbilityEffect> ForStrength(string[] row) =>
    [
        Effect("str.hit", row[0]), Effect("str.damage", row[1]), Effect("str.carried", $"{row[2]} lb"), Effect("str.max", $"{row[3]} lb"),
        Effect("str.doors", row[4]), Effect("str.bars", $"{row[5]} %"),
    ];

    private static IReadOnlyList<AbilityEffect> ForConstitution(int score, string[] row) =>
    [
        Effect("con.hp", score switch
        {
            20 => $"{row[0]} (los 1 de los DG cuentan como 2)",
            21 or 22 => $"{row[0]} (los 1 y 2 de los DG cuentan como 3)",
            >= 23 => $"{row[0]} (los 1, 2 y 3 de los DG cuentan como 4)",
            _ => row[0],
        }),
        Effect("con.shock", $"{row[1]} %"), Effect("con.resurrection", $"{row[2]} %"), Effect("con.poison", row[3]),
        Effect("con.immunity", $"{row[4]} %"),
        Effect("con.healing", score switch
        {
            1 => "Cura 1 PG cada 2 semanas",
            2 => "Cura 1 PG por semana",
            <= 6 => "Cura 1 PG cada 2 días",
            <= 17 => "Cura 1 PG por día",
            18 => "Cura 1 PG cada 18 horas",
            19 => "Cura 1 PG cada 12 horas",
            25 => "Regenera 1 PG por turno",
            _ => $"Regenera 1 PG cada {26 - score} turnos",
        }),
    ];

    private static IReadOnlyList<AbilityEffect> ForIntelligence(int score, string[] row) =>
    [
        Effect("int.languages", row[0]), Effect("int.spellLevel", row[1]), Effect("int.learning", score <= 7 ? $"{row[2]} % (solo habilidades y competencias)" : $"{row[2]} %"),
        Effect("int.spellsPerLevel", row[3]), Effect("int.illusions", row[4].EndsWith("nivel", StringComparison.Ordinal) ? $"Hasta {row[4]}" : row[4]), Effect("int.failure", row[5]),
    ];

    /// <summary>Los conjuros de bonificación y las inmunidades de las filas anteriores se conservan (MJ p. 20).</summary>
    private static IReadOnlyList<AbilityEffect> ForWisdom(int last)
    {
        var rows = Wisdom.Take(last + 1).Select(row => row.Split('|')).ToList();
        var row = rows[last];
        var bonus = rows.SelectMany(item => item[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)).GroupBy(level => level)
            .OrderBy(level => level.Key, StringComparer.Ordinal).Select(level => $"{level.Count()} de {level.Key}.º").ToList();
        var immunities = rows.Select(item => item[3]).Where(text => text.Length > 0).ToList();
        return
        [
            Effect("wis.defense", row[0]), Effect("wis.bonus", bonus.Count == 0 ? Dash : string.Join(", ", bonus)), Effect("wis.failure", $"{row[2]} %"),
            Effect("wis.immunity", immunities.Count == 0 ? Dash : string.Join(", ", immunities)), Effect("wis.improvement", $"{row[4]} %"),
        ];
    }

    /// <summary>Tabla 1G (MJ p. 21), con palabras propias.</summary>
    private static string Comeliness(int score) => score switch
    {
        <= -16 => "Causa horror",
        <= -9 => "Causa repugnancia",
        <= 0 => "Causa aversión",
        <= 6 => "Incomoda",
        <= 9 => "Mala primera impresión",
        <= 13 => "Sin efecto",
        <= 17 => "Despierta interés",
        <= 21 => "Atrae mucho",
        _ => "Fascina",
    };
}
