using System.Globalization;

namespace HackMaster.Domain;

/// <summary>
/// Tabla 5C (MJ p. 85): el Dado de Honor por nivel y Honor. El Honor de cada fila es su máximo (errata de la
/// p. 85): la fila 15 vale de 11 a 15. Interpretaciones del agente: el 10, que no está en ninguna fila, va
/// con la 15 (como al crear el personaje), y el «d0+1» impreso en la fila 55 es d10+1.
/// </summary>
public static class HonorDieTable
{
    public const int MaxLevel = 20;

    /// <summary>
    /// Honor, primer nivel que tiene dado (los anteriores son «1») y los dados desde ese nivel; «×n» repite. «4+» es
    /// d4+1 y «12++», d12+2. Honor 50 baja de d8+1 a d8 entre los niveles 5 y 6: así está impreso.
    /// </summary>
    private static readonly (int Honor, HonorDie[] Dice)[] Rows =
    [
        Row(15, 1, "3×20"),
        Row(20, 1, "4×20"),
        Row(25, 1, "3 4+×19"),
        Row(30, 1, "3 6×19"),
        Row(35, 2, "4+ 6 6 6+×16"),
        Row(40, 2, "4 6+ 6+ 6+ 8×15"),
        Row(45, 2, "3 6 6+ 6+ 8 8+×14"),
        Row(50, 2, "3 4+ 8 8+ 8 8+ 10×13"),
        Row(55, 3, "4+ 6+ 8 8+ 8+ 10 10+×12"),
        Row(60, 3, "4 6 8+ 8+ 8+ 10 10+ 12×11"),
        Row(65, 3, "4 4+ 8 8+ 10 10 10+ 12 12+×10"),
        Row(70, 3, "3 4+ 6+ 10 10 10+ 10+ 12 12+×9 12++"),
        Row(75, 3, "3 4 6+ 8+ 10 10+ 10+ 12 12+ 12+ 12++×7 20"),
        Row(80, 3, "3 4 6 8 10+ 10+ 12 12 12+ 12+ 12++×6 20 20"),
        Row(85, 4, "3 6 6+ 10 10+ 12 12+ 12+ 12++ 12++ 12++ 20×6"),
        Row(90, 4, "3 4+ 6+ 8+ 12 12 12+ 12+ 12++ 12++ 12++ 20×6"),
        Row(95, 4, "3 4+ 6 8+ 10+ 12 12+ 12++ 12++ 12++ 20×7"),
        Row(100, 5, "4+ 6 8 10 12+ 12+ 12++ 12++ 12++ 20×7"),
        Row(105, 5, "4 4+ 8 8+ 12 12+ 12++ 12++ 12++ 20×7"),
        Row(110, 5, "4 4+ 6+ 8+ 10+ 12++ 12++ 12++ 20×8"),
        Row(115, 5, "4 4+ 6+ 8 10+ 12+ 12++ 12++ 20×8"),
        Row(120, 5, "3 4 6+ 8 10 12 20×10"),
        Row(125, 5, "3 4 6 6+ 10 10+ 12++ 20×9"),
        Row(130, 5, "3 4 6 6+ 8+ 10+ 12+ 20×9"),
        Row(135, 5, "3 3 6 6+ 8+ 10 12 12++ 20×8"),
        Row(140, 6, "3 4+ 6 8+ 10 10+ 12+ 20×8"),
        Row(145, 6, "3 4+ 6 8 8+ 10+ 12 12++ 20×7"),
        Row(150, 6, "3 4+ 6 8 8+ 10 10+ 12+ 20×7"),
        Row(155, 7, "4+ 4+ 8 8+ 10 10+ 12 12++ 20×6"),
        Row(160, 7, "4 4+ 6+ 8 8+ 10 10+ 12+ 20×6"),
        Row(165, 7, "4 4+ 6+ 8 8+ 10 10+ 12 12++ 20×5"),
        Row(170, 7, "4 4+ 6+ 8 8+ 8+ 10 10+ 12+ 20×5"),
        Row(175, 7, "4 4 6+ 6+ 8 8+ 10 10+ 12 12++ 20×4"),
        Row(180, 7, "3 4 6 6+ 8 8+ 8+ 10 10+ 12+ 20×4"),
        Row(185, 7, "3 4 6 6+ 8 8 8+ 10 10+ 12 12++ 20×3"),
        Row(190, 7, "3 4 6 6+ 6+ 8 8+ 8+ 10 10+ 12+ 20×3"),
        Row(195, 7, "3 3 6 6 6+ 8 8 8+ 10 10+ 12 12++ 20 20"),
        Row(200, 7, "3 3 4+ 6 6+ 6+ 8 8+ 8+ 10 10+ 12+ 20 20"),
        Row(205, 7, "3 3 4+ 6 6+ 6+ 8 8 8+ 10 10+ 12 12++ 20"),
        Row(210, 7, "3 3 4+ 6 6 6+ 6+ 8 8+ 8+ 10 10+ 12+ 20"),
        Row(215, 7, "3 3 4+ 4+ 6 6+ 6+ 8 8 8+ 10 10+ 12 12++"),
        Row(220, 9, "4+ 4+ 6 6 6+ 6+ 8 8+ 8+ 10 10+ 12+"),
        Row(225, 9, "4 4+ 6 6 6+ 6+ 8 8 8+ 10 10+ 12"),
        Row(230, 9, "4 4+ 4+ 6 6 6+ 6+ 8 8+ 8+ 10 10+"),
        Row(235, 9, "4 4+ 4+ 6 6 6+ 6+ 8 8 8+ 10 10+"),
        Row(240, 9, "4 4 4+ 4+ 6 6 6+ 6+ 8 8+ 8+ 10"),
        Row(245, 9, "4 4 4+ 4+ 6 6 6+ 6+ 8 8 8+ 10"),
        Row(250, 9, "3 4 4+ 4+ 4+ 6 6 6+ 6+ 8 8+ 8+"),
        Row(255, 9, "3 4 4 4+ 4+ 6 6 6+ 6+ 8 8 8+"),
        Row(260, 9, "3 4 4 4+ 4+ 4+ 6 6 6+ 6+ 8 8+"),
        Row(265, 9, "3 3 4 4 4+ 4+ 6 6 6+ 6+ 8 8"),
        Row(270, 9, "3 3 4 4 4+ 4+ 4+ 6 6 6+ 6+ 8"),
        Row(275, 10, "3 4 4 4 4+ 4+ 6 6 6+ 6+ 8"),
        Row(280, 10, "3 4 4 4 4+ 4+ 4+ 6 6 6+ 6+"),
        Row(285, 10, "3 4 4 4 4 4+ 4+ 6 6 6+ 6+"),
        Row(290, 11, "3 4 4 4 4+ 4+ 4+ 6 6 6+"),
        Row(295, 11, "3 4 4 4 4 4+ 4+ 6 6 6+"),
        Row(300, 11, "3 3 4 4 4 4+ 4+ 4+ 6 6"),
        Row(305, 11, "3 3 4 4 4 4 4+ 4+ 6 6"),
        Row(310, 11, "3 3 3 4 4 4 4+ 4+ 4+ 6"),
        Row(315, 12, "3 3 4 4 4 4 4+ 4+ 6"),
        Row(320, 12, "3 3 3 4 4 4 4+ 4+ 4+"),
        Row(325, 13, "3 3 4 4 4 4 4+ 4+"),
        Row(330, 13, "3 3 3 4 4 4 4+ 4+"),
        Row(335, 14, "3 3 4 4 4 4 4+"),
        Row(340, 14, "3 3 3 4 4 4 4+"),
        Row(345, 15, "3 3 4 4 4 4"),
        Row(350, 15, "3 3 3 4 4 4"),
        Row(355, 16, "3 3 4 4 4"),
        Row(360, 16, "3 3 3 4 4"),
        Row(365, 17, "3 3 4 4"),
        Row(370, 17, "3 3 3 4"),
        Row(375, 18, "3 3 4"),
        Row(380, 18, "3 3 3"),
        Row(385, 19, "3 3"),
        Row(390, 19, "3 3"),
        Row(395, 20, "3"),
        Row(400, 20, "3"),
    ];

