using HackMaster.Domain;
using HackMaster.Web.Account;

namespace HackMaster.Web;

/// <summary>
/// El personaje a medio crear de este dispositivo (F010, FR-009): uno por cuenta, y sin sincronizar. Antes de
/// escribir se mira que siga siendo el que se leyó: otra pestaña puede haberlo cambiado, terminado o descartado.
/// </summary>
public sealed class PendingCreation(IndexedStore store, AccountSession? session = null)
{
    private const string ChangedElsewhere = "Este personaje se cambió, se terminó o se descartó en otra pestaña. Recarga la página para seguir con lo último.";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _account;

    /// <summary>Lo guardado, o nulo si no hay ninguno a medias.</summary>
    public CharacterCreation? Current { get; private set; }

    /// <summary>Motivo por el que no se pudo leer; mientras exista no se guarda nada, salvo al descartarlo.</summary>
    public string? LoadError { get; private set; }

    public Task LoadAsync() => LockedAsync<object?>(async () =>
    {
        (Current, LoadError) = await ReadAsync();
        return null;
    });

    /// <summary>Guarda lo decidido hasta ahora. Devuelve el motivo si no se guarda.</summary>
    public Task<string?> SaveAsync(CharacterCreation creation) => LockedAsync(async () =>
    {
        var known = Current;
        var (stored, error) = await ReadAsync();
        if (error is not null)
        {
            LoadError = error;
            return $"No se guarda para no borrar lo que no se pudo leer ({error}).";
        }

        if (stored?.Id != known?.Id || stored?.UpdatedAt != known?.UpdatedAt)
        {
            return ChangedElsewhere;
        }

        await store.SetAsync(PendingCreationFile.StorageKey, StoredData.Write(PendingCreationFile.Empty with { Creation = creation }));
        Current = creation;
        return null;
    });

    /// <summary>
    /// Borra el personaje a medias, también si no se podía leer. Devuelve el motivo si no se borra: lo guardado ya
    /// no es lo que el jugador tiene delante.
    /// </summary>
    public Task<string?> DiscardAsync() => LockedAsync(async () =>
    {
        var (known, wasUnreadable) = (Current, LoadError is not null);
        var (stored, error) = await ReadAsync();
        if (wasUnreadable != error is not null || (!wasUnreadable && (stored?.Id != known?.Id || stored?.UpdatedAt != known?.UpdatedAt)))
        {
            return ChangedElsewhere;
        }

        await store.SetAsync(PendingCreationFile.StorageKey, StoredData.Write(PendingCreationFile.Empty));
        Current = null;
        LoadError = null;
        return null;
    });

    private async Task<T> LockedAsync<T>(Func<Task<T>> action)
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
                return await action();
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

    /// <summary>Lee lo guardado. Si no hay nada, vale lo que haya en memoria de la misma cuenta, como en las fichas.</summary>
    private async Task<(CharacterCreation? Creation, string? Error)> ReadAsync()
    {
        var known = session?.AccountId == _account ? Current : null;
        _account = session?.AccountId;
        var text = await store.GetAsync(PendingCreationFile.StorageKey);
        if (text.Failed)
        {
            return (known, "el navegador no dejó leer lo guardado");
        }

        if (text.Value is null)
        {
            return (known, null);
        }

        var read = StoredData.ReadCreation(text.Value);
        return read.Error is null ? (read.Value!.Creation, null) : (known, read.Error);
    }
}
