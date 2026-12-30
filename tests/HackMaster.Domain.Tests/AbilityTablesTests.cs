namespace HackMaster.Domain.Tests;

/// <summary>Valores que salen de las características (F032).</summary>
public class AbilityTablesTests
{
    private static string[] Values(Ability ability, int score, int? fraction = null) =>
        [.. AbilityTables.For(ability, new AbilityScore(score, fraction)).Select(effect => effect.Value)];

    [Theory]
    [InlineData(3, 47, "-3|-6|5 lb|10 lb|2|0 %")]
    [InlineData(4, 51, "-2|-5|11 lb|30 lb|3|0 %")] // errata p. 16
    [InlineData(5, 10, "-2|-4|13 lb|35 lb|3|0 %")] // errata p. 16
    [InlineData(10, 50, "0|0|43 lb|115 lb|6|2 %")]
    [InlineData(10, 51, "0|0|47 lb|125 lb|6|3 %")]
    [InlineData(15, 47, "+1|+3|86 lb|185 lb|9|9 %")]
    [InlineData(18, 1, "+3|+6|130 lb|350 lb|12(3)|25 %")]
    [InlineData(18, 0, "+3|+6|160 lb|480 lb|14(6)|35 %")] // 18/00 es 100
    [InlineData(20, 51, "+3|+8|500 lb|725 lb|17(11)|65 %")] // errata p. 16
    [InlineData(25, 1, "+7|+14|1500 lb|1750 lb|19(18)|99 %")]
    public void Strength_Gives_Its_Row_Of_The_Table__MJ16_Table_1A(int score, int fraction, string expected) =>
        Assert.Equal(expected.Split('|'), Values(Ability.FUE, score, fraction));

    [Theory]
    [InlineData(1, 1, "+5|-5|-6")]
    [InlineData(8, 50, "0|-1|-1")]
    [InlineData(8, 51, "0|0|-1")]
    [InlineData(12, 51, "0|0|+1")]
    [InlineData(18, 0, "-4|+4|+5")]
    [InlineData(25, 1, "-8|+9|+9")]
    public void Dexterity_Gives_Its_Row_Of_The_Table__MJ17_Table_1B(int score, int fraction, string expected) =>
        Assert.Equal(expected.Split('|'), Values(Ability.DES, score, fraction));

    [Theory]
    [InlineData(1, "-5|25 %|30 %|-2|+30 %|Cura 1 PG cada 2 semanas")]
    [InlineData(7, "-2|55 %|60 %|0|0 %|Cura 1 PG por día")]
    [InlineData(16, "+3|95 %|96 %|0|-50 %|Cura 1 PG por día")]
    [InlineData(20, "+5 (los 1 de los DG cuentan como 2)|99 %|100 %|+1|-70 %|Regenera 1 PG cada 6 turnos")]
    [InlineData(25, "+7 (los 1, 2 y 3 de los DG cuentan como 4)|100 %|100 %|+4|-99 %|Regenera 1 PG por turno")]
    public void Constitution_Gives_Its_Row_Of_The_Table__MJ18_Table_1C(int score, string expected) => Assert.Equal(expected.Split('|'), Values(Ability.CON, score));

    [Theory]
    [InlineData(8, null, "1|Trucos|30 %|5|—|35 %")]
    [InlineData(12, null, "3|6.º|50 %|7|—|5 %")]
    [InlineData(18, 50, "7|9.º|85 %|18|—|0 %")]
    [InlineData(18, 51, "7|9.º|90 %|20|Trucos|0 %")]
    [InlineData(19, null, "8|9.º|95 %|Todos|Hasta 1.er nivel|0 %")]
    [InlineData(25, null, "20|9.º|100 %|Todos|Hasta 7.º nivel|0 %")]
    public void Intelligence_Gives_Its_Row_Of_The_Table__MJ18_Table_1D(int score, int? fraction, string expected) =>
        Assert.Equal(expected.Split('|'), Values(Ability.INT, score, fraction));

    [Theory]
    [InlineData(1, null, "-6|—|80 %|—|0 %")]
    [InlineData(14, null, "0|2 de 1.º|0 %|—|6 %")]
    [InlineData(18, 1, "+4|2 de 1.º, 2 de 2.º, 1 de 3.º, 1 de 4.º|0 %|—|10 %")]
    [InlineData(18, 51, "+4|2 de 1.º, 2 de 2.º, 1 de 3.º, 1 de 4.º, 1 de 5.º|0 %|hacer amigos|11 %")]
    [InlineData(19, null, "+4|3 de 1.º, 2 de 2.º, 2 de 3.º, 1 de 4.º, 1 de 5.º|0 %|hacer amigos, hechizar persona, hipnotismo, orden imperiosa, provocar miedo|12 %")]
    public void Wisdom_Keeps_The_Bonus_Spells_And_Immunities_Of_The_Rows_Before__MJ19_Table_1E(int score, int? fraction, string expected) =>
        Assert.Equal(expected.Split('|'), Values(Ability.SAB, score, fraction));

    [Theory]
    [InlineData(1, "0 (siempre puede tener un compinche)|-8|-7")]
    [InlineData(13, "5|0|+1")]
    [InlineData(25, "45|+20|+14")]
    public void Charisma_Gives_Its_Row_Of_The_Table__MJ20_Table_1F(int score, string expected) => Assert.Equal(expected.Split('|'), Values(Ability.CAR, score));

    [Theory]
    [InlineData(-16, "Causa horror")]
    [InlineData(0, "Causa aversión")]
    [InlineData(1, "Incomoda")]
    [InlineData(10, "Sin efecto")]
    [InlineData(14, "Despierta interés")]
    [InlineData(22, "Fascina")]
    public void Comeliness_Has_Its_Effect__MJ21_Table_1G(int score, string expected) => Assert.Equal([expected], Values(Ability.ASP, score));

    [Fact]
    public void Every_Score_Of_Every_Table_Has_Its_Values__F032()
    {
        var counts = new Dictionary<Ability, int> { [Ability.FUE] = 6, [Ability.DES] = 3, [Ability.CON] = 6, [Ability.INT] = 6, [Ability.SAB] = 5, [Ability.CAR] = 3, [Ability.ASP] = 1 };
        foreach (var (ability, count) in counts)
        {
            for (var score = AbilityTables.Min; score <= AbilityTables.Max; score++)
            {
                Assert.All(new int?[] { null, 1, 50, 51, 99, 0 }, fraction => Assert.Equal(count, Values(ability, score, fraction).Count(value => value.Length > 0)));
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(26)]
    public void Without_A_Score_Of_The_Table_There_Are_No_Values__F032(int? score) =>
        Assert.Empty(AbilityTables.For(Ability.FUE, new AbilityScore(score)));

    [Fact]
    public void The_Keys_Are_Those_Of_The_Advanced_Sheet__F032_FR004()
    {
        var abilities = Enum.GetValues<Ability>().Aggregate(CharacterAbilities.Empty, (all, ability) => all.With(ability, new AbilityScore(12)));

        Assert.All(AbilityTables.All(abilities).Keys, key => Assert.Contains(key, SheetLayout.FieldKeys));
        Assert.Equal(30, AbilityTables.All(abilities).Count);
    }
}
