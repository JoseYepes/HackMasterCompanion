using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Components;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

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

    private static string Id(string testId) => $"[data-testid='{testId}']";

    [Fact]
    public void Each_Ability_Shows_Its_Values_And_The_Temporary_Modifier_Changes_Them__F032_FR004_FR005()
    {
        Save(Hero());
        var cut = Edit();
        Assert.Contains("Ajuste al daño: +3", cut.Find(Id("character-effects-FUE")).TextContent, StringComparison.Ordinal);
        Assert.Contains("Peso transportado: 86 lb", cut.Find(Id("character-effects-FUE")).TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(Id("character-effects-DES")));

        cut.Find(Id("character-temporary-FUE")).Input("3");

        Assert.Contains("Ajuste al daño: +6", cut.Find(Id("character-effects-FUE")).TextContent, StringComparison.Ordinal);
        Assert.Contains("18/47", cut.Find(Id("character-current-FUE")).TextContent, StringComparison.Ordinal);
        cut.Find(Id("character-save")).Click();
        Assert.Equal((new AbilityScore(15, 47), 3), (Saved.Abilities.FUE, Saved.TemporaryModifier(Ability.FUE)));

        cut = Edit();
        cut.Find(Id("character-temporary-FUE")).Input("");
        cut.Find(Id("character-save")).Click();
        Assert.Null(Saved.Advanced);
    }

    [Fact]
    public void A_Badly_Written_Temporary_Modifier_Is_Not_Saved__F032()
    {
        Save(Hero());
        var cut = Edit();

        cut.Find(Id("character-temporary-FUE")).Input("1.5");
        cut.Find(Id("character-save")).Click();

        Assert.Contains("Modificador temporal de Fuerza", cut.Find(Id("character-problem")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Value_Written_By_Hand_In_The_Advanced_Sheet_Is_Shown_Next_To_The_Table__F032_FR004()
    {
        Save(Hero(AdvancedSheet.Empty.With("abilities.str.damage", "+5")));

        Assert.Contains("+3 (a mano en la ficha avanzada: +5)", Edit().Find(Id("character-effects-FUE")).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Honor_Die_Follows_The_Table_And_A_Different_One_Warns__F032_FR003()
    {
        Save(Hero() with { HonorDie = new HonorDie(3) });
        var cut = Edit();
        Assert.Equal("Automático (d6+1)", cut.Find(Id("character-honor-die") + " option").TextContent.Trim());
        Assert.Contains("le toca d6+1", cut.Find(Id("character-honor-die-warning")).TextContent, StringComparison.Ordinal);

        cut.Find(Id("character-honor-die-automatic")).Click();
        Assert.Empty(cut.FindAll(Id("character-honor-die-warning")));
        cut.Find(Id("character-level")).Input("2");
        Assert.Equal("Automático (d4)", cut.Find(Id("character-honor-die") + " option").TextContent.Trim());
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
    public void Every_Removed_Skill_Can_Be_Put_Back__F032_FR001()
    {
        CharacterSkill[] skills = [new("rastrear", "Rastrear", 25), new("botanica", "Botánica", 30), new("zoologia", "Zoología", 35)];
        Save(Hero(skills: skills));
        var cut = Edit();

        cut.FindAll(Id("character-skill-remove"))[0].Click();
        cut.FindAll(Id("character-skill-remove"))[0].Click();
        Assert.Contains("Botánica» y 1 más", cut.Find(Id("character-skill-removed")).TextContent, StringComparison.Ordinal);
        cut.Find(Id("character-skill-undo")).Click();
        cut.Find(Id("character-skill-undo")).Click();
        Assert.Empty(cut.FindAll(Id("character-skill-undo")));
        cut.Find(Id("character-save")).Click();

        Assert.Equal(skills, Saved.Skills);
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
        cut.Find(Id("character-temporary-FUE")).Input("20");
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
        Assert.Equal("14", input.GetAttribute("placeholder"));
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
        Assert.Equal("+3", damage.GetAttribute("placeholder"));
        Assert.True(string.IsNullOrEmpty(damage.GetAttribute("value")));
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
