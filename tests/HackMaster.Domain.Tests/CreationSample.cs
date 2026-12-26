using System.Text.Json;
using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Reglas con los datos versionados y una creación de partida para las pruebas de F010.</summary>
internal static class CreationSample
{
    public static IReadOnlyList<Skill> Skills { get; } = JsonSerializer.Deserialize<SkillsFile>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "skills.json")), GameDataJson.Options)!.Skills;

    public static CreationRules Rules { get; } = new(CreationDataTests.Data, Skills);

    public static DateTimeOffset Now { get; } = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);

    /// <summary>FUE, DES, CON, INT, SAB, CAR y ASP, todas con fracción 50.</summary>
    public static CharacterCreation Creation(int str = 12, int dex = 12, int con = 12, int intelligence = 12, int wis = 12, int cha = 10, int looks = 10) => new()
    {
        Id = "a",
        Name = "Puño Cerrado",
        Sex = CharacterSex.Male,
        Race = "humano",
        Classes = ["guerrero"],
        Rolls = new CharacterAbilities
        {
            FUE = new(str, 50),
            DES = new(dex, 50),
            CON = new(con, 50),
            INT = new(intelligence, 50),
            SAB = new(wis, 50),
            CAR = new(cha, 50),
            ASP = new(looks, 50),
        },
        StartedAt = Now,
        UpdatedAt = Now,
    };

    public static Skill Skill(string slug) => Skills.Single(skill => skill.Slug == slug);

    public static CreationSkill Bought(string slug, params SkillImprovement?[] rolls) => new(slug, Skill(slug).Name, rolls);

    public static bool HasIssue(this CreationResult result, string keyStart) => result.Issues.Any(issue => issue.Key.StartsWith(keyStart, StringComparison.Ordinal));
}
