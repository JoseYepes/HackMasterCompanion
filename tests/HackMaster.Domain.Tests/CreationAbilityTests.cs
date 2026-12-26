using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>Características al crear un personaje (F010, US1).</summary>
public sealed class CreationAbilityTests
{
    [Fact]
    public void An_Ability_Is_3d6_And_A_D100__MJ15()
    {
        var random = new SequenceRandom(2, 6, 5, 47);

        Assert.Equal(new AbilityScore(13, 47), CreationRules.RollAbility(random));
        Assert.Equal([(1, 6), (1, 6), (1, 6), (1, 100)], random.Requests);
    }

    [Fact]
    public void Two_Points_Of_One_Ability_Give_One_To_Another_And_Keep_The_Fraction__MJ16()
    {
        var scores = Rules.Evaluate(Creation(str: 12, intelligence: 12) with { Trades = [new(Ability.INT, Ability.FUE)] }).Final;

        Assert.Equal((new AbilityScore(13, 50), new AbilityScore(10, 50)), (scores.FUE, scores.INT));
    }

    [Theory]
    [InlineData(Ability.ASP, Ability.FUE)]
    [InlineData(Ability.FUE, Ability.ASP)]
    public void Looks_Cannot_Be_Traded__MJ16(Ability from, Ability to) =>
        Assert.True(Rules.Evaluate(Creation() with { Trades = [new(from, to)] }).HasIssue("trade:ASP"));

    [Fact]
    public void A_Sacrificed_Point_Gives_Two_Building_Points__MJ16()
    {
        var before = Rules.Evaluate(Creation(wis: 12));
        var after = Rules.Evaluate(Creation(wis: 12) with { Sacrifices = new Dictionary<Ability, int> { [Ability.SAB] = 3 } });

        Assert.Equal(9, after.Final.SAB.Score);
        Assert.Contains(new PointMovement(CharacterCreation.AdjustmentsStep, "Sacrificio de 3 de SAB", 6), after.Movements);
        Assert.Equal(before.Movements.Count + 1, after.Movements.Count);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void No_Ability_Goes_Below_3__MJ16(int points, bool wrong) =>
        Assert.Equal(wrong, Rules.Evaluate(Creation(wis: 4) with { Sacrifices = new Dictionary<Ability, int> { [Ability.SAB] = points } }).HasIssue("min:SAB"));

    [Theory]
    [InlineData("hada-duende", false)]
    [InlineData("humano", true)]
    public void Only_The_Strength_Of_A_Pixie_Fairy_Goes_Down_To_1__MJ16(string race, bool wrong) =>
        Assert.Equal(wrong, Rules.Evaluate(Creation(str: 4) with { Race = race, Sacrifices = new Dictionary<Ability, int> { [Ability.FUE] = 3 } }).HasIssue("min:FUE"));

    [Fact]
    public void Looks_Get_The_Charisma_Adjustment_Once_After_The_Race__MJ20()
    {
        // Elfo gris: ASP +2; Carisma 16: Aspecto +2.
        var result = Rules.Evaluate(Creation(cha: 16, looks: 10) with { Race = "elfo-gris" });

        Assert.Equal((14, 14), (result.BeforeClass.ASP.Score, result.Final.ASP.Score));
        Assert.Equal(10, result.BeforeRace.ASP.Score);
    }

    [Theory]
    [InlineData(1, -8)]
    [InlineData(2, -8)]
    [InlineData(3, -5)]
    [InlineData(5, -3)]
    [InlineData(8, -1)]
    [InlineData(9, 0)]
    [InlineData(12, 0)]
    [InlineData(13, 1)]
    [InlineData(17, 2)]
    [InlineData(18, 3)]
    [InlineData(20, 4)]
    [InlineData(22, 5)]
    [InlineData(23, 6)]
    [InlineData(24, 7)]
    [InlineData(25, 8)]
    public void Looks_By_Charisma__MJ20(int charisma, int expected) => Assert.Equal(expected, CreationRules.LooksByCharisma(charisma));

    [Theory]
    [InlineData(1, 12, 75)] // 50 + 25
    [InlineData(2, 12, 100)] // 100 justos no suben
    [InlineData(3, 13, 25)]
    [InlineData(7, 14, 25)]
    public void Each_Point_Buys_25_Fractional_Points_And_Above_100_The_Score_Rises__MJ15_80(int points, int score, int fraction)
    {
        var result = Rules.Evaluate(Creation(str: 12) with { Fractions = new Dictionary<Ability, int> { [Ability.FUE] = points } });

        Assert.Equal(new AbilityScore(score, fraction), result.Final.FUE);
        Assert.Contains(result.Movements, movement => movement.Step == CharacterCreation.FractionsStep && movement.Points == -points);
    }

    [Fact]
    public void Only_What_Is_Missing_Is_Rolled__FR002()
    {
        Assert.Equal(new AbilityScore(12, 40), CreationRules.RollAbility(new SequenceRandom(40), new AbilityScore(12, null)));
        Assert.Equal(new AbilityScore(9, 70), CreationRules.RollAbility(new SequenceRandom(2, 3, 4), new AbilityScore(null, 70)));
    }

    [Fact]
    public void A_Score_Without_Its_Fraction_Is_Pending__MJ15()
    {
        var creation = Creation();
        creation = creation with { Rolls = creation.Rolls with { FUE = new(12, null) } };

        Assert.True(Rules.Evaluate(creation).HasIssue("fraction:FUE"));
        Assert.Null(Rules.Finish(creation, "b", Now));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void A_Point_Received_In_A_Trade_Can_Be_Sacrificed__MJ16(int sacrificed, bool wrong)
    {
        var creation = Creation(str: 3) with
        {
            Trades = [new(Ability.DES, Ability.FUE)],
            Sacrifices = new Dictionary<Ability, int> { [Ability.FUE] = sacrificed },
        };

        Assert.Equal(wrong, Rules.Evaluate(creation).HasIssue("min:FUE"));
    }

    [Fact]
    public void Without_A_Roll_Nothing_Is_Calculated_From_It__FR002()
    {
        var creation = Creation();
        var result = Rules.Evaluate(creation with { Rolls = creation.Rolls with { CON = AbilityScore.Empty } });

        Assert.Null(result.Honor);
        Assert.Null(result.Final.CON.Score);
        Assert.True(result.HasIssue("roll:CON"));
    }
}
