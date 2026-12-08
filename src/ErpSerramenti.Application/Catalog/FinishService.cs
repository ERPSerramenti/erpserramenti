using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Servizio applicativo per la gestione delle finiture.
/// </summary>
public sealed class FinishService
{
    private readonly IFinishRepository repository;

    /// <summary>
    /// Costruttore del servizio finiture.
    /// </summary>
    /// <param name="repository">Repository delle finiture.</param>
    public FinishService(IFinishRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca le finiture ordinate per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le finiture disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle finiture.</returns>
    public Task<IReadOnlyList<Finish>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Crea una nuova finitura.
    /// </summary>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La finitura creata.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Finish> CreateAsync(FinishInput input, CancellationToken ct)
    {
        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var finish = new Finish(normalizedCode, input.Name, input.Type, input.Side, input.ColorReference, input.CostUnit, input.CostAmount, input.SalesSurchargePercent);

        await repository.AddAsync(finish, ct);
        await repository.SaveChangesAsync(ct);

        return finish;
    }

    /// <summary>
    /// Aggiorna una finitura esistente.
    /// </summary>
    /// <param name="id">Identificativo della finitura.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La finitura aggiornata.</returns>
    /// <exception cref="DomainException">Se la finitura non esiste o il codice è duplicato.</exception>
    public async Task<Finish> UpdateAsync(int id, FinishInput input, CancellationToken ct)
    {
        var finish = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Finitura non trovata.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        finish.Update(normalizedCode, input.Name, input.Type, input.Side, input.ColorReference);
        finish.SetCost(input.CostUnit, input.CostAmount);
        finish.SetSalesSurcharge(input.SalesSurchargePercent);

        await repository.SaveChangesAsync(ct);

        return finish;
    }

    /// <summary>
    /// Attiva o disattiva una finitura.
    /// </summary>
    /// <param name="id">Identificativo della finitura.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se la finitura non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var finish = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Finitura non trovata.");

        if (active)
        {
            finish.Activate();
        }
        else
        {
            finish.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina una finitura. Se non trovata non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo della finitura.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var finish = await repository.GetAsync(id, ct);

        if (finish is null)
        {
            return;
        }

        repository.Remove(finish);
        await repository.SaveChangesAsync(ct);
    }
}
