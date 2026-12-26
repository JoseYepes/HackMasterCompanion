using HackMaster.Domain;
using HackMaster.Domain.Sync;
using HackMaster.Web.Account;

namespace HackMaster.Web;

/// <summary>
/// Libros de conjuros guardados en el dispositivo (F024). Como <see cref="PlayerCharacters"/>: se vuelve a
/// leer al abrir cada página y justo antes de escribir, y si lo guardado no se pudo leer no se escribe nada.
/// </summary>
public sealed class PlayerBooks(IndexedStore store, AccountSession? session = null)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private BooksFile _file = BooksFile.Empty;
    private string? _account;

    /// <summary>Motivo por el que no se pudieron leer los libros guardados; mientras exista no se guarda nada.</summary>
    public string? LoadError { get; private set; }

    /// <summary>Los libros, por nombre (sin importar acentos ni mayúsculas).</summary>
    public IReadOnlyList<SpellBook> Books =>
        [.. _file.Books
            .OrderBy(book => TextNormalizer.Normalize(book.Name), StringComparer.Ordinal)
            .ThenBy(book => book.CreatedAt)
            .ThenBy(book => book.Id, StringComparer.Ordinal)];

    public SpellBook? Find(string id) => _file.Books.FirstOrDefault(book => book.Id == id);

    /// <summary>Los libros asignados a una ficha.</summary>
    public IReadOnlyList<SpellBook> Of(string characterId) => [.. Books.Where(book => book.CharacterId == characterId)];

    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await ReadAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Guarda un libro según <paramref name="mode"/>. Devuelve el motivo si no se guarda.</summary>
    public async Task<string?> SaveAsync(SpellBook book, SaveMode mode = SaveMode.Upsert) =>
        book.Problems().FirstOrDefault() ?? await ChangeAsync(books =>
        {
            var exists = books.Any(other => other.Id == book.Id);
            return (mode, exists) switch
            {
                (SaveMode.Create, true) => (null, "Ya hay un libro con el mismo identificador en este dispositivo."),
                (SaveMode.Update, false) => (null, "Este libro se borró en otra pestaña o dispositivo."),
                _ => ([.. books.Where(other => other.Id != book.Id), book], null),
            };
        });

    /// <summary>Borra un libro. Devuelve el motivo si no se pudo.</summary>
    public Task<string?> DeleteAsync(string id) => ChangeAsync(books => ([.. books.Where(book => book.Id != id)], null));

    private async Task<string?> ChangeAsync(Func<IReadOnlyList<SpellBook>, (IReadOnlyList<SpellBook>? Changed, string? Problem)> change)
    {
        if (session is not null)
        {
            await session.DataGate.WaitAsync();
        }

        try
        {
            await _gate.WaitAsync();
            try
            {
                await ReadAsync();
                if (LoadError is not null)
                {
                    return $"No se guarda para no borrar los libros que no se pudieron leer ({LoadError}).";
                }

                var (changed, problem) = change(_file.Books);
                if (changed is null)
                {
                    return problem;
                }

                _file = _file with { Books = changed };
                await store.SetAsync(LocalDocs.BooksKey, StoredData.Write(_file));
                return null;
            }
            finally
            {
                _gate.Release();
            }
        }
        finally
        {
            session?.DataGate.Release();
        }
    }

    /// <summary>Lee lo guardado; si no hay nada, se conserva lo que hay en memoria, como en las fichas.</summary>
    private async Task ReadAsync()
    {
        if (session?.AccountId != _account)
        {
            // Otra cuenta, o sin sesión: lo que había en memoria era de la anterior (F006 FR-009).
            _account = session?.AccountId;
            _file = BooksFile.Empty;
        }

        var stored = await store.GetAsync(LocalDocs.BooksKey);
        if (stored.Failed)
        {
            LoadError = "el navegador no dejó leer los libros guardados";
            return;
        }

        if (stored.Value is null)
        {
            LoadError = null;
            return;
        }

        var read = StoredData.ReadBooks(stored.Value);
        _file = read.Value ?? _file;
        LoadError = read.Error;
    }
}
