using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per gli tipi di apertura.
/// </summary>
public interface IOpeningTypeRepository
{
    /// <summary>Elenca i tipi di apertura ordinati per codice.</summary>
    Task<IReadOnlyList<OpeningType>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce il tipo di apertura con l'identificativo specificato, o null.</summary>
    Task<OpeningType?> GetAsync(int id, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo tipo di apertura.</summary>
    Task AddAsync(OpeningType openingType, CancellationToken ct);

    /// <summary>Rimuove un tipo di apertura.</summary>
    void Remove(OpeningType openingType);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
