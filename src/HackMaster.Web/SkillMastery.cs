using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>Maestría que se muestra: el valor (nulo si no se puede calcular), el texto y el desglose.</summary>
public sealed record SkillMastery(int? Value, string Text, string Breakdown)
{
    /// <summary>
    /// Maestría de una habilidad de la ficha (F005, MJ p. 100–101 y 307): la escrita a mano si la hay; si no, la
    /// característica relevante más las mejoras, con tope de 125 %.
    /// </summary>
    public static SkillMastery Of(CharacterAbilities scores, CharacterSkill skill, Skill? data) => Of(scores, skill, data?.Abilities);

    /// <summary>Lo mismo con las características de la habilidad o del conjunto; nulas si ya no está en los datos.</summary>
    public static SkillMastery Of(CharacterAbilities scores, CharacterSkill skill, IReadOnlyList<Ability>? relevant)
    {
        var improvements = skill.Improvements.Sum(improvement => improvement.Total);
        if (skill.Mastery is { } written)
        {
            return new SkillMastery(written, WithLevel(written), "escrita a mano (bórrala en «Mejoras y datos» para calcularla)");
        }

        if (relevant is null)
        {
            return new SkillMastery(null, "pendiente: la habilidad ya no está en los datos", "escribe la maestría a mano");
        }

        var abilities = string.Join(", ", relevant);
        if (SkillRules.BaseMastery(relevant, scores) is not { } baseMastery)
        {
            return new SkillMastery(null, relevant.Count == 0 ? $"pendiente: {(skill.Suite is null ? "la habilidad" : "el conjunto")} no tiene característica" : $"pendiente: falta {abilities}", "rellena las características");
        }

        var mastery = SkillRules.Mastery(relevant, scores, skill.Improvements)!.Value;
        var source = relevant.Count == 1 ? $"{abilities} {baseMastery}" : $"media de {abilities}: {baseMastery}";
        var capped = baseMastery + improvements > SkillRules.MaxMastery ? $" (tope de {SkillRules.MaxMastery} %)" : string.Empty;
        return new SkillMastery(mastery, WithLevel(mastery), $"{source} + mejoras {improvements}{capped}");
    }

    private static string WithLevel(int mastery) => $"{mastery} % · {SkillRules.LevelName(SkillRules.Level(mastery))}";
}
