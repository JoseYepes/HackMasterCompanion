using HackMaster.Domain;
using static HackMaster.Domain.Tests.CreationSample;

namespace HackMaster.Domain.Tests;

/// <summary>Comprar habilidades y talentos y terminar el personaje (F010, US3).</summary>
public sealed class CreationFinishTests
{
    private static CharacterClass Class(string slug) => CreationDataTests.Data.Classes.Single(item => item.Slug == slug);

    private static Race Race(string slug) => CreationDataTests.Data.Races.Single(race => race.Slug == slug);

    private static Skill Sample(string type, int cost) => new() { Slug = "x", Name = "X", SearchName = "x", Type = type, Cost = cost };

    [Theory]
    [InlineData("Procedimiento de combate", "mago", 10)]
    [InlineData("Artes marciales", "ilusionista", 10)]
    [InlineData("Académicas", "mago", 3)]
    [InlineData("Mundanas", "mago", 5)]
    [InlineData("Procedimiento de combate", "mago-de-batalla", 5)]
    [InlineData("Académicas", "mago-de-batalla", 5)]
    [InlineData("Procedimiento de combate", "guerrero", 5)]
    public void Mages_Pay_Double_For_Combat_And_Half_For_Academic_Skills__MJ100(string type, string item, int cost) =>
        Assert.Equal(cost, CreationRules.SkillCost(Sample(type, 5), Race("humano"), [Class(item)]));

    [Fact]
    public void A_Titan_Gnome_Pays_Half_For_Combat_Skills__MJ33()
    {
        Assert.Equal(3, CreationRules.SkillCost(Sample("Procedimiento de combate", 5), Race("gnomo-titan"), [Class("guerrero")]));
        Assert.Equal(5, CreationRules.SkillCost(Sample("Académicas", 5), Race("gnomo-titan"), [Class("guerrero")]));
        Assert.Equal(5, CreationRules.SkillCost(Sample("Procedimiento de combate", 5), Race("gnomo"), [Class("guerrero")]));
    }

    [Fact]
    public void The_Prerequisites_Must_Be_Bought_Too__US3_1()
    {
        var advanced = Skill("colocar-trampas-avanzadas");

        Assert.Equal(PrerequisiteStatus.Missing, CreationRules.CheckPrerequisite(advanced, []));
        Assert.Equal(PrerequisiteStatus.Met, CreationRules.CheckPrerequisite(advanced, ["colocar-trampas"]));
    }

    [Fact]
    public void Either_Prerequisite_Is_Enough_With_O__US3_1()
    {
        var blow = Skills.Single(skill => skill.Name.StartsWith("Golpe aplastante", StringComparison.Ordinal));

        Assert.Equal(PrerequisiteStatus.Missing, CreationRules.CheckPrerequisite(blow, []));
        Assert.Equal(PrerequisiteStatus.Met, CreationRules.CheckPrerequisite(blow, ["gung-fu"]));
    }

    [Fact]
    public void A_Prerequisite_That_Is_Not_A_List_Of_Skills_Is_For_The_Player_To_Check__FR007()
    {
        var jousting = Skills.Single(skill => skill.Name.StartsWith("Justa", StringComparison.Ordinal));

        Assert.Equal(PrerequisiteStatus.Unknown, CreationRules.CheckPrerequisite(jousting, []));
    }

    [Fact]
    public void Paying_Again_Rolls_Again_And_The_Ability_Counts_Once__MJ101()
    {
        var trap = Bought("colocar-trampas", new SkillImprovement(5, 2), new SkillImprovement(3, 1));
        var result = Rules.Evaluate(Creation() with { Skills = [trap] });
        var data = Skill("colocar-trampas");

        Assert.Equal(-2 * data.Cost, result.Movements.Single(movement => movement.Step == CharacterCreation.PurchasesStep).Points);
        Assert.Equal(SkillRules.BaseMastery(data.Abilities, result.Final) + 11, Rules.Mastery(trap, result));
    }

    [Fact]
    public void Paying_After_125_Is_Warned__MJ101()
    {
        var full = Bought("colocar-trampas", new SkillImprovement(100, 20), new SkillImprovement(1, 1));

        Assert.Equal(SkillRules.MaxMastery, Rules.Mastery(full, Rules.Evaluate(Creation())));
        Assert.True(Rules.Evaluate(Creation() with { Skills = [full] }).HasIssue("skill:colocar-trampas:max"));
    }

    [Fact]
    public void The_Mastery_And_Honor_Dice_Penetrate__Errata()
    {
        // d10: 9. d3: 3, otra vez 2 − 1: 4, como en el ejemplo de la errata.
        Assert.Equal(new SkillImprovement(9, 4), CreationRules.RollImprovement(10, new HonorDie(3), new SequenceRandom(9, 3, 2)));
        // d4+1: 4, 4 − 1 y 1 − 1, más el bono. Un Dado de Honor de 1 no se tira.
        Assert.Equal(new SkillImprovement(2, 8), CreationRules.RollImprovement(6, new HonorDie(4, 1), new SequenceRandom(2, 4, 4, 1)));
        Assert.Equal(new SkillImprovement(2, 1), CreationRules.RollImprovement(6, new HonorDie(1), new SequenceRandom(2)));
    }

