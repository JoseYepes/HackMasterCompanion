using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Components;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace HackMaster.Web.Tests;

/// <summary>Mejoras de la ficha (F032): valores calculados, listas con peso, quitar habilidades y añadir desde la consulta.</summary>
public class CharacterImprovementsPagesTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 28, 12, 0, 0, TimeSpan.FromHours(1));

    private readonly PlayerCharacters _characters;

    public CharacterImprovementsPagesTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        Services.AddSingleton(TestData.Create());
        var store = new IndexedStore(JSInterop.JSRuntime);
        Services.AddSingleton(store);
        _characters = new PlayerCharacters(store);
        Services.AddSingleton(_characters);
        Services.AddSingleton(new PlayerBooks(store));
        Services.AddSingleton(new PendingCreation(store));
        Services.AddSingleton(new BrowserStore(JSInterop.JSRuntime));
        Services.AddSingleton<PlayerSuites>();
        Services.AddSingleton<IRandom>(new QueueRandom());
    }

    private static Character Hero(AdvancedSheet? advanced = null, string id = "ficha-1", params CharacterSkill[] skills) => new()
    {
        Id = id,
        Name = "Grimbold",
        Class = "Guerrero",
        Level = 3,
        Honor = 40,
        Abilities = CharacterAbilities.Empty.With(Ability.FUE, new AbilityScore(15, 47)).With(Ability.INT, new AbilityScore(14)),
        Skills = skills,
        Advanced = advanced,
        CreatedAt = At,
        UpdatedAt = At,
    };

    private static Dictionary<string, string> Row(params (string Key, string Value)[] cells) => cells.ToDictionary(cell => cell.Key, cell => cell.Value);

    private Character Saved => _characters.Find("ficha-1")!;

    private void Save(Character character) => Assert.Null(_characters.SaveAsync(character).GetAwaiter().GetResult());

    private IRenderedComponent<CharacterEditor> Edit()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("fichas/ficha-1");
        return Render<CharacterEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));
    }

    private const string Damage = "character-effect-abilities.str.damage";

    private static string? Shown(IRenderedComponent<CharacterEditor> cut, string testId) => cut.Find(Id(testId)).GetAttribute("value");

    private static bool ByHand(IRenderedComponent<CharacterEditor> cut, string testId) => cut.Find(Id(testId)).ClassList.Contains("by-hand");

    /// <summary>La dirección cambia después del último dibujado, así que WaitForAssertion, que mira al dibujar, no la vería.</summary>
    private static void AssertGoesTo(NavigationManager navigation, string end)
    {
        SpinWait.SpinUntil(() => navigation.Uri.EndsWith(end, StringComparison.Ordinal), TimeSpan.FromSeconds(10));
        Assert.EndsWith(end, navigation.Uri, StringComparison.Ordinal);
    }

    private static string Id(string testId) => $"[data-testid='{testId}']";

    [Fact]
    public void Each_Ability_Shows_Its_Values_And_The_Temporary_Score_Changes_Them__F032_FR004_FR005()
    {
        Save(Hero());
        var cut = Edit();
        Assert.Equal(("+3", "86 lb"), (Shown(cut, Damage), Shown(cut, "character-effect-abilities.str.carried")));
        Assert.All(cut.FindAll(Id("character-effects-DES") + " input"), input => Assert.True(string.IsNullOrEmpty(input.GetAttribute("value"))));

        cut.Find(Id("character-temporary-FUE")).Input("18");
        cut.Find(Id("character-temporary-fraction-FUE")).Input("47");

        Assert.Equal("+6", Shown(cut, Damage));
        cut.Find(Id("character-save")).Click();
        Assert.Equal((new AbilityScore(15, 47), new AbilityScore(18, 47)), (Saved.Abilities.FUE, Saved.EffectiveAbilities.FUE));

        cut = Edit();
        cut.Find(Id("character-temporary-FUE")).Input("");
        cut.Find(Id("character-temporary-fraction-FUE")).Input("");
        cut.Find(Id("character-save")).Click();
        Assert.Null(Saved.Advanced);
    }

    [Fact]
    public void A_Badly_Written_Temporary_Score_Is_Not_Saved__F032()
    {
        Save(Hero());
        var cut = Edit();

        cut.Find(Id("character-temporary-FUE")).Input("1.5");
        cut.Find(Id("character-save")).Click();

        Assert.Contains("Fuerza temporal", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Value_Of_The_Table_Can_Be_Changed_And_Only_Its_Color_Says_It__F032_FR011()
    {
        Save(Hero());
        var cut = Edit();
        Assert.False(ByHand(cut, Damage));

        cut.Find(Id(Damage)).Input("+5");
        cut.Find(Id(Damage)).Blur();
        Assert.Equal(("+5", true), (Shown(cut, Damage), ByHand(cut, Damage)));
        Assert.DoesNotContain("utomático", cut.Markup, StringComparison.Ordinal);
        cut.Find(Id("character-save")).Click();
        Assert.Equal("+5", Saved.Advanced!.Get("abilities.str.damage"));

        // Mientras se escribe, el campo vacío se queda vacío; al salir de él vuelve el de la tabla.
        cut = Edit();
        Assert.Equal(("+5", true), (Shown(cut, Damage), ByHand(cut, Damage)));
        cut.Find(Id(Damage)).Input("");
        Assert.Equal("", Shown(cut, Damage));
        cut.Find(Id(Damage)).Blur();
        Assert.Equal(("+3", false), (Shown(cut, Damage), ByHand(cut, Damage)));
        cut.Find(Id("character-save")).Click();
        Assert.Null(Saved.Advanced);
    }

    [Fact]
    public void Writing_The_Same_As_The_Table_Follows_It_Again__F032_FR011()
    {
        Save(Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+5")) with { HonorDie = new HonorDie(20) });
        var cut = Edit();

        cut.Find(Id(Damage)).Input("+3");
        cut.Find(Id("character-honor-die")).Change("d6+1");
        cut.Find(Id("character-ability-FUE")).Input("18");
        cut.Find(Id("character-level")).Input("2");
        Assert.False(ByHand(cut, Damage) || ByHand(cut, "character-honor-die"));
        cut.Find(Id("character-save")).Click();

        Assert.Equal((null, "d4", null), (Saved.HonorDie, Saved.CurrentHonorDie!.ToString(), Saved.Advanced));
    }

    [Fact]
    public void What_Is_Written_By_Hand_Is_Not_Lost_For_Matching_The_Table__F032_FR011()
    {
        // «+3» y d6+1 son los de la tabla de FUE 15/47, nivel 3 y Honor 40; ahora manda la temporal.
        Save(Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+3").With("current.FUE", "18")) with { HonorDie = new HonorDie(6, 1) });
        for (var times = 0; times < 2; times++)
        {
            var cut = Edit();
            Assert.Equal(("+3", true), (Shown(cut, Damage), ByHand(cut, Damage)));
            cut.Find(Id("character-notes")).Input($"Vez {times}");
            cut.Find(Id("character-save")).Click();
        }

        Assert.Equal(("+3", new HonorDie(6, 1)), (Saved.Advanced!.Get("abilities.str.damage"), Saved.HonorDie));
    }

    [Fact]
    public void What_The_Other_Page_Changed_Is_Kept_Although_It_Was_The_Same_As_The_Table__F032_FR010()
    {
        Save(Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+3")) with { HonorDie = new HonorDie(6, 1) });
        var cut = Edit();
        Save(Saved with { HonorDie = new HonorDie(20), Advanced = AdvancedSheet.Empty.With("abilities.str.damage", "+5") });

        cut.Find(Id("character-notes")).Input("Mías");
        cut.Find(Id("character-save")).Click();

        Assert.Equal(("Mías", new HonorDie(20), "+5"), (Saved.Notes, Saved.HonorDie, Saved.Advanced!.Get("abilities.str.damage")));
    }

    [Fact]
    public void A_Value_Written_By_Hand_Is_Seen_Although_The_Score_Is_Not_In_The_Table__F032_FR011()
    {
        Save(Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+5").With("current.FUE", "40")));

        Assert.Equal("+5", Shown(Edit(), Damage));
    }

    [Fact]
    public void A_Skill_Value_Written_By_Hand_Is_Marked_Even_If_It_Matches__F032_FR011()
    {
        Save(Hero(skills: new CharacterSkill("botanica", "Botánica", 14)));
        var cut = Edit();
        Assert.True(ByHand(cut, "character-skill-mastery"));

        cut.Find(Id("character-skill-mastery")).Input("014");
        cut.Find(Id("character-save")).Click();

        Assert.Null(Saved.Skills.Single().Mastery);
    }

    [Theory]
    [InlineData(true, "/magia")]
    [InlineData(false, "/fichas/ficha-1")]
    public void If_The_Dialog_Cannot_Open_The_Browser_Asks__F032_FR012(bool accepts, string expected)
    {
        Save(Hero());
        var cut = Edit();
        JSInterop.SetupModule("./js/dialog.js").SetupVoid("open", _ => true).SetException(new JSException("sin conexión"));
        JSInterop.Setup<bool>("confirm", _ => true).SetResult(accepts);
        cut.Find(Id("character-notes")).Input("Nuevas");

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("magia");

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(Id("leave-dialog"))));
        AssertGoesTo(navigation, expected);
    }

    [Fact]
    public void If_Saving_Breaks_The_Question_Can_Still_Be_Answered__F032_FR012()
    {
        var cut = Render<LeaveGuard>(parameters => parameters.Add(guard => guard.IsDirty, () => true).Add(guard => guard.Save, () => throw new InvalidOperationException("roto")));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("magia");
        cut.WaitForElement(Id("leave-save")).Click();

        cut.WaitForElement(Id("leave-problem"));
        cut.Find(Id("leave-discard")).Click();

        AssertGoesTo(navigation, "/magia");
    }

    [Fact]
    public void The_Value_Of_A_Skill_Is_Shown_And_Changes_Color_By_Hand__F032_FR011()
    {
        Save(Hero(skills: new CharacterSkill("botanica", "Botánica")));
        var cut = Edit();
        const string Value = "character-skill-mastery";
        Assert.Equal(("14", false), (Shown(cut, Value), ByHand(cut, Value)));

        cut.Find(Id(Value)).Input("30");
        Assert.True(ByHand(cut, Value));
        cut.Find(Id(Value)).Input("14");
        cut.Find(Id(Value)).Blur();
        cut.Find(Id("character-save")).Click();

        Assert.Null(Saved.Skills.Single().Mastery);
    }

    [Theory]
    [InlineData("leave-save", true, true)]
    [InlineData("leave-discard", true, false)]
    [InlineData("leave-stay", false, false)]
    public void Leaving_Offers_To_Save__F032_FR012(string button, bool leaves, bool saves)
    {
        Save(Hero());
        var cut = Edit();
        cut.Find(Id("character-notes")).Input("Nuevas");

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("magia");
        cut.WaitForElement(Id(button)).Click();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(Id("leave-dialog"))));
        AssertGoesTo(navigation, leaves ? "/magia" : "/fichas/ficha-1");
        Assert.Equal(saves ? "Nuevas" : null, Saved.Notes);
    }

    [Fact]
    public void Leaving_Without_Being_Able_To_Save_Says_Why_And_Keeps_Asking__F032_FR012()
    {
        Save(Hero());
        var cut = Edit();
        cut.Find(Id("character-name")).Input("");

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("magia");
        cut.WaitForElement(Id("leave-save")).Click();

        cut.WaitForAssertion(() => Assert.Contains("Escribe un nombre", cut.Find(Id("leave-problem")).TextContent, StringComparison.Ordinal));
        cut.Find(Id("leave-stay")).Click();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(Id("leave-dialog"))));
        Assert.EndsWith("/fichas/ficha-1", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Clicking_The_Name_Adds_The_Skill__F032_FR013()
    {
        Save(Hero());
        var cut = Edit();
        cut.Find(Id("character-skill-search")).Input("rastrear");

        var row = cut.WaitForElement(Id("character-skill-result"));
        Assert.Equal("button", Assert.Single(row.Children).LocalName);
        row.QuerySelector("button > span")!.Click();

        Assert.Single(cut.FindAll(Id("character-skill")));
    }

    [Fact]
    public void The_Honor_Die_Follows_The_Table_And_A_Different_One_Has_Another_Color__F032_FR003()
    {
        Save(Hero() with { HonorDie = new HonorDie(3) });
        var cut = Edit();
        Assert.Equal(("d3", true), (Shown(cut, "character-honor-die"), ByHand(cut, "character-honor-die")));

        cut.Find(Id("character-honor-die")).Change("d6+1");
        Assert.Equal(("d6+1", false), (Shown(cut, "character-honor-die"), ByHand(cut, "character-honor-die")));
        cut.Find(Id("character-level")).Input("2");
        Assert.Equal("d4", Shown(cut, "character-honor-die"));
        cut.Find(Id("character-save")).Click();

        Assert.Equal((null, "d4"), (Saved.HonorDie, Saved.CurrentHonorDie!.ToString()));
    }

    [Fact]
    public void A_Removed_Skill_Can_Be_Put_Back_Where_It_Was__F032_FR001()
    {
        var botany = new CharacterSkill("botanica", "Botánica", Points: 2) { Improvements = [new SkillImprovement(3, 8)] };
        Save(Hero(skills: [botany, new CharacterSkill("rastrear", "Rastrear", 25)]));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        Assert.Single(cut.FindAll(Id("character-skill")));
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-notes")).Input("x");
        cut.Find(Id("character-save")).Click();

        Assert.Equal(botany, Saved.Skills[0]);
        Assert.Equal(2, Saved.Skills.Count);
    }

    [Fact]
    public void Remove_Stands_Out_With_A_Trash_Can_For_Skills_And_Suites__Buzon_2026_12_27()
    {
        var suite = new CharacterSkill("acrobacia", "Acrobacia")
        {
            Suite = new(ElementKind.Suite, false, [Ability.DES], "d6", 6, ["Todas"], [new(ElementKind.Skill, "saltar", "Saltar")]),
        };
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 25), suite]));
        var cut = Edit();

        var buttons = cut.FindAll(Id("character-skill-remove"));

        Assert.Equal(["Quitar Rastrear", "Quitar Acrobacia (conjunto)"], buttons.Select(button => button.GetAttribute("aria-label")));
        Assert.All(buttons, button =>
        {
            Assert.Contains("skill-remove", button.ClassList);
            Assert.Equal("Quitar", button.TextContent.Trim());
            Assert.Equal("true", button.QuerySelector("svg")?.GetAttribute("aria-hidden"));
        });
    }

    [Fact]
    public void Every_Removed_Skill_Can_Be_Put_Back__F032_FR001()
    {
        CharacterSkill[] skills = [new("rastrear", "Rastrear", 25), new("botanica", "Botánica", 30), new("zoologia", "Zoología", 35)];
        Save(Hero(skills: skills));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.FindAll(Id("character-skill-remove"))[0].Click();
        Assert.Equal(["Deshacer: devolver Botánica", "Deshacer: devolver Rastrear"], UndoNames(cut));
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-skill-undo")).Click();
        Assert.Empty(cut.FindAll(Id("character-skill-undo")));
        cut.Find(Id("character-save")).Click();

        Assert.Equal(skills, Saved.Skills);
    }

    private static IEnumerable<string?> UndoNames(IRenderedComponent<CharacterEditor> cut) =>
        cut.FindAll(Id("character-skill-undo")).Select(button => button.GetAttribute("aria-label"));

    /// <summary>Se quitan en un orden y se devuelven en otro: cada una vuelve a su sitio.</summary>
    [Theory]
    [InlineData("0123", "0123")]
    [InlineData("0123", "2031")]
    [InlineData("3120", "3012")]
    [InlineData("2013", "1203")]
    [InlineData("13", "13")]
    [InlineData("31", "31")]
    public void Each_Removed_Skill_Is_Put_Back_On_Its_Own_In_Its_Place__Peticion_2027_01_01(string removed, string undone)
    {
        CharacterSkill[] skills = [new("rastrear", "Rastrear", 25), new("botanica", "Botánica", 30), new("zoologia", "Zoología", 35), new("saltar", "Saltar", 40)];
        Save(Hero(skills: skills));
        var cut = Edit();

        foreach (var name in removed.Select(digit => skills[digit - '0'].Name))
        {
            cut.Find($"button[aria-label='Quitar {name}']").Click();
        }

        Assert.Equal(removed.Length, cut.FindAll(Id("character-skill-removed")).Count);
        foreach (var name in undone.Select(digit => skills[digit - '0'].Name))
        {
            cut.Find($"button[aria-label='Deshacer: devolver {name}']").Click();
            Assert.DoesNotContain($"Deshacer: devolver {name}", UndoNames(cut));
        }

        cut.Find(Id("character-notes")).Input("x");
        cut.Find(Id("character-save")).Click();
        Assert.Equal(skills, Saved.Skills);
    }

    [Fact]
    public void Repeated_Skills_Are_Both_Put_Back_In_Any_Order__Peticion_2027_01_01()
    {
        CharacterSkill[] skills = [new("rastrear", "Rastrear", 25), new("rastrear", "Rastrear", 60)];
        Save(Hero(skills: skills));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.Find(Id("character-skill-remove")).Click();
        cut.FindAll(Id("character-skill-undo"))[1].Click();
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-notes")).Input("x");
        cut.Find(Id("character-save")).Click();

        Assert.Equal(skills, Saved.Skills);
    }

    /// <summary>Solo queda una, y la que sale se puede devolver: lo apuntado en la primera no se pierde (revisión).</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_Skill_Added_And_Removed_Again_Is_Never_Repeated_Or_Lost__Peticion_2027_01_01(int first)
    {
        var original = new CharacterSkill("rastrear", "Rastrear", null, 7) { Improvements = [new(4, 2)] };
        Save(Hero(skills: [original]));
        var cut = Edit();

        cut.Find(Id("character-skill-remove")).Click();
        cut.Find(Id("character-skill-search")).Input("rastrear");
        cut.WaitForElement("button[aria-label^='Añadir Rastrear']").Click();
        cut.Find(Id("character-skill-remove")).Click();
        cut.FindAll(Id("character-skill-undo"))[first].Click();
        cut.Find(Id("character-skill-undo")).Click();
        Assert.Single(cut.FindAll(Id("character-skill")));
        if (cut.Find(Id("character-skill-points")).GetAttribute("value") != "7")
        {
            cut.Find(Id("character-skill-undo")).Click();
        }

        Assert.Single(cut.FindAll(Id("character-skill")));
        cut.Find(Id("character-notes")).Input("x");
        cut.Find(Id("character-save")).Click();
        var saved = Assert.Single(Saved.Skills);
        Assert.Equal(7, saved.Points);
        Assert.Equal(original.Improvements, saved.Improvements);
    }

    [Fact]
    public void Order_Is_Kept_When_A_Removed_Skill_Was_Added_Again__Peticion_2027_01_01()
    {
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 25), new CharacterSkill("zoologia", "Zoología", 35)]));
        var cut = Edit();

        cut.Find("button[aria-label='Quitar Rastrear']").Click();
        foreach (var name in new[] { "Rastrear", "Botánica", "Kárate" })
        {
            cut.Find(Id("character-skill-search")).Input(name);
            cut.WaitForElement($"button[aria-label='Añadir {name}']").Click();
        }

        cut.Find("button[aria-label='Quitar Botánica']").Click();
        cut.Find("button[aria-label='Deshacer: devolver Rastrear']").Click();
        cut.Find("button[aria-label='Deshacer: devolver Botánica']").Click();
        cut.Find(Id("character-notes")).Input("x");
        cut.Find(Id("character-save")).Click();

        Assert.Equal(["Rastrear", "Zoología", "Botánica", "Kárate"], Saved.Skills.Select(skill => skill.Name));
        Assert.Equal(25, Saved.Skills[0].Mastery);
    }

    [Fact]
    public void The_Removed_Notice_Can_Be_Closed_And_Starts_Again__Peticion_2027_01_01()
    {
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 25), new CharacterSkill("botanica", "Botánica", 30), new CharacterSkill("zoologia", "Zoología", 35)]));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.Find(Id("character-skill-undo-close")).Click();
        Assert.Empty(cut.FindAll(Id("character-skill-removed")));
        Assert.Empty(cut.FindAll(Id("character-skill-undo-close")));
        Assert.Equal(2, cut.FindAll(Id("character-skill")).Count);

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        Assert.Equal(["Deshacer: devolver Botánica"], UndoNames(cut));
    }

    [Fact]
    public void A_Bad_Number_Comes_Back_With_Its_Skill_In_Any_Order__Peticion_2027_01_01()
    {
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 25), new CharacterSkill("botanica", "Botánica", 30), new CharacterSkill("zoologia", "Zoología", 35)]));
        var cut = Edit();

        cut.FindAll(Id("character-skill-mastery"))[1].Input("4.5");
        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.Find("button[aria-label='Deshacer: devolver Rastrear']").Click();
        cut.Find("button[aria-label='Deshacer: devolver Botánica']").Click();
        cut.Find(Id("character-save")).Click();
        Assert.Contains("Valor de Botánica", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);

        cut.FindAll(Id("character-skill-mastery"))[1].Input("45");
        cut.Find(Id("character-save")).Click();
        Assert.Equal([25, 45, 35], Saved.Skills.Select(skill => skill.Mastery));
    }

    [Fact]
    public void Removing_A_Skill_Does_Not_Forget_A_Bad_Number_In_Another__F032_FR001()
    {
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 25), new CharacterSkill("botanica", "Botánica", 40)]));
        var cut = Edit();

        cut.FindAll(Id("character-skill-mastery"))[1].Input("4.5");
        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.Find(Id("character-save")).Click();
        Assert.Contains("Valor de Botánica", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-save")).Click();
        Assert.Contains("Valor de Botánica", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);

        cut.FindAll(Id("character-skill-mastery"))[1].Input("45");
        cut.Find(Id("character-save")).Click();
        Assert.Equal([25, 45], Saved.Skills.Select(skill => skill.Mastery));
    }

    [Fact]
    public void Undoing_After_Adding_It_Again_Does_Not_Repeat_It__F032_FR001()
    {
        CharacterSkill[] skills = [new("rastrear", "Rastrear", 25), new("botanica", "Botánica", 40)];
        Save(Hero(skills: skills));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.Find(Id("character-skill-search")).Input("rastrear");
        cut.WaitForElement("button[aria-label^='Añadir Rastrear']").Click();
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-save")).Click();

        Assert.Equal(skills, Saved.Skills);
    }

    [Fact]
    public void Undoing_A_Skill_With_A_Bad_Number_Still_Asks_For_It__F032_FR001()
    {
        Save(Hero(skills: [new CharacterSkill("rastrear", "Rastrear", 40)]));
        var cut = Edit();

        cut.Find(Id("character-skill-mastery")).Input("4.5");
        cut.Find(Id("character-skill-remove")).Click();
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-save")).Click();

        Assert.Contains("Valor de Rastrear", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);
        Assert.Equal(40, Saved.Skills.Single().Mastery);
    }

    [Fact]
    public void What_Cannot_Be_Added_Up_Is_Said__F032_FR007()
    {
        Save(Hero(AdvancedSheet.Empty.WithRows("gear", [Row(("item", "Baúl"), ("weight", "1.500"), ("carried", "x")), Row(("item", "Saco"), ("carried", "x"))])));
        var cut = Edit();

        var text = cut.Find(Id("character-load-not-added")).TextContent;
        Assert.Contains("Baúl", text, StringComparison.Ordinal);
        Assert.Contains("1 fila sin peso", text, StringComparison.Ordinal);
        cut.Find(Id("character-temporary-FUE")).Input("40");
        Assert.Contains("fuera de la tabla", cut.Find(Id("character-load")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Changing_Page_While_Adding_Does_Not_Mix_The_Two__F032_FR008()
    {
        Save(Hero());
        var held = JSInterop.Setup<string?>("localStorage.getItem", "hackmaster.suites");
        var cut = Render<SkillDetail>(parameters => parameters.Add(page => page.Slug, "botanica"));

        cut.Find(Id("add-to-character")).Click();
        cut.Render(parameters => parameters.Add(page => page.Slug, "zoologia"));
        held.SetResult(null);

        cut.WaitForAssertion(() => Assert.Equal(["botanica"], Saved.Skills.Select(skill => skill.Slug)));
        Assert.Equal(string.Empty, cut.Find(Id("add-to-character-status")).TextContent.Trim());
    }

    [Fact]
    public void The_Value_Is_Written_Without_Opening_Anything_And_Shows_The_Calculated_One__F032_FR001()
    {
        Save(Hero(skills: new CharacterSkill("botanica", "Botánica")));
        var cut = Edit();
        var input = cut.Find(Id("character-skill-mastery"));

        Assert.Null(input.Closest("details"));
        Assert.Null(cut.Find(Id("character-skill-remove")).Closest("details"));
        Assert.Equal("14", input.GetAttribute("value"));
        input.Input("60");
        Assert.Contains("60 %", cut.Find(Id("character-skill-value")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Weapons_And_Gear_Are_Rows_With_Weight_And_Place_And_Warn_When_Too_Heavy__F032_FR006_FR007()
    {
        Save(Hero());
        var cut = Edit();
        cut.Find(Id("sheet-add-weapons")).Click();
        cut.Find(Id("sheet-weapons-0-name")).Input("Hacha");
        cut.Find(Id("sheet-weapons-0-weight")).Input("7,5");
        cut.Find(Id("sheet-weapons-0-place")).Input("Cinturón");
        cut.Find(Id("sheet-add-gear")).Click();
        cut.Find(Id("sheet-gear-0-item")).Input("Yunque");
        cut.Find(Id("sheet-gear-0-weight")).Input("100");
        Assert.Contains("Lleva 112,5 lb", cut.Find(Id("character-load")).TextContent, StringComparison.Ordinal);
        Assert.Contains("Estorbo moderado", cut.Find(Id("character-overload")).TextContent, StringComparison.Ordinal);

        cut.Find(Id("sheet-gear-0-carried")).Change(false);
        Assert.Empty(cut.FindAll(Id("character-overload")));
        Assert.Contains("1 fila con peso que no se suma", cut.Find(Id("character-load-not-carried")).TextContent, StringComparison.Ordinal);
        cut.Find(Id("sheet-add-ranged")).Click(); // en blanco: no se guarda
        cut.Find(Id("character-save")).Click();

        Assert.Equal(["gear", "weapons"], Saved.Advanced!.Lists.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(("Hacha", "Cinturón", "x"), (Saved.Advanced.Rows("weapons")[0]["name"], Saved.Advanced.Rows("weapons")[0]["place"], Saved.Advanced.Rows("weapons")[0]["carried"]));
        Assert.False(Saved.Advanced.Rows("gear")[0].ContainsKey("carried"));
    }

    [Fact]
    public void The_Normal_Sheet_Keeps_The_Columns_It_Does_Not_Show__F032_FR010()
    {
        Save(Hero(AdvancedSheet.Empty.With("armor.ac", "4").WithRows("weapons", [Row(("name", "Hacha"), ("special", "Mágica"))])));
        var cut = Edit();

        cut.Find(Id("sheet-weapons-0-weight")).Input("7");
        cut.Find(Id("character-save")).Click();

        Assert.Equal("4", Saved.Advanced!.Get("armor.ac"));
        Assert.Equal(Row(("name", "Hacha"), ("special", "Mágica"), ("weight", "7")), Assert.Single(Saved.Advanced.Rows("weapons")));
    }

    [Fact]
    public void Saving_Does_Not_Undo_What_Was_Saved_Elsewhere_Meanwhile__F032_FR010()
    {
        Save(Hero(skills: new CharacterSkill("rastrear", "Rastrear", 25)));
        var normal = Edit();
        var advanced = Render<AdvancedSheetEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));

        // Mientras las dos están abiertas, se añade una habilidad desde su página y un arma en otra pestaña.
        Save(Saved with
        {
            HitPoints = 20,
            Skills = [.. Saved.Skills, new CharacterSkill("botanica", "Botánica")],
            Advanced = AdvancedSheet.Empty.With("armor.ac", "4").WithRows("weapons", [Row(("name", "Hacha"))]),
        });
        normal.Find(Id("character-notes")).Input("Notas");
        normal.Find(Id("character-save")).Click();
        Assert.Equal((2, "Notas", "4", 1), (Saved.Skills.Count, Saved.Notes, Saved.Advanced!.Get("armor.ac"), Saved.Advanced.Rows("weapons").Count));

        Assert.Equal(20, Saved.HitPoints);

        advanced.Find(Id("sheet-identity.player")).Input("Ana");
        advanced.Find(Id("sheet-save")).Click();
        Assert.Equal((20, "Notas"), (Saved.HitPoints, Saved.Notes));
        Assert.Equal(("Ana", 1, 2), (Saved.Advanced!.Get("identity.player"), Saved.Advanced.Rows("weapons").Count, Saved.Skills.Count));
    }

    [Fact]
    public void The_Advanced_Sheet_Shows_The_Table_Values_Where_Nothing_Is_Written__F032_FR004()
    {
        Save(Hero());
        var cut = Render<AdvancedSheetEditor>(parameters => parameters.Add(page => page.Id, "ficha-1"));

        cut.Find("[data-testid=sheet-section-abilities] h2 button").Click();

        var damage = cut.Find(Id("sheet-abilities.str.damage"));
        Assert.Equal("+3", damage.GetAttribute("value"));
        damage.Input("+4");
        Assert.Contains("by-hand", cut.Find(Id("sheet-abilities.str.damage")).ClassList);
    }

    [Fact]
    public void A_Skill_Is_Added_To_The_Chosen_Sheet_Only_Once__F032_FR008()
    {
        Save(Hero());
        Save(Hero(id: "ficha-2") with { Name = "Zora" });
        var cut = Render<SkillDetail>(parameters => parameters.Add(page => page.Slug, "botanica"));

        cut.Find(Id("add-to-character-select")).Change("ficha-2");
        cut.Find(Id("add-to-character")).Click();
        Assert.Contains("se ha añadido a la ficha de Zora", cut.Find(Id("add-to-character-status")).TextContent, StringComparison.Ordinal);
        Assert.Equal("fichas/ficha-2", cut.Find(Id("add-to-character-status") + " a").GetAttribute("href"));
        cut.Find(Id("add-to-character")).Click();

        Assert.Contains("ya está en la ficha", cut.Find(Id("add-to-character-status")).TextContent, StringComparison.Ordinal);
        Assert.Equal(["botanica"], _characters.Find("ficha-2")!.Skills.Select(skill => skill.Slug));
        Assert.Empty(Saved.Skills);
    }

    [Fact]
    public void A_Suite_Is_Added_With_What_It_Contains__F032_FR008()
    {
        Save(Hero());
        var suite = Services.GetRequiredService<GameData>().FindSuite(SuiteKind.Custom, "herbalista")!;
        var cut = Render<SuiteView>(parameters => parameters.Add(view => view.Suite, suite));

        cut.Find(Id("add-to-character")).Click();

        var skill = Assert.Single(Saved.Skills);
        Assert.Equal((ElementKind.Suite, "herbalista"), (skill.Kind, skill.Slug));
        Assert.Equal(suite.Components.Count, skill.Suite!.Components.Count);
    }

    [Fact]
    public void Without_Sheets_The_Skill_Page_Offers_To_Create_One__F032_FR008()
    {
        var cut = Render<SkillDetail>(parameters => parameters.Add(page => page.Slug, "botanica"));

        Assert.Equal("fichas", cut.Find(".add-to-character a").GetAttribute("href"));
        Assert.Empty(cut.FindAll(Id("add-to-character")));
    }
}
