using System.Text.Json.Nodes;
using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Conjuntos de habilidades en la ficha (F011).</summary>
public sealed class SheetSuiteTests
{
    internal static SkillSuite Suite(string slug, SuiteKind kind, params SuiteComponent[] components) => new()
    {
        Slug = slug,
        Name = slug,
        SearchName = slug,
        Kind = kind,
        Cost = 6,
        Abilities = [Ability.DES],
        MasteryDie = "d6",
        Classes = ["Todas"],
        Components = components,
    };

    private static SuiteComponent Part(string slug, ElementKind kind = ElementKind.Skill) => new(slug, kind, slug);

    private static CharacterSkill Acrobat(int? mastery = null) => new("acrobata", "Acróbata", mastery)
    {
        Suite = SheetSuite.From(Suite("acrobata", SuiteKind.Custom, Part("saltar"), Part("rodar")), own: false, (_, _) => null),
    };

    [Fact]
    public void The_Copy_Keeps_What_The_Suite_Had__FR004()
    {
        var copy = Acrobat().Suite!;

        Assert.Equal((ElementKind.Suite, false, "d6", 6), (copy.Kind, copy.Own, copy.MasteryDie, copy.Cost));
        Assert.Equal([Ability.DES], copy.Abilities);
        Assert.Equal(["saltar", "rodar"], copy.Components.Select(part => part.Slug));
        Assert.Equal(ElementKind.OfficialSuite, SheetSuite.From(Suite("x", SuiteKind.Official), own: false, (_, _) => null).Kind);
    }

    [Fact]
    public void A_Suite_Inside_Another_Shows_Its_Skills_Once__EdgeCases()
    {
        var inner = Suite("dentro", SuiteKind.Custom, Part("saltar"), Part("nadar"), Part("fuera", ElementKind.Suite));
        var outer = Suite("fuera", SuiteKind.Custom, Part("saltar"), Part("dentro", ElementKind.Suite), Part("auxilios", ElementKind.OfficialSuite));

        var copy = SheetSuite.From(outer, own: true, (kind, slug) => slug switch
        {
            "dentro" => inner,
            "fuera" => outer,
            "auxilios" => Suite("auxilios", SuiteKind.Official),
            _ => null,
        });

        Assert.Equal(
            [(ElementKind.Skill, "saltar"), (ElementKind.Skill, "nadar"), (ElementKind.OfficialSuite, "auxilios")],
            copy.Components.Select(part => (part.Kind, part.Slug)));
    }

    [Theory]
    [InlineData(60, 40, "Saltar")]
    [InlineData(40, 60, "Acróbata")]
    [InlineData(50, 50, "Saltar")]
    [InlineData(null, 40, "Acróbata")]
    public void The_Best_Mastery_Of_A_Skill_Is_Used__US1_4(int? loose, int suite, string expected)
    {
        var jump = new CharacterSkill("saltar", "Saltar");
        SheetMastery[] lines = [new(Acrobat(), Acrobat().Suite!.Components, suite), new(jump, [], loose)];

        Assert.Equal(expected, SheetMastery.Best(lines, ElementKind.Skill, "saltar")!.Skill.Name);
        Assert.Null(SheetMastery.Best(lines, ElementKind.Skill, "nadar"));
        Assert.Null(SheetMastery.Best(lines, ElementKind.OfficialSuite, "saltar"));
    }

    [Fact]
    public void A_Skill_And_A_Suite_With_The_Same_Slug_Are_Different__FR001()
    {
        var skill = new CharacterSkill("acrobata", "Acróbata");

        Assert.False(skill.IsSame(Acrobat().Kind, "acrobata"));
        Assert.True(Acrobat().IsSame(ElementKind.Suite, "acrobata"));
        Assert.NotEqual(skill, Acrobat());
        Assert.Equal(Acrobat(), Acrobat());
    }

    [Fact]
    public void A_Sheet_With_Suites_Survives_Export_And_Import__SC002()
    {
        var original = CharacterTests.Full() with { Skills = [Acrobat() with { Improvements = [new SkillImprovement(3, 4)] }, new CharacterSkill("saltar", "Saltar")] };

        var json = StoredData.WriteCharacterFile(original);
        var read = StoredData.ReadCharacterFile(json);

        Assert.Null(read.Error);
        Assert.True(original.HasSameData(read.Value!.Character));
        Assert.Equal(5, (int)JsonNode.Parse(json)!["schemaVersion"]!);
        Assert.Single(json.Split("\"suite\":")[1..]);
        Assert.DoesNotContain("\"kind\":\"skill\"", json.Replace(" ", "", StringComparison.Ordinal).Split("\"components\"")[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_Version_4_File_Is_Read_The_Same__FR009()
    {
        var original = CharacterTests.Full() with { Advanced = AdvancedSheetTests.Sample() };
        var file = JsonNode.Parse(StoredData.WriteCharacterFile(original))!;
        file["schemaVersion"] = 4;

        var read = StoredData.ReadCharacterFile(file.ToJsonString());

        Assert.Null(read.Error);
        Assert.Equal(5, read.Value!.SchemaVersion);
        Assert.True(original.HasSameData(read.Value.Character));
    }

    [Theory]
    [InlineData("abilities")]
    [InlineData("classes")]
    [InlineData("components")]
    public void A_Suite_Without_Its_Parts_Is_Not_Read__PrincipleV(string missing)
    {
        var file = JsonNode.Parse(StoredData.WriteCharacterFile(CharacterTests.Full() with { Skills = [Acrobat()] }))!;
        file["character"]!["skills"]![0]!["suite"]![missing] = null;

        Assert.NotNull(StoredData.ReadCharacterFile(file.ToJsonString()).Error);
    }
}
