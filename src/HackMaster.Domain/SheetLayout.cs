namespace HackMaster.Domain;

/// <summary>Cómo se escribe un campo de la ficha avanzada.</summary>
public enum SheetInput
{
    Short,
    Long,

    /// <summary>Casilla; marcada vale <see cref="SheetLayout.Checked"/>.</summary>
    Check,
}

/// <summary>Un campo, o una columna de una lista. El peso reparte la anchura al imprimir.</summary>
public sealed record SheetField(string Key, string Label, SheetInput Input = SheetInput.Short, int Weight = 1);

/// <summary>Una fila o una columna de una tabla fija.</summary>
public sealed record SheetAxis(string Key, string Label);

public abstract record SheetBlock(string? Title);

public sealed record SheetFields(string? Title, IReadOnlyList<SheetField> Fields) : SheetBlock(Title);

/// <summary>Tabla de filas y columnas fijas; cada casilla es el campo <c>tabla.fila.columna</c>.</summary>
public sealed record SheetGrid(string? Title, string Key, IReadOnlyList<SheetAxis> Rows, IReadOnlyList<SheetAxis> Columns) : SheetBlock(Title)
{
    public string CellKey(SheetAxis row, SheetAxis column) => $"{Key}.{row.Key}.{column.Key}";
}

/// <summary>Lista de filas que añade el jugador; las de muchas columnas se enseñan como tarjetas.</summary>
public sealed record SheetList(string? Title, string Key, string AddLabel, IReadOnlyList<SheetField> Columns, int BlankRows, bool Cards = false) : SheetBlock(Title);

/// <summary>Partes que no se guardan en <see cref="AdvancedSheet"/>: lo común con la ficha normal, los libros y los huecos para dibujar.</summary>
public enum SheetCommonPart
{
    Basics,
    Skills,
    Equipment,
    Notes,
    SpellBooks,
    Portrait,
    Plan,
}

public sealed record SheetCommon(string? Title, SheetCommonPart Part) : SheetBlock(Title);

public sealed record SheetSection(string Id, string Title, IReadOnlyList<SheetBlock> Blocks)
{
    /// <summary>Si hay algo escrito en el apartado. Los libros están fuera de la ficha, así que se dice si los tiene.</summary>
    public bool HasData(Character character, bool hasBooks = false) => Blocks.Any(block => SheetLayout.HasData(block, character, hasBooks));
}

/// <summary>
/// Apartados de la ficha avanzada (F020): los campos del libro de registro 3.0 (specs/024-ficha-avanzada/campos.md)
/// con orden y diseño propios. Las claves se guardan en las fichas: no se cambian aunque cambie el nombre visible.
/// Las siglas que el libro no explica se dejan como están en él.
/// </summary>
public static class SheetLayout
{
    /// <summary>Valor de una casilla marcada.</summary>
    public const string Checked = "x";

    /// <summary>Columna «Lo llevo encima» de las armas y del equipo (F032): solo pesa lo marcado.</summary>
    public const string Carried = "carried";

    /// <summary>Listas que se escriben en las dos fichas y cuyo peso se suma (F032).</summary>
    public static IReadOnlyList<string> WeightLists { get; } = ["weapons", "ranged", "gear"];

    /// <summary>Campo de la puntuación temporal de una característica (F032). Se escribe junto a ella, no en un apartado.</summary>
    public static string TemporaryKey(Ability ability) => $"current.{ability}";

    /// <summary>Campo de su porcentaje.</summary>
    public static string TemporaryFractionKey(Ability ability) => $"{TemporaryKey(ability)}.fraction";

    /// <summary>Fama, que en la hoja va junto al Dado de Honor.</summary>
    public const string Fame = "abilities.com.fame";

    /// <summary>
    /// Si el campo se escribe también en la ficha normal: las temporales, los valores de las características y la fama. Los
    /// «temporary.» son de una versión de pruebas y ya no se leen.
    /// </summary>
    public static bool IsBasicField(string key) =>
        key.StartsWith("current.", StringComparison.Ordinal) || key.StartsWith("temporary.", StringComparison.Ordinal) || key.StartsWith("abilities.", StringComparison.Ordinal);

    /// <summary>Los valores que salen de una característica, en el orden de la hoja (F032).</summary>
    public static IReadOnlyList<SheetField> ValuesOf(Ability ability) =>
        [.. Sections.Single(section => section.Id == "abilities").Blocks.OfType<SheetFields>().Single(block => block.Title!.Contains($"({ability})", StringComparison.Ordinal))
            .Fields.Where(field => field.Key != Fame)];

    private static readonly SheetAxis[] Sides = [new("right", "Derecha"), new("left", "Izquierda")];

