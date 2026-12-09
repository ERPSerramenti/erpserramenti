using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per le schede ferramenta.
/// </summary>
public interface IHardwareSheetRepository
{
    /// <summary>Elenca le schede ferramenta ordinate per codice, con gli articoli.</summary>
    Task<IReadOnlyList<HardwareSheet>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce la scheda ferramenta con l'identificativo specificato, con gli articoli, o null.</summary>
    Task<HardwareSheet?> GetAsync(int id, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge una nuova scheda ferramenta.</summary>
    Task AddAsync(HardwareSheet sheet, CancellationToken ct);

    /// <summary>Rimuove una scheda ferramenta.</summary>
    void Remove(HardwareSheet sheet);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
