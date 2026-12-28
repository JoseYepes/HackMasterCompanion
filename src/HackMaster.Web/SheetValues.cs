using System.Globalization;
using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>Textos de lo que la ficha calcula (F032), iguales en pantalla, al imprimir y en las fichas compartidas.</summary>
public static class SheetValues
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>«15/47», o «15/47 (temporal +3: 18/47)» si tiene un modificador temporal.</summary>
    public static string Score(Character character, Ability ability)
    {
        var (written, current) = (character.Abilities[ability], character.EffectiveAbilities[ability]);
        return written == current ? written.ToString() : $"{written} (temporal {Signed(current.Score!.Value - written.Score!.Value)}: {current})";
    }

    /// <summary>Un ajuste de característica: lo escrito a mano o, si no, el de la tabla.</summary>
    public static string? Adjustment(Character character, string key) =>
        character.Advanced?.Get(key) is { } written && !string.IsNullOrWhiteSpace(written) ? written : AbilityTables.All(character.EffectiveAbilities).GetValueOrDefault(key);

    public static string Signed(int value) => value.ToString("+0;−0;0", CultureInfo.InvariantCulture);

    public static string Pounds(decimal weight) => $"{weight.ToString("0.##", Spanish)} lb";

    /// <summary>«Lleva 14,5 lb (5 de la ropa); transporta 86 lb sin estorbo».</summary>
    public static string Load(CarriedLoad load) =>
        $"Lleva {Pounds(load.Total)} ({CarriedLoad.Clothes} de la ropa)" + (load.Limits is { } limits ? $"; transporta {Pounds(limits.None)} sin estorbo" : null);

    /// <summary>Lo marcado que no se ha podido sumar, para que el total no engañe; nulo si se ha sumado todo.</summary>
    public static string? NotAdded(CarriedLoad load)
    {
        var parts = new List<string>();
        if (load.Unreadable.Count > 0)
        {
            parts.Add($"{string.Join(", ", load.Unreadable)} (su peso no se entiende como un número de libras)");
        }

        if (load.WithoutWeight > 0)
        {
            parts.Add(load.WithoutWeight == 1 ? "1 fila sin peso escrito" : $"{load.WithoutWeight} filas sin peso escrito");
        }

        return parts.Count == 0 ? null : $"No se suma: {string.Join(" y ", parts)}.";
    }

    /// <summary>El peso en un texto, para imprimir y compartir; nulo si no lleva nada apuntado.</summary>
    public static string? Summary(Character character) =>
        CarriedLoad.Of(character) is var load && (load.Items > 0 || NotAdded(load) is not null)
            ? string.Join(" ", new[] { $"{Load(load)}.", Overload(load), NotAdded(load) }.Where(text => text is not null))
            : null;

    /// <summary>Aviso si lleva más de lo que transporta, con los efectos de la p. 121 del MJ; nulo si no.</summary>
    public static string? Overload(CarriedLoad load) => (load.Encumbrance, load.Limits) switch
    {
        (Encumbrance.Light, { } limits) => $"Estorbo ligero (hasta {Pounds(limits.Light)}): pierde un tercio del movimiento.",
        (Encumbrance.Moderate, { } limits) => $"Estorbo moderado (hasta {Pounds(limits.Moderate)}): la mitad del movimiento y −1 al ataque.",
        (Encumbrance.Heavy, { } limits) => $"Estorbo pesado (hasta {Pounds(limits.Heavy)}): pierde dos tercios del movimiento, −2 al ataque y la CA empeora en 1.",
        (Encumbrance.Severe, { } limits) => $"Estorbo severo (hasta {Pounds(limits.Severe)}): movimiento 1, −4 al ataque y la CA empeora en 3.",
        (Encumbrance.Impossible, { } limits) => $"Es más de lo que puede llevar: el máximo es {Pounds(limits.Severe)}.",
        _ => null,
    };
}
