namespace HackMaster.Domain;

/// <summary>Material de las páginas (Tabla 7J1, SSG 85).</summary>
public enum PageMaterial
{
    Vellum,
    Parchment,
}

/// <summary>Tinta (Tabla 7J2, SSG 85).</summary>
public enum InkType
{
    Standard,
    Economy,
    Scroll,
}

/// <summary>Encuadernación (Tabla 7J3, SSG 85).</summary>
public enum BindingType
{
    Standard,
    Travel,
    Heavy,
}

/// <summary>Cubierta (Tabla 7J4, SSG 85).</summary>
public enum CoverType
{
    Leather,
    AnimalHide,
    MonsterHide,
    Special,
}

/// <summary>Bonificadores del libro a sus salvaciones: a todas y, además, a cada tipo.</summary>
public sealed record BookSaves(int All, int Blows, int Acid, int Fire, int Liquids);

/// <summary>
/// Lo que sale de fabricar un libro. El peso va en libras y las medidas de la cubierta, en pulgadas.
/// <see cref="HideArea"/> es la piel necesaria, en pulgadas cuadradas (nulo con cubierta de cuero), y
/// <see cref="CostIsPartial"/> dice que falta escribir el precio de la piel o de la cerradura.
/// </summary>
public sealed record BookMakingResult(
    int Cost,
    bool CostIsPartial,
    decimal Hours,
    decimal Weight,
    int Height,
    int Width,
    int Thickness,
    int EncumbranceModifier,
    int? HideArea,
    BookSaves Saves);

/// <summary>
/// Materiales y mejoras de un libro de conjuros (F024; SSG 85–87). Las ampliaciones van en pulgadas de más:
/// las de las páginas, sobre su medida básica; las de la cubierta, sobre la mínima que exigen las páginas.
/// </summary>
public sealed record BookMaking
{
    private const string SizeSource = "SSG 86";

    public PageMaterial Pages { get; init; }

    public InkType Ink { get; init; }

    public BindingType Binding { get; init; }

    public CoverType Cover { get; init; }

    /// <summary>Precio de la piel, en po: la SSG lo deja abierto. No cuenta con cubierta de cuero.</summary>
    public int? HideCost { get; init; }

    /// <summary>Clase de armadura del animal o monstruo de la piel (SSG 86).</summary>
    public int? HideArmorClass { get; init; }

    /// <summary>Precio de la cerradura, en po, si lleva cierre con cerradura.</summary>
    public int? LockCost { get; init; }

    public int PageHeight { get; init; }

    public int PageWidth { get; init; }

    public int CoverHeight { get; init; }

    public int CoverWidth { get; init; }

    /// <summary>Mejoras elegidas, por su <see cref="BookFeature.Id"/>; las desconocidas se conservan sin contar.</summary>
    public IReadOnlyList<string> Features { get; init; } = [];

    public bool Has(string featureId) => Features.Contains(featureId, StringComparer.Ordinal);

    /// <summary>El libro básico de su tipo (SSG 85).</summary>
    public static BookMaking Basic(BookKind kind) => kind == BookKind.Travel
        ? new() { Pages = PageMaterial.Parchment, Binding = BindingType.Travel }
        : new();