    private static readonly SheetAxis[] CoinAxes =
        [new("PC", "PC (×1/100)"), new("PP", "PP (×1/10)"), new("PE", "PE (×1/2)"), new("PO", "PO (×1)"), new("PPD", "PPD (×2)"), new("PPt", "PPt (×5)")];

    public static IReadOnlyList<SheetSection> Sections { get; } =
    [
        new("main", "Principal",
        [
            new SheetCommon("Personaje", SheetCommonPart.Basics),
            new SheetFields("Más datos",
            [
                Text("identity.player", "Jugador", 2), Text("identity.titles", "Títulos", 2), Text("identity.sex", "Sexo"), Text("identity.age", "Edad"),
                Text("identity.height", "Altura"), Text("identity.weight", "Peso"), Text("identity.hair", "Pelo (¿calvicie masculina?)", 2), Text("identity.eyes", "Ojos"),
                Text("identity.deity", "Dios protector", 2), Text("identity.handedness", "Mano hábil"), Text("identity.companionOf", "Compadre o protegido de", 2),
            ]),
        ]),
        new("abilities", "Ajustes de características y Honor",
        [
            new SheetFields("Fuerza (FUE)",
            [
                Text("abilities.str.hit", "Ajuste a dar"), Text("abilities.str.damage", "Ajuste al daño"), Text("abilities.str.carried", "Peso transportado"),
                Text("abilities.str.max", "Peso máximo"), Text("abilities.str.doors", "Abrir puertas"), Text("abilities.str.bars", "DB/LV"),
            ]),
            new SheetFields("Destreza (DES)",
                [Text("abilities.dex.defense", "Ajuste defensivo"), Text("abilities.dex.reaction", "Ajuste de reacción"), Text("abilities.dex.missile", "Ajuste a distancia")]),
            new SheetFields("Constitución (CON)",
            [
                Text("abilities.con.hp", "Ajuste a los PG"), Text("abilities.con.shock", "Shock de sistema"), Text("abilities.con.resurrection", "Supervivencia a la resurrección"),
                Text("abilities.con.poison", "Salvar contra venenos"), Text("abilities.con.immunity", "Inmunidad a enfermedad/alcohol"), Text("abilities.con.healing", "Regeneración/curación"),
            ]),
            new SheetFields("Inteligencia (INT)",
            [
                Text("abilities.int.languages", "N.º máximo de idiomas"), Text("abilities.int.spellLevel", "Nivel máximo de conjuros"), Text("abilities.int.learning", "Capacidad de aprendizaje"),
                Text("abilities.int.spellsPerLevel", "N.º máximo de conjuros por nivel"), Text("abilities.int.illusions", "Inmunidad a ilusiones"), Text("abilities.int.failure", "% de fallo de conjuro"),
            ]),
            new SheetFields("Sabiduría (SAB)",
            [
                Text("abilities.wis.defense", "Ajuste de defensa mágica"), Text("abilities.wis.bonus", "Conjuros de bonificación"), Text("abilities.wis.failure", "Probabilidad de fallo de conjuro"),
                Text("abilities.wis.immunity", "Inmunidad a conjuros"), Text("abilities.wis.improvement", "Probabilidad de mejora"),
            ]),
            new SheetFields("Carisma (CAR)",
                [Text("abilities.cha.henchmen", "N.º máximo de allegados"), Text("abilities.cha.loyalty", "Base de lealtad"), Text("abilities.cha.reaction", "Ajuste de reacción")]),
            new SheetFields("Aspecto (ASP) y fama",
                [Text("abilities.com.effect", "Efecto en otros"), Text("abilities.com.fame", "Fama: (HON × nivel)/10 + premios especiales", 2)]),
            new SheetFields("Honor",
            [
                Text("honor.temporary", "Honor temporal"), Text("honor.check", "Modificador al chequeo de Honor"), Text("honor.bonus", "Bonificación/penalización de Honor"),
                Text("honor.window", "Ventana de Honor"), Text("honor.penaltyWindow", "Ventana de penalización de Honor"),
            ]),
        ]),
        new("movement", "Movimiento y experiencia",
        [
            new SheetFields(null, [Text("movement.base", "Tasa base"), Text("movement.unencumbered", "Sin estorbo"), Text("movement.jog", "Trote (×2)")]),
            new SheetGrid("Estorbo", "movement",
                [new("light", "Ligero"), new("moderate", "Moderado"), new("heavy", "Pesado"), new("severe", "Severo")],
                [new("weight", "Peso"), new("rate", "Movimiento")]),
            new SheetFields("Experiencia", [Text("experience.points", "Experiencia", 2), Text("experience.bonus", "Bonificación (%)"), Text("experience.next", "Para el siguiente nivel")]),
        ]),
        new("saves", "Tiradas de salvación",
        [
            new SheetGrid(null, "saves",
                [
                    new("paralyzation", "Paralización, veneno, muerte mágica"), new("rod", "Cetro, bastón, vara o varita"),
                    new("petrification", "Petrificación, HackFrenesí, HackAnsia, polimorfización"), new("breath", "Arma de aliento"), new("apology", "Disculpas"), new("spell", "Conjuro"),
                ],
                [new("modifier", "Modificador"), new("target", "Salvar")]),
        ]),
        new("defense", "Defensa y puntos de golpe",
        [
            new SheetFields("Clase de armadura", [Text("armor.ac", "CA")]),
            new SheetList("CA ajustada", "adjustedAc", "Añadir CA ajustada",
                [Column("when", "Situación (sin escudo, sin DES…)", 3), Column("ac", "CA"), Column("otherAc", "Otra CA"), Column("versus", "Contra", 3)], 4),
            new SheetFields("Armadura llevada",
                [Text("armor.body", "Cuerpo", 2), Text("armor.helmet", "Yelmo", 2), Text("armor.shield", "Escudo", 2), Text("armor.other", "Otro", 2)]),
            new SheetFields("Primera fila de las tablas de abajo", [Text("armor.topAc", "CA de la armadura"), Text("shield.topBonus", "Bonificación del escudo")]),
            new SheetGrid("Puntos de golpe de la armadura, por CA", "armor.hp",
                [new("top", "La de arriba"), .. Enumerable.Range(1, 9).Select(ac => new SheetAxis($"{ac}", $"CA {ac}"))],
                [new("state", "Estado actual"), new("damage", "Daño sufrido")]),
            new SheetGrid("Puntos de golpe del escudo, por bonificación", "shield.hp",
                [new("top", "La de arriba"), new("4", "+4"), new("3", "+3"), new("2", "+2"), new("1", "+1")],
                [new("state", "Estado actual"), new("damage", "Daño sufrido")]),
            new SheetFields("Puntos de golpe",
            [
                Text("hp.current", "PG actuales"), Text("hp.dice", "DG"), Text("hp.conAdjustment", "Ajuste de CON"), Text("hp.subdual", "Daño contundente"),
                Text("hp.threshold", "UdD (PG/2)"), Text("hp.fatigueFactor", "Factor de fatiga (CON/2)"), Text("hp.fatigueCheck", "Chequeo de fatiga ((CON+SAB)/2)"),
            ]),
            new SheetFields("Penalizaciones y condiciones temporales",
            [
                Check("hp.held", "Paralizado/retenido"), Check("hp.poisoned", "Envenenado"), Check("hp.prone", "Derribado"), Long("hp.conditions", "Otras"),
            ]),
        ]),
        new("combat", "Combate",
        [
            new SheetList("Armas", "weapons", "Añadir arma", [.. WeaponColumns("# At./asalto"), Column("special", "Especial", 3)], 6, Cards: true),
            new SheetList("Armas a distancia", "ranged", "Añadir arma a distancia",
                [.. WeaponColumns("CdT"), Column("range", "Alcance (C/M/L)", 2), Column("ammo", "Munición"), Column("special", "Especial", 3)], 4, Cards: true),
            new SheetList("Artes marciales", "martialArts", "Añadir estilo",
                [Column("style", "Estilo", 2), Column("attacks", "# At"), Column("damage", "Daño/At"), Column("ac", "CA"), Column("moves", "Maniobras especiales", 3)], 3),
        ]),
        new("thief", "Habilidades de ladrón",
        [
            new SheetGrid(null, "thief",
                [
                    new("base", "Base"), new("race", "Aj. raza"), new("dex", "Aj. DES"), new("armor", "Aj. armadura"), new("other1", "Otro aj."), new("other2", "Otro aj. (2)"),
                    new("total", "Total"),
                ],
                [.. new[] { "VB", "AC", "ET", "RT", "MS", "ES", "DR", "TP", "LL" }.Select(skill => new SheetAxis(skill, skill))]),
        ]),
        new("talents", "Habilidades, talentos e idiomas",
        [
            new SheetCommon("Habilidades", SheetCommonPart.Skills),
            new SheetFields("Talentos y rasgos",
            [
                Long("talents.talents", "Talentos, aptitudes raciales y otras"), Long("talents.languages", "Idiomas"), Long("talents.quirks", "Rasgos y defectos"),
                Long("talents.proficiencies", "Competencias"),
            ]),
        ]),
        new("supplies", "Suministros y luz",
        [
            new SheetFields("Nombres de los suministros", [Text("supplies.names.rations1", "Raciones (1)"), Text("supplies.names.rations2", "Raciones (2)"), Text("supplies.names.other", "Otro suministro")]),
            new SheetGrid("Suministros", "supplies",
                [new("water", "Agua"), new("rations1", "Raciones (1)"), new("rations2", "Raciones (2)"), new("other", "Otro suministro")],
                [new("weeks", "Semanas"), new("days", "Días")]),
            new SheetFields("Fuentes de luz (cantidad)",
            [
                Text("light.candle", "Vela: radio 5 pies, 10 min./pulgada"), Text("light.bullseye", "Linterna sorda: cono 60 pies, 2 h/pinta"),
                Text("light.hooded", "Linterna con capucha: radio 30 pies, 2 h/pinta"), Text("light.magicWeapon", "Arma mágica que da luz: radio 5 pies, a voluntad"),
                Text("light.continualLight", "Conjuro Luz continua: radio 60 pies, indefinida"), Text("light.light", "Conjuro Luz: radio 20 pies, variable"),
                Text("light.torches", "Antorchas: radio 15 pies, 1/2 hora"), Text("light.oil", "Frascos de aceite"),
            ]),
            new SheetList("Otras fuentes de luz", "otherLights", "Añadir fuente de luz",
                [Column("quantity", "Cantidad"), Column("name", "Fuente", 3), Column("range", "Alcance"), Column("duration", "Duración")], 2),
        ]),
        new("treasure", "Tesoro y deudas",
        [
            Coins("Tesoro que lleva", "carriedCoins", 5),
            Coins("Tesoro guardado (en mochilas, bolsas, etc.)", "storedCoins", 4),
            Coins("Tesoro escondido", "hiddenCoins", 4),
            new SheetGrid("Valor en PO", "coins.value", [new("carried", "Que lleva"), new("stored", "Guardado"), new("hidden", "Escondido")], CoinAxes),
            new SheetFields("Otras riquezas", [Long("treasure.gems", "Gemas"), Long("treasure.jewelry", "Joyas"), Long("treasure.art", "Arte"), Long("treasure.other", "Otros")]),
            new SheetList("Deudas y obligaciones", "debts", "Añadir deuda", [Column("nature", "Naturaleza", 4), Column("amount", "Cantidad"), Column("due", "Vence")], 4),
        ]),
        new("items", "Objetos mágicos y guardados",
        [
            new SheetList("Objetos mágicos", "magicItems", "Añadir objeto mágico", [Column("name", "Objeto mágico", 3), Column("aura", "Aura (fuerza/tipo)", 2), Column("effects", "Efectos y notas", 4)], 12),
            new SheetList("Objetos guardados", "storedItems", "Añadir objeto guardado", [Column("item", "Objeto", 3), Column("place", "Ubicación", 2)], 10),
        ]),
        new("gear", "Equipo",
        [
            new SheetCommon("Equipo", SheetCommonPart.Equipment),
            new SheetList("Equipo llevado o guardado", "gear", "Añadir equipo", [Column("item", "Objeto", 4), Column("place", "Localización", 2), Column("weight", "Peso (lb)"), CarriedColumn], 20),
            new SheetList("Auditorías de carga", "loadAudits", "Añadir auditoría", [Column("date", "Fecha"), Column("master", "Firma del Máster", 2), Column("number", "N.º HMGMA")], 2),
        ]),
        new("placement", "Colocación de armadura, armas y objetos",
        [
            new SheetFields("Este mapa vale para",
                [Check("placement.for.dungeon", "Mazmorra"), Check("placement.for.city", "Ciudad"), Check("placement.for.wilderness", "Tierras salvajes"), Text("placement.for.other", "Otro sitio")]),
            new SheetList("Piedras ioun", "iounStones", "Añadir piedra", [Column("shape", "Forma"), Column("color", "Color"), Column("effects", "Efectos", 3)], 4),
            new SheetGrid("Manos y antebrazos", "placement.hands",
                [
                    new("held", "Arma, escudo u objeto llevado"), new("glove", "Guante/guantelete"), new("thumb", "Pulgar"), new("index", "Índice"), new("middle", "Corazón"),
                    new("ring", "Anular"), new("little", "Meñique"), new("bracer", "Brazal"), new("bracelet", "Pulsera"), new("innerWeapon", "Arma pequeña (interior)"),
                    new("outerWeapon", "Arma pequeña (exterior)"), new("forearmBack", "Antebrazo, dorso"), new("forearmInner", "Antebrazo, interior"), new("wristBack", "Muñeca, dorso"),
                    new("wristInner", "Muñeca, interior"), new("handBack", "Mano, dorso"), new("palm", "Palma"), new("fingers", "Dedos"),
                ],
                Sides),
            new SheetGrid("Brazos", "placement.arms",
                [
                    new("sleeve", "Manga"), new("elbowPiece", "Codo (pieza)"), new("innerWeapon", "Arma pequeña (interior)"), new("outerWeapon", "Arma pequeña (exterior)"),
                    new("shoulderSide", "Hombro, lateral"), new("shoulderTop", "Hombro, superior"), new("upperOuter", "Brazo, exterior alto"), new("upperInner", "Brazo, interior alto"),
                    new("elbow", "Codo"), new("innerJoint", "Articulación interior"),
                ],
                Sides),
            new SheetFields("Cabeza y cuello",
            [
                Text("placement.head.headgear", "Tocado"), Text("placement.head.earring", "Pendiente"), Text("placement.head.piercings", "Otros piercings"),
                Text("placement.head.napeLow", "Cabeza, nuca baja"), Text("placement.head.faceLow", "Cara, centro, baja"), Text("placement.head.napeHigh", "Cabeza, nuca alta"),
                Text("placement.head.faceHigh", "Cara, centro, alta"), Text("placement.head.crown", "Cabeza, coronilla"),
                Text("placement.neck.guard", "Protección de cuello"), Text("placement.neck.amulet", "Amuleto/medallón"), Text("placement.neck.brooch", "Broche"),
                Text("placement.neck.front", "Cuello, frente"), Text("placement.neck.nape", "Cuello, nuca"), Text("placement.neck.side", "Cuello, lateral"),
            ]),
            new SheetGrid("Cabeza, a los lados", "placement.headSides",
                [new("head", "Cabeza, lateral"), new("faceLow", "Cara, lateral, baja"), new("faceHigh", "Cara, lateral, alta")], Sides),
            new SheetFields("Pecho y espalda",
            [
                Text("placement.chest.plate", "Peto"), Text("placement.chest.cloak", "Capa"), Text("placement.chest.shirt", "Camisa"), Text("placement.chest.tunic", "Túnica"),
                Text("placement.chest.chest", "Pecho"),
            ]),
            new SheetGrid("Pecho y espalda, a los lados", "placement.chestSides",
                [
                    new("frontWeapon", "Arma pequeña (frontal)"), new("sideWeapon", "Arma pequeña (lateral)"), new("backWeapon", "Arma grande (trasera)"), new("flankHigh", "Costado, alto"),
                    new("backHigh", "Espalda, alta"), new("backMid", "Espalda, media alta"), new("armpit", "Axila"),
                ],
                Sides),
            new SheetFields("Torso inferior",
            [
                Text("placement.waist.skirt", "Armadura/faldón"), Text("placement.waist.belt", "Cinturón"), Text("placement.waist.groin", "Ingle (varón)"),
                Text("placement.waist.abdomenLow", "Abdomen, bajo"), Text("placement.waist.abdomenHigh", "Abdomen, alto"), Text("placement.waist.kidneys", "Riñones"),
                Text("placement.waist.backLow", "Espalda, baja"),
            ]),
            new SheetGrid("Torso inferior, a los lados", "placement.waistSides",
                [
                    new("weapon", "Arma"), new("frontWeapon", "Arma pequeña (frontal)"), new("backWeapon", "Arma pequeña (trasera)"), new("hip", "Cadera"), new("buttock", "Nalga"),
                    new("flankLow", "Costado, bajo"),
                ],
                Sides),
            new SheetGrid("Piernas", "placement.legs",
                [
                    new("trousers", "Pantalones"), new("innerWeapon", "Arma pequeña (interior)"), new("outerWeapon", "Arma pequeña (exterior)"), new("knee", "Rodilla"),
                    new("kneeBack", "Rodilla, corva"), new("ham", "Corva"),
                ],
                Sides),
            new SheetGrid("Botas y pies", "placement.feet",
                [
                    new("boot", "Bota"), new("anklet", "Tobillera"), new("sock", "Calcetín/zapatilla"), new("innerWeapon", "Arma pequeña (interior)"), new("outerWeapon", "Arma pequeña (exterior)"),
                    new("instep", "Pie, empeine"), new("heel", "Talón"), new("toes", "Dedos del pie"), new("arch", "Pie, arco"), new("calf", "Pantorrilla"), new("ankleInner", "Tobillo, interior"),
                    new("ankleOuter", "Tobillo, exterior"), new("shin1", "Espinilla"), new("shin2", "Espinilla (2)"),
                ],
                Sides),
        ]),
        new("notes", "Notas, enemigos y objetivos",
        [
            new SheetCommon("Retrato", SheetCommonPart.Portrait),
            new SheetCommon("Notas", SheetCommonPart.Notes),
            new SheetFields(null, [Long("notes.enemies", "Enemigos"), Long("notes.clues", "Pistas"), Long("notes.goals", "Objetivos"), Long("notes.list", "La Lista")]),
        ]),
        new("family", "Familia, clan y trasfondo",
        [
            new SheetFields("Familia",
            [
                Text("family.birth", "Circunstancias del nacimiento", 2), Text("family.birthDate", "Fecha de nacimiento"), Text("family.legitimate", "¿Legítimo? (S/N)"),
                Text("family.siblings", "N.º de hermanos"), Text("family.birthOrder", "Orden de nacimiento"), Text("family.mother", "Madre", 2), Text("family.fatherName", "Padre", 2),
                Text("family.homeland", "Tierra natal", 2), Text("family.socialClass", "Clase social (familia)"), Text("family.honor", "Honor familiar"), Long("family.siblingNotes", "Notas de hermanos"),
            ]),
            new SheetFields("Clan",
            [
                Text("family.clan.name", "Nombre del clan", 2), Text("family.clan.seat", "Sede del clan", 2), Text("family.clan.power", "Base de poder"), Text("family.clan.alignment", "Alineamiento"),
                Text("family.clan.honor", "Honor del clan"), Text("family.clan.socialClass", "Clase social del clan"), Long("family.feuds", "Rencillas hereditarias"),
                Long("family.enemies", "Enemigos hereditarios"), Long("family.allies", "Aliados hereditarios"), Long("family.ancestors", "Antepasados notables"), Long("family.notes", "Notas"),
            ]),
            new SheetFields("Herencia",
            [
                Text("family.father.weapon", "Arma del padre", 2), Text("family.father.helmet", "Yelmo/escudo del padre", 2), Text("family.father.armor", "Armadura del padre", 2),
                Text("family.father.item", "Objeto variado", 2),
            ]),
            new SheetList("Escrituras", "deeds", "Añadir escritura",
                [Column("name", "Negocio familiar u otra", 2), Column("place", "Ubicación", 2), Column("kind", "Tipo de propiedad", 2), Column("notes", "Notas", 3)], 4),
            new SheetFields(null, [Long("family.background", "Trasfondo, educación y entrenamiento base")]),
        ]),
        new("levels", "Registro de niveles",
        [
            new SheetFields("Dado de cada tirada", [.. LevelRolls.Select(roll => Text($"levels.dice.{roll.Key}", $"d ({roll.Label})"))]),
            new SheetList("Subidas de nivel", "levels", "Añadir nivel",
                [Column("from", "De niv."), Column("to", "A niv."), .. LevelRolls.Select(roll => Column(roll.Key, roll.Label)), Column("benefits", "Beneficios de nivel", 5)], 14),
        ]),
        new("tally", "Recuento",
        [
            new SheetList("Encuentros", "kills", "Añadir encuentro", [Column("encounter", "Encuentro", 4), Column("count", "Muertes")], 20),
            new SheetList("PG curados", "healed", "Añadir curación", [Column("hp", "PG"), Column("who", "A quién", 4)], 6),
            new SheetFields("Récords",
            [
                Text("tally.couponsBy", "Cupones usados por el jugador", 2), Text("tally.couponsAgainst", "Cupones usados al jugador", 2), Text("tally.bestHit", "Más daño causado de un solo golpe"),
                Text("tally.bestSpell", "Más daño causado con un conjuro"), Text("tally.worstHit", "Más daño sufrido en un ataque"), Text("tally.worstSurvived", "Más daño sufrido en un ataque (sobrevivido)"),
                Text("tally.mortalBlows", "N.º de golpes mortales"), Text("tally.bestSession", "Más PX en una sola sesión"), Text("tally.raised", "N.º de veces resucitado/alzado"),
                Text("tally.bestPlayer", "N.º de premios al mejor jugador"), Text("tally.honorLoss", "Mayor pérdida de Honor"), Text("tally.honorAward", "Mayor premio de Honor"),
                Text("tally.gutbuster", "Control de Revientaentrañas", 2),
            ]),
            new SheetFields("Críticos",
            [
                Text("tally.critsMelee", "N.º de críticos causados (c. a c.)"), Text("tally.critsMeleeSeverity", "Nivel de severidad (c. a c.)", 2),
                Text("tally.critsRanged", "N.º de críticos causados (a distancia)"), Text("tally.critsRangedSeverity", "Nivel de severidad (a distancia)", 2),
                Text("tally.critsTaken", "N.º de críticos recibidos"), Text("tally.critsTakenSeverity", "Nivel de severidad (recibidos)", 2),
            ]),
        ]),
        new("books", "Libros de conjuros", [new SheetCommon(null, SheetCommonPart.SpellBooks)]),
        new("spells", "Conjuros por día y memorizados",
        [
            new SheetGrid("Mago: conjuros al día", "spells.mage", SpellLevels(9), [new("perDay", "Al día"), new("stolen", "Robados")]),
            SpellList("Conjuros de mago (nivel 0 = trucos)", "mageSpells", 20),
            new SheetGrid("Clérigo: conjuros al día", "spells.cleric", SpellLevels(7), [new("perDay", "Al día")]),
            SpellList("Conjuros de clérigo", "clericSpells", 20),
            new SheetGrid("Druida: conjuros al día", "spells.druid", SpellLevels(7), [new("perDay", "Al día")]),
            SpellList("Conjuros de druida", "druidSpells", 20),
        ]),
        new("animals", "Animales",
        [
            new SheetList(null, "animals", "Añadir animal",
                [
                    Column("type", "Tipo", 2), Column("name", "Nombre", 2), Column("ac", "CA"), Column("hit", "Ajuste a dar"), Column("attacks", "# At"), Column("damage", "Daño/efectos", 2),
                    Column("crit", "Crít. NSB"), Column("dice", "DG/niv."), Column("maxHp", "PG máx."), Column("hp", "PG actuales"), Column("description", "Descripción (color, marcas únicas)", 4, SheetInput.Long),
                    Column("skills", "Habilidades/aptitudes", 4, SheetInput.Long), Column("load", "Carga a mov. base (lbs.)"), Column("move", "Mov. base"), Column("load23", "Carga a 2/3 (lbs.)"),
                    Column("move23", "Mov. 2/3"), Column("load13", "Carga a 1/3 (lbs.)"), Column("move13", "Mov. 1/3"), Column("currentLoad", "Carga actual (lbs.)"),
                    Column("barding", "Tipo de barda", 2), Column("bardingAc", "CA de barda y daño sufrido", 2),
                ],
                2, Cards: true),
        ]),
        new("stronghold", "Fortaleza o castillo",
        [
            new SheetFields(null,
            [
                Text("stronghold.place", "Ubicación", 4), Long("stronghold.description", "Descripción (breve)"), Long("stronghold.lords", "Señores"), Long("stronghold.vassals", "Vasallos"),
                Long("stronghold.towns", "Ciudades, pueblos y aldeas"), Long("stronghold.manor", "Mansión o casa principal"), Long("stronghold.defenses", "Defensas y magia de la mansión"),
            ]),
            new SheetCommon("Plano de la mansión y sus defensas", SheetCommonPart.Plan),
        ]),
        new("henchmen", "Allegados",
        [
            new SheetList(null, "henchmen", "Añadir allegado",
                [
                    Column("name", "Nombre", 3), Column("race", "Raza"), Column("class", "Clase", 2), Column("sex", "Sexo"), Column("level", "Nivel"), Column("alignment", "Alineamiento", 2),
                    Column("ac", "CA"), Column("attacks", "# At"), Column("damage", "Daño vs. D/P/M/G/E/Gt", 2),
                    .. new[] { "FUE", "DES", "CON", "INT", "SAB", "CAR", "ASP", "HON" }.Select(ability => Column(ability, ability)), Column("honorDie", "Dado de Honor"),
                    Column("move", "Mov."), Column("threshold", "UdD"), Column("fatigue", "FF"), Column("maxHp", "PG máx."), Column("hp", "PG actuales"),
                    Column("saveParalyzation", "Salv. parál./veneno/muerte"), Column("saveRod", "Salv. cetro, bastón, vara o varita"), Column("savePetrification", "Salv. petrificación, HackFrenesí, HackAnsia, polimorfización", 2),
                    Column("saveBreath", "Salv. arma de aliento"), Column("saveApology", "Salv. disculpas"), Column("saveSpell", "Salv. conjuro"),
                    Column("quirks", "Rasgos/defectos", 4, SheetInput.Long), Column("ts", "TS", 4, SheetInput.Long), Column("notes", "Notas", 4, SheetInput.Long),
                ],
                2, Cards: true),
        ]),
        new("followers", "Seguidores",
        [
            new SheetList(null, "followers", "Añadir comandante o unidad",
                [
                    Column("kind", "Comandante, unidad o élite", 2), Column("name", "Nombre", 3), Column("ac", "CA"), Column("race", "Raza"), Column("class", "Clase/tipo", 2), Column("level", "Nivel"),
                    Column("attacks", "# At"), Column("damage", "Daño", 2), Column("crit", "NSB crít."), Column("cost", "Coste"), Column("count", "N.º en la unidad"),
                    Column("skills", "Habilidades/aptitudes", 4, SheetInput.Long), Column("armor", "Tipo de armadura", 2), Column("shield", "Tipo de escudo", 2), Column("weapons", "Armas", 2),
                    Column("armorDamage", "Armadura: CA y daño sufrido", 2), Column("shieldDamage", "Escudo: bonificación y daño sufrido", 2), Column("hp", "PG"),
                    Column("members", "PG y CA de cada miembro (élite)", 4, SheetInput.Long), Column("discipline", "Notas disciplinarias", 4, SheetInput.Long), Column("notes", "Notas", 4, SheetInput.Long),
                ],
                2, Cards: true),
        ]),
        // F026; MJ 142-143. No es del libro de registro: en él son dos páginas sin apartados.
        new("will", "Última voluntad y testamento",
        [
            new SheetList("Herederos", "heirs", "Añadir heredero", [Column("name", "Heredero", 2), Column("receives", "Qué recibe", 4), Column("notes", "Notas", 2)], 6),
            new SheetFields(null,
            [
                Text("will.date", "Fecha"), Text("will.lawyer", "Abogado", 2), Text("will.sworn", "Quién ha jurado cumplirlo", 4), Long("will.funeral", "Funeral y entierro"),
                Long("will.other", "Otras voluntades"),
            ]),
        ]),
    ];

