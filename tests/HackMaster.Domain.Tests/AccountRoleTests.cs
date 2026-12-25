using System.Text.Json;
using HackMaster.Domain.Sync;

namespace HackMaster.Domain.Tests;

/// <summary>Roles de las cuentas y fichas compartidas con el máster (F015).</summary>
public class AccountRoleTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private static Character Pj(bool shared = false) =>
        new() { Id = "ficha-1", Name = "Grimbold", CreatedAt = At, UpdatedAt = At, SharedWithMaster = shared };

    [Theory]
    [InlineData("player", AccountRole.Player)]
    [InlineData("master", AccountRole.Master)]
    [InlineData("admin", AccountRole.Admin)]
    public void Each_Role_Has_Its_Own_Id__F015_FR001(string id, AccountRole role)
    {
        Assert.Equal(id, AccountRoles.Id(role));
        Assert.Equal(role, AccountRoles.Parse(id));
        Assert.False(string.IsNullOrWhiteSpace(AccountRoles.Name(role)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Master")]
    [InlineData("2")]
    [InlineData("otro")]
    public void Unknown_Role_Counts_As_Player__F015_FR004(string? id) => Assert.Equal(AccountRole.Player, AccountRoles.Parse(id));

    [Fact]
    public void Each_Role_Includes_The_Previous_One__F015_FR006() =>
        Assert.True(AccountRole.Player < AccountRole.Master && AccountRole.Master < AccountRole.Admin);

    [Fact]
    public void A_Sheet_That_Is_Not_Shared_Is_Stored_As_Before__F015_SC004() =>
        Assert.DoesNotContain("shared", JsonSerializer.Serialize(Pj(), GameDataJson.Options), StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void Sharing_Is_Stored_And_Is_A_Change_To_Upload__F015_FR013()
    {
        var before = StoredData.Write(CharactersFile.Empty with { Characters = [Pj()] });
        var after = StoredData.Write(CharactersFile.Empty with { Characters = [Pj(shared: true)] });

        var change = Assert.Single(LocalDocs.Changes(LocalDocs.CharactersKey, before, after, At));

        Assert.True(LocalDocs.IsSharedCharacter(change));
        Assert.True(LocalDocs.ReadCharacter(change)!.SharedWithMaster);
        Assert.False(Pj().HasSameData(Pj(shared: true)));
    }

    [Theory]
    [InlineData("""{"id":"a","sharedWithMaster":true}""", true)]
    [InlineData("""{"id":"a","sharedWithMaster":false}""", false)]
    [InlineData("""{"id":"a","sharedWithMaster":"true"}""", false)]
    [InlineData("""{"id":"a"}""", false)]
    [InlineData("""["sharedWithMaster"]""", false)]
    [InlineData("no es json", false)]
    [InlineData(null, false)]
    public void Only_A_Clear_Mark_Shares_A_Sheet__F015_FR013(string? payload, bool shared) =>
        Assert.Equal(shared, LocalDocs.IsSharedCharacter(new SyncDoc("character:a", SyncKinds.Character, 3, At, false, payload)));

    [Fact]
    public void Deleted_Sheets_And_Other_Documents_Are_Never_Shared__F015_FR006()
    {
        const string payload = """{"sharedWithMaster":true}""";

        Assert.False(LocalDocs.IsSharedCharacter(new SyncDoc("character:a", SyncKinds.Character, 3, At, true, payload)));
        Assert.False(LocalDocs.IsSharedCharacter(new SyncDoc("suite:a", SyncKinds.Suite, 1, At, false, payload)));
    }

    [Fact]
    public void A_Copy_Is_Not_Shared__F015_FR014() => Assert.False(Pj(shared: true).Duplicate("ficha-2", At).SharedWithMaster);

    [Fact]
    public void An_Unreadable_Shared_Sheet_Is_Null__F015_US4() =>
        Assert.Null(LocalDocs.ReadCharacter(new SyncDoc("character:a", SyncKinds.Character, 3, At, false, "no es json")));
}
