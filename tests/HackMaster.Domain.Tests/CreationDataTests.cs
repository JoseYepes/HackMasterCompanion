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

    internal static Race Race(string slug) => Data.Races.Single(race => race.Slug == slug);

    internal static CharacterClass Class(string slug) => Data.Classes.Single(item => item.Slug == slug);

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
    public void Classes_And_Races_Of_The_Class_Books__CG_GrG_SSG_ZG_PFG()
    {
        var byBook = Data.Classes.GroupBy(item => item.Books[0].Acronym).ToDictionary(group => group.Key, group => group.Count());

        // SSG: 7 escuelas además de la de ilusión, 8 dobles, 19 exclusivos y 4 magos distintos. ZG: 46 zelotes, elegido y chamán. PFG: 12 zelotes y animalista.
        Assert.Equal((7, 8, 38, 48, 13), (byBook["CG"], byBook["GrG"], byBook["SSG"], byBook["ZG"], byBook["PFG"]));
        Assert.Equal(7, Data.Races.Count(race => race.Books[0].Acronym == "PFG"));
    }

    [Theory]
    [InlineData("cazarrecompensas-bounty-hunter", 9, 8)]
    [InlineData("samurai", 9, 10)]
    [InlineData("espadachin-swashbuckler", 13, 8)]
    [InlineData("caballero-sagrado-holy-knight", 6, 12)]
    [InlineData("acrobata-acrobat", 8, 6)]
    [InlineData("charlatan-charlatan", 15, 6)]
    [InlineData("ninja", 4, 6)]
    [InlineData("abjurador-abjurer", 11, 4)]
    [InlineData("adivino-doble-double-specialist-diviner", 10, 4)]
    [InlineData("francotirador-sniper", 5, 4)]
    [InlineData("elementalista-elementalist", 8, 4)]
    [InlineData("chaman", 10, 8)]
    [InlineData("zelote-de-hokalas", 1, 4)]
    [InlineData("zelote-de-odin", 4, 10)]
    [InlineData("zelote-de-navinger", 12, 6)]
    [InlineData("zelote-de-auberon", 2, 4)]
    [InlineData("animalista-animalist", 7, 6)]
    public void Points_And_Hit_Die_Of_The_Class_Books__CG14_GrG6_SSG8_ZG6_PFG19(string slug, int points, int hitDie) =>
        Assert.Equal((points, hitDie), (Class(slug).Points, Class(slug).HitDie));

    [Fact]
    public void A_Sole_Practitioner_Meets_The_School_And_Its_Own_Requirements__SSG21_22() =>
        Assert.Equal([(Ability.CON, new ScoreLimits(15, null, 93)), (Ability.INT, new ScoreLimits(12, null, 1)), (Ability.SAB, new ScoreLimits(13, null, 11))],
            Class("orador-del-poder-power-speaker").Requirements.Select(pair => (pair.Key, pair.Value)));

    [Theory]
    [InlineData("humano", "samurai", true, null)]
    [InlineData("enano", "samurai", false, null)]
    [InlineData("enano", "juglar-minstrel", true, 3)]
    [InlineData("semiogro", "juglar-minstrel", false, null)]
    [InlineData("gnomo-titan", "elementalista-elementalist", false, null)]
    [InlineData("elfo-oscuro-drow", "nigromante-necromancer", true, null)]
    [InlineData("elfo-alto", "nigromante-necromancer", false, null)]
    [InlineData("hada-duende", "zelote-de-benyar", true, 10)]
    [InlineData("hada-duende", "zelote-de-titania", true, 20)]
    [InlineData("humano", "zelote-de-titania", false, null)]
    [InlineData("elfo-grunge-grel", "zelote-de-gronfyr", true, null)]
    [InlineData("elfo-gris", "zelote-de-gronfyr", false, null)]
    [InlineData("elvariel", "mago-tatuado-painted-mage", false, null)]
    [InlineData("grixie", "mago-de-sangre-blood-mage", true, 15)]
    public void Races_And_Levels_Of_The_Class_Books__GrG6_SSG17_ZG12_PFG16_19(string race, string characterClass, bool allowed, int? level)
    {
        var found = Race(race).Classes.SingleOrDefault(item => item.Class == characterClass);

        Assert.Equal((allowed, level), (found is not null, found?.MaxLevel));
    }

    [Fact]
    public void Pixie_Hybrids_Only_Buy_The_Talents_Of_Their_Box__PFG9_15()
    {
        string[] Talents(string race) => [.. Data.Talents.Where(talent => talent.Races.Contains(race)).Select(talent => talent.Slug).Order(StringComparer.Ordinal)];

        Assert.Equal(["bonificador-a-los-puntos-de-golpe", "bonificador-de-ataque", "bonificador-magico", "resistencia-al-frio"], Talents("duende-nixie-pixie-nixie"));
        Assert.Contains("elvariel", Data.Talents.Single(talent => talent.Slug == "ambidiestro").FreeFor);
        Assert.Equal(2, Race("duende-brownie-pixie-brownie").Adjustments[Ability.DES]);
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
