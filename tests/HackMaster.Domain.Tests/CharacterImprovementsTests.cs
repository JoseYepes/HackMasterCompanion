namespace HackMaster.Domain.Tests;

/// <summary>Dado de Honor automático, modificadores temporales, peso y listas de las dos fichas (F032).</summary>
public class CharacterImprovementsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    private static Character Hero(AdvancedSheet? advanced = null) => new() { Id = "1", Name = "Grimbold", CreatedAt = Now, UpdatedAt = Now, Advanced = advanced };

    private static Dictionary<string, string> Row(params (string Key, string Value)[] cells) => cells.ToDictionary(cell => cell.Key, cell => cell.Value);

    [Theory]
    [InlineData(1, 9, "1")]
    [InlineData(1, 10, "d3")]
    [InlineData(20, 15, "d3")]
    [InlineData(1, 16, "d4")] // errata p. 85: la fila es el máximo
    [InlineData(1, 31, "1")]
    [InlineData(3, 40, "d6+1")]
    [InlineData(5, 50, "d8+1")]
    [InlineData(6, 50, "d8")]
    [InlineData(20, 70, "d12+2")]
    [InlineData(19, 75, "d12+2")]
    [InlineData(20, 75, "d20")]
    [InlineData(10, 100, "d12+1")]
    [InlineData(20, 215, "d12+2")]
    [InlineData(8, 220, "1")]
    [InlineData(20, 400, "d3")]
    [InlineData(20, 405, "1")]
    [InlineData(35, 75, "d20")]
    public void The_Honor_Die_Comes_From_Level_And_Honor__MJ85_Table_5C(int level, int honor, string die) =>
        Assert.Equal(die, HonorDieTable.For(level, honor)!.ToString());

    [Fact]
    public void The_Honor_Die_Is_The_Table_Unless_Written_By_Hand__F032_FR003()
    {
        var hero = Hero() with { Level = 3, Honor = 40 };

        Assert.Equal("d6+1", hero.CurrentHonorDie!.ToString());
        Assert.Equal("d12", (hero with { HonorDie = new HonorDie(12) }).CurrentHonorDie!.ToString());
        Assert.Null((hero with { Honor = null }).CurrentHonorDie);
        Assert.Null((hero with { Level = 0 }).CurrentHonorDie);
    }

    [Fact]
    public void A_Multiclass_Of_Level_1_Uses_The_Column_Of_Level_2__F019_Guide()
    {
        var hero = Hero() with { Level = 1, Honor = 30 };

        Assert.Equal("d3", hero.CurrentHonorDie!.ToString());
        Assert.Equal("d6", (hero with { Class = "Guerrero/Mago" }).CurrentHonorDie!.ToString());
    }

    [Fact]
    public void A_Temporary_Score_Replaces_The_Written_One_Without_Erasing_It__F032_FR005()
    {
        var hero = Hero(AdvancedSheet.Empty.With("current.FUE", "18")) with { Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)) };

        Assert.Equal(new AbilityScore(18), hero.EffectiveAbilities.FUE);
        Assert.Equal(new AbilityScore(18, 60), (hero with { Advanced = hero.Advanced!.With("current.FUE.fraction", "60") }).EffectiveAbilities.FUE);
        Assert.Equal(new AbilityScore(15, 60), (hero with { Advanced = AdvancedSheet.Empty.With("current.FUE.fraction", "60") }).EffectiveAbilities.FUE);
        Assert.Equal(new AbilityScore(15, 47), hero.Abilities.FUE);
        Assert.Equal(18, SkillRules.BaseMastery([Ability.FUE], hero.EffectiveAbilities));
        Assert.Empty(hero.Problems());
    }

    [Fact]
    public void Temporary_Charisma_Also_Moves_Comeliness__MJ21()
    {
        var hero = Hero(AdvancedSheet.Empty.With("current.CAR", "10")) with
        {
            Abilities = CharacterAbilities.Empty.With(Ability.CAR, new AbilityScore(12)).With(Ability.ASP, new AbilityScore(14)),
        };

        Assert.Equal((10, 12), (hero.EffectiveAbilities.CAR.Score, hero.EffectiveAbilities.ASP.Score));
        Assert.Equal(17, (hero with { Advanced = hero.Advanced!.With("current.ASP", "17") }).EffectiveAbilities.ASP.Score);
    }

    [Theory]
    [InlineData("100")]
    [InlineData("-1")]
    [InlineData("mucho")]
    public void A_Temporary_Score_Out_Of_Range_Is_A_Problem_And_Does_Not_Count__F032(string text)
    {
        var hero = Hero(AdvancedSheet.Empty.With("current.FUE", text)) with { Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15)) };

        Assert.Equal(["La puntuación temporal de FUE va de 0 a 99."], hero.Problems());
        Assert.Equal(15, hero.EffectiveAbilities.FUE.Score);
    }

    [Fact]
    public void What_Equals_The_Automatic_Value_Is_Not_Kept_As_Written_By_Hand__F032_FR011()
    {
        var hero = Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+3").With("abilities.str.hit", "+9")) with
        {
            Level = 3,
            Honor = 40,
            HonorDie = new HonorDie(6, 1),
            Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)),
        };

        var clean = hero.WithoutRepeatedValues();

        Assert.Equal((null, null, "+9"), (clean.HonorDie, clean.Advanced!.Get("abilities.str.damage"), clean.Advanced.Get("abilities.str.hit")));
        Assert.Equal(new HonorDie(3), (hero with { HonorDie = new HonorDie(3) }).WithoutRepeatedValues().HonorDie);
        Assert.Null((hero with { Advanced = AdvancedSheet.Empty.With("abilities.str.damage", "+3") }).WithoutRepeatedValues().Advanced);

        // Coincidir con lo que da una puntuación temporal es casualidad: lo escrito se queda.
        var weakened = hero with { Advanced = AdvancedSheet.Empty.With("abilities.str.damage", "+6").With("current.FUE", "18").With("current.FUE.fraction", "47") };
        Assert.Equal("+6", weakened.WithoutRepeatedValues().Advanced!.Get("abilities.str.damage"));
    }

    [Theory]
    [InlineData("3", 3)]
    [InlineData("3,5", 3.5)]
    [InlineData(" 3.5 lb ", 3.5)]
    [InlineData("10 lbs.", 10)]
    [InlineData("1/2", 0.5)]
    [InlineData("1 1/2", 1.5)]
    [InlineData("1½", 1.5)]
    [InlineData("0", 0)]
    public void A_Weight_Is_Read_As_It_Is_Usually_Written__F032_FR007(string text, double weight) => Assert.Equal((decimal)weight, CarriedLoad.Weight(text));

    [Theory]
    [InlineData("ligero")]
    [InlineData("lb")]
    [InlineData("-3")]
    [InlineData("3 kg")]
    [InlineData("1/0")]
    [InlineData("3-4")]
    [InlineData("11/2/3")]
    public void What_Is_Not_A_Weight_Is_Not_Guessed__F032(string text) => Assert.Null(CarriedLoad.Weight(text));

    [Fact]
    public void Eleven_Halves_Is_Not_One_And_A_Half__F032() => Assert.Equal(5.5m, CarriedLoad.Weight("11/2"));

    [Fact]
    public void Only_What_Is_Carried_Weighs_And_Clothes_Add_5__F032_FR007_MJ121()
    {
        var hero = Hero(AdvancedSheet.Empty
            .WithRows("weapons", [Row(("name", "Hacha"), ("weight", "7"), ("carried", "x")), Row(("name", "Lanza"), ("weight", "5"))])
            .WithRows("ranged", [Row(("name", "Arco"), ("weight", "2,5"), ("carried", "x"))])
            .WithRows("gear", [Row(("item", "Cuerda"), ("weight", "ligera"), ("carried", "x")), Row(("item", "Saco"), ("carried", "x"))])
            .WithRows("storedItems", [Row(("item", "Baúl"), ("weight", "50"), ("carried", "x"))])) with
        {
            Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(4)),
        };

        var load = CarriedLoad.Of(hero);

        Assert.Equal((9.5m, 14.5m, 1), (load.Items, load.Total, load.NotCarried));
        Assert.Equal(["Cuerda"], load.Unreadable);
        Assert.Equal(Encumbrance.Heavy, load.Encumbrance);
        Assert.Null(CarriedLoad.Of(hero with { Abilities = CharacterAbilities.Empty }).Encumbrance);
    }

    [Theory]
    [InlineData(1, 3, 5, 7, 9)]
    [InlineData(5, 7, 9, 11, 15)]
    [InlineData(43, 54, 65, 86, 129)]
    [InlineData(86, 108, 129, 172, 258)]
    [InlineData(130, 163, 195, 260, 390)]
    public void The_Limits_Of_Each_Encumbrance_Come_From_The_Weight_Carried__MJ121_Table_9Y(int carried, int light, int moderate, int heavy, int severe) =>
        Assert.Equal(new LoadLimits(carried, light, moderate, heavy, severe), CarriedLoad.LimitsFor(carried));

    [Theory]
    [InlineData(43, Encumbrance.None)]
    [InlineData(43.5, Encumbrance.Light)]
    [InlineData(54, Encumbrance.Light)]
    [InlineData(55, Encumbrance.Moderate)]
    [InlineData(86, Encumbrance.Heavy)]
    [InlineData(129, Encumbrance.Severe)]
    [InlineData(130, Encumbrance.Impossible)]
    public void Each_Weight_Has_Its_Encumbrance__MJ121(double weight, Encumbrance expected) => Assert.Equal(expected, CarriedLoad.LimitsFor(43).For((decimal)weight));

    [Fact]
    public void A_New_Row_With_Only_The_Carried_Mark_Is_Not_Saved__F032()
    {
        Assert.Null(AdvancedSheet.Empty.WithRows("gear", [Row(("item", ""), ("carried", "x"))]).Clean());
        Assert.Equal("x", Assert.Single(AdvancedSheet.Empty.WithRows("gear", [Row(("item", "Cuerda"), ("carried", "x"))]).Clean()!.Rows("gear"))["carried"]);
    }

    [Fact]
    public void Saving_One_Sheet_Keeps_What_Only_The_Other_Changed__F032_FR010()
    {
        var opened = AdvancedSheet.Empty.With("armor.ac", "5").With("current.FUE", "1").WithRows("gear", [Row(("item", "Cuerda"))]);
        var saved = opened.With("armor.ac", "4").With("current.FUE", "2").WithRows("weapons", [Row(("name", "Hacha"))]);
        var mine = opened.WithRows("gear", [Row(("item", "Cuerda"), ("weight", "5")), Row(("item", ""))]);

        var result = AdvancedSheet.Merge(mine, opened, saved)!;

        Assert.Equal(("4", "2"), (result.Get("armor.ac"), result.Get("current.FUE")));
        Assert.Equal("Hacha", Assert.Single(result.Rows("weapons"))["name"]);
        Assert.Equal("5", Assert.Single(result.Rows("gear"))["weight"]);
        Assert.Null(AdvancedSheet.Merge(null, opened, opened));
    }

    [Fact]
    public void The_New_Data_Is_Saved_And_Read_Without_A_New_Format__F032_FR010()
    {
        var hero = Hero(AdvancedSheet.Empty.With("current.FUE", "3").WithRows("weapons", [Row(("name", "Hacha"), ("place", "Cinturón"), ("carried", "x"))]));

        var read = StoredData.ReadCharacterFile(StoredData.WriteCharacterFile(hero));

        Assert.True(hero.HasSameData(read.Value!.Character));
    }
}
