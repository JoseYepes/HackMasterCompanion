using System.Text.Json.Nodes;
using HackMaster.Domain.Sync;

namespace HackMaster.Domain.Tests.Sync;

public class LocalDocsTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 24, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = T0.AddHours(1);

    private static Character Pj(string id, string name, DateTimeOffset? updated = null) =>
        new() { Id = id, Name = name, CreatedAt = T0, UpdatedAt = updated ?? T0 };

    private static PlayerSuite Suite(string slug, string name) =>
        new() { Slug = slug, Name = name, CreatedAt = T0, UpdatedAt = T0.AddMinutes(3) };

    private static string Characters(params Character[] characters) =>
        StoredData.Write(new CharactersFile(StoredData.CharactersVersion, characters));

    private static string Suites(params PlayerSuite[] suites) =>
        StoredData.Write(new PlayerSuitesFile(StoredData.SuitesVersion, suites));

    [Fact]
    public void Characters_Split_One_Doc_Each_With_Their_Date__F006_ResearchR4()
    {
        var docs = LocalDocs.Split(LocalDocs.CharactersKey, Characters(Pj("c1", "Ana"), Pj("c2", "Bo", T0.AddDays(1))), Now)!;

        Assert.Equal(["character:c1", "character:c2"], docs.Select(d => d.Id));
        Assert.All(docs, d => Assert.Equal(StoredData.CharactersVersion, d.SchemaVersion));
        Assert.Equal(T0.AddDays(1), docs[1].UpdatedAt);
        Assert.Equal("Bo", docs[1].Label);
    }

    [Fact]
    public void Suites_Split_By_Slug__F006_ResearchR4()
    {
        var doc = Assert.Single(LocalDocs.Split(LocalDocs.SuitesKey, Suites(Suite("mi-conjunto", "Mi conjunto")), Now)!);

        Assert.Equal("suite:mi-conjunto", doc.Id);
        Assert.Equal(T0.AddMinutes(3), doc.UpdatedAt);
        Assert.Equal("Mi conjunto", doc.Label);
    }

    [Fact]
    public void Rolls_And_Theme_Are_One_Doc_Each__F006_FR004()
    {
        var rolls = StoredData.Write(RollHistoryFile.Empty);
        var theme = """{"schemaVersion":1,"mode":"dark"}""";

        var rollDoc = Assert.Single(LocalDocs.Split(LocalDocs.RollsKey, rolls, Now)!);
        var themeDoc = Assert.Single(LocalDocs.Split(LocalDocs.ThemeKey, theme, Now)!);

        Assert.Equal("rolls:main", rollDoc.Id);
        Assert.Equal(Now, rollDoc.UpdatedAt);
        Assert.Equal("theme:main", themeDoc.Id);
        Assert.Equal(theme, themeDoc.Payload);
    }

    [Fact]
    public void Nothing_Saved_Splits_To_No_Docs_And_Unreadable_To_Null__F006_Edge_Unreadable()
    {
        Assert.Empty(LocalDocs.Split(LocalDocs.CharactersKey, null, Now)!);
        Assert.Null(LocalDocs.Split(LocalDocs.CharactersKey, "basura", Now));
        Assert.Null(LocalDocs.Split(LocalDocs.ThemeKey, """{"schemaVersion":1,"mode":"rosa"}""", Now));
        Assert.Null(LocalDocs.Split("hackmaster.otra", "{}", Now));
    }

    [Fact]
    public void Changes_Give_New_Edited_And_Deleted_Items__F006_FR005()
    {
        var before = Characters(Pj("c1", "Ana"), Pj("c2", "Bo"), Pj("c3", "Cid"));
        var after = Characters(Pj("c1", "Ana"), Pj("c2", "Bo el Bravo"), Pj("c4", "Dax"));

        var changes = LocalDocs.Changes(LocalDocs.CharactersKey, before, after, Now);

        Assert.Equal(["character:c2", "character:c4", "character:c3"], changes.Select(d => d.Id));
        Assert.All(changes, d => Assert.Equal(Now, d.UpdatedAt));
        Assert.True(changes[2].Deleted);
        Assert.Null(changes[2].Payload);
    }

    [Fact]
    public void Unreadable_Files_Give_No_Changes__F006_Edge_Unreadable()
    {
        Assert.Empty(LocalDocs.Changes(LocalDocs.CharactersKey, Characters(Pj("c1", "Ana")), "basura", Now));
    }

    [Fact]
    public void Apply_Adds_Replaces_And_Removes_Characters__F006_FR006()
    {
        var local = Characters(Pj("c1", "Ana"), Pj("c2", "Bo"));
        var incoming = LocalDocs.Split(LocalDocs.CharactersKey, Characters(Pj("c2", "Bo el Bravo"), Pj("c3", "Cid")), Now)!
            .Append(new SyncDoc("character:c1", SyncKinds.Character, StoredData.CharactersVersion, Now, true, null));

        var result = StoredData.ReadCharacters(LocalDocs.Apply(LocalDocs.CharactersKey, local, incoming));

        Assert.Equal(["Bo el Bravo", "Cid"], result.Value!.Characters.Select(c => c.Name));
    }

    [Fact]
    public void Apply_Migrates_Older_Character_Payloads__F006_Edge_SchemaVersion()
    {
        var v1 = JsonNode.Parse(StoredData.Write(new CharactersFile(1, [Pj("c1", "Antigua")])))!["characters"]![0]!.ToJsonString();
        var doc = new SyncDoc("character:c1", SyncKinds.Character, 1, Now, false, v1);

        var result = StoredData.ReadCharacters(LocalDocs.Apply(LocalDocs.CharactersKey, null, [doc]));

        Assert.Null(result.Error);
        Assert.Equal("Antigua", Assert.Single(result.Value!.Characters).Name);
    }

    [Fact]
    public void Apply_Skips_Unreadable_Payloads_Without_Losing_The_Rest__F006_Edge_Unreadable()
    {
        var local = Suites(Suite("a", "A"));
        var bad = new SyncDoc("suite:b", SyncKinds.Suite, 1, Now, false, "basura");

        var result = StoredData.ReadSuites(LocalDocs.Apply(LocalDocs.SuitesKey, local, [bad]));

        Assert.Equal(["A"], result.Value!.Suites.Select(s => s.Name));
    }

    [Fact]
    public void Apply_Replaces_Whole_Rolls_And_Theme__F006_FR006()
    {
        var rolls = StoredData.Write(RollHistoryFile.Empty with { Penetrating = true });
        var rollDoc = Assert.Single(LocalDocs.Split(LocalDocs.RollsKey, rolls, Now)!);
        var themeDoc = new SyncDoc("theme:main", SyncKinds.Theme, 1, Now, false, """{"schemaVersion":1,"mode":"dark"}""");

        Assert.True(StoredData.ReadRolls(LocalDocs.Apply(LocalDocs.RollsKey, null, [rollDoc])).Value!.Penetrating);
        Assert.Equal(themeDoc.Payload, LocalDocs.Apply(LocalDocs.ThemeKey, null, [themeDoc]));
    }

    [Fact]
    public void Apply_Ignores_Docs_Of_Other_Kinds__F006_DataModel()
    {
        var local = Characters(Pj("c1", "Ana"));
        var theme = new SyncDoc("theme:main", SyncKinds.Theme, 1, Now, false, "{}");

        Assert.Equal(local, LocalDocs.Apply(LocalDocs.CharactersKey, local, [theme]));
    }

    [Fact]
    public void Kind_Maps_To_Its_Key__F006_DataModel()
    {
        Assert.Equal(LocalDocs.CharactersKey, LocalDocs.KeyForKind(SyncKinds.Character));
        Assert.Equal(LocalDocs.ThemeKey, LocalDocs.KeyForKind(SyncKinds.Theme));
        Assert.Null(LocalDocs.KeyForKind("otro"));
    }

    // F011: no perder los conjuntos por culpa de una aplicación sin actualizar (FR-005).
    private static readonly CharacterSkill Suited = new("acrobata", "Acróbata", 40)
    {
        Suite = new(ElementKind.Suite, true, [Ability.DES], "d6", 6, ["Todas"], [new(ElementKind.Skill, "saltar", "Saltar")]),
    };

    private static readonly CharacterSkill Jump = new("saltar", "Saltar", 30);

    [Fact]
    public void A_Doc_Of_Format_4_Takes_The_Suites_Of_The_Newer_And_Nothing_Else__F011_FR005()
    {
        var old = PjDoc(Pj("c1", "Vieja") with { Skills = [Jump] }, 4, "e1");

        var kept = LocalDocs.KeepAdvanced(old, PjDoc(Pj("c1", "Nueva") with { Skills = [Suited, new("nadar", "Nadar")], Advanced = Advanced }, 5, "e2"));

        var character = LocalDocs.ReadCharacter(kept)!;
        Assert.Equal((5, "e1", "Vieja"), (kept.SchemaVersion, kept.ETag, character.Name));
        Assert.Equal([Jump, Suited], character.Skills);
        Assert.Null(character.Advanced);
        var emptied = PjDoc(Pj("c1", "Sin conjuntos"), 5);
        Assert.Same(emptied, LocalDocs.KeepAdvanced(emptied, PjDoc(Pj("c1", "Nueva") with { Skills = [Suited] }, 5)));
    }

    [Fact]
    public void A_Sheet_With_Suites_Is_Never_Sent_As_An_Older_Format__F011_FR005()
    {
        var marked = LocalDocs.UnawareOfNewer(PjDoc(Pj("c1", "Nueva", T0) with { Skills = [Suited] }, 5), advancedRead: false);
        Assert.Equal((3, 5), (marked.SchemaVersion, LocalDocs.ToSend(marked).SchemaVersion));

        var kept = LocalDocs.KeepAdvanced(marked, PjDoc(Pj("c1", "Vieja") with { Advanced = Advanced }, 4, "e2"));
        Assert.Equal((5, Advanced), (kept.SchemaVersion, LocalDocs.ReadCharacter(kept)!.Advanced));

        var plain = PjDoc(Pj("c1", "Sin conjuntos"), 4);
        Assert.Same(plain, LocalDocs.ToSend(plain));
    }

    [Fact]
    public void Restoring_Keeps_The_Newest_Data_With_The_Suites__F011_FR005()
    {
        var cloud = PjDoc(Pj("c1", "Nube", T0.AddMinutes(5)) with { Skills = [Suited] }, 5, "e2");

        var local = LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Después", T0.AddMinutes(9)) with { Skills = [Jump] }), restoreSharing: false)!;

        Assert.Equal([Jump, Suited], LocalDocs.ReadCharacter(local)!.Skills);
    }

    [Fact]
    public void A_Change_Made_Before_Reading_The_Cloud_Does_Not_Claim_To_Know_The_Suites__F011_FR005()
    {
        var plain = PjDoc(Pj("c1", "Ana"), 5);
        var advanced = PjDoc(Pj("c1", "Ana") with { Advanced = Advanced }, 5);
        var suited = PjDoc(Pj("c1", "Ana") with { Skills = [Suited], Advanced = Advanced }, 5);

        Assert.Equal(3, LocalDocs.UnawareOfNewer(plain, advancedRead: false).SchemaVersion);
        Assert.Equal(4, LocalDocs.UnawareOfNewer(plain, advancedRead: true).SchemaVersion);
        Assert.Equal(4, LocalDocs.UnawareOfNewer(advanced, advancedRead: false).SchemaVersion);
        Assert.Same(suited, LocalDocs.UnawareOfNewer(suited, advancedRead: false));
    }

    // F020: no perder los apartados avanzados por culpa de una aplicación sin actualizar (FR-009).
    private static readonly AdvancedSheet Advanced = AdvancedSheetTests.Sample();

    private static SyncDoc PjDoc(Character character, int version, string? etag = null) =>
        LocalDocs.Split(LocalDocs.CharactersKey, Characters(character), Now)!.Single() with { SchemaVersion = version, ETag = etag };

    [Fact]
    public void A_Doc_Of_An_Older_Format_Takes_The_Advanced_Sheet_Of_The_Newer__F020_FR009()
    {
        var old = PjDoc(Pj("c1", "Vieja"), 3, "e1");

        var kept = LocalDocs.KeepAdvanced(old, PjDoc(Pj("c1", "Nueva") with { Advanced = Advanced }, 4, "e2"));

        Assert.Equal((4, "e1", old.UpdatedAt), (kept.SchemaVersion, kept.ETag, kept.UpdatedAt));
        Assert.Equal(("Vieja", Advanced), (LocalDocs.ReadCharacter(kept)!.Name, LocalDocs.ReadCharacter(kept)!.Advanced));
    }

    [Fact]
    public void A_Doc_Of_The_Current_Format_Keeps_Its_Own_Advanced_Sheet__F020_FR009()
    {
        var emptied = PjDoc(Pj("c1", "Vaciada"), 4);
        var old = PjDoc(Pj("c1", "Vieja"), 3);
        var deleted = old with { Deleted = true, Payload = null };
        var cloud = PjDoc(Pj("c1", "Nueva") with { Advanced = Advanced }, 4);

        Assert.Same(emptied, LocalDocs.KeepAdvanced(emptied, cloud));
        Assert.Same(deleted, LocalDocs.KeepAdvanced(deleted, cloud));
        Assert.Same(old, LocalDocs.KeepAdvanced(old, old));
        Assert.Same(old, LocalDocs.KeepAdvanced(old, cloud with { Deleted = true, Payload = null }));
    }

    [Fact]
    public void Restoring_Keeps_The_Newest_Data_With_The_Advanced_Sheet__F020_FR009()
    {
        var cloud = PjDoc(Pj("c1", "Nube", T0.AddMinutes(5)) with { Advanced = Advanced, SharedWithMaster = true }, 4, "e2");

        Assert.Equal(cloud, LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Antes")), restoreSharing: false));
        var local = LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Después", T0.AddMinutes(9))), restoreSharing: true)!;
        Assert.Equal((T0.AddMinutes(9), "e2"), (local.UpdatedAt, local.ETag));
        var character = LocalDocs.ReadCharacter(local)!;
        Assert.Equal(("Después", Advanced, true), (character.Name, character.Advanced, character.SharedWithMaster));
        Assert.False(LocalDocs.ReadCharacter(LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Después", T0.AddMinutes(9))), restoreSharing: false)!)!.SharedWithMaster);
    }

    /// <summary>Un arma escrita en la ficha normal no quiere decir que este dispositivo haya leído la avanzada (F032, FR-010).</summary>
    [Fact]
    public void Only_Weapons_Or_Temporaries_Do_Not_Hide_The_Advanced_Sheet_Of_The_Cloud__F032_FR010()
    {
        IReadOnlyDictionary<string, string> bow = new Dictionary<string, string> { ["name"] = "Arco", ["carried"] = "x" };
        var basic = AdvancedSheet.Empty.With("current.FUE", "2").With("abilities.str.damage", "+5").With("abilities.com.fame", "3").With("temporary.CAR", "1").WithRows("weapons", [bow]);
        var expected = Advanced.With("current.FUE", "2").With("abilities.str.damage", "+5").With("abilities.com.fame", "3").With("temporary.CAR", "1").WithRows("weapons", [bow, .. Advanced.Rows("weapons")]);
        var cloud = PjDoc(Pj("c1", "Nube") with { Advanced = Advanced }, 4, "e2");

        var sent = LocalDocs.UnawareOfNewer(PjDoc(Pj("c1", "Ana") with { Advanced = basic }, 4), advancedRead: false);
        Assert.Equal(3, sent.SchemaVersion);
        Assert.Equal(expected, LocalDocs.ReadCharacter(LocalDocs.KeepAdvanced(sent, cloud))!.Advanced);

        var restored = LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Ana", T0.AddMinutes(9)) with { Advanced = basic }), restoreSharing: false)!;
        Assert.Equal(expected, LocalDocs.ReadCharacter(restored)!.Advanced);
    }

    [Fact]
    public void Nothing_To_Restore_When_Both_Are_The_Same_Or_Cannot_Be_Read__F020_FR009()
    {
        var cloud = PjDoc(Pj("c1", "Nube") with { Advanced = Advanced }, 4);

        Assert.Null(LocalDocs.RestoreAdvanced(PjDoc(Pj("c1", "Nube"), 4), Characters(Pj("c1", "Nube")), restoreSharing: false));
        Assert.Null(LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Nube") with { Advanced = Advanced }), restoreSharing: false));
        Assert.Null(LocalDocs.RestoreAdvanced(cloud, "basura", restoreSharing: false));
    }

    [Fact]
    public void The_Newest_Of_Two_Different_Sheets_Is_Restored_Even_Without_Advanced_Data__F020_FR009()
    {
        var cloud = PjDoc(Pj("c1", "Nube"), 4);
        var own = Advanced.With("a.b", "c");

        Assert.Same(cloud, LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Antes", T0.AddMinutes(-9))), restoreSharing: false));
        Assert.Equal("Después", LocalDocs.ReadCharacter(LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Después", T0.AddMinutes(9))), restoreSharing: false)!)!.Name);
        Assert.Equal(own, LocalDocs.ReadCharacter(LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c1", "Después", T0.AddMinutes(9)) with { Advanced = own }), restoreSharing: false)!)!.Advanced);
        Assert.Same(cloud, LocalDocs.RestoreAdvanced(cloud, Characters(Pj("c2", "Otra")), restoreSharing: false));
    }

    [Fact]
    public void Without_Having_Read_The_Cloud_A_Sheet_Is_Sent_As_The_Older_Format__F020_FR009()
    {
        var plain = PjDoc(Pj("c1", "Ana"), 4);
        var advanced = PjDoc(Pj("c1", "Ana") with { Advanced = Advanced }, 4);
        var theme = new SyncDoc("theme:main", SyncKinds.Theme, 1, Now, false, "{}");

        Assert.Equal(plain with { SchemaVersion = 3 }, LocalDocs.UnawareOfNewer(plain, advancedRead: false));
        Assert.Same(advanced, LocalDocs.UnawareOfNewer(advanced, advancedRead: false));
        Assert.Same(theme, LocalDocs.UnawareOfNewer(theme, advancedRead: false));
    }
}
