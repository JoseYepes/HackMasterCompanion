using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>Comprar conjuntos de habilidades al crear un personaje (F011, US3).</summary>
public sealed class CreationSuiteTests
{
    private static CreationSkill Suite(int? cost, string[] parts, params SkillImprovement?[] rolls) => new("mio", "Mío", rolls)
    {
        Suite = new(ElementKind.Suite, true, [Ability.DES], "d6", cost, ["Todas"], [.. parts.Select(slug => new SheetSuiteComponent(ElementKind.Skill, slug, Skill(slug).Name))]),
    };

    private static int Paid(CharacterCreation creation) =>
        Rules.Evaluate(creation).Movements.Where(movement => movement.Step == CharacterCreation.PurchasesStep).Sum(movement => movement.Points);

    [Fact]
    public void A_Suite_Costs_Its_Points_Each_Time__US3_1() =>
        Assert.Equal(-12, Paid(Creation() with { Skills = [Suite(6, ["colocar-trampas"], new(1, 1), new(2, 2))] }));

    [Fact]
    public void A_Mage_Pays_The_Difference_Of_Each_Skill__FR007()
    {
        var combat = Skills.First(skill => skill.Type == "Procedimiento de combate" && skill.Cost > 0);
        var academic = Skills.First(skill => skill.Type == "Académicas" && skill.Cost > 1);
        var suite = Suite(combat.Cost + academic.Cost - 1, [combat.Slug, academic.Slug], new SkillImprovement(1, 1));

        Assert.Equal(
            -((combat.Cost * 2) + ((academic.Cost + 1) / 2) - 1),
            Paid(Creation() with { Classes = ["mago"], Skills = [suite] }));
    }

    [Fact]
    public void A_Suite_Does_Not_Ask_For_The_Prerequisites_And_Its_Skills_Count_For_Others__HJ405_10()
    {
        var alone = Creation() with { Skills = [Suite(6, ["colocar-trampas-avanzadas"], new SkillImprovement(1, 1))] };
        Assert.DoesNotContain(Rules.Evaluate(alone).Issues, issue => issue.Text.Contains("necesita", StringComparison.Ordinal));

        var advanced = Bought("colocar-trampas-avanzadas", new SkillImprovement(1, 1));
        var with = Creation() with { Skills = [Suite(6, ["colocar-trampas"], new SkillImprovement(1, 1)), advanced] };
        Assert.False(Rules.Evaluate(with).HasIssue("skill:colocar-trampas-avanzadas:missing"));
        Assert.True(Rules.Evaluate(Creation() with { Skills = [advanced] }).HasIssue("skill:colocar-trampas-avanzadas:missing"));
    }

    [Fact]
    public void Its_Mastery_Is_The_Ability_Plus_The_Rolls_Up_To_125__MJ101()
    {
        var result = Rules.Evaluate(Creation(dex: 14));

        Assert.Equal(21, Rules.Mastery(Suite(6, [], new SkillImprovement(3, 4)), result));
        Assert.Equal(125, Rules.Mastery(Suite(6, [], new SkillImprovement(100, 100)), result));
    }

    [Fact]
    public void What_Is_Missing_Or_Out_Of_Class_Is_Warned__FR007()
    {
        var suite = Suite(null, [], (SkillImprovement?)null);
        suite = suite with { Suite = suite.Suite! with { Classes = ["Grupo de magos"] } };

        var result = Rules.Evaluate(Creation() with { Skills = [suite] });

        Assert.True(result.HasIssue("skill:Suite:mio:cost"));
        Assert.True(result.HasIssue("skill:Suite:mio:class"));
        Assert.Contains(result.Issues, issue => issue.Key == "skill:Suite:mio:roll" && issue.IsMissing && !issue.CanAllow);
        Assert.False(result.HasIssue("skill:Suite:mio:gone"));
        var none = Rules.Evaluate(Creation() with { Skills = [suite with { Suite = suite.Suite! with { Classes = [] } }] });
        Assert.True(none.HasIssue("skill:Suite:mio:class"));
    }

    [Fact]
    public void The_Sheet_Gets_The_Suite_With_Its_Rolls_And_Points__US3_4()
    {
        var suite = Suite(6, ["colocar-trampas"], new SkillImprovement(3, 4));
        var creation = Creation() with { Skills = [suite] };
        var result = Rules.Evaluate(creation);
        creation = creation with { Allowed = [.. result.Issues.Where(issue => issue.CanAllow).Select(issue => issue.Key)] };

        var skill = Assert.Single(Rules.Finish(creation, "ficha", Now)!.Skills);

        Assert.Equal(new CharacterSkill("mio", "Mío", Points: 6) { Suite = suite.Suite, Improvements = [new SkillImprovement(3, 4)] }, skill);
    }

    [Fact]
    public void A_Skill_Without_Its_Prerequisite_Ends_Only_With_The_Master_And_Is_Written__FR008()
    {
        var creation = Creation() with { Skills = [Bought("colocar-trampas-avanzadas", new SkillImprovement(1, 1))] };
        var others = Rules.Evaluate(creation).Issues.Select(issue => issue.Key).ToList();
        var missing = Assert.Single(others, key => key.EndsWith(":missing", StringComparison.Ordinal));

        Assert.Null(Rules.Finish(creation with { Allowed = [.. others.Where(key => key != missing)] }, "ficha", Now));
        Assert.Contains("Permitido por el Máster:", Rules.Finish(creation with { Allowed = others }, "ficha", Now)!.Notes, StringComparison.Ordinal);
    }
}
