using HackMaster.Domain;
using HackMaster.Domain.Sync;

namespace HackMaster.Domain.Tests.Sync;

/// <summary>Guardado y documentos de los libros de conjuros (F024, FR-009).</summary>
public class BookDocsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private static SpellBook Book(string id, string name) => new()
    {
        Id = id,
        Name = name,
        Kind = BookKind.Travel,
        Pages = 24,
        CharacterId = "c1",
        Spells = [new("agrandar", "Agrandar", 1, 3), new("luz", "Luz", 1)],
        Making = BookMaking.Basic(BookKind.Travel) with { Features = ["leather-clasp"], LockCost = 3 },
        CreatedAt = At,
        UpdatedAt = At,
    };

    private static string File(params SpellBook[] books) => StoredData.Write(BooksFile.Empty with { Books = books });

    [Fact]
    public void Books_Are_Written_And_Read_Back__FR009()
    {
        var json = File(Book("b1", "Viaje"));

        var read = StoredData.ReadBooks(json);

        Assert.Null(read.Error);
        Assert.Equal(json, StoredData.Write(read.Value!));
        Assert.Equal((BookKind.Travel, 3), (read.Value!.Books[0].Kind, read.Value.Books[0].Spells[0].Pages));
        Assert.Contains("leather-clasp", read.Value.Books[0].Making!.Features);
        Assert.Empty(StoredData.ReadBooks(null).Value!.Books);
    }

    [Theory]
    [InlineData("basura")]
    [InlineData("""{"books":[]}""")]
    [InlineData("""{"schemaVersion":99,"books":[]}""")]
    [InlineData("""{"schemaVersion":1}""")]
    [InlineData("""{"schemaVersion":1,"books":[null]}""")]
    [InlineData("""{"schemaVersion":1,"books":[{"id":"b","name":"x","spells":null,"createdAt":"2026-12-26T12:00:00Z","updatedAt":"2026-12-26T12:00:00Z"}]}""")]
    [InlineData("""{"schemaVersion":1,"books":[{"id":"b","name":"x","making":{"features":null},"createdAt":"2026-12-26T12:00:00Z","updatedAt":"2026-12-26T12:00:00Z"}]}""")]
    public void Unreadable_Books_Give_A_Reason_Instead_Of_Being_Lost__FR009(string json) =>
        Assert.NotNull(StoredData.ReadBooks(json).Error);

    [Fact]
    public void Each_Book_Is_A_Document_And_A_Removed_One_Leaves_A_Mark__FR009()
    {
        Assert.Contains(LocalDocs.BooksKey, LocalDocs.SyncedKeys);
        Assert.Equal((SyncKinds.Book, LocalDocs.BooksKey), (LocalDocs.KindForKey(LocalDocs.BooksKey), LocalDocs.KeyForKind(SyncKinds.Book)));

        var changes = LocalDocs.Changes(LocalDocs.BooksKey, File(Book("b1", "Viaje"), Book("b2", "Casa")), File(Book("b1", "Viaje nuevo")), At.AddHours(1));

        Assert.Equal([("book:b1", false, "Viaje nuevo"), ("book:b2", true, "b2")], changes.Select(c => (c.Id, c.Deleted, c.Label)));
    }

    [Fact]
    public void Cloud_Books_Are_Applied_Without_Touching_The_Others__FR009()
    {
        var incoming = LocalDocs.Split(LocalDocs.BooksKey, File(Book("b2", "Casa")), At)!.Single();
        var deleted = new SyncDoc("book:b3", SyncKinds.Book, StoredData.BooksVersion, At, true, null);
        var broken = new SyncDoc("book:b4", SyncKinds.Book, StoredData.BooksVersion, At, false, "basura");

        var result = LocalDocs.Apply(LocalDocs.BooksKey, File(Book("b1", "Viaje"), Book("b3", "Viejo")), [incoming, deleted, broken]);

        Assert.Equal(["Viaje", "Casa"], StoredData.ReadBooks(result).Value!.Books.Select(b => b.Name));
        Assert.Equal("basura", LocalDocs.Apply(LocalDocs.BooksKey, "basura", [incoming]));
    }
}
