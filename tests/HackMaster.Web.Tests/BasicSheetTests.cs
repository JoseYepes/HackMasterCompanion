using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>La hoja básica de dos caras para imprimir (F012).</summary>
public sealed class BasicSheetTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);

    private readonly PlayerCharacters _characters;

    public BasicSheetTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        var store = new IndexedStore(JSInterop.JSRuntime);
        _characters = new PlayerCharacters(store);
        Services.AddSingleton(TestData.Create());
        Services.AddSingleton(store);
        Services.AddSingleton(_characters);
        Services.AddSingleton(new PlayerBooks(store));
    }

    private static Character Grimbold(AdvancedSheet? advanced = null) => new()
    {
        Id = "ficha-1",
        Name = "Grimbold",
        Race = "Enano",
        Class = "Guerrero",
        Level = 3,
        Alignment = "Legal bueno",
        HitPoints = 41,
        Honor = 17,
        HonorDie = new HonorDie(6, 1),
        Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)),
        Skills = [new CharacterSkill("rastrear", "Rastrear", 25, 2)],
        Equipment = "Cuerda de seda",
        Notes = "Odia a los orcos",
        Advanced = advanced,
        CreatedAt = At,
        UpdatedAt = At,
    };

    private IRenderedComponent<SheetPrint> Basic(Character character)
    {
        Assert.Null(_characters.SaveAsync(character).GetAwaiter().GetResult());
        var page = Render<SheetPrint>(parameters => parameters.Add(print => print.Id, character.Id));
        page.Find("[data-testid=print-basic]").Change("basic");
        return page;
    }

    private static string Text(IRenderedComponent<SheetPrint> page) => page.Find("[data-testid=sheet-print]").TextContent;

    [Fact]
    public void The_Basic_Sheet_Is_Chosen_Instead_Of_The_Sections_And_Back__F012_FR001()
    {
        var page = Basic(Grimbold());

        Assert.Equal(2, page.FindAll(".basic-side").Count);
        Assert.Empty(page.FindAll(".print-section"));
        Assert.Empty(page.FindAll("[data-testid^=print-choose-]"));
        Assert.Contains("ficha avanzada", page.Find("[data-testid=print-basic-help]").TextContent, StringComparison.Ordinal);
        page.Find("[data-testid=print-now]").Click();
        Assert.Single(JSInterop.Invocations["print"]);

        page.Find("[data-testid=print-sections]").Change("sections");
        Assert.Empty(page.FindAll(".basic-side"));
        Assert.NotEmpty(page.FindAll(".print-section"));
    }

    [Fact]
    public void The_Common_Data_Is_Written__F012_US1_2()
    {
        var text = Text(Basic(Grimbold()));

        Assert.All(
            ["Grimbold", "Enano", "Guerrero", "Legal bueno", "41", "17", $"{new HonorDie(6, 1)}", $"{new AbilityScore(15, 47)}", "Rastrear: 25 %", "Cuerda de seda", "Odia a los orcos"],
            value => Assert.Contains(value, text, StringComparison.Ordinal));
    }

    /// <summary>Los campos de la avanzada que tienen sitio en la hoja de papel (plan.md).</summary>
    public static TheoryData<string> Places => new(
        "identity.player", "identity.sex", "identity.age", "identity.height", "identity.weight", "identity.hair", "identity.eyes", "identity.deity", "identity.handedness",
        "family.clan.name", "family.homeland", "family.socialClass", "family.birthDate", "family.birthOrder", "family.siblings", "family.background", "family.feuds", "family.enemies",
        "abilities.*", "honor.temporary", "movement.*", "saves.*", "armor.ac", "armor.body", "armor.helmet", "armor.shield", "armor.other", "hp.current", "hp.dice", "hp.conAdjustment",
        "talents.*", "supplies.*", "experience.*", "treasure.*", "notes.*");

    [Theory]
    [MemberData(nameof(Places))]
    public void Every_Advanced_Field_With_A_Place_Is_Written__F012_FR003(string pattern)
    {
        var keys = SheetLayout.FieldKeys.Where(key => pattern.EndsWith('*') ? key.StartsWith(pattern[..^1], StringComparison.Ordinal) : key == pattern).ToList();
        Assert.NotEmpty(keys);
        var sheet = keys.Aggregate(AdvancedSheet.Empty, (all, key) => all.With(key, $"[{key}]"));

        var text = Text(Basic(Grimbold(sheet)));

        Assert.All(keys, key => Assert.Contains($"[{key}]", text, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("weapons", "name hit damageBonus speed type weight damage special")]
    [InlineData("ranged", "name hit damageBonus speed type weight damage special range ammo")]
    [InlineData("adjustedAc", "when ac otherAc versus")]
    [InlineData("gear", "item place weight")]
    [InlineData("carriedCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("storedCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("hiddenCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("magicItems", "name aura effects")]
    [InlineData("mageSpells", "level name memorized")]
    [InlineData("clericSpells", "level name memorized")]
    [InlineData("druidSpells", "level name memorized")]
    [InlineData("henchmen", "name ac race class level attacks damage hp quirks notes")]
    [InlineData("animals", "type name ac dice attacks damage hp skills description")]
    public void Every_Row_Is_Written_Even_If_The_Paper_Has_Fewer__F012_US1_4(string list, string columns)
    {
        var names = columns.Split(' ');
        var rows = Enumerable.Range(1, 40).Select(i => (IReadOnlyDictionary<string, string>)names.ToDictionary(name => name, name => $"[{name}{i}]")).ToList();

        var text = Text(Basic(Grimbold(AdvancedSheet.Empty.WithRows(list, rows))));

        Assert.All(rows.SelectMany(row => row.Values), value => Assert.Contains(value, text, StringComparison.Ordinal));
    }

    [Fact]
    public void Skills_Beyond_The_Sixteen_Of_The_Paper_Are_Written__F012_US1_4()
    {
        var skills = Enumerable.Range(1, 20).Select(i => new CharacterSkill($"h{i}", $"Habilidad {i}", 10 + i)).ToList();

        var text = Text(Basic(Grimbold() with { Skills = skills }));

        Assert.All(skills, skill => Assert.Contains($"{skill.Name}: {skill.Mastery} %", text, StringComparison.Ordinal));
    }

    [Fact]
    public void What_Is_Missing_Has_A_Gap_To_Write__F012_US1_3()
    {
        var page = Basic(new Character { Id = "ficha-1", Name = "Vacía", CreatedAt = At, UpdatedAt = At });

        Assert.All(["Señor/patrón", "Dios protector", "Fama"], label => Assert.Contains(page.FindAll(".print-field"), field =>
            field.QuerySelector(".print-label")!.TextContent == label && field.QuerySelector(".print-value")!.TextContent.Length == 0));
        Assert.Equal(5, page.FindAll("[data-list=basic-weapons] tbody tr").Count);
        Assert.Equal(16, page.FindAll("[data-list=basic-skills] li").Count);
        Assert.Equal(10, page.FindAll("[data-list=basic-gear] tbody tr").Count);
        Assert.Equal(2, page.FindAll("[data-list=basic-henchmen] tbody").Count);
    }
}
