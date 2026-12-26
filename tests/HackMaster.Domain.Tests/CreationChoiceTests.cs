using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>Raza, clase y multiclase al crear un personaje (F010, US1).</summary>
public sealed class CreationChoiceTests
{
    private static IReadOnlyList<string> RaceProblems(CharacterCreation creation, string race) => Rules.RaceOptions(creation).Single(option => option.Value.Slug == race).Problems;

    private static IReadOnlyList<string> ClassProblems(CharacterCreation creation, string item) => Rules.ClassOptions(creation).Single(option => option.Value.Slug == item).Problems;

    [Fact]
    public void A_Race_Says_What_Is_Missing__MJ23()
    {
        Assert.Equal(["CON 11: necesita 12"], RaceProblems(Creation(con: 11), "enano"));
        Assert.Empty(RaceProblems(Creation(con: 12), "enano"));
        Assert.Equal(["CAR 17: máximo 16"], RaceProblems(Creation(cha: 17), "enano"));
    }

    [Fact]
    public void The_Limits_Depend_On_The_Sex__MJ23()
    {
        Assert.Empty(RaceProblems(Creation(str: 18), "enano"));
        Assert.Equal(["FUE 18: máximo 17"], RaceProblems(Creation(str: 18) with { Sex = CharacterSex.Female }, "enano"));
        Assert.Empty(RaceProblems(Creation(str: 18) with { Sex = null }, "enano"));
    }

    [Fact]
    public void The_Limits_Are_Checked_Before_The_Adjustments__MJ23()
    {
        // Un semiogro con FUE 19 sería imposible de tirar; con 18 cumple y acaba en 20, por encima de su máximo.
        var result = Rules.Evaluate(Creation(str: 18, con: 14, cha: 9) with { Race = "semiogro" });

        Assert.False(result.HasIssue("race:"));
        Assert.Equal(20, result.Final.FUE.Score);
    }

    [Fact]
    public void A_Score_Can_Be_Lowered_To_Fit_A_Maximum_Without_Gaining_Points__MJ23()
    {
        var creation = Creation(str: 18) with { Race = "gnomiano" };
        var lowered = creation with { Lowered = new Dictionary<Ability, int> { [Ability.FUE] = 1 } };

        Assert.True(Rules.Evaluate(creation).HasIssue("race:gnomiano"));
        Assert.False(Rules.Evaluate(lowered).HasIssue("race:gnomiano"));
        Assert.DoesNotContain(Rules.Evaluate(lowered).Movements, movement => movement.Step == CharacterCreation.AdjustmentsStep);
    }

    [Fact]
    public void A_Class_Needs_Its_Minimums_And_The_Race__MJ24_41()
    {
        Assert.Equal(["CAR 10: necesita 17"], ClassProblems(Creation(wis: 13), "paladin"));
        Assert.Empty(ClassProblems(Creation(wis: 13, cha: 17), "paladin"));
        Assert.Equal(["no la admite la raza (Enano)"], ClassProblems(Creation(wis: 13, cha: 18) with { Race = "enano" }, "paladin"));
    }

    [Fact]
    public void The_Class_Minimums_Use_The_Adjusted_Scores__MJ24_41()
    {
        // El elfo alto sube a DES 9 y puede ser ladrón.
        Assert.Empty(ClassProblems(Creation(dex: 8) with { Race = "elfo-alto" }, "ladron"));
        Assert.Equal(["DES 8: necesita 9"], ClassProblems(Creation(dex: 8), "ladron"));
    }

    [Fact]
    public void A_Barbarian_Cannot_Be_Too_Wise__MJ41() =>
        Assert.Equal(["SAB 17: máximo 16"], ClassProblems(Creation(str: 15, dex: 14, con: 15, wis: 17), "barbaro"));

    [Theory]
    [InlineData(12, 100, 0, "SAB 12: necesita 13/76")]
    [InlineData(13, 75, 0, "SAB 13/75: necesita 13/76")]
    [InlineData(13, 76, 0, null)]
    [InlineData(14, 1, 0, null)]
    [InlineData(13, 60, 1, null)] // 60 + 25 comprados
    public void A_School_May_Need_A_Fraction__SSG8(int wisdom, int fraction, int bought, string? problem)
    {
        var creation = Creation() with { Fractions = new Dictionary<Ability, int> { [Ability.SAB] = bought } };
        creation = creation with { Rolls = creation.Rolls with { SAB = new(wisdom, fraction) } };

        Assert.Equal(problem is null ? [] : [problem], ClassProblems(creation, "abjurador-abjurer"));
    }

    [Fact]
    public void A_Blood_Mage_Cannot_Be_Wise__SSG33() =>
        Assert.Equal(["SAB 9: máximo 8"], ClassProblems(Creation(con: 16, wis: 9), "mago-de-sangre-blood-mage"));

    [Theory]
    [InlineData(7, true)] // 7 + 1 de la raza
    [InlineData(6, false)]
    public void A_Titan_Gnome_Is_A_Battle_Mage_With_Intelligence_8__MJ33(int intelligence, bool allowed) =>
        Assert.Equal(allowed, ClassProblems(Creation(intelligence: intelligence) with { Race = "gnomo-titan" }, "mago-de-batalla").Count == 0);

    [Fact]
    public void A_Multiclass_Character_Gets_The_Highest_Points_Not_The_Sum__MJ73()
    {
        var result = Rules.Evaluate(Creation() with { Race = "elfo-gris", Classes = ["guerrero", "ladron"] });

        Assert.Equal(12, result.Movements.Single(movement => movement.Step == CharacterCreation.ClassStep).Points);
        Assert.False(result.HasIssue("multiclass"));
    }

    [Theory]
    [InlineData("humano", "guerrero", "mago")]
    [InlineData("enano", "guerrero", "mago-de-batalla")]
    public void Only_The_Combinations_Of_The_Race_Are_Allowed__MJ73(string race, string one, string other) =>
        Assert.True(Rules.Evaluate(Creation() with { Race = race, Classes = [one, other] }).HasIssue("multiclass"));

    [Fact]
    public void The_Order_Of_The_Classes_Does_Not_Matter__MJ73() =>
        Assert.False(Rules.Evaluate(Creation() with { Race = "elfo-gris", Classes = ["ladron", "mago", "guerrero"] }).HasIssue("multiclass"));

    [Fact]
    public void The_Master_Can_Allow_What_The_Rules_Do_Not__FR007()
    {
        var creation = Creation(con: 11) with { Race = "enano" };
        var issue = Rules.Evaluate(creation).Issues.Single();
        var allowed = creation with { Allowed = [issue.Key] };

        Assert.Equal([issue], CreationRules.Blocking(creation, Rules.Evaluate(creation)));
        Assert.Empty(CreationRules.Blocking(allowed, Rules.Evaluate(allowed)));
    }
}
