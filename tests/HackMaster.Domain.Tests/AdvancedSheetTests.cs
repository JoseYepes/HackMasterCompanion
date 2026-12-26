using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Apartados avanzados de la ficha (F020): lo que se guarda y la lista de campos del libro de registro.</summary>
public class AdvancedSheetTests
{
    private static Dictionary<string, string> Row(params (string Key, string Value)[] cells) => cells.ToDictionary(c => c.Key, c => c.Value);

    /// <summary>Apartados de prueba con un texto, una casilla de tabla y una lista de dos filas.</summary>
    public static AdvancedSheet Sample() => AdvancedSheet.Empty
        .With("identity.player", "Ana")
        .With("saves.spell.target", "15")
        .WithRows("weapons", [Row(("name", "Hacha"), ("speed", "7")), Row(("name", "Daga"))]);

    [Fact]
    public void Texts_And_Rows_Are_Kept_In_Their_Order__F020_FR002()
    {
        var sheet = Sample();

        Assert.Equal("Ana", sheet.Get("identity.player"));
        Assert.Null(sheet.Get("identity.titles"));
        Assert.Equal(["Hacha", "Daga"], sheet.Rows("weapons").Select(row => row["name"]));
        Assert.Empty(sheet.Rows("gear"));
    }

    [Fact]
    public void Blank_Texts_Rows_And_Lists_Are_Not_Saved__F020_FR002()
    {
        var sheet = Sample()
            .With("identity.titles", "  ")
            .WithRows("weapons", [Row(("name", "")), Row(("name", "Daga"), ("speed", " "))])
            .WithRows("gear", [Row(("item", ""))])
            .Clean();

        Assert.NotNull(sheet);
        Assert.False(sheet.Fields.ContainsKey("identity.titles"));
        var row = Assert.Single(sheet.Rows("weapons"));
        Assert.Equal(["name"], row.Keys);
        Assert.False(sheet.Lists.ContainsKey("gear"));
    }

    [Fact]
    public void With_Nothing_Written_There_Is_No_Advanced_Sheet__F020_FR002()
    {
        Assert.Null(AdvancedSheet.Empty.Clean());
        Assert.Null(AdvancedSheet.Empty.With("identity.player", "Ana").With("identity.player", null).Clean());
        Assert.Null(AdvancedSheet.Empty.WithRows("gear", [Row()]).Clean());
    }

    [Fact]
    public void Unknown_Keys_Are_Kept__F020_DataModel()
    {
        var sheet = AdvancedSheet.Empty.With("futuro.campo", "x").WithRows("futura", [Row(("a", "b"))]).Clean();

        Assert.Equal("x", sheet!.Get("futuro.campo"));
        Assert.Equal("b", sheet.Rows("futura")[0]["a"]);
    }

    [Fact]
    public void Equality_Looks_At_The_Content__F020_SC002()
    {
        Assert.Equal(Sample(), Sample());
        Assert.Equal(Sample().GetHashCode(), Sample().GetHashCode());
        Assert.NotEqual(Sample(), Sample().With("identity.player", "Luis"));
        Assert.NotEqual(Sample(), Sample().WithRows("weapons", [.. Sample().Rows("weapons").Reverse()]));
        Assert.NotEqual(Sample(), Sample().WithRows("gear", [Row(("item", "Cuerda"))]));
    }

    [Fact]
    public void Every_Section_Of_The_Record_Book_Is_There__F020_SC001()
    {
        Assert.Equal(
            ["main", "abilities", "movement", "saves", "defense", "combat", "thief", "talents", "supplies", "treasure", "items", "gear", "placement",
                "notes", "family", "levels", "tally", "books", "spells", "animals", "stronghold", "henchmen", "followers", "will"],
            SheetLayout.Sections.Select(section => section.Id));
        Assert.All(SheetLayout.Sections, section => Assert.NotEmpty(section.Blocks));
        foreach (var part in Enum.GetValues<SheetCommonPart>())
        {
            Assert.Single(SheetLayout.Sections.SelectMany(section => section.Blocks).OfType<SheetCommon>(), block => block.Part == part);
        }
    }

