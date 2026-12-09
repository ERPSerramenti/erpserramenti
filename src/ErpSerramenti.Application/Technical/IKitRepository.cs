using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per i kit.
/// </summary>
public interface IKitRepository
{
    /// <summary>Elenca i kit ordinati per codice.</summary>
    Task<IReadOnlyList<Kit>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce il kit con l'identificativo specificato, o null.</summary>
    Task<Kit?> GetAsync(int id, CancellationToken ct);

    /// <summary>Restituisce i kit con gli identificativi specificati, con i figli.</summary>
    Task<IReadOnlyList<Kit>> GetManyAsync(IReadOnlyCollection<int> ids, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo kit.</summary>
    Task AddAsync(Kit kit, CancellationToken ct);

    /// <summary>Rimuove un kit.</summary>
    void Remove(Kit kit);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
