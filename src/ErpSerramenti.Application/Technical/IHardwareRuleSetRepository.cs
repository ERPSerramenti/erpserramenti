using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per i set di regole hardware.
/// </summary>
public interface IHardwareRuleSetRepository
{
    /// <summary>Elenca i set di regole hardware ordinati per codice.</summary>
    Task<IReadOnlyList<HardwareRuleSet>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce il set di regole hardware con l'identificativo specificato, o null.</summary>
    Task<HardwareRuleSet?> GetAsync(int id, CancellationToken ct);

    /// <summary>Restituisce i set di regole per un tipo di apertura, con le regole.</summary>
    Task<IReadOnlyList<HardwareRuleSet>> ListForOpeningTypeAsync(int openingTypeId, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo set di regole hardware.</summary>
    Task AddAsync(HardwareRuleSet ruleSet, CancellationToken ct);

    /// <summary>Rimuove un set di regole hardware.</summary>
    void Remove(HardwareRuleSet ruleSet);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
