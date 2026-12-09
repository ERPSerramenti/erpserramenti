using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione dei kit.
/// </summary>
public sealed class KitService
{
    private readonly IKitRepository repository;

    /// <summary>
    /// Costruttore del servizio kit.
    /// </summary>
    /// <param name="repository">Repository dei kit.</param>
    public KitService(IKitRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i kit ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i kit disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei kit.</returns>
    public Task<IReadOnlyList<Kit>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un kit per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del kit.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il kit, o null se non trovato.</returns>
    public Task<Kit?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Ottiene i kit per una lista di identificativi.
    /// </summary>
    /// <param name="ids">Identificativi dei kit.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Dictionary id-kit.</returns>
    public async Task<IReadOnlyDictionary<int, Kit>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct)
    {
        var idList = ids.Distinct().ToList();

        if (idList.Count == 0)
        {
            return new Dictionary<int, Kit>();
        }

        var kits = await repository.GetManyAsync(idList, ct);
        return kits.ToDictionary(k => k.Id);
    }

    /// <summary>
    /// Crea un nuovo kit.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il kit creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Kit> CreateAsync(string code, string name, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var kit = new Kit(normalizedCode, name);

        await repository.AddAsync(kit, ct);
        await repository.SaveChangesAsync(ct);

        return kit;
    }

    /// <summary>
    /// Aggiorna un kit esistente.
    /// </summary>
    /// <param name="id">Identificativo del kit.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il kit aggiornato.</returns>
    /// <exception cref="DomainException">Se il kit non esiste o il codice è duplicato.</exception>
    public async Task<Kit> UpdateAsync(int id, string code, string name, CancellationToken ct)
    {
        var kit = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Kit non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        kit.Update(normalizedCode, name);

        await repository.SaveChangesAsync(ct);

        return kit;
    }

    /// <summary>
    /// Carica, modifica e salva un kit tramite un'azione di modifica.
    /// </summary>
    /// <param name="id">Identificativo del kit.</param>
    /// <param name="edit">Azione di modifica.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il kit modificato.</returns>
    /// <exception cref="DomainException">Se il kit non esiste.</exception>
    public async Task<Kit> EditAsync(int id, Action<Kit> edit, CancellationToken ct)
    {
        var kit = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Kit non trovato.");

        edit(kit);

        await repository.SaveChangesAsync(ct);

        return kit;
    }

    /// <summary>
    /// Attiva o disattiva un kit.
    /// </summary>
    /// <param name="id">Identificativo del kit.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il kit non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var kit = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Kit non trovato.");

        if (active)
        {
            kit.Activate();
        }
        else
        {
            kit.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un kit. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del kit.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var kit = await repository.GetAsync(id, ct);

        if (kit is null)
        {
            return;
        }

        repository.Remove(kit);
        await repository.SaveChangesAsync(ct);
    }
}