    public static IReadOnlyList<SheetList> Lists { get; } = [.. Sections.SelectMany(section => section.Blocks).OfType<SheetList>()];

    /// <summary>Todos los campos sueltos, con las casillas de las tablas.</summary>
    public static IReadOnlyList<string> FieldKeys { get; } = [.. Sections.SelectMany(section => section.Blocks).SelectMany(Keys)];

    private static SheetAxis[] LevelRolls =>
        [new("FUE", "FUE"), new("DES", "DES"), new("CON", "CON"), new("INT", "INT"), new("SAB", "SAB"), new("CAR", "CAR"), new("ASP", "ASP"), new("HP", "PG")];

    /// <summary>Si hay algo escrito en el bloque.</summary>
    public static bool HasData(SheetBlock block, Character character, bool hasBooks = false) => block switch
    {
        SheetCommon { Part: SheetCommonPart.Basics } => true,
        SheetCommon { Part: SheetCommonPart.Skills } => character.Skills.Count > 0,
        SheetCommon { Part: SheetCommonPart.Equipment } => Written(character.Equipment),
        SheetCommon { Part: SheetCommonPart.Notes } => Written(character.Notes),
        SheetCommon { Part: SheetCommonPart.SpellBooks } => hasBooks,
        _ => character.Advanced is { } sheet && HasData(block, sheet),
    };

