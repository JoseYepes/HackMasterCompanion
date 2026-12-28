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
    public void The_Will_Goes_In_Its_Box__F026_US4_2()
    {
        var sheet = AdvancedSheet.Empty
            .With("will.funeral", "Pira junto al río")
            .With("will.lawyer", "Maese Tolo")
            .WithRows("heirs", [new Dictionary<string, string> { ["name"] = "Dorna", ["receives"] = "El hacha" }]);

        var text = Text(Basic(Grimbold(sheet)));

        Assert.All(new[] { "Dorna — El hacha", "Pira junto al río", "Abogado: Maese Tolo" }, part => Assert.Contains(part, text, StringComparison.Ordinal));
    }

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

    [Fact]
    public void What_The_Sheet_Calculates_Is_Printed_Unless_Written_By_Hand__F032_FR004_FR007()
    {
        var sheet = AdvancedSheet.Empty.With("current.FUE", "18").With("current.FUE.fraction", "47").With("abilities.str.hit", "+9")
            .WithRows("gear", [new Dictionary<string, string> { ["item"] = "Yunque", ["weight"] = "200", ["carried"] = "x" }]);
        var page = Basic(Grimbold(sheet) with { Honor = 40, HonorDie = null });

        var text = Text(page);

        foreach (var part in new[] { "15/47 (temporal 18/47)", "+9", "130 lb", "d6+1", "Lleva 205 lb", "Estorbo pesado" })
        {
            Assert.Contains(part, text, StringComparison.Ordinal);
        }
    }

    /// <summary>Los campos de la avanzada que tienen sitio en la hoja de papel (plan.md).</summary>
    public static TheoryData<string> Places => new(
        "identity.player", "identity.sex", "identity.age", "identity.height", "identity.weight", "identity.hair", "identity.eyes", "identity.deity", "identity.handedness",
        "family.clan.name", "family.homeland", "family.socialClass", "family.birthDate", "family.birthOrder", "family.siblings", "family.background", "family.feuds", "family.enemies",
        "abilities.*", "honor.temporary", "movement.*", "saves.*", "armor.*", "shield.*", "hp.current", "hp.dice", "hp.conAdjustment",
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
    [InlineData("weapons", "name place hit damageBonus speed type weight damage special")]
    [InlineData("ranged", "name place hit damageBonus speed type weight damage special range ammo")]
    [InlineData("adjustedAc", "when ac otherAc versus")]
    [InlineData("gear", "item place weight")]
    [InlineData("storedItems", "item place")]
    [InlineData("carriedCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("storedCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("hiddenCoins", "PC PP PE PO PPD PPt place")]
    [InlineData("magicItems", "name aura effects")]
    [InlineData("mageSpells", "level name memorized")]
    [InlineData("clericSpells", "level name memorized")]
    [InlineData("druidSpells", "level name memorized")]
    [InlineData("henchmen", "name ac race class level attacks damage hp maxHp quirks ts notes")]
    [InlineData("animals", "type name ac dice attacks damage hp maxHp skills description")]
    public void Every_Row_Is_Written_Even_If_The_Paper_Has_Fewer__F012_US1_4(string list, string columns)
    {
        var names = columns.Split(' ');
        var rows = Enumerable.Range(1, 40).Select(i => (IReadOnlyDictionary<string, string>)names.ToDictionary(name => name, name => $"[{name}{i}]")).ToList();

        var text = Text(Basic(Grimbold(AdvancedSheet.Empty.WithRows(list, rows))));

        Assert.All(rows.SelectMany(row => row.Values), value => Assert.Contains(value, text, StringComparison.Ordinal));
    }

    /// <summary>Cada hueco con la clave que le toca, para que dos campos no puedan cruzarse.</summary>
    [Theory]
    [InlineData("Jugador", "identity.player")]
    [InlineData("Familia/clan", "family.clan.name")]
    [InlineData("Tierra natal", "family.homeland")]
    [InlineData("Dios protector", "identity.deity")]
    [InlineData("Clase social", "family.socialClass")]
    [InlineData("Fecha de nacimiento", "family.birthDate")]
    [InlineData("Orden de nacimiento", "family.birthOrder")]
    [InlineData("N.º de hermanos", "family.siblings")]
    [InlineData("Sexo", "identity.sex")]
    [InlineData("Edad", "identity.age")]
    [InlineData("Altura", "identity.height")]
    [InlineData("Peso", "identity.weight")]
    [InlineData("Ojos", "identity.eyes")]
    [InlineData("Pelo", "identity.hair")]
    [InlineData("Mano hábil", "identity.handedness")]
    [InlineData("Historia familiar", "family.background")]
    [InlineData("Rasgos y defectos", "talents.quirks")]
    [InlineData("Temporal", "honor.temporary")]
    [InlineData("Fama", "abilities.com.fame")]
    [InlineData("Tasa base", "movement.base")]
    [InlineData("Sin estorbo", "movement.unencumbered")]
    [InlineData("Trote (×2)", "movement.jog")]
    [InlineData("CA", "armor.ac")]
    [InlineData("Cuerpo", "armor.body")]
    [InlineData("Yelmo", "armor.helmet")]
    [InlineData("Escudo", "armor.shield")]
    [InlineData("Otra pieza", "armor.other")]
    [InlineData("PG actuales", "hp.current")]
    [InlineData("Ajuste por CON", "hp.conAdjustment")]
    [InlineData("DG", "hp.dice")]
    [InlineData("Experiencia", "experience.points")]
    [InlineData("Bonificación (%)", "experience.bonus")]
    [InlineData("Siguiente nivel", "experience.next")]
    [InlineData("Gemas", "treasure.gems")]
    public void Each_Value_Is_In_Its_Own_Gap__F012_FR003(string label, string key)
    {
        var page = Basic(Grimbold(AdvancedSheet.Empty.With(key, "[dato]")));

        var field = Assert.Single(page.FindAll(".print-field"), field => field.QuerySelector(".print-value")?.TextContent == "[dato]");
        Assert.Equal(label, field.QuerySelector(".print-label")!.TextContent);
    }

    [Theory]
    [InlineData("weapons", "basic-weapons", "name=Arma speed=Vel. type=Tipo weight=Peso damage=Daño_D/P/M/G/E")]
    [InlineData("ranged", "basic-weapons", "name=Arma range=Alcances speed=Vel. type=Tipo weight=Peso damage=Daño_D/P/M/G/E")]
    [InlineData("gear", "basic-gear", "item=Objeto place=Lugar weight=Peso")]
    [InlineData("henchmen", "basic-henchmen", "name=Nombre ac=CA level=DG/nivel attacks=N.º_at. damage=Daño/efectos hp=PG quirks=Aptitudes")]
    [InlineData("animals", "basic-henchmen", "name=Nombre ac=CA type=Raza/clase dice=DG/nivel attacks=N.º_at. damage=Daño/efectos hp=PG skills=Aptitudes")]
    public void Each_Cell_Is_Under_Its_Heading__F012_FR003(string list, string table, string columns)
    {
        var pairs = columns.Split(' ').Select(pair => pair.Replace('_', ' ').Split('=')).ToList();
        var row = pairs.ToDictionary(pair => pair[0], pair => $"[{pair[0]}]");

        var page = Basic(Grimbold(AdvancedSheet.Empty.WithRows(list, [row])));

        var headings = page.FindAll($"[data-list={table}] thead th").Select(heading => heading.TextContent).ToList();
        var cells = page.FindAll($"[data-list={table}] tbody tr:first-child")[0].Children.Select(cell => cell.TextContent).ToList();
        Assert.All(pairs, pair => Assert.Equal($"[{pair[0]}]", cells[headings.IndexOf(pair[1])]));
    }

    [Fact]
    public void Armour_And_Allies_Show_Their_Hit_Points__F012_FR003()
    {
        var sheet = AdvancedSheet.Empty.With("armor.topAc", "4").With("armor.hp.top.state", "12").With("armor.hp.5.damage", "3").With("shield.hp.2.state", "6")
            .WithRows("henchmen", [new Dictionary<string, string> { ["hp"] = "8", ["maxHp"] = "11" }])
            .WithRows("animals", [new Dictionary<string, string> { ["maxHp"] = "20" }]);

        var page = Basic(Grimbold(sheet));

        string Value(string label) => page.FindAll(".print-field").Single(field => field.QuerySelector(".print-label")?.TextContent == label).QuerySelector(".print-value")!.TextContent;
        Assert.Equal("CA 4: 12; CA 5: daño 3", Value("PG armadura"));
        Assert.Equal("+2: 6", Value("PG escudo"));
        var cells = page.FindAll("[data-list=basic-henchmen] tbody td").Select(cell => cell.TextContent).ToList();
        Assert.Contains("8 / 11", cells);
        Assert.Contains("— / 20", cells);
    }

    [Fact]
    public void Writing_One_Adjusted_Ac_Keeps_The_Other_Gaps__F012_FR003()
    {
        var sheet = AdvancedSheet.Empty.WithRows("adjustedAc", [new Dictionary<string, string> { ["when"] = "sin escudo", ["ac"] = "5" }]);

        var labels = Basic(Grimbold(sheet)).FindAll(".print-label").Select(label => label.TextContent).ToList();

        Assert.Contains("CA sin escudo", labels);
        Assert.Contains("Sorprendido", labels);
        Assert.Contains("Por la espalda", labels);
        Assert.DoesNotContain("Sin escudo", labels);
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