    public BookMakingResult Calculate(BookKind kind, int pages)
    {
        var travel = kind == BookKind.Travel;
        var sheets = (pages + 3) / 4;
        var size = SizeOf(kind);
        var features = BookFeatures.All.Where(feature => Has(feature.Id)).ToList();

        var (pageCost, pageHours) = Pages == PageMaterial.Parchment ? (3, 2m) : (5, 1m);
        var (inkCost, inkHours) = Ink switch
        {
            InkType.Economy => (10, 0.5m),
            InkType.Scroll => (50, 2m),
            _ => (25, 1m),
        };
        var (bindingCost, bindingHours, bindingWeight) = Binding switch
        {
            BindingType.Travel => (100, 1m, 0.25m),
            BindingType.Heavy => (400, 4m, 1m),
            _ => (200, 2m, 0.5m),
        };
        var (coverHours, coverWeight) = Cover switch
        {
            CoverType.AnimalHide => (4m, 2m),
            CoverType.MonsterHide => (6m, 3m),
            CoverType.Special => (8m, 4m),
            _ => (2m, 1.5m),
        };
        var coverCost = Cover == CoverType.Leather ? 20 : HideCost ?? 0;

        // Ampliaciones (Tabla 7K): lo que crece la cubierta sobre la básica incluye lo que obligan las páginas.
        var pageInches = PageHeight + PageWidth;
        var coverInches = size.CoverHeight - size.BasicCoverHeight + size.CoverWidth - size.BasicCoverWidth;
        var sizeCost = (2 * pageInches * sheets) + (25 * PageHeight) + (15 * coverInches);
        var sizeHours = (pageInches > 0 ? 0.5m * sheets : 0) + (PageHeight > 0 ? 4 : 0) + (coverInches > 0 ? 4 : 0);
        var sizeWeight = coverInches / 2 * (travel ? 0.25m : 0.5m);

        var thickness = Math.Max(1, Pages == PageMaterial.Parchment ? (pages + 47) / 48 : (pages + 11) / 12);
        var hasLock = Has(BookFeatures.Lock);
        var cost = (sheets * (pageCost + inkCost)) + bindingCost + coverCost + sizeCost
            + features.Sum(feature => feature.Cost * (feature.PerSheet ? sheets : 1)) + (hasLock ? LockCost ?? 0 : 0);
        var hours = (sheets * (pageHours + inkHours)) + bindingHours + coverHours + sizeHours
            + features.Sum(feature => feature.Hours * (feature.PerSheet ? sheets : 1));
        // El pergamino resta media libra al total (SSG 86, como en las tablas 7G2 y 7I1).
        var weight = (thickness * 0.5m) - (Pages == PageMaterial.Parchment ? 0.5m : 0) + bindingWeight + (travel ? coverWeight / 2 : coverWeight)
            + sizeWeight + features.Sum(feature => travel ? feature.TravelWeight : feature.StandardWeight);

        return new(
            cost,
            (Cover != CoverType.Leather && HideCost is null) || (hasLock && LockCost is null),
            hours,
            weight,
            size.CoverHeight,
            size.CoverWidth,
            Has(BookFeatures.QuickRelease) ? thickness * 2 : thickness,
            Math.Max(1, ((size.CoverHeight + 4) / 5) - (Has(BookFeatures.Bag) ? 1 : 0)),
            Cover == CoverType.Leather ? null : 4 * size.CoverHeight * size.CoverWidth,
            Saves(features, size));
    }

    /// <summary>Mejoras incompatibles y tamaños no permitidos (SSG 85–87).</summary>
    public IReadOnlyList<BookWarning> Warnings(BookKind kind)
    {
        var warnings = new List<BookWarning>();
        foreach (var group in BookFeatures.All.Where(feature => feature.Exclusive && Has(feature.Id)).GroupBy(feature => feature.Category).Where(group => group.Count() > 1))
        {
            warnings.Add(new("exclusive", $"Solo se puede llevar una de estas mejoras: {string.Join(", ", group.Select(feature => feature.Name.ToLowerInvariant()))}.", "SSG 85 a 87"));
        }

        var size = SizeOf(kind);
        if (kind == BookKind.Travel)
        {
            if (size.PageHeight > 11 || size.PageWidth > 8 || size.CoverHeight > 12 || size.CoverWidth > 9)
            {
                warnings.Add(new("size", "Un libro de viaje mide como mucho 11 × 8 pulgadas de página y 12 × 9 de cubierta.", SizeSource));
            }
        }
        else if (size.PageHeight > 17 || size.PageWidth > 11 || size.CoverHeight > 18 || size.CoverWidth > 12)
        {
            warnings.Add(new("size", "Un libro normal mide como mucho 17 × 11 pulgadas de página y 18 × 12 de cubierta: solo puede crecer a lo alto.", SizeSource));
        }

        return warnings;
    }

    private BookSaves Saves(IReadOnlyList<BookFeature> features, BookSize size)
    {
        var hide = (Cover, HideArmorClass) switch
        {
            (CoverType.AnimalHide, <= 6) => 1,
            (CoverType.MonsterHide or CoverType.Special, { } armorClass) => armorClass switch
            {
                <= 0 => 4,
                <= 2 => 3,
                <= 5 => 2,
                <= 9 => 1,
                _ => 0,
            },
            _ => 0,
        };
        var margin = size.CoverHeight - size.PageHeight + size.CoverWidth - size.PageWidth;
        var binding = Binding switch
        {
            BindingType.Travel => -1,
            BindingType.Heavy => 1,
            _ => 0,
        };
        return new(
            (Pages == PageMaterial.Vellum && !Has(BookFeatures.Skin) ? 2 : 0) + hide + (margin / 4) + features.Sum(feature => feature.Saves.All),
            binding + features.Sum(feature => feature.Saves.Blows),
            features.Sum(feature => feature.Saves.Acid),
            features.Sum(feature => feature.Saves.Fire),
            ((PageHeight + PageWidth) / 4) + features.Sum(feature => feature.Saves.Liquids));
    }

