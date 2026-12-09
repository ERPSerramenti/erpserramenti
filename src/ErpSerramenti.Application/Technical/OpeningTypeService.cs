using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione dei tipi di apertura.
/// </summary>
public sealed class OpeningTypeService
{
    private readonly IOpeningTypeRepository repository;

    /// <summary>
    /// Costruttore del servizio tipi di apertura.
    /// </summary>
    /// <param name="repository">Repository dei tipi di apertura.</param>
    public OpeningTypeService(IOpeningTypeRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i tipi di apertura ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i tipi disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei tipi di apertura.</returns>
    public Task<IReadOnlyList<OpeningType>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un tipo di apertura per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del tipo di apertura.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il tipo di apertura, o null se non trovato.</returns>
    public Task<OpeningType?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo tipo di apertura.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="kind">Tipo di apertura.</param>
    /// <param name="sashCount">Numero di ante.</param>
    /// <param name="minW">Larghezza minima in mm.</param>
    /// <param name="maxW">Larghezza massima in mm.</param>
    /// <param name="minH">Altezza minima in mm.</param>
    /// <param name="maxH">Altezza massima in mm.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il tipo di apertura creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<OpeningType> CreateAsync(string code, string name, OpeningKind kind, int sashCount, int minW, int maxW, int minH, int maxH, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var openingType = new OpeningType(normalizedCode, name, kind, sashCount);
        openingType.SetLimits(minW, maxW, minH, maxH);

        await repository.AddAsync(openingType, ct);
        await repository.SaveChangesAsync(ct);

        return openingType;
    }

    /// <summary>
    /// Aggiorna un tipo di apertura esistente.
    /// </summary>
    /// <param name="id">Identificativo del tipo di apertura.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="kind">Tipo di apertura.</param>
    /// <param name="sashCount">Numero di ante.</param>
    /// <param name="minW">Larghezza minima in mm.</param>
    /// <param name="maxW">Larghezza massima in mm.</param>
    /// <param name="minH">Altezza minima in mm.</param>
    /// <param name="maxH">Altezza massima in mm.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il tipo di apertura aggiornato.</returns>
    /// <exception cref="DomainException">Se il tipo non esiste o il codice è duplicato.</exception>
    public async Task<OpeningType> UpdateAsync(int id, string code, string name, OpeningKind kind, int sashCount, int minW, int maxW, int minH, int maxH, CancellationToken ct)
    {
        var openingType = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Tipo di apertura non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        openingType.Update(normalizedCode, name, kind, sashCount);
        openingType.SetLimits(minW, maxW, minH, maxH);

        await repository.SaveChangesAsync(ct);

        return openingType;
    }

    /// <summary>
    /// Carica, modifica e salva un tipo di apertura tramite un'azione di modifica.
    /// </summary>
    /// <param name="id">Identificativo del tipo di apertura.</param>
    /// <param name="edit">Azione di modifica.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il tipo di apertura modificato.</returns>
    /// <exception cref="DomainException">Se il tipo non esiste.</exception>
    public async Task<OpeningType> EditAsync(int id, Action<OpeningType> edit, CancellationToken ct)
    {
        var openingType = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Tipo di apertura non trovato.");

        edit(openingType);

        await repository.SaveChangesAsync(ct);

        return openingType;
    }

    /// <summary>
    /// Attiva o disattiva un tipo di apertura.
    /// </summary>
    /// <param name="id">Identificativo del tipo di apertura.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il tipo non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var openingType = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Tipo di apertura non trovato.");

        if (active)
        {
            openingType.Activate();
        }
        else
        {
            openingType.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un tipo di apertura. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del tipo di apertura.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var openingType = await repository.GetAsync(id, ct);

        if (openingType is null)
        {
            return;
        }

        repository.Remove(openingType);
        await repository.SaveChangesAsync(ct);
    }
}
