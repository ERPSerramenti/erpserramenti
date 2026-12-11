using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione degli accessori.
/// </summary>
public sealed class AccessoryService
{
    private readonly IAccessoryRepository repository;

    /// <summary>
    /// Costruttore del servizio accessori.
    /// </summary>
    /// <param name="repository">Repository degli accessori.</param>
    public AccessoryService(IAccessoryRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca gli accessori ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche gli accessori disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista degli accessori.</returns>
    public Task<IReadOnlyList<Accessory>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un accessorio per identificativo.
    /// </summary>
    /// <param name="id">Identificativo dell'accessorio.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'accessorio, o null se non trovato.</returns>
    public Task<Accessory?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo accessorio.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <param name="mode">Modalità di quantità.</param>
    /// <param name="fixedQuantity">Quantità fissa.</param>
    /// <param name="articleId">Identificativo dell'articolo collegato (opzionale).</param>
    /// <param name="widthSource">Origine della larghezza.</param>
    /// <param name="widthValueMm">Valore larghezza in millimetri.</param>
    /// <param name="heightSource">Origine dell'altezza.</param>
    /// <param name="heightValueMm">Valore altezza in millimetri.</param>
    /// <param name="depthMm">Profondità in millimetri (opzionale).</param>
    /// <param name="costUnit">Modo di calcolo del prezzo: al metro lineare, al metro quadro o al pezzo.</param>
    /// <param name="costAmount">Costo per unità (€ al pezzo, al metro o al m², secondo la quantità).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'accessorio creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Accessory> CreateAsync(string code, string name, AccessoryCategory category, QuantityMode mode, decimal fixedQuantity, int? articleId, AccessoryDimensionSource widthSource, decimal widthValueMm, AccessoryDimensionSource heightSource, decimal heightValueMm, decimal? depthMm, CostUnit costUnit, decimal costAmount, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var accessory = new Accessory(normalizedCode, name, category);
        accessory.SetQuantity(mode, fixedQuantity);
        accessory.SetArticle(articleId);
        accessory.SetDimensions(widthSource, widthValueMm, heightSource, heightValueMm, depthMm);
        accessory.SetCost(costUnit, costAmount);

        await repository.AddAsync(accessory, ct);
        await repository.SaveChangesAsync(ct);

        return accessory;
    }

    /// <summary>
    /// Aggiorna un accessorio esistente.
    /// </summary>
    /// <param name="id">Identificativo dell'accessorio.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <param name="mode">Modalità di quantità.</param>
    /// <param name="fixedQuantity">Quantità fissa.</param>
    /// <param name="articleId">Identificativo dell'articolo collegato (opzionale).</param>
    /// <param name="widthSource">Origine della larghezza.</param>
    /// <param name="widthValueMm">Valore larghezza in millimetri.</param>
    /// <param name="heightSource">Origine dell'altezza.</param>
    /// <param name="heightValueMm">Valore altezza in millimetri.</param>
    /// <param name="depthMm">Profondità in millimetri (opzionale).</param>
    /// <param name="costUnit">Modo di calcolo del prezzo: al metro lineare, al metro quadro o al pezzo.</param>
    /// <param name="costAmount">Costo per unità (€ al pezzo, al metro o al m², secondo la quantità).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'accessorio aggiornato.</returns>
    /// <exception cref="DomainException">Se l'accessorio non esiste o il codice è duplicato.</exception>
    public async Task<Accessory> UpdateAsync(int id, string code, string name, AccessoryCategory category, QuantityMode mode, decimal fixedQuantity, int? articleId, AccessoryDimensionSource widthSource, decimal widthValueMm, AccessoryDimensionSource heightSource, decimal heightValueMm, decimal? depthMm, CostUnit costUnit, decimal costAmount, CancellationToken ct)
    {
        var accessory = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Accessorio non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        accessory.Update(normalizedCode, name, category);
        accessory.SetQuantity(mode, fixedQuantity);
        accessory.SetArticle(articleId);
        accessory.SetDimensions(widthSource, widthValueMm, heightSource, heightValueMm, depthMm);
        accessory.SetCost(costUnit, costAmount);

        await repository.SaveChangesAsync(ct);

        return accessory;
    }

    /// <summary>
    /// Attiva o disattiva un accessorio.
    /// </summary>
    /// <param name="id">Identificativo dell'accessorio.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'accessorio non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var accessory = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Accessorio non trovato.");

        if (active)
        {
            accessory.Activate();
        }
        else
        {
            accessory.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un accessorio. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo dell'accessorio.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var accessory = await repository.GetAsync(id, ct);

        if (accessory is null)
        {
            return;
        }

        repository.Remove(accessory);
        await repository.SaveChangesAsync(ct);
    }
}
