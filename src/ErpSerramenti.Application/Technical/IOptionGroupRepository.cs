using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Repository per i gruppi di opzioni.
/// </summary>
public interface IOptionGroupRepository
{
    /// <summary>Elenca i gruppi di opzioni ordinati per codice.</summary>
    Task<IReadOnlyList<OptionGroup>> ListAsync(bool includeInactive, CancellationToken ct);

    /// <summary>Restituisce il gruppo di opzioni con l'identificativo specificato, o null.</summary>
    Task<OptionGroup?> GetAsync(int id, CancellationToken ct);

    /// <summary>Verifica se il codice esiste, escludendo eventualmente un id.</summary>
    Task<bool> CodeExistsAsync(string code, int? excludeId, CancellationToken ct);

    /// <summary>Aggiunge un nuovo gruppo di opzioni.</summary>
    Task AddAsync(OptionGroup optionGroup, CancellationToken ct);

    /// <summary>Rimuove un gruppo di opzioni.</summary>
    void Remove(OptionGroup optionGroup);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
