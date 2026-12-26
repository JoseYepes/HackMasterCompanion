using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Fabricación de libros de conjuros (F024; SSG 85–87), contrastada con las tablas de libros ya hechos (SSG 82–83).</summary>
public class BookMakingTests
{
    private static readonly BookMaking Standard = BookMaking.Basic(BookKind.Standard);
    private static readonly BookMaking Travel = BookMaking.Basic(BookKind.Travel);

    private static BookMakingResult Of(BookMaking making, int pages = 64, BookKind kind = BookKind.Standard) => making.Calculate(kind, pages);

    [Fact]
    public void The_Basic_Books_Match_The_Guide__SSG85_86()
    {
        var standard = Of(Standard);
        Assert.Equal((700, 36m, 5m), (standard.Cost, standard.Hours, standard.Weight));
        Assert.Equal((12, 12, 6, 3), (standard.Height, standard.Width, standard.Thickness, standard.EncumbranceModifier));

        var travel = Of(Travel, 24, BookKind.Travel);
        Assert.Equal((288, 1), (travel.Cost, travel.Thickness));
        Assert.Equal((9, 6, 2), (travel.Height, travel.Width, travel.EncumbranceModifier));
    }

    // Tabla 7G1: altura, peso base con cubierta de cuero y modificador de carga.
    [Theory]
    [InlineData(12, 2, 3)]
    [InlineData(13, 2, 3)]
    [InlineData(14, 2.5, 3)]
    [InlineData(15, 2.5, 3)]
    [InlineData(16, 3, 4)]
    [InlineData(17, 3, 4)]
    [InlineData(18, 3.5, 4)]
    public void Standard_Sizes_Weigh_As_In_Table_7G1__SSG82(int height, decimal baseWeight, int modifier)
    {
        var result = Of(Standard with { CoverHeight = height - 12 });

        Assert.Equal((height, baseWeight + 3, modifier), (result.Height, result.Weight, result.EncumbranceModifier));
    }

    // Tabla 7G2: páginas, peso en vitela y en pergamino, y grosor en vitela.
    [Theory]
    [InlineData(64, 3, 0.5, 6)]
    [InlineData(72, 3, 0.5, 6)]
    [InlineData(76, 3.5, 0.5, 7)]
    [InlineData(84, 3.5, 0.5, 7)]
    [InlineData(88, 4, 0.5, 8)]
    [InlineData(96, 4, 0.5, 8)]
    [InlineData(100, 4.5, 1, 9)]
    [InlineData(108, 4.5, 1, 9)]
    [InlineData(112, 5, 1, 10)]
    public void Pages_Weigh_As_In_Table_7G2__SSG82(int pages, decimal vellum, decimal parchment, int thickness)
    {
        Assert.Equal((2 + vellum, thickness), (Of(Standard, pages).Weight, Of(Standard, pages).Thickness));
        Assert.Equal(2 + parchment, Of(Standard with { Pages = PageMaterial.Parchment }, pages).Weight);
    }

    // Tablas 7I1 y 7I2: medidas de la cubierta, peso base, modificador de carga, y peso y grosor de las páginas.
    [Theory]
    [InlineData(9, 6, 0.5, 2, 24, 0.5, 1)]
    [InlineData(9, 7, 0.5, 2, 28, 0.5, 1)]
    [InlineData(9, 8, 0.75, 2, 32, 0.5, 1)]
    [InlineData(9, 9, 0.75, 2, 36, 0.5, 1)]
    [InlineData(10, 6, 0.5, 2, 40, 0.5, 1)]
    [InlineData(10, 7, 0.75, 2, 44, 0.5, 1)]
    [InlineData(10, 8, 0.75, 2, 48, 0.5, 1)]
    [InlineData(10, 9, 1, 2, 52, 1, 2)]
    [InlineData(11, 6, 0.75, 3, 24, 0.5, 1)]
    [InlineData(11, 7, 0.75, 3, 24, 0.5, 1)]
    [InlineData(11, 8, 1, 3, 24, 0.5, 1)]
    [InlineData(11, 9, 1, 3, 24, 0.5, 1)]
    [InlineData(12, 6, 0.75, 3, 24, 0.5, 1)]
    [InlineData(12, 7, 1, 3, 24, 0.5, 1)]
    [InlineData(12, 8, 1, 3, 24, 0.5, 1)]
    [InlineData(12, 9, 1.25, 3, 52, 1, 2)]
    public void Travel_Books_Weigh_As_In_Tables_7I1_And_7I2__SSG83(int height, int width, decimal baseWeight, int modifier, int pages, decimal pagesWeight, int thickness)
    {
        var result = Of(Travel with { CoverHeight = height - 9, CoverWidth = width - 6 }, pages, BookKind.Travel);

        Assert.Equal((baseWeight + pagesWeight, modifier, thickness), (result.Weight, result.EncumbranceModifier, result.Thickness));
    }

