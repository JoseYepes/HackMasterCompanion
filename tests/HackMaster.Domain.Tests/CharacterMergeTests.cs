using System.Security.Cryptography;
using System.Text;

namespace HackMaster.Domain.Tests;

/// <summary>Guardar una ficha no pisa lo que solo cambió la otra (F032, FR-010; revisión independiente).</summary>
public class CharacterMergeTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    private static readonly Character Opened = new()
    {
        Id = "1",
        Name = "Grimbold",
        HitPoints = 10,
        Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15)).With(Ability.DES, new AbilityScore(12)),
        Skills = [new CharacterSkill("rastrear", "Rastrear", 25), new CharacterSkill("nadar", "Nadar", 30)],
        Advanced = AdvancedSheet.Empty.With("armor.ac", "5").WithRows("gear", [Row(("item", "Cuerda")), Row(("item", "Saco"))]),
        CreatedAt = At,
        UpdatedAt = At,
    };

    private static Dictionary<string, string> Row(params (string Key, string Value)[] cells) => cells.ToDictionary(cell => cell.Key, cell => cell.Value);

    [Fact]
    public void Common_Data_Is_Merged_One_By_One__F032_FR010()
    {
        var saved = Opened with { HitPoints = 20, SharedWithMaster = true, Abilities = Opened.Abilities.With(Ability.FUE, new AbilityScore(16)) };
        var mine = Opened with { Notes = "Mías", Abilities = Opened.Abilities.With(Ability.DES, new AbilityScore(13)), UpdatedAt = At.AddMinutes(1) };

        var merged = Character.Merge(mine, Opened, saved);

        Assert.Equal((20, "Mías", true, At.AddMinutes(1)), (merged.HitPoints, merged.Notes, merged.SharedWithMaster, merged.UpdatedAt));
        Assert.Equal((16, 13), (merged.Abilities.FUE.Score, merged.Abilities.DES.Score));
    }

    [Fact]
    public void What_Both_Changed_Is_Mine_And_What_I_Cleared_Stays_Cleared__F032_FR010()
    {
        var merged = Character.Merge(Opened with { HitPoints = null, Advanced = Opened.Advanced!.With("armor.ac", null) }, Opened, Opened with { HitPoints = 20 });

        Assert.Null(merged.HitPoints);
        Assert.Null(merged.Advanced!.Get("armor.ac"));
    }

    [Fact]
    public void Skills_Added_Changed_And_Removed_On_Each_Side_Are_Kept__F032_FR010()
    {
        var saved = Opened with { Skills = [Opened.Skills[0], Opened.Skills[1] with { Mastery = 50 }, new CharacterSkill("botanica", "Botánica")] };
        var mine = Opened with { Skills = [Opened.Skills[0] with { Mastery = 40 }, Opened.Skills[1]] };

        Assert.Equal([("rastrear", 40), ("nadar", 50), ("botanica", null)], Character.Merge(mine, Opened, saved).Skills.Select(skill => (skill.Slug, skill.Mastery)));
        Assert.Equal(["nadar", "botanica"], Character.Merge(Opened with { Skills = [Opened.Skills[1]] }, Opened, saved).Skills.Select(skill => skill.Slug));
    }

    [Fact]
    public void A_Skill_Removed_In_The_Other_Does_Not_Come_Back_Unless_It_Was_Changed_Here__F032_FR010()
    {
        var saved = Opened with { Skills = [Opened.Skills[0]] };

        Assert.Equal(["rastrear"], Character.Merge(Opened with { Skills = [Opened.Skills[0] with { Mastery = 40 }, Opened.Skills[1]] }, Opened, saved).Skills.Select(skill => skill.Slug));
        Assert.Equal(["rastrear", "nadar"], Character.Merge(Opened with { Skills = [Opened.Skills[0], Opened.Skills[1] with { Mastery = 40 }] }, Opened, saved).Skills.Select(skill => skill.Slug));
    }

    [Fact]
    public void A_Second_Equal_Row_Added_In_The_Other_Is_Kept__F032_FR010()
    {
        AdvancedSheet Gear(params string[] items) => AdvancedSheet.Empty.WithRows("gear", items.Select(item => Row(("item", item))).ToList());

        var merged = AdvancedSheet.Merge(Gear("Farol", "Saco"), Gear("Antorcha", "Saco"), Gear("Antorcha", "Saco", "Antorcha", "Saco"))!;

        Assert.Equal(["Farol", "Saco", "Antorcha", "Saco"], merged.Rows("gear").Select(row => row["item"]));
    }

    [Fact]
    public void Rows_Added_And_Changed_On_Each_Side_Are_Kept__F032_FR010()
    {
        var saved = Opened with { Advanced = Opened.Advanced!.WithRows("gear", [Row(("item", "Cuerda"), ("place", "Mochila")), Row(("item", "Saco")), Row(("item", "Vela"))]) };
        var mine = Opened with { Advanced = Opened.Advanced!.WithRows("gear", [Row(("item", "Cuerda"), ("weight", "5")), Row(("item", "Saco")), Row(("item", "Pala"))]) };

        var rows = Character.Merge(mine, Opened, saved).Advanced!.Rows("gear");

        Assert.Equal(["Cuerda", "Saco", "Pala", "Vela"], rows.Select(row => row["item"]));
        Assert.Equal(("5", "Mochila"), (rows[0]["weight"], rows[0]["place"]));

        // Si aquí se quitó una fila, no se sabe cuál es cuál: se conservan las de aquí y las nuevas de allí.
        var removed = Opened with { Advanced = Opened.Advanced!.WithRows("gear", [Row(("item", "Saco"))]) };
        var added = Opened with { Advanced = Opened.Advanced!.WithRows("gear", [.. Opened.Advanced!.Rows("gear"), Row(("item", "Vela"))]) };
        Assert.Equal(["Saco", "Vela"], Character.Merge(removed, Opened, added).Advanced!.Rows("gear").Select(row => row["item"]));
    }

    [Theory]
    [InlineData("1.500")]
    [InlineData("1,500 lb")]
    public void A_Thousands_Separator_Is_Not_Read_As_Decimals__F032_FR007(string text) => Assert.Null(CarriedLoad.Weight(text));

    [Fact]
    public void Carried_Rows_Without_Weight_Are_Counted_And_A_Written_Limit_Is_Used__F032_FR007()
    {
        var hero = Opened with
        {
            Advanced = AdvancedSheet.Empty.With("abilities.str.carried", "40 lb").WithRows("gear", [Row(("item", "Saco"), ("carried", "x")), Row(("item", "Baúl"))]),
        };

        var load = CarriedLoad.Of(hero);

        Assert.Equal((1, 40, 50), (load.WithoutWeight, load.Limits!.None, load.Limits.Light));
        Assert.Equal(86, CarriedLoad.Of(hero with { Advanced = hero.Advanced.With("abilities.str.carried", "mucho") }).Limits!.None);
    }

    [Fact]
    public void The_Notes_Of_The_Tables_Are_Shown__MJ18_MJ20()
    {
        static string Value(Ability ability, int score, string key) => AbilityTables.For(ability, new AbilityScore(score)).Single(effect => effect.Key == key).Value;

        Assert.Equal("30 % (solo habilidades y competencias)", Value(Ability.INT, 7, "abilities.int.learning"));
        Assert.Equal("30 %", Value(Ability.INT, 8, "abilities.int.learning"));
        Assert.Equal("Hasta 2.º nivel", Value(Ability.INT, 20, "abilities.int.illusions"));
        Assert.Equal("0 (siempre puede tener un compinche)", Value(Ability.CAR, 1, "abilities.cha.henchmen"));
    }

    /// <summary>La tabla entera, comprobada casilla a casilla contra la p. 85 en la revisión independiente: si algo cambia sin querer, se nota.</summary>
    [Fact]
    public void The_Whole_Honor_Die_Table_Is_The_Reviewed_One__MJ85_Table_5C()
    {
        var table = string.Join('\n', Enumerable.Range(3, 79).Select(row => $"{row * 5}: " + string.Join(' ', Enumerable.Range(1, 20).Select(level => HonorDieTable.For(level, row * 5)))));

        Assert.Equal("3BDC7C240EAA9FD41CA147EA451EC2F66C875F5258113F9F1EF1504B3CC564DC", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(table))));
    }
}