    private BookSize SizeOf(BookKind kind)
    {
        var (height, width) = kind == BookKind.Travel ? (8, 5) : (11, 11);
        return new(height + PageHeight, width + PageWidth, height + PageHeight + 1 + CoverHeight, width + PageWidth + 1 + CoverWidth, height + 1, width + 1);
    }

    private readonly record struct BookSize(int PageHeight, int PageWidth, int CoverHeight, int CoverWidth, int BasicCoverHeight, int BasicCoverWidth);
}

/// <summary>Parte del libro a la que se aplica una mejora (Tabla 7K, SSG 85).</summary>
public enum BookFeatureCategory
{
    Pages,
    Ink,
    Binding,
    Cover,
    Security,
    Case,
}

/// <summary>
/// Una mejora de la Tabla 7K (SSG 85): coste en po y horas (por pliego de cuatro páginas si
/// <see cref="PerSheet"/>), peso en libras y disponibilidad en tanto por ciento según lo fácil que sea
/// encontrarla. De cada categoría solo cabe una de las <see cref="Exclusive"/>.
/// </summary>
public sealed record BookFeature(
    string Id,
    BookFeatureCategory Category,
    string Name,
    int Cost,
    decimal Hours,
    decimal StandardWeight,
    decimal TravelWeight,
    int High,
    int Medium,
    int Low,
    bool Exclusive,
    string Effect,
    BookSaves Saves)
{
    public bool PerSheet => Category is BookFeatureCategory.Pages or BookFeatureCategory.Ink;
}

/// <summary>Las mejoras de la Tabla 7K, con un resumen propio de lo que hacen (SSG 86–87). Las de tamaño van aparte, en pulgadas.</summary>
public static class BookFeatures
{
    public const string Skin = "skin-pages";
    public const string ExtraFineInk = "extra-fine-ink";
    public const string QuickRelease = "quick-release";
    public const string Lock = "metal-lock";
    public const string Bag = "leather-bag";

    private static readonly BookSaves None = new(0, 0, 0, 0, 0);