    /// <summary>Si hay algo escrito en el bloque, sin contar lo común con la ficha normal.</summary>
    public static bool HasData(SheetBlock block, AdvancedSheet sheet) => block is SheetList list
        ? sheet.Rows(list.Key).Any(row => row.Any(cell => cell.Key != Carried && Written(cell.Value)))
        : Keys(block).Any(key => Written(sheet.Get(key)));

    private static IEnumerable<string> Keys(SheetBlock block) => block switch
    {
        SheetFields fields => fields.Fields.Select(field => field.Key),
        SheetGrid grid => grid.Rows.SelectMany(row => grid.Columns.Select(column => grid.CellKey(row, column))),
        _ => [],
    };

    private static bool Written(string? text) => !string.IsNullOrWhiteSpace(text);

    internal static SheetField Text(string key, string label, int weight = 1) => new(key, label, SheetInput.Short, weight);

    internal static SheetField Long(string key, string label) => new(key, label, SheetInput.Long, 4);

    private static SheetField Check(string key, string label) => new(key, label, SheetInput.Check);

    internal static SheetField Column(string key, string label, int weight = 1, SheetInput input = SheetInput.Short) => new(key, label, input, weight);

    private static IEnumerable<SheetField> WeaponColumns(string attacks) =>
    [
        Column("name", "Arma", 3), new("proficient", "¿Competente?", SheetInput.Check), Column("attacks", attacks), Column("speed", "Velocidad"), Column("initiative", "Mod. iniciativa"),
        Column("hit", "Ajuste a dar"), Column("damageBonus", "Ajuste al daño"), Column("damage", "Daño vs. D/P/M/G/E/Gt", 3), Column("crit", "Crít. NSB"), Column("type", "Tipo"), Column("weight", "Peso (lb)"),
        Column("place", "Localización", 2), CarriedColumn,
    ];

    private static SheetField CarriedColumn => new(Carried, "Lo llevo encima", SheetInput.Check);

    private static SheetList Coins(string title, string key, int blankRows) =>
        new(title, key, "Añadir monedas", [.. CoinAxes.Select(coin => Column(coin.Key, coin.Key)), Column("place", "Ubicación", 3)], blankRows);

    private static SheetAxis[] SpellLevels(int max) => [.. Enumerable.Range(1, max).Select(level => new SheetAxis($"{level}", $"Nivel {level}"))];

    private static SheetList SpellList(string title, string key, int blankRows) =>
        new(title, key, "Añadir conjuro", [Column("level", "Nivel"), Column("name", "Conjuro", 5), Column("memorized", "Memorizados")], blankRows);
}
