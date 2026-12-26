using System.Globalization;
using HackMaster.Domain;
using Microsoft.AspNetCore.Components;

namespace HackMaster.Web;

/// <summary>Lectura de lo que se escribe en los campos de las fichas.</summary>
public static class FormInput
{
    public static string? Text(ChangeEventArgs args) => args.Value?.ToString() is { Length: > 0 } text ? text : null;

    /// <summary>
    /// El número escrito, o nulo si está vacío; si no es un entero, lo apunta en <paramref name="invalid"/>
    /// (clave del campo → nombre que se muestra) para no guardar mientras siga así.
    /// </summary>
    public static int? Number(ChangeEventArgs args, IDictionary<string, string> invalid, string key, string label)
    {
        var text = args.Value?.ToString()?.Trim();
        invalid.Remove(key);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        invalid[key] = label;
        return null;
    }

    /// <summary>Lo que impide guardar una ficha, o nulo.</summary>
    public static string? Problem(Character character, IReadOnlyDictionary<string, string> invalid) =>
        invalid.Count > 0 ? $"«{invalid.Values.First()}» debe ser un número entero." : character.Problems().FirstOrDefault();
}
