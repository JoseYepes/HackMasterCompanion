using System.Globalization;
using HackMaster.Domain;
using Microsoft.AspNetCore.Components;

namespace HackMaster.Web.Components.Creation;

/// <summary>Lo común a los pasos de crear un personaje (F010): lo decidido, lo calculado y cómo cambiarlo.</summary>
public abstract class CreationStep : ComponentBase
{
    [Parameter, EditorRequired]
    public CharacterCreation Creation { get; set; } = default!;

    [Parameter, EditorRequired]
    public CreationResult Result { get; set; } = default!;

    [Parameter, EditorRequired]
    public CreationRules Rules { get; set; } = default!;

    [Parameter]
    public EventCallback<CharacterCreation> Changed { get; set; }

    [Inject]
    protected IRandom Random { get; set; } = default!;

    protected static IReadOnlyList<Ability> Abilities { get; } = Enum.GetValues<Ability>();

    protected Task ChangeAsync(CharacterCreation creation) => Changed.InvokeAsync(creation);

    /// <summary>El entero escrito, o nulo si está vacío o no lo es.</summary>
    protected static int? Number(ChangeEventArgs args) =>
        int.TryParse(args.Value?.ToString()?.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>El diccionario con el valor de una característica cambiado; el cero se quita.</summary>
    protected static IReadOnlyDictionary<Ability, int> With(IReadOnlyDictionary<Ability, int> values, Ability ability, int value)
    {
        var changed = new Dictionary<Ability, int>(values);
        if (value > 0)
        {
            changed[ability] = value;
        }
        else
        {
            changed.Remove(ability);
        }

        return changed;
    }

    /// <summary>Puntuación y fracción para leer: «14/50», o «—» si falta.</summary>
    protected static string Score(AbilityScore score) => score.Score is null ? "—" : (score.Fraction == 100 ? score with { Fraction = 0 } : score).ToString();

    /// <summary>Verdadero si no sale en el Manual del Jugador, que es el primer libro cuando sale en él.</summary>
    protected static bool IsFromOtherBook(IReadOnlyList<BookRef> books) => books.Count > 0 && books[0].Acronym != "MJ";

    /// <summary>Un número con su signo.</summary>
    protected static string Signed(int value) => value.ToString("+0;−0;0", CultureInfo.InvariantCulture);
}
