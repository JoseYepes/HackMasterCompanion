using System.Text.Json;
using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>
/// Contrasta <c>data/creation.json</c> con valores leídos en la imagen del manual (F010, FR-003). Si falla
/// tras una importación, la hoja ha cambiado: hay que comprobar el libro.
/// </summary>
public sealed class CreationDataTests
{
    internal static CreationFile Data { get; } = JsonSerializer.Deserialize<CreationFile>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "creation.json")), GameDataJson.Options)!;

    private static Race Race(string slug) => Data.Races.Single(race => race.Slug == slug);

    private static CharacterClass Class(string slug) => Data.Classes.Single(item => item.Slug == slug);

    [Theory]
    [InlineData("elfo-alto", 12)]
    [InlineData("elfo-silvano", 12)]
    [InlineData("elfo-gris", 12)]
    [InlineData("elfo-grunge-grel", 13)]
    [InlineData("elfo-oscuro-drow", 13)]
    [InlineData("enano", 10)]
    [InlineData("gnomiano", 10)]
    [InlineData("gnomo", 10)]
    [InlineData("gnomo-titan", 15)]
    [InlineData("hada-duende", 14)]
    [InlineData("humano", 10)]
    [InlineData("mediano", 11)]
    [InlineData("mediano-farrucon", 11)]
    [InlineData("semielfo", 11)]
    [InlineData("semiogro", 8)]
    [InlineData("semiorco", 8)]
    public void Race_Points__MJ25_38(string slug, int points) => Assert.Equal(points, Race(slug).Points);

    [Theory]
    [InlineData("guerrero", 10, 10)]
    [InlineData("barbaro", 7, 12)]
    [InlineData("berserk", 8, 12)]
    [InlineData("caballero", 10, 12)]
    [InlineData("caballero-errante", 5, 10)]
    [InlineData("caballero-oscuro", 12, 10)]
    [InlineData("explorador", 10, 8)]
    [InlineData("monje", 12, 6)]
    [InlineData("paladin", 12, 10)]
    [InlineData("mago", 9, 4)]
    [InlineData("ilusionista", 9, 4)]
    [InlineData("mago-de-batalla", 8, 4)]
    [InlineData("clerigo", 10, 8)]
    [InlineData("druida", 10, 8)]
    [InlineData("ladron", 12, 6)]
    [InlineData("asesino", 9, 6)]
    [InlineData("bardo", 8, 6)]
    public void Class_Points_And_Hit_Die__MJ40(string slug, int points, int hitDie) => Assert.Equal((points, hitDie), (Class(slug).Points, Class(slug).HitDie));

    [Fact]
    public void There_Are_No_Other_Races_Or_Classes_Of_The_Manual__MJ23_39()
    {
        Assert.Equal(16, Data.Races.Count(race => race.Books[0].Acronym == "MJ"));
        Assert.Equal(17, Data.Classes.Count(item => item.Books[0].Acronym == "MJ"));
    }

    [Fact]
    public void Race_Limits_Depend_On_The_Sex__MJ23()
    {
        Assert.Equal(new AbilityLimits(new ScoreLimits(8, 18), new ScoreLimits(8, 17)), Race("enano").Limits[Ability.FUE]);
        Assert.Equal(new AbilityLimits(new ScoreLimits(null, 12), new ScoreLimits(null, 12)), Race("semiogro").Limits[Ability.ASP]);
        Assert.Equal(6, Race("semiorco").Limits[Ability.FUE].Female.Min);
        Assert.Empty(Race("humano").Limits);
        Assert.All(Data.Races.Where(race => race.Slug != "humano"), race => Assert.Equal(7, race.Limits.Count));
    }

    [Fact]
    public void Race_Adjustments__MJ24()
    {
        Assert.Equal([(Ability.FUE, -6), (Ability.DES, 2), (Ability.INT, 1), (Ability.SAB, 1), (Ability.CAR, 2), (Ability.ASP, 3)],
            Race("hada-duende").Adjustments.Select(pair => (pair.Key, pair.Value)));
        Assert.Equal([(Ability.FUE, 2), (Ability.CON, 2), (Ability.INT, -2), (Ability.SAB, -1), (Ability.CAR, -3), (Ability.ASP, -5)],
            Race("semiogro").Adjustments.Select(pair => (pair.Key, pair.Value)));
    }

    [Theory]
    [InlineData("gnomo-titan", "mago-de-batalla", true)]
    [InlineData("gnomo", "mago-de-batalla", false)]
    [InlineData("mediano-farrucon", "asesino", true)]
    [InlineData("mediano", "asesino", false)]
    [InlineData("elfo-silvano", "barbaro", true)]
    [InlineData("elfo-gris", "barbaro", false)]
    [InlineData("elfo-oscuro-drow", "caballero", false)]
    [InlineData("semielfo", "bardo", true)]
    [InlineData("humano", "paladin", true)]
    public void Classes_Allowed_To_Each_Race__MJ24(string race, string characterClass, bool allowed) =>
        Assert.Equal(allowed, Race(race).Classes.Any(item => item.Class == characterClass));

    [Fact]
    public void Every_Combination_Uses_Classes_The_Race_Allows__MJ73() =>
        Assert.All(Data.Races, race => Assert.All(race.Combinations, combination =>
            Assert.All(combination, slug => Assert.Contains(race.Classes, item => item.Class == slug))));

    [Theory]
    [InlineData("ambidiestro", 5, "elfo-gris", true)]
    [InlineData("piel-dura", 10, "semiogro", true)]
    [InlineData("piel-gruesa", 10, "enano", false)]
    [InlineData("revolotear", 2, "hada-duende", false)]
    [InlineData("rastrear-caza", 5, "elfo-grunge-grel", false)]
    public void Talent_Costs_And_Who_Has_Them_Free__MJ337_340(string slug, int cost, string race, bool free)
    {
        var talent = Data.Talents.Single(item => item.Slug == slug);

        Assert.Equal(cost, talent.Cost);
        Assert.Contains(race, free ? talent.FreeFor : talent.Races);
    }

    [Fact]
    public void Every_Doubt_Has_A_Provisional_Decision__Constitution_II() => Assert.All(Data.Doubts, doubt => Assert.NotNull(doubt.Provisional));
}
