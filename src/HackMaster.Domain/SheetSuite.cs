namespace HackMaster.Domain;

/// <summary>Una habilidad de un conjunto de la ficha, o un conjunto que la fuente no detalla.</summary>
public sealed record SheetSuiteComponent(ElementKind Kind, string Slug, string Name);

/// <summary>
/// Copia de lo que tenía un conjunto al añadirlo a la ficha (F011, FR-004): así lo ven el máster y otros
/// dispositivos, y un conjunto propio no cambia en la ficha aunque se cambie o se borre.
/// </summary>
/// <param name="Kind"><see cref="ElementKind.Suite"/> u <see cref="ElementKind.OfficialSuite"/>.</param>
/// <param name="Own">Creado por el jugador: no está en los datos de la aplicación.</param>
/// <param name="Components">Las habilidades finales, sin conjuntos por medio y sin repetir.</param>
public sealed record SheetSuite(
    ElementKind Kind,
    bool Own,
    IReadOnlyList<Ability> Abilities,
    string? MasteryDie,
    int? Cost,
    IReadOnlyList<string> Classes,
    IReadOnlyList<SheetSuiteComponent> Components)
{
    internal bool IsComplete => Kind is ElementKind.Suite or ElementKind.OfficialSuite
        && Abilities is not null && Classes is not null && Classes.All(name => name is not null)
        && Components is not null && Components.All(part => part is { Slug: not null, Name: not null });

    /// <summary>Copia un conjunto. <paramref name="find"/> da los conjuntos que lleva dentro, o nulo si ya no existen.</summary>
    public static SheetSuite From(SkillSuite suite, bool own, Func<ElementKind, string, SkillSuite?> find)
    {
        var kind = KindOf(suite);
        var components = new List<SheetSuiteComponent>();
        AddComponents(suite, [(kind, suite.Slug)]);
        return new(kind, own, suite.Abilities, suite.Pending.Contains("masteryDie") ? null : suite.MasteryDie, suite.Cost, suite.Classes, components);

        void AddComponents(SkillSuite from, HashSet<(ElementKind, string)> visited)
        {
            foreach (var part in from.Components)
            {
                if (part.Kind is ElementKind.Suite or ElementKind.OfficialSuite)
                {
                    if (!visited.Add((part.Kind, part.Target)))
                    {
                        continue;
                    }

                    if (find(part.Kind, part.Target) is { Components.Count: > 0 } inner)
                    {
                        AddComponents(inner, visited);
                        continue;
                    }
                }

                var component = new SheetSuiteComponent(part.Kind, part.Target, part.Name);
                if (!components.Any(other => other.Kind == component.Kind && other.Slug == component.Slug))
                {
                    components.Add(component);
                }
            }
        }
    }

    public static ElementKind KindOf(SkillSuite suite) => suite.Kind == SuiteKind.Official ? ElementKind.OfficialSuite : ElementKind.Suite;

    /// <summary>Compara también las listas, elemento a elemento.</summary>
    public bool Equals(SheetSuite? other) =>
        other is not null && Kind == other.Kind && Own == other.Own && MasteryDie == other.MasteryDie && Cost == other.Cost
        && Abilities.SequenceEqual(other.Abilities) && Classes.SequenceEqual(other.Classes) && Components.SequenceEqual(other.Components);

    public override int GetHashCode() => HashCode.Combine(Kind, Own, MasteryDie, Cost, Abilities.Count, Classes.Count, Components.Count);
}

/// <summary>Una línea de la ficha con su maestría (nula si no se puede calcular) y, si es un conjunto, lo que contiene.</summary>
public sealed record SheetMastery(CharacterSkill Skill, IReadOnlyList<SheetSuiteComponent> Components, int? Value)
{
    /// <summary>
    /// La línea que da la mejor maestría para una habilidad: ella misma o un conjunto que la contiene (decisión del
    /// usuario, F011). A igualdad, ella misma. Nulo si ninguna la da.
    /// </summary>
    public static SheetMastery? Best(IEnumerable<SheetMastery> lines, ElementKind kind, string slug) =>
        lines
            .Where(line => line.Value is not null && (line.Skill.IsSame(kind, slug) || line.Components.Any(part => part.Kind == kind && part.Slug == slug)))
            .OrderByDescending(line => line.Value)
            .ThenBy(line => line.Skill.IsSame(kind, slug) ? 0 : 1)
            .FirstOrDefault();
}
