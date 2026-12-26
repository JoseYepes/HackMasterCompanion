using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Components;
using HackMaster.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Conjuntos y muchas habilidades en la ficha (F011).</summary>
public sealed class CharacterSuiteTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private readonly PlayerCharacters _characters;
    private readonly PlayerSuites _suites;
    private readonly QueueRandom _random = new();

    public CharacterSuiteTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        var data = TestData.Create();
        var store = new IndexedStore(JSInterop.JSRuntime);
        var browser = new BrowserStore(JSInterop.JSRuntime);
        _characters = new PlayerCharacters(store);
        _suites = new PlayerSuites(data, browser);
        Services.AddSingleton(data);
        Services.AddSingleton(store);
        Services.AddSingleton(browser);
        Services.AddSingleton(_characters);
        Services.AddSingleton(_suites);
        Services.AddSingleton(new PlayerBooks(store));
        Services.AddSingleton<IRandom>(_random);
    }

    private static Character Hero(params CharacterSkill[] skills) => new()
    {
        Id = "ficha-1",
        Name = "Grimbold",
        Abilities = Enum.GetValues<Ability>().Aggregate(CharacterAbilities.Empty, (all, ability) => all.With(ability, new AbilityScore(12))),
        HonorDie = new HonorDie(12, 1),
        Skills = skills,
        CreatedAt = At,
        UpdatedAt = At,
    };

    private IRenderedComponent<CharacterEditor> Edit(Character character)
    {
        Assert.Null(_characters.SaveAsync(character).GetAwaiter().GetResult());
        return Render<CharacterEditor>(parameters => parameters.Add(page => page.Id, character.Id));
    }

    private CharacterSkill Suite(SkillSuite suite, int? mastery = null) => new(suite.Slug, suite.Name, mastery) { Suite = _suites.ToSheetSuite(suite) };

    private static string Text(IRenderedComponent<CharacterEditor> page, string testId) => page.Find($"[data-testid={testId}]").TextContent.Trim();

    private static string[] Names(IRenderedComponent<CharacterEditor> page) =>
        [.. page.FindAll("[data-testid=character-skill] > .component-name").Select(name => name.TextContent.Trim().Split("  ")[0].Split('\n')[0].Trim())];

    private void Add(IRenderedComponent<CharacterEditor> page, string search, string label)
    {
        page.Find("[data-testid=character-skill-search]").Input(search);
        page.FindAll("[data-testid=character-skill-result] button").Single(button => button.GetAttribute("aria-label") == $"Añadir {label}").Click();
    }

    [Fact]
    public void A_Suite_Is_Found_And_Added_As_One_Line_Showing_Its_Skills__US1_1()
    {
        var page = Edit(Hero());

        Add(page, "carto", "Cartógrafo (conjunto)");

        Assert.Single(page.FindAll("[data-testid=character-skill]"));
        Assert.Contains("(conjunto)", Text(page, "character-skill-kind"), StringComparison.Ordinal);
        Assert.Contains("12 %", Text(page, "character-skill-value"), StringComparison.Ordinal);
        Assert.Contains("Zoología", Assert.Single(page.FindAll("[data-testid=character-suite-part]")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Official_Suite_Of_The_Same_Name_Is_Another_One_And_Says_Its_Skills_Are_Unknown__FR001()
    {
        var page = Edit(Hero());

        Add(page, "carto", "Cartógrafo (conjunto)");
        Add(page, "carto", "Cartógrafo (conjunto oficial)");
        Add(page, "carto", "Cartógrafo (conjunto)");

        Assert.Equal(2, page.FindAll("[data-testid=character-skill]").Count);
        Assert.Contains("ya está en la ficha", page.Markup, StringComparison.Ordinal);
        Assert.Contains("La fuente no detalla", page.FindAll("[data-testid=character-suite-parts]")[1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_Skill_Is_Rolled_With_The_Best_Mastery_From_Both_Places__US1_4()
    {
        var page = Edit(Hero(Suite(TestData.CartografoCustom, 40), new CharacterSkill("zoologia", "Zoología", 60)));

        Assert.Contains("suelta: 60 %", Text(page, "character-suite-part-best"), StringComparison.Ordinal);
        _random.Enqueue(50);
        page.Find("[data-testid=character-suite-part-check]").Click();

        var result = Text(page, "character-suite-part-result");
        Assert.Contains("contra 60 % («Zoología»)", result, StringComparison.Ordinal);
        Assert.Contains("Éxito", result, StringComparison.Ordinal);

        var other = Edit(Hero(Suite(TestData.CartografoCustom, 40), new CharacterSkill("zoologia", "Zoología", 20)) with { Id = "ficha-2" });
        Assert.Contains("Se tira con «Cartógrafo»: 40 %", Text(other, "character-skill-best"), StringComparison.Ordinal);
        _random.Enqueue(30);
        other.FindAll("[data-testid=character-skill-check]")[1].Click();
        Assert.Contains("contra 40 % («Cartógrafo»)", Text(other, "character-skill-check-result"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_Suite_Is_Improved_And_Saved_Like_A_Skill__US1_2()
    {
        var page = Edit(Hero(Suite(TestData.CartografoCustom)));

        page.Find("[data-testid=character-skill-new-mastery]").Input("3");
        page.Find("[data-testid=character-skill-new-honor]").Input("8");
        page.Find("[data-testid=character-skill-add-improvement]").Click();
        Assert.Contains("23 %", Text(page, "character-skill-value"), StringComparison.Ordinal);
        page.Find("[data-testid=character-save]").Click();

        var saved = Assert.Single(_characters.Find("ficha-1")!.Skills);
        Assert.Equal([new SkillImprovement(3, 8)], saved.Improvements);
        Assert.Equal("zoologia", Assert.Single(saved.Suite!.Components).Slug);
    }

    [Fact]
    public async Task An_Own_Suite_Stays_In_The_Sheet_When_It_Is_Deleted__US1_5()
    {
        var components = new[] { new SuiteComponentRef(ElementKind.Skill, "rastrear"), new SuiteComponentRef(ElementKind.Skill, "zoologia") };
        Assert.Null((await _suites.SaveAsync("Batidor", components, [Ability.SAB], null, At)).Problem);
        var page = Edit(Hero());
        Add(page, "batidor", "Batidor (conjunto)");
        page.Find("[data-testid=character-save]").Click();

        await _suites.DeleteAsync("batidor");
        var again = Edit(_characters.Find("ficha-1")!);

        Assert.Contains("conjunto propio", Text(again, "character-skill-kind"), StringComparison.Ordinal);
        Assert.Contains("12 %", Text(again, "character-skill-value"), StringComparison.Ordinal);
        Assert.Equal(2, again.FindAll("[data-testid=character-suite-part]").Count);
        Assert.Empty(again.FindAll("[data-testid=character-skill-missing]"));
    }

    [Fact]
    public void The_Printed_Sheet_Names_The_Skills_Of_The_Suite__US1_6()
    {
        var character = Hero(Suite(TestData.CartografoCustom, 40));

        var line = SheetSkill.All(character, TestData.Create()).Single();

        Assert.Equal("Cartógrafo (conjunto: Zoología): 40 % · aprendiz", line.Summary);
        var printed = Render<SheetView>(parameters => parameters
            .Add(view => view.Character, character)
            .Add(view => view.Blanks, true)
            .Add(view => view.Section, SheetLayout.Sections.Single(section => section.Blocks.Any(block => block is SheetCommon { Part: SheetCommonPart.Skills }))));
        Assert.Contains(line.Summary, printed.Markup, StringComparison.Ordinal);
    }

    // US2: muchas habilidades.
    private Character Crowd() => Hero(
        [
            .. Enumerable.Range(1, 8).Select(number => new CharacterSkill($"h{number}", $"Habilidad {number}", number)),
            new CharacterSkill("bot", "Álgebra", 90),
            Suite(TestData.CartografoCustom, 50),
        ]);

    [Fact]
    public void A_Short_List_Has_No_Filter__US2_1()
    {
        Assert.Empty(Edit(Hero(new CharacterSkill("a", "A"))).FindAll("[data-testid=character-skill-filter]"));
        Assert.Single(Edit(Crowd() with { Id = "ficha-2" }).FindAll("[data-testid=character-skill-filter]"));
    }

    [Theory]
    [InlineData("ALGE", "Álgebra")]
    [InlineData("zoo", "Cartógrafo")]
    public void The_Filter_Finds_Names_And_The_Skills_Of_A_Suite__US2_1(string filter, string expected)
    {
        var page = Edit(Crowd());

        page.Find("[data-testid=character-skill-filter]").Input(filter);

        Assert.StartsWith(expected, Assert.Single(Names(page)), StringComparison.Ordinal);
        Assert.Equal("Se ven 1 de 10.", Text(page, "character-skill-shown"));
    }

    [Fact]
    public void The_Order_Changes_Only_What_Is_Seen__US2_2()
    {
        var page = Edit(Crowd());

        page.Find("[data-testid=character-skill-order]").Change("Mastery");
        Assert.StartsWith("Álgebra", Names(page)[0], StringComparison.Ordinal);
        Assert.StartsWith("Cartógrafo", Names(page)[1], StringComparison.Ordinal);
        Assert.StartsWith("Habilidad 1", Names(page)[^1], StringComparison.Ordinal);
        page.Find("[data-testid=character-skill-order]").Change("Name");
        Assert.StartsWith("Habilidad 8", Names(page)[^1], StringComparison.Ordinal);
        page.Find("[data-testid=character-save]").Click();

        Assert.Equal("Habilidad 1", _characters.Find("ficha-1")!.Skills[0].Name);
    }

    [Fact]
    public async Task An_Own_Suite_Is_Found_And_Copied_Whole_After_The_Account_Reads_Again__F011_Review()
    {
        var components = new[] { new SuiteComponentRef(ElementKind.Skill, "rastrear"), new SuiteComponentRef(ElementKind.Skill, "zoologia") };
        Assert.Null((await _suites.SaveAsync("Batidor", components, [Ability.SAB], null, At)).Problem);
        JSInterop.Setup<string?>(invocation => invocation.Arguments.Contains("hackmaster.suites")).SetResult(StoredData.Write(new PlayerSuitesFile(StoredData.SuitesVersion, _suites.Suites)));
        var page = Edit(Hero());

        _suites.Invalidate();
        page.Find("[data-testid=character-skill-search]").Input("batidor");
        var add = page.Find("[data-testid=character-skill-result] button");
        _suites.Invalidate();
        add.Click();

        Assert.Contains("conjunto propio", Text(page, "character-skill-kind"), StringComparison.Ordinal);
        Assert.Equal(2, page.FindAll("[data-testid=character-suite-part]").Count);
    }

    [Fact]
    public void A_Line_With_A_Wrong_Number_Is_Never_Hidden_By_The_Filter__F011_Review()
    {
        var page = Edit(Crowd());
        page.Find("[data-testid=character-skill-mastery]").Input("12.5");

        page.Find("[data-testid=character-skill-filter]").Input("algebra");

        Assert.Collection(
            Names(page),
            name => Assert.StartsWith("Habilidad 1", name, StringComparison.Ordinal),
            name => Assert.StartsWith("Álgebra", name, StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_Do_Not_Jump_While_A_Mastery_Is_Written__F011_Review()
    {
        var page = Edit(Crowd());
        page.Find("[data-testid=character-skill-order]").Change("Mastery");
        var before = Names(page);

        page.FindAll("[data-testid=character-skill-mastery]")[^1].Input("95");
        Assert.Equal(before, Names(page));

        page.Find("[data-testid=character-skill-order]").Change("Mastery");
        Assert.Equal(before[^1], Names(page)[0]);
    }

    [Fact]
    public void What_Is_Done_In_A_Filtered_List_Goes_To_That_Skill__US2_3()
    {
        var page = Edit(Crowd());
        page.Find("[data-testid=character-skill-filter]").Input("algebra");
        _random.Enqueue(30);

        page.Find("[data-testid=character-skill-check]").Click();
        Assert.Contains("contra 90 %", Text(page, "character-skill-check-result"), StringComparison.Ordinal);
        page.Find("[data-testid=character-skill-remove]").Click();
        page.Find("[data-testid=character-save]").Click();

        Assert.DoesNotContain(_characters.Find("ficha-1")!.Skills, skill => skill.Name == "Álgebra");
        Assert.Equal(9, _characters.Find("ficha-1")!.Skills.Count);
    }
}