    /// <summary>
    /// El dado de ese nivel y ese Honor; nulo por debajo del nivel 1. Por encima del 20 vale la última columna. Un
    /// Honor menor de 10 no tiene fila: es «1», como al crear el personaje.
    /// </summary>
    public static HonorDie? For(int level, int honor)
    {
        if (level < 1)
        {
            return null;
        }

        if (honor < 10)
        {
            return new HonorDie(1);
        }

        foreach (var (max, dice) in Rows)
        {
            if (honor <= max)
            {
                return dice[Math.Min(level, MaxLevel) - 1];
            }
        }

        return new HonorDie(1);
    }

    private static (int Honor, HonorDie[] Dice) Row(int honor, int firstLevel, string text)
    {
        var dice = Enumerable.Repeat(new HonorDie(1), firstLevel - 1).Concat(text.Split(' ').SelectMany(Repeated)).ToArray();
        return dice.Length == MaxLevel ? (honor, dice) : throw new InvalidOperationException($"La fila {honor} de la tabla 5C tiene {dice.Length} niveles.");
    }

    private static IEnumerable<HonorDie> Repeated(string text)
    {
        var parts = text.Split('×');
        var sides = int.Parse(parts[0].TrimEnd('+'), CultureInfo.InvariantCulture);
        return Enumerable.Repeat(new HonorDie(sides, parts[0].Count(mark => mark == '+')), parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 1);
    }
}
