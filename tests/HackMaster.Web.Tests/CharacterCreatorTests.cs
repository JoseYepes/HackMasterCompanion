using Bunit;
using HackMaster.Domain;
using HackMaster.Web.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace HackMaster.Web.Tests;

/// <summary>Crear un personaje paso a paso (F010). Usa los datos versionados de razas, clases y habilidades.</summary>
public sealed class CharacterCreatorTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly GameData Game = GameData.LoadEmbedded();
    private static readonly CreationGameData Creations = CreationGameData.LoadEmbedded(Game.Skills);

    private readonly QueueRandom _random = new();
    private readonly PendingCreation _pending;
    private readonly PlayerCharacters _characters;

    public CharacterCreatorTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(IndexedStore.ModulePath);
        var store = new IndexedStore(JSInterop.JSRuntime);
        _pending = new PendingCreation(store);
        _characters = new PlayerCharacters(store);
        Services.AddSingleton(store);
        Services.AddSingleton(_pending);
        Services.AddSingleton(_characters);
        Services.AddSingleton(Game);
        Services.AddSingleton(Creations);
        Services.AddSingleton<IRandom>(_random);
    }

    private static CharacterCreation Human(int step) => new()
    {
        Id = "a",
        Name = "Grimbold",
        Step = step,
        Sex = CharacterSex.Male,
        Race = "humano",
        Classes = ["guerrero"],
        Rolls = Enum.GetValues<Ability>().Aggregate(CharacterAbilities.Empty, (all, ability) => all.With(ability, new AbilityScore(12, 50))),
        StartedAt = At,
        UpdatedAt = At,
    };

    private IRenderedComponent<CharacterCreator> Open(CharacterCreation? creation = null)
    {
        if (creation is not null)
        {
            Assert.Null(_pending.SaveAsync(creation).GetAwaiter().GetResult());
        }

        return Render<CharacterCreator>();
    }

    private static string Text(IRenderedComponent<CharacterCreator> page, string testId) => page.Find($"[data-testid={testId}]").TextContent.Trim();

    private static void Click(IRenderedComponent<CharacterCreator> page, string testId) => page.Find($"[data-testid={testId}]").Click();

    [Fact]
    public void The_Data_Of_The_App_Load__FR003()
    {
        Assert.Null(Creations.LoadError);
        Assert.NotNull(CreationGameData.FromJson("{", []).LoadError);
        Assert.NotNull(CreationGameData.FromJson("{\"schemaVersion\":1}", []).LoadError);
        Assert.NotNull(CreationGameData.FromJson("{\"schemaVersion\":9}", []).LoadError);
    }

    [Fact]
    public void The_Seven_Abilities_Are_Rolled_Keeping_What_Was_Typed__US1_1()
    {
        var page = Open();
        page.Find("[data-testid=roll-FUE]").Change("17");
        page.Find("[data-testid=fraction-FUE]").Change("30");
        _random.Enqueue([.. Enumerable.Repeat(new[] { 4, 4, 5, 60 }, 6).SelectMany(values => values)]);

        Click(page, "roll-abilities");

        Assert.Equal(new AbilityScore(17, 30), _pending.Current!.Rolls.FUE);
        Assert.Equal(new AbilityScore(13, 60), _pending.Current.Rolls.ASP);
        Assert.True(page.Find("[data-testid=roll-abilities]").HasAttribute("disabled"));
    }

    [Fact]
    public void A_Sacrifice_Changes_The_Points_In_Sight__US1_2()
    {
        var page = Open(Human(CharacterCreation.AdjustmentsStep));
        var before = int.Parse(Text(page, "points-left"), System.Globalization.CultureInfo.InvariantCulture);

        Click(page, "sacrifice-SAB-plus");

        Assert.Equal($"{before + 2}", Text(page, "points-left"));
        Assert.Equal("11/50", Text(page, "adjusted-SAB"));
        Assert.Contains(page.FindAll("[data-testid=points-movement]"), row => row.TextContent.Contains("Sacrificio de 1 de SAB", StringComparison.Ordinal));
    }

    [Fact]
    public void The_Points_Of_The_Honor_Are_Only_Expected_Until_Its_Step__US2_5()
    {
        var high = Human(CharacterCreation.FractionsStep) with
        {
            Rolls = Enum.GetValues<Ability>().Aggregate(CharacterAbilities.Empty, (all, ability) => all.With(ability, new AbilityScore(15, 50))),
        };
        var page = Open(high);
        Assert.Contains("previstos por el Honor", Text(page, "points-ledger"), StringComparison.Ordinal);

        Click(page, "creation-next");

        Assert.DoesNotContain("previstos", Text(page, "points-ledger"), StringComparison.Ordinal);
    }

    [Fact]
    public void Races_Out_Of_Reach_Say_What_Is_Missing__US1_3()
    {
        var page = Open(Human(CharacterCreation.RaceStep));

        Assert.Contains("FUE 12: necesita 14", page.Find("[data-testid=race-unavailable]").TextContent, StringComparison.Ordinal);
        page.Find("[data-testid=race-enano]").Change("enano");
        Assert.Equal("enano", _pending.Current!.Race);
    }

    [Fact]
    public void A_Race_Out_Of_Reach_Needs_The_Master__FR007()
    {
        var page = Open(Human(CharacterCreation.RaceStep));

        page.Find("[data-testid=race-semiogro]").Change("semiogro");
        Assert.NotEmpty(page.FindAll("[data-testid=creation-issue]"));
        page.Find("[data-testid=creation-allow]").Change(true);

        Assert.Single(_pending.Current!.Allowed);
    }

    [Fact]
    public void The_Combinations_Of_The_Race_Are_Offered_As_One_Choice__US1_5()
    {
        var page = Open(Human(CharacterCreation.ClassStep) with { Race = "elfo-gris" });

        page.Find("[data-testid='class-guerrero+ladron']").Change("guerrero+ladron");

        Assert.Equal(["guerrero", "ladron"], _pending.Current!.Classes);
        Assert.Empty(page.FindAll("[data-testid=creation-issue]"));
        Assert.True(page.Find("[data-testid='class-guerrero+ladron']").HasAttribute("checked"));
    }

    [Fact]
    public void Classes_Of_Other_Books_Are_Folded_And_Can_Be_Searched__FR003()
    {
        var page = Open(Human(CharacterCreation.ClassStep));
        Assert.False(page.Find("[data-testid=class-others]").HasAttribute("open"));
        Assert.DoesNotContain("Guerrero ·", Text(page, "class-others"), StringComparison.Ordinal);

        page.Find("[data-testid=class-search]").Input("KUCHOOLÓO");

        Assert.True(page.Find("[data-testid=class-others]").HasAttribute("open"));
        Assert.Empty(page.FindAll("[data-testid=class-guerrero]"));
        page.Find("[data-testid=class-zelote-de-kuchooloo]").Change("zelote-de-kuchooloo");
        Assert.Equal(["zelote-de-kuchooloo"], _pending.Current!.Classes);

        page.Find("[data-testid=class-search]").Input("hechicera");
        Assert.NotEmpty(page.FindAll("[data-testid=class-empty]"));
    }

    [Fact]
    public void Background_Results_And_Rerolls_Are_Written__US2_2()
    {
        var page = Open(Human(CharacterCreation.BackgroundStep) with { Classes = [] });
        page.Find("[data-testid=entry-text]").Input("Noble");
        page.Find("[data-testid=entry-points]").Input("-2");
        page.Find("[data-testid=entry-honor]").Input("3");
        Click(page, "entry-add");
        Click(page, "entry-reroll");

        Assert.Equal(
            [new CreationEntry(4, "Noble", -2, 3), new CreationEntry(4, "Repetir una tirada", -1, Reroll: true)],
            _pending.Current!.Entries);
        page.Find("[data-testid=entry-remove]").Click();
        Assert.Single(_pending.Current.Entries);
    }

    [Fact]
    public void Without_Points_There_Is_No_Reroll__US2_2() =>
        Assert.True(Open(Human(CharacterCreation.BackgroundStep) with { Race = null }).Find("[data-testid=entry-reroll]").HasAttribute("disabled"));

    [Fact]
    public void Rolled_Quirks_Ask_For_The_Points_Of_The_Table__US2_4()
    {
        var page = Open(Human(CharacterCreation.QuirksStep));
        Assert.Empty(page.FindAll("[data-testid=quirk-points]"));

        page.Find("[data-testid=quirks-rolled]").Change(true);
        page.Find("[data-testid=quirks-declared]").Change("1");
        page.Find("[data-testid=quirk-name]").Input("Tuerto");
        page.Find("[data-testid=quirk-points]").Input("6");
        Click(page, "quirk-add");

        Assert.Equal(new CreationQuirk("Tuerto", false, 6), Assert.Single(_pending.Current!.Quirks));
    }

    [Fact]
    public void The_Honor_Step_Shows_Its_Points_And_Its_Die__US2_5()
    {
        var page = Open(Human(CharacterCreation.HonorStep));

        // Media de siete 12: 12; Carisma 12: +1.
        Assert.Equal(("13", "0", "d3 (MJ 85)"), (Text(page, "creation-honor"), Text(page, "creation-honor-points"), Text(page, "creation-honor-die")));
    }

    [Fact]
    public void A_Skill_Is_Bought_Rolled_And_Paid_Again__US3_1()
    {
        var page = Open(Human(CharacterCreation.PurchasesStep));
        var cost = Game.FindSkill("colocar-trampas")!.Cost!.Value;
        page.Find("[data-testid=creation-skill-search]").Input("colocar trampas");
        page.Find("[aria-label='Comprar Colocar trampas']").Click();
        Assert.Equal($"{20 - cost}", Text(page, "points-left"));

        _random.Enqueue(3, 2);
        Click(page, "creation-skill-roll");
        Click(page, "creation-skill-again");
        page.Find("[data-testid=creation-skill-typed]").Change("4");
        page.Find("[data-testid=creation-skill-typed-honor]").Change("1");
        Click(page, "creation-skill-write");

        Assert.Equal([new SkillImprovement(3, 2), new SkillImprovement(4, 1)], Assert.Single(_pending.Current!.Skills).Rolls);
        Assert.Equal("22 %", Text(page, "creation-skill-mastery"));
        Assert.Equal($"{20 - (2 * cost)}", Text(page, "points-left"));
    }

    [Fact]
    public void A_Skill_Without_Its_Prerequisite_Cannot_Be_Bought__US3_1()
    {
        var page = Open(Human(CharacterCreation.PurchasesStep) with { Classes = ["ladron"] });

        page.Find("[data-testid=creation-skill-search]").Input("colocar trampas avanzadas");

        Assert.True(page.Find("[data-testid=creation-skill-result] button").HasAttribute("disabled"));
    }

    [Fact]
    public void A_Skill_Of_Another_Class_Is_Not_Offered_And_Says_Why__US3_1()
    {
        var page = Open(Human(CharacterCreation.PurchasesStep));

        page.Find("[data-testid=creation-skill-search]").Input("colocar trampas avanzadas");

        Assert.Empty(page.FindAll("[data-testid=creation-skill-result]"));
        Assert.Contains("Colocar trampas avanzadas", Text(page, "creation-skill-other-class"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_Free_Talent_Is_Marked_And_The_Others_Are_Paid__FR006()
    {
        var page = Open(Human(CharacterCreation.PurchasesStep) with { Race = "elfo-gris" });

        Assert.True(page.Find("[data-testid=talent-ambidiestro]").HasAttribute("disabled"));
        page.Find("[data-testid=talent-vista-aguda]").Change(true);

        Assert.Equal(["vista-aguda"], _pending.Current!.Talents);
    }

    [Fact]
    public void Finishing_Creates_The_Sheet_And_Opens_It__US3_3()
    {
        var page = Open(Human(CharacterCreation.SummaryStep));
        Assert.Equal("20 → 500 po (25 por PC, MJ 80)", Text(page, "creation-gold"));

        Click(page, "creation-finish");

        var character = Assert.Single(_characters.Characters);
        Assert.Equal(("Grimbold", "Humano", "Guerrero"), (character.Name, character.Race, character.Class));
        Assert.Null(_pending.Current);
        Assert.EndsWith($"fichas/{character.Id}", Services.GetRequiredService<NavigationManager>().Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void Something_Missing_Blocks_The_End_And_Links_To_Its_Step__US2_6()
    {
        var page = Open(Human(CharacterCreation.SummaryStep) with { Classes = [] });

        Assert.True(page.Find("[data-testid=creation-finish]").HasAttribute("disabled"));
        page.Find("[data-testid=creation-issue] button").Click();

        Assert.Equal("Clase", Text(page, "creation-title"));
    }

    [Fact]
    public void It_Goes_On_Where_It_Was__US4_1()
    {
        var page = Open(Human(CharacterCreation.FractionsStep));
        Assert.Equal("Puntos fraccionales", Text(page, "creation-title"));

        Click(page, "creation-previous");

        Assert.Equal(CharacterCreation.QuirksStep, _pending.Current!.Step);
        Assert.Contains("Seguir creando a Grimbold (paso 6)", Render<Characters>().Find("[data-testid=character-create]").TextContent, StringComparison.Ordinal);
        Assert.Empty(_characters.Characters);
    }

    [Fact]
    public void Discarding_Asks_First__US4_2()
    {
        var page = Open(Human(CharacterCreation.RaceStep));

        Click(page, "creation-discard");
        Assert.NotNull(_pending.Current);
        Click(page, "creation-discard-confirm");

        Assert.Null(_pending.Current);
        Assert.Equal("Características", Text(page, "creation-title"));
    }
}
