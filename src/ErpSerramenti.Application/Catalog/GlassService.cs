using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Servizio applicativo per la gestione dei vetri.
/// </summary>
public sealed class GlassService
{
    private readonly IGlassRepository repository;

    /// <summary>
    /// Costruttore del servizio vetri.
    /// </summary>
    /// <param name="repository">Repository dei vetri.</param>
    public GlassService(IGlassRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i vetri ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i vetri disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei vetri.</returns>
    public Task<IReadOnlyList<Glass>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Crea un nuovo vetro.
    /// </summary>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il vetro creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Glass> CreateAsync(GlassInput input, CancellationToken ct)
    {
        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var glass = new Glass(normalizedCode, input.Description, input.ThicknessMm);
        glass.Update(normalizedCode, input.Description, input.ThicknessMm, input.Composition, input.IsInsulatedUnit);
        glass.SetPerformance(input.Ug, input.G, input.Rw);
        glass.SetManufacturer(input.ManufacturerId);

        await repository.AddAsync(glass, ct);
        await repository.SaveChangesAsync(ct);

        return glass;
    }

    /// <summary>
    /// Aggiorna un vetro esistente.
    /// </summary>
    /// <param name="id">Identificativo del vetro.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il vetro aggiornato.</returns>
    /// <exception cref="DomainException">Se il vetro non esiste o il codice è duplicato.</exception>
    public async Task<Glass> UpdateAsync(int id, GlassInput input, CancellationToken ct)
    {
        var glass = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Vetro non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        glass.Update(normalizedCode, input.Description, input.ThicknessMm, input.Composition, input.IsInsulatedUnit);
        glass.SetPerformance(input.Ug, input.G, input.Rw);
        glass.SetManufacturer(input.ManufacturerId);

        await repository.SaveChangesAsync(ct);

        return glass;
    }

    /// <summary>
    /// Attiva o disattiva un vetro.
    /// </summary>
    /// <param name="id">Identificativo del vetro.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il vetro non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var glass = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Vetro non trovato.");

        if (active)
        {
            glass.Activate();
        }
        else
        {
            glass.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un vetro. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del vetro.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var glass = await repository.GetAsync(id, ct);

        if (glass is null)
        {
            return;
        }

        repository.Remove(glass);
        await repository.SaveChangesAsync(ct);
    }
}