    [Theory]
    [InlineData(PageMaterial.Parchment, 48, 32)]
    [InlineData(PageMaterial.Vellum, 80, 16)]
    public void Pages_Cost_By_The_Sheet_Of_Four__SSG85(PageMaterial material, int cost, int hours)
    {
        var vellum = Of(Standard);
        var result = Of(Standard with { Pages = material });

        Assert.Equal((cost - 80, hours - 16m), (result.Cost - vellum.Cost, result.Hours - vellum.Hours));
    }

    [Theory]
    [InlineData(InkType.Economy, 160, 8)]
    [InlineData(InkType.Standard, 400, 16)]
    [InlineData(InkType.Scroll, 800, 32)]
    public void Ink_Costs_By_Its_Type__SSG85(InkType ink, int cost, int hours) =>
        Assert.Equal((300 + cost, 20m + hours), (Of(Standard with { Ink = ink }).Cost, Of(Standard with { Ink = ink }).Hours));

    [Theory]
    [InlineData(BindingType.Travel, 100, 1, 0.25)]
    [InlineData(BindingType.Standard, 200, 2, 0.5)]
    [InlineData(BindingType.Heavy, 400, 4, 1)]
    public void Binding_Costs_By_Its_Type__SSG85(BindingType binding, int cost, int hours, decimal weight)
    {
        var result = Of(Standard with { Binding = binding });

        Assert.Equal((500 + cost, 34m + hours, 4.5m + weight), (result.Cost, result.Hours, result.Weight));
    }

    [Theory]
    [InlineData(CoverType.Leather, 20, 2, 1.5, 0.75)]
    [InlineData(CoverType.AnimalHide, 7, 4, 2, 1)]
    [InlineData(CoverType.MonsterHide, 7, 6, 3, 1.5)]
    [InlineData(CoverType.Special, 7, 8, 4, 2)]
    public void Cover_Costs_By_Its_Type_And_The_Price_Of_The_Hide__SSG85(CoverType cover, int cost, int hours, decimal standard, decimal travel)
    {
        var result = Of(Standard with { Cover = cover, HideCost = 7 });

        Assert.Equal((680 + cost, 34m + hours, 3.5m + standard), (result.Cost, result.Hours, result.Weight));
        Assert.Equal(Of(Travel, 24, BookKind.Travel).Weight - 0.75m + travel, Of(Travel with { Cover = cover }, 24, BookKind.Travel).Weight);
        Assert.Equal(cover == CoverType.Leather ? null : 576, result.HideArea);
    }

    [Fact]
    public void An_Unwritten_Hide_Or_Lock_Price_Is_Said_To_Be_Missing__SSG85()
    {
        Assert.False(Of(Standard).CostIsPartial);
        Assert.True(Of(Standard with { Cover = CoverType.MonsterHide }).CostIsPartial);
        Assert.False(Of(Standard with { Cover = CoverType.MonsterHide, HideCost = 0 }).CostIsPartial);
        Assert.True(Of(Standard with { Features = ["metal-lock"] }).CostIsPartial);
        Assert.Equal(700 + 25 + 40, Of(Standard with { Features = ["metal-lock"], LockCost = 40 }).Cost);
    }

    [Fact]
    public void Bigger_Pages_Drag_The_Binding_And_The_Cover__SSG85_86()
    {
        // 3 pulgadas más de alto: páginas 2 × 3 × 16, encuadernación 25 × 3 y cubierta 15 × 3; 8 + 4 + 4 horas y media libra.
        var result = Of(Standard with { PageHeight = 3 });

        Assert.Equal((700 + 96 + 75 + 45, 36m + 8 + 4 + 4, 5.5m, 15), (result.Cost, result.Hours, result.Weight, result.Height));
        // Más ancho, en uno de viaje: la encuadernación no cambia.
        var wide = Of(Travel with { PageWidth = 2 }, 24, BookKind.Travel);
        Assert.Equal(288 + (2 * 2 * 6) + (15 * 2), wide.Cost);
        Assert.Equal((9, 8), (wide.Height, wide.Width));
    }

