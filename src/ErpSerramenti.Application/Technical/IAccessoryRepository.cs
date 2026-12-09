using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per gli accessori.
/// </summary>
public interface IAccessoryRepository
{
    /// <summary>Elenca gli accessori ordinati per codice.</summary>
    Task<IReadOnlyList<Accessory>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce l'accessorio con l'identificativo specificato, o null.</summary>
    Task<Accessory?> GetAsync(int id, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo accessorio.</summary>
    Task AddAsync(Accessory accessory, CancellationToken ct);

    /// <summary>Rimuove un accessorio.</summary>
    void Remove(Accessory accessory);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