    [Fact]
    public void A_Talent_Costs_Its_Points_Unless_The_Race_Has_It_Free__MJ337()
    {
        var human = Rules.Evaluate(Creation() with { Talents = ["ambidiestro"] });
        var elf = Rules.Evaluate(Creation() with { Race = "elfo-gris", Talents = ["ambidiestro"] });

        Assert.Equal(-5, human.Movements.Single(movement => movement.Step == CharacterCreation.PurchasesStep).Points);
        Assert.Equal(0, elf.Movements.Single(movement => movement.Step == CharacterCreation.PurchasesStep).Points);
        Assert.True(Rules.Evaluate(Creation() with { Talents = ["revolotear"] }).HasIssue("talent:revolotear"));
    }

    [Fact]
    public void A_Skill_For_Some_Mages_Is_Offered_To_Them_And_Checked_By_The_Player__SSG53()
    {
        var skill = CreationSample.Skills.Single(item => item.Classes.Any(allowed => allowed.StartsWith("Grupo de magos (", StringComparison.Ordinal)));
        var creation = Creation() with { Skills = [new(skill.Slug, skill.Name, [new SkillImprovement(1, 1)])] };

        Assert.True(Rules.Evaluate(creation).HasIssue($"skill:{skill.Slug}:class"));
        var mage = Rules.Evaluate(creation with { Classes = ["mago"] });
        Assert.False(mage.HasIssue($"skill:{skill.Slug}:class"));
        Assert.True(mage.HasIssue($"skill:{skill.Slug}:condition"));
    }

    [Fact]
    public void Honor_And_Points_Of_The_Same_Entry_Are_Both_In_The_Sheet__FR004()
    {
        var creation = Creation() with { Entries = [new(CharacterCreation.BackgroundStep, "Bastardo noble", 2, -3)] };

        var notes = Rules.Finish(creation, "b", Now)!.Notes!;

        Assert.Contains("- Bastardo noble: −3 de Honor", notes, StringComparison.Ordinal);
        Assert.Contains("- Bastardo noble: +2", notes, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Skill_Without_Its_Roll_Blocks_The_End__US3_1()
    {
        var creation = Creation() with { Skills = [Bought("colocar-trampas", [null])] };

        Assert.Null(Rules.Finish(creation, "b", Now));
        Assert.True(Rules.Evaluate(creation).HasIssue("skill:colocar-trampas:roll"));
    }

    [Fact]
    public void Finishing_Creates_A_Normal_Sheet_And_Turns_The_Points_Left_Into_Gold__MJ80_Errata()
    {
        var creation = Creation(str: 14) with
        {
            Race = "semielfo",
            Alignment = "Neutral",
            Skills = [Bought("colocar-trampas", new SkillImprovement(5, 2))],
            Talents = ["vista-aguda"],
            Quirks = [new("Tacaño", Major: false)],
            Fractions = new Dictionary<Ability, int> { [Ability.FUE] = 2 },
        };
        var result = Rules.Evaluate(creation);

        var sheet = Rules.Finish(creation, "b", Now);

        Assert.NotNull(sheet);
        Assert.Empty(sheet.Problems());
        Assert.Equal(("b", "Puño Cerrado", "Semielfo", "Guerrero", 1, "Neutral"), (sheet.Id, sheet.Name, sheet.Race, sheet.Class, sheet.Level, sheet.Alignment));
        Assert.Equal(new AbilityScore(14, 0), sheet.Abilities.FUE); // 14/100 se escribe 14/00
        Assert.Equal(result.Honor, sheet.Honor);
        Assert.Null(sheet.HonorDie); // sale solo de la tabla y cambia con el nivel (F032)
        Assert.Equal(result.HonorDie, sheet.CurrentHonorDie);
        var skill = Assert.Single(sheet.Skills);
        Assert.Equal((Skill("colocar-trampas").Cost, new SkillImprovement(5, 2)), (skill.Points, Assert.Single(skill.Improvements)));
        Assert.Equal($"{result.PointsLeft * 25} po de los PC que sobraron", sheet.Equipment);
        Assert.Equal("Vista aguda", sheet.Advanced!.Get("talents.talents"));
        Assert.Equal("Tacaño (menor)", sheet.Advanced.Get("talents.quirks"));
        Assert.Contains("Raza: Semielfo: +11", sheet.Notes, StringComparison.Ordinal);
    }

    [Fact]
    public void What_The_Master_Allowed_Is_Written_In_The_Sheet__FR007()
    {
        var creation = Creation(con: 11) with { Race = "enano" };
        creation = creation with { Allowed = [.. Rules.Evaluate(creation).Issues.Select(issue => issue.Key)] };

        Assert.Contains("Permitido por el Máster:\n- Enano: CON 11: necesita 12.", Rules.Finish(creation, "b", Now)!.Notes, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Free_Talents_Of_The_Race_Are_In_The_Sheet__MJ337() =>
        Assert.Contains("Ambidiestro (por su raza)", Rules.Finish(Creation() with { Race = "elfo-gris" }, "b", Now)!.Advanced!.Get("talents.talents"), StringComparison.Ordinal);
}