    // Tabla 7K con un libro básico normal (16 pliegos) y de viaje (6 pliegos).
    [Theory]
    [InlineData("acid-pages", 6400, 16, 0, 0)]
    [InlineData("cloth-pages", 240, 32, 0, 0)]
    [InlineData("fire-pages", 1600, 16, 0, 0)]
    [InlineData("skin-pages", 0, 24, 0, 0)]
    [InlineData("perfumed-pages", 80, 8, 0, 0)]
    [InlineData("water-pages", 800, 8, 0, 0)]
    [InlineData("extra-fine-ink", 800, 8, 0, 0)]
    [InlineData("platinum-ink", 1680, 16, 0, 0)]
    [InlineData("water-ink", 2400, 16, 0, 0)]
    [InlineData("acid-binding", 500, 1, 0, 0)]
    [InlineData("fire-binding", 100, 1, 0, 0)]
    [InlineData("metal-binding", 45, 3, 1, 0.5)]
    [InlineData("quick-release", 10000, 12, 2, 1)]
    [InlineData("water-binding", 50, 1, 0, 0)]
    [InlineData("acid-cover", 2000, 3, 1, 0.5)]
    [InlineData("fire-cover", 50, 2, 1, 0.5)]
    [InlineData("metal-cover", 50, 4, 3, 1.5)]
    [InlineData("silver-spine", 40, 4, 0, 0)]
    [InlineData("gold-spine", 100, 6, 0, 0)]
    [InlineData("water-cover", 30, 2, 1, 0.5)]
    [InlineData("leather-clasp", 5, 0.5, 0, 0)]
    [InlineData("metal-clasp", 20, 1, 0.5, 0.5)]
    [InlineData("metal-lock", 25, 2, 1, 1)]
    [InlineData("leather-bag", 25, 2, 1, 0.5)]
    [InlineData("leather-case", 10, 2, 0.5, 0.25)]
    [InlineData("wooden-case", 50, 3, 3, 1.5)]
    public void Features_Add_Cost_Time_And_Weight__SSG85_7K(string id, int cost, decimal hours, decimal standard, decimal travel)
    {
        var result = Of(Standard with { Features = [id] });

        Assert.Equal((700 + cost, 36 + hours, 5 + standard), (result.Cost, result.Hours, result.Weight));
        Assert.Equal(1 + travel, Of(Travel with { Features = [id] }, 24, BookKind.Travel).Weight);
    }

    [Fact]
    public void Every_Feature_Has_A_Summary_And_Its_Availability__FR013()
    {
        Assert.Equal(26, BookFeatures.All.Count);
        Assert.Equal(26, BookFeatures.All.Select(f => f.Id).Distinct().Count());
        Assert.All(BookFeatures.All, f => Assert.False(string.IsNullOrWhiteSpace(f.Effect)));
        Assert.All(BookFeatures.All.Where(f => f.Id != "skin-pages"), f => Assert.True(f.High >= f.Medium && f.Medium >= f.Low && f.Low > 0));
    }

    [Theory]
    [InlineData(true, "acid-pages", "fire-pages")]
    [InlineData(true, "quick-release", "water-binding")]
    [InlineData(true, "metal-cover", "acid-cover")]
    [InlineData(true, "leather-clasp", "metal-lock")]
    [InlineData(true, "leather-bag", "wooden-case")]
    [InlineData(false, "acid-pages", "perfumed-pages")]
    [InlineData(false, "metal-binding", "fire-binding")]
    [InlineData(false, "fire-pages", "water-cover")]
    [InlineData(false, "extra-fine-ink", "water-ink")]
    [InlineData(false, "silver-spine", "metal-cover")]
    public void Some_Features_Exclude_Each_Other__SSG85_87(bool warns, params string[] features) =>
        Assert.Equal(warns, (Standard with { Features = features }).Warnings(BookKind.Standard).Any(w => w.Code == "exclusive"));

