namespace HackMaster.Domain.Sync;

/// <summary>
/// Resultado de un conflicto: el documento que se queda y el aviso para el jugador. Suele hacer falta o
/// subirlo o guardarlo en el dispositivo; las dos cosas, si se ha completado con lo avanzado del otro (F020).
/// </summary>
public sealed record ConflictResult(SyncDoc Winner, bool LocalWins, string Warning, bool Completed = false)
{
    public bool Upload => LocalWins || Completed;

    public bool Apply => !LocalWins || Completed;
}

/// <summary>Resultado de aplicar lo que trae la nube: lo que hay que guardar en el dispositivo, el nuevo estado y los avisos.</summary>
public sealed record IncomingResult(IReadOnlyList<SyncDoc> Apply, SyncState State, IReadOnlyList<string> Warnings);

/// <summary>
/// Reglas de fusión entre el dispositivo y la nube (data-model.md de F006, FR-006 y FR-007): por
/// documento, se queda el cambio más reciente y, si empatan, el de la nube.
/// </summary>
public static class SyncMerge
{
    /// <summary>Resuelve un conflicto entre un cambio del dispositivo y la versión de la nube.</summary>
    public static ConflictResult Resolve(SyncDoc local, SyncDoc remote)
    {
        var localWins = local.UpdatedAt > remote.UpdatedAt;
        var newest = localWins ? local with { ETag = remote.ETag } : remote;
        var loser = localWins ? remote : local;
        var winner = LocalDocs.KeepAdvanced(newest, loser);
        var label = winner.Deleted ? loser.Label : winner.Label;
        return new(winner, localWins, $"Se ha quedado la versión más reciente de «{label}».", Completed: winner != newest);
    }

    /// <summary>Aplica los documentos que trae la nube al estado del dispositivo.</summary>
    public static IncomingResult ApplyIncoming(IEnumerable<SyncDoc> incoming, SyncState state)
    {
        var apply = new List<SyncDoc>();
        var warnings = new List<string>();

        foreach (var remote in incoming)
        {
            var current = SyncKinds.CurrentVersion(remote.Kind);
            if (current is null || remote.SchemaVersion > current)
            {
                warnings.Add($"No se ha podido leer «{remote.Label}»: es de una versión más nueva de la aplicación.");
                continue;
            }

            var pending = state.Pending.FirstOrDefault(p => p.Id == remote.Id);
            if (pending is null)
            {
                apply.Add(remote);
                state = remote.ETag is null ? state : state.WithKnown(remote.Id, remote.ETag);
                continue;
            }

            if (pending.ETag is not null && pending.ETag == remote.ETag)
            {
                // El cambio pendiente se basa en esta misma versión: no hay conflicto. Solo se completa si lo
                // apuntó una versión sin ficha avanzada (F020).
                var completed = LocalDocs.KeepAdvanced(pending, remote);
                if (completed != pending)
                {
                    state = state.Replacing(completed);
                    apply.Add(completed);
                }

                continue;
            }

            var conflict = Resolve(pending, remote);
            warnings.Add(conflict.Warning);
            state = remote.ETag is null ? state : state.WithKnown(remote.Id, remote.ETag);
            state = conflict.Upload ? state.Replacing(conflict.Winner) : state.WithoutPending(remote.Id);
            if (conflict.Apply)
            {
                apply.Add(conflict.Winner);
            }
        }

        return new(apply, state, warnings);
    }
}
