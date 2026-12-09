using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio applicativo per la gestione dei listini di vendita.
/// </summary>
public sealed class PriceListService
{
    private readonly IPriceListRepository repository;

    /// <summary>
    /// Costruttore del servizio listini.
    /// </summary>
    /// <param name="repository">Repository dei listini.</param>
    public PriceListService(IPriceListRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i listini ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i listini disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei listini.</returns>
    public Task<IReadOnlyList<PriceList>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un listino per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del listino.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il listino, o null se non trovato.</returns>
    public Task<PriceList?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo listino.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="validFrom">Data di validità.</param>
    /// <param name="notes">Note opzionali.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il listino creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<PriceList> CreateAsync(string code, string name, DateOnly validFrom, string? notes, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.ExistsCodeAsync(normalizedCode, null, ct))
        {
            throw new DomainException("Esiste già un listino con questo codice.");
        }

        var priceList = new PriceList(normalizedCode, name, validFrom);

        if (!string.IsNullOrWhiteSpace(notes))
        {
            priceList.Update(normalizedCode, name, validFrom, notes);
        }

        await repository.AddAsync(priceList, ct);
        await repository.SaveChangesAsync(ct);

        return priceList;
    }

    /// <summary>
    /// Aggiorna un listino esistente.
    /// </summary>
    /// <param name="id">Identificativo del listino.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="validFrom">Data di validità.</param>
    /// <param name="notes">Note opzionali.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il listino aggiornato.</returns>
    /// <exception cref="DomainException">Se il listino non esiste o il codice è duplicato.</exception>
    public async Task<PriceList> UpdateAsync(int id, string code, string name, DateOnly validFrom, string? notes, CancellationToken ct)
    {
        var priceList = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Listino non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.ExistsCodeAsync(normalizedCode, id, ct))
        {
            throw new DomainException("Esiste già un listino con questo codice.");
        }

        priceList.Update(normalizedCode, name, validFrom, notes);

        await repository.SaveChangesAsync(ct);

        return priceList;
    }

    /// <summary>
    /// Carica, modifica e salva un listino tramite un'azione di modifica.
    /// </summary>
    /// <param name="id">Identificativo del listino.</param>
    /// <param name="edit">Azione di modifica.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il listino modificato.</returns>
    /// <exception cref="DomainException">Se il listino non esiste.</exception>
    public async Task<PriceList> EditAsync(int id, Action<PriceList> edit, CancellationToken ct)
    {
        var priceList = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Listino non trovato.");

        edit(priceList);

        await repository.SaveChangesAsync(ct);

        return priceList;
    }

    /// <summary>
    /// Attiva o disattiva un listino.
    /// </summary>
    /// <param name="id">Identificativo del listino.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il listino non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var priceList = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Listino non trovato.");

        if (active)
        {
            priceList.Activate();
        }
        else
        {
            priceList.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un listino. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del listino.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var priceList = await repository.GetAsync(id, ct);

        if (priceList is null)
        {
            return;
        }

        repository.Remove(priceList);
        await repository.SaveChangesAsync(ct);
    }
}
