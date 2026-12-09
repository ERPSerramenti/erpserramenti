using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione dei set di regole hardware.
/// </summary>
public sealed class HardwareRuleSetService
{
    private readonly IHardwareRuleSetRepository repository;

    /// <summary>
    /// Costruttore del servizio set di regole hardware.
    /// </summary>
    /// <param name="repository">Repository dei set di regole hardware.</param>
    public HardwareRuleSetService(IHardwareRuleSetRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i set di regole hardware ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i set disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei set di regole hardware.</returns>
    public Task<IReadOnlyList<HardwareRuleSet>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un set di regole hardware per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del set di regole hardware.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il set di regole hardware, o null se non trovato.</returns>
    public Task<HardwareRuleSet?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Trova il set di regole hardware attivo per un tipo di apertura e sistema.
    /// Prima cerca un set con SystemId corrispondente, poi uno con SystemId null.
    /// </summary>
    /// <param name="openingTypeId">Identificativo del tipo di apertura.</param>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il set di regole trovato, o null.</returns>
    public async Task<HardwareRuleSet?> FindForAsync(int openingTypeId, int systemId, CancellationToken ct)
    {
        var ruleSets = await repository.ListForOpeningTypeAsync(openingTypeId, ct);

        var activeSets = ruleSets.Where(rs => rs.IsActive).ToList();

        var withSystem = activeSets.FirstOrDefault(rs => rs.SystemId == systemId);
        if (withSystem is not null)
        {
            return withSystem;
        }

        return activeSets.FirstOrDefault(rs => rs.SystemId is null);
    }

    /// <summary>
    /// Crea un nuovo set di regole hardware.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="openingTypeId">Identificativo del tipo di apertura.</param>
    /// <param name="systemId">Identificativo del sistema (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il set di regole hardware creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<HardwareRuleSet> CreateAsync(string code, string name, int openingTypeId, int? systemId, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var ruleSet = new HardwareRuleSet(normalizedCode, name, openingTypeId, systemId);

        await repository.AddAsync(ruleSet, ct);
        await repository.SaveChangesAsync(ct);

        return ruleSet;
    }

    /// <summary>
    /// Aggiorna un set di regole hardware esistente.
    /// </summary>
    /// <param name="id">Identificativo del set di regole hardware.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="openingTypeId">Identificativo del tipo di apertura.</param>
    /// <param name="systemId">Identificativo del sistema (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il set di regole hardware aggiornato.</returns>
    /// <exception cref="DomainException">Se il set non esiste o il codice è duplicato.</exception>
    public async Task<HardwareRuleSet> UpdateAsync(int id, string code, string name, int openingTypeId, int? systemId, CancellationToken ct)
    {
        var ruleSet = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Set di regole hardware non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        ruleSet.Update(normalizedCode, name, openingTypeId, systemId);

        await repository.SaveChangesAsync(ct);

        return ruleSet;
    }

    /// <summary>
    /// Carica, modifica e salva un set di regole hardware tramite un'azione di modifica.
    /// </summary>
    /// <param name="id">Identificativo del set di regole hardware.</param>
    /// <param name="edit">Azione di modifica.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il set di regole hardware modificato.</returns>
    /// <exception cref="DomainException">Se il set non esiste.</exception>
    public async Task<HardwareRuleSet> EditAsync(int id, Action<HardwareRuleSet> edit, CancellationToken ct)
    {
        var ruleSet = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Set di regole hardware non trovato.");

        edit(ruleSet);

        await repository.SaveChangesAsync(ct);

        return ruleSet;
    }

    /// <summary>
    /// Attiva o disattiva un set di regole hardware.
    /// </summary>
    /// <param name="id">Identificativo del set di regole hardware.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il set non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var ruleSet = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Set di regole hardware non trovato.");

        if (active)
        {
            ruleSet.Activate();
        }
        else
        {
            ruleSet.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un set di regole hardware. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del set di regole hardware.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var ruleSet = await repository.GetAsync(id, ct);

        if (ruleSet is null)
        {
            return;
        }

        repository.Remove(ruleSet);
        await repository.SaveChangesAsync(ct);
    }
}
