using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>La cuenta de los PC y el Honor inicial (F010, US2).</summary>
public sealed class CreationPointsTests
{
    [Theory]
    [InlineData(1, -9)]
    [InlineData(9, -1)]
    [InlineData(10, 0)]
    [InlineData(13, 0)]
    [InlineData(14, 1)]
    [InlineData(25, 12)]
    public void Points_By_Initial_Honor__MJ22(int honor, int points) => Assert.Equal(points, CreationRules.PointsByHonor(honor));

    [Theory]
    [InlineData(3, -7)]
    [InlineData(9, -1)]
    [InlineData(10, 0)]
    [InlineData(11, 0)]
    [InlineData(12, 1)]
    [InlineData(24, 13)]
    [InlineData(25, 14)]
    public void Honor_By_Charisma__MJ20(int charisma, int adjustment) => Assert.Equal(adjustment, CreationRules.HonorByCharisma(charisma));

    [Theory]
    [InlineData(new[] { 12, 12, 12, 12, 12, 10, 10 }, 11)] // 80/7 = 11,43
    [InlineData(new[] { 12, 12, 12, 12, 13, 10, 10 }, 12)] // 81/7 = 11,57
    public void Honor_Is_The_Average_Rounded_To_The_Nearest__MJ22(int[] scores, int honor) => Assert.Equal(honor, CreationRules.InitialHonor(scores, 10));

    [Fact]
    public void Honor_Adds_Charisma_And_The_Written_Adjustments__MJ22()
    {
        // Media (12×5 + 14 + 11)/7 = 12,14 → 12; Carisma 14: +3; apunte: −2. Aspecto 10 + 1 por Carisma.
        var result = Rules.Evaluate(Creation(cha: 14) with { Entries = [new(CharacterCreation.BackgroundStep, "Bastardo", Honor: -2)] });

        Assert.Equal(13, result.Honor);
        Assert.DoesNotContain(result.Movements, movement => movement.Step is CharacterCreation.HonorStep or CharacterCreation.BackgroundStep);
    }

    [Theory]
    [InlineData(9, false, "1")]
    [InlineData(10, false, "d3")]
    [InlineData(15, false, "d3")]
    [InlineData(16, false, "d4")]
    [InlineData(20, false, "d4")]
    [InlineData(21, false, "d3")]
    [InlineData(30, false, "d3")]
    [InlineData(31, false, "1")]
    [InlineData(20, true, "d4")]
    [InlineData(25, true, "d4+1")]
    [InlineData(30, true, "d6")]
    [InlineData(35, true, "d4+1")]
    [InlineData(40, true, "d4")]
    [InlineData(50, true, "d3")]
    [InlineData(51, true, "1")]
    public void Honor_Die_Of_Level_1_Or_2_If_Multiclass__MJ85(int honor, bool multiclass, string die) =>
        Assert.Equal(die, CreationRules.InitialHonorDie(honor, multiclass).ToString());

    [Fact]
    public void The_Points_Left_Are_The_Sum_Of_Every_Movement__MJ75()
    {
        var result = Rules.Evaluate(Creation() with
        {
            Quirks = [new("Tuerto", Major: true), new("Tacaño", Major: false)],
            Entries = [new(CharacterCreation.BackgroundStep, "Hijo legítimo", 1)],
            Fractions = new Dictionary<Ability, int> { [Ability.FUE] = 2 },
        });

        // Humano 10 + guerrero 10 + 4 + 2 + 1 − 2; Honor 11: 0.
        Assert.Equal(25, result.PointsLeft);
        Assert.Equal(625, result.Gold);
        Assert.Equal(result.Movements.OrderBy(movement => movement.Step), result.Movements);
    }

    [Fact]
    public void Chosen_Quirks_Are_Two_Minor_And_One_Major__MJ75()
    {
        CreationQuirk minor = new("Menor", false), major = new("Mayor", true);

        Assert.False(Rules.Evaluate(Creation() with { Quirks = [minor, minor, major] }).HasIssue("quirks"));
        Assert.True(Rules.Evaluate(Creation() with { Quirks = [minor, minor, minor] }).HasIssue("quirks:minor"));
        Assert.True(Rules.Evaluate(Creation() with { Quirks = [major, major] }).HasIssue("quirks:major"));
    }

    [Fact]
    public void Rolled_Quirks_Give_The_Points_Of_The_Table_Up_To_Nine_Declared__MJ75()
    {
        var creation = Creation() with { QuirksRolled = true, DeclaredQuirks = 3, Quirks = [new("a", false, 3), new("b", true, 7), new("c", false, 1)] };

        var result = Rules.Evaluate(creation);

        Assert.Equal(11, result.Movements.Where(movement => movement.Step == CharacterCreation.QuirksStep).Sum(movement => movement.Points));
        Assert.False(result.HasIssue("quirks"));
        Assert.True(Rules.Evaluate(creation with { DeclaredQuirks = 2 }).HasIssue("quirks:count"));
        Assert.True(Rules.Evaluate(creation with { DeclaredQuirks = 10 }).HasIssue("quirks:declared"));
    }

    [Fact]
    public void A_Reroll_Is_Paid_With_Points_Of_Earlier_Steps__MJ75_Errata()
    {
        var reroll = new CreationEntry(CharacterCreation.BackgroundStep, "Repetir: hermanos", -1, Reroll: true);
        var gain = new CreationEntry(CharacterCreation.BackgroundStep, "Pariente rico", 5);

        // La raza da 10; el PC ganado en el mismo paso no sirve para repetir en él.
        Assert.False(Rules.Evaluate(Creation() with { Entries = [.. Enumerable.Repeat(reroll, 10)] }).HasIssue("reroll"));
        Assert.True(Rules.Evaluate(Creation() with { Entries = [gain, .. Enumerable.Repeat(reroll, 11)] }).HasIssue("reroll"));
    }

    [Fact]
    public void Negative_Points_Must_Be_Solved_And_The_Master_Cannot_Allow_Them__FR007()
    {
        var creation = Creation() with { Entries = [new(CharacterCreation.PurchasesStep, "Kit", -30)], Allowed = ["points"] };
        var result = Rules.Evaluate(creation);

        Assert.Equal((-10, 0), (result.PointsLeft, result.Gold));
        Assert.Contains(CreationRules.Blocking(creation, result), issue => issue.Key == "points");
    }

    [Fact]
    public void Changing_An_Earlier_Step_Recalculates_Everything__US2_6()
    {
        var creation = Creation(con: 12) with { Race = "enano" };
        var changed = creation with { Sacrifices = new Dictionary<Ability, int> { [Ability.CON] = 2 } };

        Assert.False(Rules.Evaluate(creation).HasIssue("race:"));
        Assert.True(Rules.Evaluate(changed).HasIssue("race:enano"));
    }

    [Fact]
    public void Fractions_Cannot_Use_The_Points_That_Honor_Gives_Later__MJ80()
    {
        // Humano guerrero: 20 PC. Con todo 15, el Honor da más, pero después de este paso.
        var creation = Creation(15, 15, 15, 15, 15, 15, 15);
        CreationResult With(int points) => Rules.Evaluate(creation with { Fractions = new Dictionary<Ability, int> { [Ability.ASP] = points } });
        var earned = CreationRules.PointsFromBefore(With(0), CharacterCreation.FractionsStep);

        Assert.True(With(0).PointsLeft > earned);
        Assert.False(With(earned).HasIssue("fractions:points"));
        Assert.True(With(earned + 1).HasIssue("fractions:points"));
    }
}