    [Theory]
    [InlineData("identity.player")]
    [InlineData("identity.titles")]
    [InlineData("identity.sex")]
    [InlineData("identity.deity")]
    [InlineData("abilities.str.doors")]
    [InlineData("abilities.dex.missile")]
    [InlineData("abilities.con.resurrection")]
    [InlineData("abilities.int.illusions")]
    [InlineData("abilities.wis.improvement")]
    [InlineData("abilities.cha.loyalty")]
    [InlineData("abilities.com.fame")]
    [InlineData("honor.window")]
    [InlineData("movement.severe.rate")]
    [InlineData("experience.next")]
    [InlineData("saves.apology.target")]
    [InlineData("armor.hp.9.damage")]
    [InlineData("shield.hp.4.state")]
    [InlineData("hp.fatigueCheck")]
    [InlineData("thief.total.LL")]
    [InlineData("supplies.water.weeks")]
    [InlineData("light.torches")]
    [InlineData("coins.value.hidden.PPt")]
    [InlineData("treasure.jewelry")]
    [InlineData("placement.hands.thumb.left")]
    [InlineData("placement.feet.heel.right")]
    [InlineData("notes.list")]
    [InlineData("family.ancestors")]
    [InlineData("family.father.armor")]
    [InlineData("levels.dice.HP")]
    [InlineData("tally.critsTaken")]
    [InlineData("spells.mage.9.perDay")]
    [InlineData("spells.druid.7.perDay")]
    [InlineData("stronghold.defenses")]
    public void The_Fields_Of_The_Record_Book_Have_Their_Place__F020_SC001(string key) =>
        Assert.Contains(key, SheetLayout.FieldKeys);

    [Theory]
    [InlineData("weapons", "special")]
    [InlineData("ranged", "ammo")]
    [InlineData("martialArts", "moves")]
    [InlineData("carriedCoins", "PPD")]
    [InlineData("debts", "due")]
    [InlineData("magicItems", "aura")]
    [InlineData("storedItems", "place")]
    [InlineData("gear", "weight")]
    [InlineData("loadAudits", "number")]
    [InlineData("iounStones", "effects")]
    [InlineData("deeds", "kind")]
    [InlineData("levels", "benefits")]
    [InlineData("kills", "count")]
    [InlineData("healed", "who")]
    [InlineData("mageSpells", "memorized")]
    [InlineData("clericSpells", "level")]
    [InlineData("druidSpells", "name")]
    [InlineData("animals", "barding")]
    [InlineData("henchmen", "saveBreath")]
    [InlineData("followers", "discipline")]
    public void The_Lists_Of_The_Record_Book_Have_Their_Columns__F020_SC001(string list, string column) =>
        Assert.Contains(SheetLayout.Lists.Single(l => l.Key == list).Columns, c => c.Key == column);

    [Fact]
    public void Keys_And_Labels_Are_Valid_And_Not_Repeated__F020_DataModel()
    {
        Assert.Equal(SheetLayout.FieldKeys.Count, SheetLayout.FieldKeys.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(SheetLayout.Lists.Count, SheetLayout.Lists.Select(l => l.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.All(SheetLayout.FieldKeys, key => Assert.Matches("^[A-Za-z0-9]+(\\.[A-Za-z0-9]+)+$", key));
        Assert.All(SheetLayout.Lists, list =>
        {
            Assert.Equal(list.Columns.Count, list.Columns.Select(c => c.Key).Distinct(StringComparer.Ordinal).Count());
            Assert.All(list.Columns, column => Assert.False(string.IsNullOrWhiteSpace(column.Label)));
            Assert.True(list.BlankRows > 0);
        });
    }

    [Fact]
    public void A_Section_Has_Data_Only_If_Something_In_It_Is_Written__F020_FR004()
    {
        var character = CharacterTests.Full() with { Skills = [], Equipment = null, Notes = null, Advanced = Sample() };

        var written = SheetLayout.Sections.Where(section => section.HasData(character)).Select(section => section.Id);

        // El principal lleva el nombre, así que siempre tiene algo.
        Assert.Equal(["main", "saves", "combat"], written);
        Assert.Equal(["main", "talents", "gear", "notes"], SheetLayout.Sections.Where(s => s.HasData(CharacterTests.Full())).Select(s => s.Id));
    }
}
