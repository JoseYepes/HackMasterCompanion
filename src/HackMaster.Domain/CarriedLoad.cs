using System.Globalization;
using System.Text.RegularExpressions;

namespace HackMaster.Domain;

/// <summary>Estorbo por el peso que se lleva (tabla 9Y, MJ p. 121).</summary>
public enum Encumbrance
{
    None,
    Light,
    Moderate,
    Heavy,
    Severe,

    /// <summary>Más de lo que permite la carga severa.</summary>
    Impossible,
}

/// <summary>Los máximos de cada estorbo, en libras; <paramref name="None"/> es el peso transportado de la tabla 1A.</summary>
public sealed record LoadLimits(int None, int Light, int Moderate, int Heavy, int Severe)
{
    public Encumbrance For(decimal weight) =>
        weight <= None ? Encumbrance.None
        : weight <= Light ? Encumbrance.Light
        : weight <= Moderate ? Encumbrance.Moderate
        : weight <= Heavy ? Encumbrance.Heavy
        : weight <= Severe ? Encumbrance.Severe
        : Encumbrance.Impossible;
}

/// <summary>El peso que lleva encima un personaje: armas y equipo marcados, más la ropa (MJ p. 121).</summary>
public sealed partial record CarriedLoad(decimal Items, IReadOnlyList<string> Unreadable, int NotCarried, int WithoutWeight, LoadLimits? Limits)
{
    /// <summary>Lo que se suma por la ropa puesta (MJ p. 121).</summary>
    public const int Clothes = 5;

    public decimal Total => Items + Clothes;

    /// <summary>Nulo si no se sabe la FUE.</summary>
    public Encumbrance? Encumbrance => Limits?.For(Total);

    /// <summary>
    /// Suma las filas marcadas. <see cref="Unreadable"/> son las marcadas cuyo peso no es un número y
    /// <see cref="NotCarried"/>, cuántas tienen peso y no están marcadas; <see cref="WithoutWeight"/>, cuántas están marcadas sin peso.
    /// </summary>
    public static CarriedLoad Of(Character character)
    {
        var items = 0m;
        var unreadable = new List<string>();
        var notCarried = 0;
        var withoutWeight = 0;
        foreach (var row in SheetLayout.WeightLists.SelectMany(list => character.Advanced?.Rows(list) ?? []))
        {
            var text = row.GetValueOrDefault("weight");
            var carried = !string.IsNullOrWhiteSpace(row.GetValueOrDefault(SheetLayout.Carried));
            if (string.IsNullOrWhiteSpace(text))
            {
                // Una fila recién añadida y sin nombre todavía no es nada.
                withoutWeight += carried && row.Any(cell => cell.Key != SheetLayout.Carried && !string.IsNullOrWhiteSpace(cell.Value)) ? 1 : 0;
            }
            else if (!carried)
            {
                notCarried++;
            }
            else if (Weight(text) is { } weight)
            {
                items += weight;
            }
            else
            {
                unreadable.Add(row.GetValueOrDefault("item") ?? row.GetValueOrDefault("name") ?? text.Trim());
            }
        }

        // El peso transportado escrito a mano en la ficha avanzada manda sobre la tabla, como los demás ajustes.
        var written = character.Advanced?.Get("abilities.str.carried") is { } byHand && Weight(byHand) is { } limit and >= 1 ? (int)limit : (int?)null;
        return new(items, unreadable, notCarried, withoutWeight, (written ?? AbilityTables.CarriedWeight(character.EffectiveAbilities.FUE)) is { } none ? LimitsFor(none) : null);
    }

    /// <summary>
    /// Tabla 9Y (MJ p. 121): 1,25, 1,5, 2 y 3 veces el peso transportado, redondeados. Las filas de FUE 1 a 3 no
    /// siguen esa cuenta y van aparte.
    /// </summary>
    public static LoadLimits LimitsFor(int carried) => carried switch
    {
        1 => new(1, 3, 5, 7, 9),
        2 => new(2, 4, 6, 8, 10),
        3 => new(3, 5, 7, 9, 11),
        4 => new(4, 6, 8, 10, 12),
        5 => new(5, 7, 9, 11, 15),
        _ => new(carried, Rounded(carried * 1.25m), Rounded(carried * 1.5m), carried * 2, carried * 3),
    };

    /// <summary>Lee un peso escrito a mano, en libras: «3», «3,5», «3.5 lb», «1/2» o «1 1/2»; nulo si no es un peso. «1.500»
    /// tampoco: no se sabe si son mil quinientas.</summary>
    public static decimal? Weight(string text)
    {
        var normalized = text.Replace("½", " 1/2", StringComparison.Ordinal).Replace("¼", " 1/4", StringComparison.Ordinal).Replace("¾", " 3/4", StringComparison.Ordinal);
        var match = WeightText().Match(normalized);
        if (!match.Success || (!match.Groups["whole"].Success && !match.Groups["top"].Success))
        {
            return null;
        }

        var weight = match.Groups["whole"].Success ? Number(match.Groups["whole"].Value) : 0;
        if (match.Groups["top"].Success)
        {
            var bottom = Number(match.Groups["bottom"].Value);
            if (bottom == 0)
            {
                return null;
            }

            weight += Number(match.Groups["top"].Value) / bottom;
        }

        return weight;
    }

    private static decimal Number(string text) => decimal.Parse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private static int Rounded(decimal weight) => (int)Math.Round(weight, MidpointRounding.AwayFromZero);

    [GeneratedRegex(@"^\s*(?:(?<whole>[0-9]{1,7}(?:[.,][0-9]{1,2})?)(?![0-9/]))?\s*(?:(?<top>[0-9]{1,3})/(?<bottom>[0-9]{1,3}))?\s*(?:lbs?|libras?)?\.?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WeightText();
}