    public static IReadOnlyList<BookFeature> All { get; } =
    [
        new("acid-pages", BookFeatureCategory.Pages, "Páginas antiácido", 400, 1, 0, 0, 60, 45, 30, true, "+2 a las salvaciones contra ácido.", None with { Acid = 2 }),
        new("cloth-pages", BookFeatureCategory.Pages, "Hojas de tela intercaladas", 15, 2, 0, 0, 60, 40, 20, false, "Si el libro se moja, salvan la tinta de 0 a 9 páginas durante 20 minutos. Hay que secarlas después.", None),
        new("fire-pages", BookFeatureCategory.Pages, "Páginas ignífugas", 100, 1, 0, 0, 80, 70, 60, true, "+2 a las salvaciones contra fuego que dure 5 minutos o menos.", None with { Fire = 2 }),
        new(Skin, BookFeatureCategory.Pages, "Piel humana o semihumana", 0, 1.5m, 0, 0, 0, 0, 0, false, "+4 a todas las salvaciones, en vez del +2 de la vitela. No se vende en ningún mercado decente.", None with { All = 4 }),
        new("perfumed-pages", BookFeatureCategory.Pages, "Páginas perfumadas", 5, 0.5m, 0, 0, 70, 60, 30, false, "75 % de que los bichos que comen papel lo dejen en paz.", None),
        new("water-pages", BookFeatureCategory.Pages, "Páginas impermeables", 50, 0.5m, 0, 0, 60, 50, 30, true, "Aguanta 5 minutos bajo el agua.", None),
        new(ExtraFineInk, BookFeatureCategory.Ink, "Tinta extrafina", 50, 0.5m, 0, 0, 75, 55, 35, false, "Cada conjuro ocupa una página menos, sin bajar de su nivel.", None),
        new("platinum-ink", BookFeatureCategory.Ink, "Tinta con platino", 105, 1, 0, 0, 50, 30, 10, false, "+1 a las salvaciones contra fuego: lo escrito queda aunque arda la tinta.", None with { Fire = 1 }),
        new("water-ink", BookFeatureCategory.Ink, "Tinta impermeable", 150, 1, 0, 0, 70, 50, 30, false, "Aguanta 4 minutos bajo el agua; después hay que dejarla secar.", None),
        new("acid-binding", BookFeatureCategory.Binding, "Encuadernación antiácido", 500, 1, 0, 0, 45, 30, 15, true, "+1 a las salvaciones contra ácido.", None with { Acid = 1 }),
        new("fire-binding", BookFeatureCategory.Binding, "Encuadernación ignífuga", 100, 1, 0, 0, 60, 45, 30, true, "+1 a las salvaciones contra fuego.", None with { Fire = 1 }),
        new("metal-binding", BookFeatureCategory.Binding, "Encuadernación con refuerzo de metal", 45, 3, 1, 0.5m, 65, 55, 45, false, "+1 a las salvaciones contra golpes normales y aplastantes.", None with { Blows = 1 }),
        new(QuickRelease, BookFeatureCategory.Binding, "Encuadernación de hojas sueltas", 10000, 12, 2, 1, 40, 20, 3, true, "Cada página se saca sin dañar las demás. −2 a todas las salvaciones y el doble de grosor.", None with { All = -2 }),
        new("water-binding", BookFeatureCategory.Binding, "Encuadernación impermeable", 50, 1, 0, 0, 55, 35, 15, true, "Aguanta 1 minuto más bajo el agua.", None),
        new("acid-cover", BookFeatureCategory.Cover, "Cubierta antiácido", 2000, 3, 1, 0.5m, 45, 30, 15, true, "+3 a las salvaciones contra ácido.", None with { Acid = 3 }),
        new("fire-cover", BookFeatureCategory.Cover, "Cubierta ignífuga", 50, 2, 1, 0.5m, 65, 50, 35, true, "+3 a las salvaciones contra fuego.", None with { Fire = 3 }),
        new("metal-cover", BookFeatureCategory.Cover, "Cubierta con refuerzo de metal", 50, 4, 3, 1.5m, 70, 60, 50, true, "+3 a las salvaciones contra golpes normales y aplastantes.", None with { Blows = 3 }),
        new("silver-spine", BookFeatureCategory.Cover, "Lomo con iniciales de plata", 40, 4, 0, 0, 50, 35, 20, false, "+1 al Honor temporal cada vez que presumes de él.", None),
        new("gold-spine", BookFeatureCategory.Cover, "Lomo con iniciales de oro", 100, 6, 0, 0, 40, 25, 10, false, "+2 al Honor temporal cada vez que presumes de él.", None),
        new("water-cover", BookFeatureCategory.Cover, "Cubierta impermeable", 30, 2, 1, 0.5m, 60, 40, 20, true, "Aguanta 5 minutos bajo el agua.", None),
        new("leather-clasp", BookFeatureCategory.Security, "Cierre de cuero", 5, 0.5m, 0, 0, 95, 90, 80, true, "Al caerse, sigue cerrado si salva contra golpe normal.", None),
        new("metal-clasp", BookFeatureCategory.Security, "Cierre de metal", 20, 1, 0.5m, 0.5m, 90, 75, 60, true, "Al caerse, solo se abre con un 1 en 1d20.", None),
        new(Lock, BookFeatureCategory.Security, "Cierre con cerradura", 25, 2, 1, 1, 85, 75, 65, true, "Nunca se abre al caerse, y hay que abrir la cerradura para leerlo. Su precio va aparte (PHB 114).", None),
        new(Bag, BookFeatureCategory.Case, "Bolsa de cuero", 25, 2, 1, 0.5m, 90, 80, 70, true, "Baja en uno el modificador de carga.", None),
        new("leather-case", BookFeatureCategory.Case, "Funda de cuero", 10, 2, 0.5m, 0.25m, 80, 60, 40, true, "Una salvación más, como «cuero o libro».", None),
        new("wooden-case", BookFeatureCategory.Case, "Caja de madera", 50, 3, 3, 1.5m, 70, 50, 30, true, "Una salvación más, como «madera o cuerda gruesa».", None),
    ];
}