    [Theory]
    [InlineData(BookKind.Standard, 6, 0, 0, 0, false)]
    [InlineData(BookKind.Standard, 7, 0, 0, 0, true)]
    [InlineData(BookKind.Standard, 0, 1, 0, 0, true)]
    [InlineData(BookKind.Standard, 0, 0, 6, 0, false)]
    [InlineData(BookKind.Standard, 0, 0, 0, 1, true)]
    [InlineData(BookKind.Standard, 3, 0, 4, 0, true)]
    [InlineData(BookKind.Travel, 3, 3, 0, 0, false)]
    [InlineData(BookKind.Travel, 4, 0, 0, 0, true)]
    [InlineData(BookKind.Travel, 0, 0, 3, 3, false)]
    [InlineData(BookKind.Travel, 0, 2, 0, 2, true)]
    public void Sizes_Have_A_Maximum__SSG86(BookKind kind, int pageHeight, int pageWidth, int coverHeight, int coverWidth, bool warns)
    {
        var making = BookMaking.Basic(kind) with { PageHeight = pageHeight, PageWidth = pageWidth, CoverHeight = coverHeight, CoverWidth = coverWidth };

        Assert.Equal(warns, making.Warnings(kind).Any(w => w.Code == "size"));
    }

    [Fact]
    public void Saving_Throw_Bonuses_Add_Up__SSG86_87()
    {
        Assert.Equal(new BookSaves(2, 0, 0, 0, 0), Of(Standard).Saves);
        Assert.Equal(new BookSaves(0, -1, 0, 0, 0), Of(Travel, 24, BookKind.Travel).Saves);
        Assert.Equal(
            new BookSaves(2, 5, 1, 4, 0),
            Of(Standard with { Binding = BindingType.Heavy, Features = ["metal-binding", "metal-cover", "acid-binding", "fire-pages", "fire-binding", "platinum-ink"] }).Saves);
        Assert.Equal(new BookSaves(0, 0, 5, 0, 0), Of(Standard with { Features = ["quick-release", "acid-pages", "acid-cover"] }).Saves);
        Assert.Equal(new BookSaves(4, 0, 0, 3, 0), Of(Standard with { Pages = PageMaterial.Parchment, Features = ["skin-pages", "fire-cover"] }).Saves);
        Assert.Equal(new BookSaves(4, 0, 0, 0, 0), Of(Standard with { Features = ["skin-pages"] }).Saves);
        // 4 pulgadas más de página: +1 contra líquidos. Cubierta 4 más grande que las páginas: +1 a todo.
        Assert.Equal(new BookSaves(2, 0, 0, 0, 1), Of(Standard with { PageHeight = 4 }).Saves);
        Assert.Equal(new BookSaves(3, 0, 0, 0, 0), Of(Standard with { CoverHeight = 2 }).Saves);
    }

    [Theory]
    [InlineData(CoverType.Leather, 0, 0)]
    [InlineData(CoverType.AnimalHide, 7, 0)]
    [InlineData(CoverType.AnimalHide, 6, 1)]
    [InlineData(CoverType.MonsterHide, null, 0)]
    [InlineData(CoverType.MonsterHide, 10, 0)]
    [InlineData(CoverType.MonsterHide, 9, 1)]
    [InlineData(CoverType.MonsterHide, 6, 1)]
    [InlineData(CoverType.MonsterHide, 5, 2)]
    [InlineData(CoverType.MonsterHide, 3, 2)]
    [InlineData(CoverType.Special, 2, 3)]
    [InlineData(CoverType.Special, 1, 3)]
    [InlineData(CoverType.Special, 0, 4)]
    [InlineData(CoverType.Special, -3, 4)]
    public void A_Hide_Protects_By_Its_Armor_Class__SSG86_7L(CoverType cover, int? armorClass, int bonus) =>
        Assert.Equal(2 + bonus, Of(Standard with { Cover = cover, HideArmorClass = armorClass }).Saves.All);

    [Fact]
    public void The_Quick_Release_Doubles_The_Thickness_And_The_Bag_Lightens_The_Load__SSG87()
    {
        Assert.Equal(12, Of(Standard with { Features = ["quick-release"] }).Thickness);
        Assert.Equal(2, Of(Standard with { Features = ["leather-bag"] }).EncumbranceModifier);
    }

    [Fact]
    public void An_Unknown_Feature_From_A_Newer_Version_Is_Ignored__FR009() =>
        Assert.Equal(700, Of(Standard with { Features = ["de-otra-version"] }).Cost);
}
