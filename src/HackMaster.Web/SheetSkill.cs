using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>
/// Una habilidad o un conjunto de la ficha, resuelto para mostrarlo (F011): con los datos vigentes de la aplicación o,
/// en un conjunto propio o que ya no exista, con la copia que guarda la ficha (FR-004).
/// </summary>
public sealed record SheetSkill(CharacterSkill Skill, bool IsKnown, string? Href, string? MasteryDie, IReadOnlyList<SheetSuiteComponent> Components, SkillMastery Mastery)
{
    /// <summary>Todas las líneas de la ficha, en su orden, con los modificadores temporales de las características (F032).</summary>
    public static IReadOnlyList<SheetSkill> All(Character character, GameData data)
    {
        var abilities = character.EffectiveAbilities;
        return [.. character.Skills.Select(skill => Of(abilities, skill, data))];
    }

    public static SheetSkill Of(CharacterAbilities scores, CharacterSkill skill, GameData data)
    {
        if (skill.Suite is not { } copy)
        {
            var known = data.FindSkill(skill.Slug);
            return new(skill, known is not null, known is null ? null : $"habilidades/{skill.Slug}", known?.MasteryDie, [], SkillMastery.Of(scores, skill, known));
        }

        var current = copy.Own ? null : data.FindSuite(copy.Kind, skill.Slug);
        var suite = current is null ? copy : SheetSuite.From(current, own: false, data.FindSuite);
        var href = current is null ? null : copy.Kind == ElementKind.OfficialSuite ? $"conjuntos/oficiales/{skill.Slug}" : $"conjuntos/{skill.Slug}";
        return new(skill, true, href, suite.MasteryDie, suite.Components, SkillMastery.Of(scores, skill, suite.Abilities));
    }

    /// <summary>La mejor maestría que tiene el personaje para una habilidad y de dónde sale; nulo si ninguna se puede calcular.</summary>
    public static SheetMastery? Best(IEnumerable<SheetSkill> lines, ElementKind kind, string slug) =>
        SheetMastery.Best(lines.Select(line => new SheetMastery(line.Skill, line.Components, line.Mastery.Value)), kind, slug);

    /// <summary>«Acróbata (conjunto: Saltar, Rodar): 40 % · aprendiz», para leer o imprimir.</summary>
    public string Summary =>
        $"{Skill.Name}{(Skill.Suite is null ? string.Empty : Components.Count == 0 ? " (conjunto)" : $" (conjunto: {string.Join(", ", Components.Select(part => part.Name))})")}: {Mastery.Text}";
}
