using HackMaster.Domain;

namespace HackMaster.Web;

/// <summary>Maestría que se muestra: el valor (nulo si no se puede calcular), el texto y el desglose.</summary>
public sealed record SkillMastery(int? Value, string Text, string Breakdown)
{
    /// <summary>
    /// Maestría de una habilidad de la ficha (F005, MJ p. 100–101 y 307): la escrita a mano si la hay; si no, la
    /// característica relevante más las mejoras, con tope de 125 %.
    /// </summary>
    public static SkillMastery Of(CharacterAbilities scores, CharacterSkill skill, Skill? data)
    {
        var improvements = skill.Improvements.Sum(improvement => improvement.Total);
        if (skill.Mastery is { } written)
        {
            return new SkillMastery(written, WithLevel(written), "escrita a mano (bórrala en «Mejoras y datos» para calcularla)");
        }

        if (data is null)
        {
            return new SkillMastery(null, "pendiente: la habilidad ya no está en los datos", "escribe la maestría a mano");
        }

        var abilities = string.Join(", ", data.Abilities);
        if (SkillRules.BaseMastery(data.Abilities, scores) is not { } baseMastery)
        {
            return new SkillMastery(null, data.Abilities.Count == 0 ? "pendiente: la habilidad no tiene característica" : $"pendiente: falta {abilities}", "rellena las características");
        }

        var mastery = SkillRules.Mastery(data.Abilities, scores, skill.Improvements)!.Value;
        var source = data.Abilities.Count == 1 ? $"{abilities} {baseMastery}" : $"media de {abilities}: {baseMastery}";
        var capped = baseMastery + improvements > SkillRules.MaxMastery ? $" (tope de {SkillRules.MaxMastery} %)" : string.Empty;
        return new SkillMastery(mastery, WithLevel(mastery), $"{source} + mejoras {improvements}{capped}");
    }

    private static string WithLevel(int mastery) => $"{mastery} % · {SkillRules.LevelName(SkillRules.Level(mastery))}";
}
