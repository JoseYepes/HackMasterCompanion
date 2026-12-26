using System.Globalization;
using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>Textos de los libros de conjuros para la interfaz (F024).</summary>
public static class BookText
{
    public static string Kind(BookKind kind) => kind switch
    {
        BookKind.Travel => "De viaje",
        BookKind.NonStandard => "No normal",
        _ => "Normal",
    };

    public static string Spells(int count) => count == 1 ? "1 conjuro" : $"{count} conjuros";

    /// <summary>«12 de 64 páginas», o solo las usadas si el libro no dice cuántas tiene.</summary>
    public static string Pages(SpellBook book)
    {
        var used = BookRules.UsedPages(book);
        return book.Pages is { } pages ? $"{used} de {pages} páginas" : used == 1 ? "1 página" : $"{used} páginas";
    }

    public static string Level(int level) => level == 0 ? "truco" : $"nivel {level}";

    /// <summary>Número con coma decimal y sin ceros de más: «36,5».</summary>
    public static string Decimal(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>Los bonificadores a las salvaciones que no son cero, o «ninguno».</summary>
    public static string Saves(BookSaves saves)
    {
        var parts = new (int Value, string To)[]
        {
            (saves.All, "a todas"),
            (saves.Blows, "contra golpes normales y aplastantes"),
            (saves.Acid, "contra ácido"),
            (saves.Fire, "contra fuego"),
            (saves.Liquids, "contra líquidos"),
        };
        var text = string.Join("; ", parts.Where(part => part.Value != 0).Select(part => $"{part.Value.ToString("+0;−0", CultureInfo.InvariantCulture)} {part.To}"));
        return text.Length == 0 ? "ninguno" : text;
    }
}
