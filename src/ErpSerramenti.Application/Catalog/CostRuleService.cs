using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Servizio applicativo per la gestione delle regole di costo.
/// </summary>
public sealed class CostRuleService
{
    private readonly ICostRuleRepository repository;

    /// <summary>
    /// Costruttore del servizio regole di costo.
    /// </summary>
    /// <param name="repository">Repository delle regole di costo.</param>
    public CostRuleService(ICostRuleRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca le regole di costo per un elemento, ordinate per data di inizio decrescente.
    /// </summary>
    /// <param name="kind">Tipo di elemento.</param>
    /// <param name="itemId">Identificativo dell'elemento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle regole di costo.</returns>
    public Task<IReadOnlyList<CostRule>> ListForAsync(CostItemKind kind, int itemId, CancellationToken ct)
        => repository.ListForAsync(kind, itemId, ct);

    /// <summary>
    /// Aggiunge una regola di costo per un profilo.
    /// </summary>
    /// <param name="profileId">Identificativo del profilo.</param>
    /// <param name="unit">Unità di misura.</param>
    /// <param name="amount">Importo.</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <param name="supplierId">Identificativo del fornitore.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La regola di costo creata.</returns>
    /// <exception cref="DomainException">Se esiste già una regola con la stessa data di inizio.</exception>
    public async Task<CostRule> AddProfileCostAsync(int profileId, CostUnit unit, decimal amount, DateOnly validFrom, int? supplierId, CancellationToken ct)
    {
        var existing = await repository.ListForAsync(CostItemKind.Profile, profileId, ct);
        await ClosePreviousRulesAsync(existing, validFrom, ct);

        if (existing.Any(r => r.ValidFrom == validFrom))
        {
            throw new DomainException("Esiste già un costo con questa data di inizio.");
        }

        var rule = CostRule.ForProfile(profileId, unit, amount, validFrom);
        rule.SetSupplier(supplierId);

        await repository.AddAsync(rule, ct);
        await repository.SaveChangesAsync(ct);

        return rule;
    }

    /// <summary>
    /// Aggiunge una regola di costo per un articolo.
    /// </summary>
    /// <param name="articleId">Identificativo dell'articolo.</param>
    /// <param name="unit">Unità di misura.</param>
    /// <param name="amount">Importo.</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <param name="supplierId">Identificativo del fornitore.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La regola di costo creata.</returns>
    /// <exception cref="DomainException">Se esiste già una regola con la stessa data di inizio.</exception>
    public async Task<CostRule> AddArticleCostAsync(int articleId, CostUnit unit, decimal amount, DateOnly validFrom, int? supplierId, CancellationToken ct)
    {
        var existing = await repository.ListForAsync(CostItemKind.Article, articleId, ct);
        await ClosePreviousRulesAsync(existing, validFrom, ct);

        if (existing.Any(r => r.ValidFrom == validFrom))
        {
            throw new DomainException("Esiste già un costo con questa data di inizio.");
        }

        var rule = CostRule.ForArticle(articleId, unit, amount, validFrom);
        rule.SetSupplier(supplierId);

        await repository.AddAsync(rule, ct);
        await repository.SaveChangesAsync(ct);

        return rule;
    }

    /// <summary>
    /// Aggiunge una regola di costo per un vetro.
    /// </summary>
    /// <param name="glassId">Identificativo del vetro.</param>
    /// <param name="amountPerSquareMeter">Importo per metro quadro.</param>
    /// <param name="minimumSquareMeters">Quantità minima in metri quadri.</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <param name="supplierId">Identificativo del fornitore.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La regola di costo creata.</returns>
    /// <exception cref="DomainException">Se esiste già una regola con la stessa data di inizio.</exception>
    public async Task<CostRule> AddGlassCostAsync(int glassId, decimal amountPerSquareMeter, decimal minimumSquareMeters, DateOnly validFrom, int? supplierId, CancellationToken ct)
    {
        var existing = await repository.ListForAsync(CostItemKind.Glass, glassId, ct);
        await ClosePreviousRulesAsync(existing, validFrom, ct);

        if (existing.Any(r => r.ValidFrom == validFrom))
        {
            throw new DomainException("Esiste già un costo con questa data di inizio.");
        }

        var rule = CostRule.ForGlass(glassId, amountPerSquareMeter, minimumSquareMeters, validFrom);
        rule.SetSupplier(supplierId);

        await repository.AddAsync(rule, ct);
        await repository.SaveChangesAsync(ct);

        return rule;
    }

    /// <summary>
    /// Recupera la regola di costo valida alla data indicata, con ValidFrom più recente.
    /// </summary>
    /// <param name="kind">Tipo di elemento.</param>
    /// <param name="itemId">Identificativo dell'elemento.</param>
    /// <param name="date">Data di riferimento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La regola valida, oppure null se nessuna.</returns>
    public async Task<CostRule?> GetCurrentAsync(CostItemKind kind, int itemId, DateOnly date, CancellationToken ct)
    {
        var rules = await repository.ListForAsync(kind, itemId, ct);

        return rules
            .Where(r => r.IsValidOn(date))
            .OrderByDescending(r => r.ValidFrom)
            .FirstOrDefault();
    }

    /// <summary>
    /// Elimina una regola di costo. Se non trovata non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo della regola.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var rule = await repository.GetAsync(id, ct);

        if (rule is null)
        {
            return;
        }

        repository.Remove(rule);
        await repository.SaveChangesAsync(ct);
    }

    private async Task ClosePreviousRulesAsync(IReadOnlyList<CostRule> existing, DateOnly validFrom, CancellationToken ct)
    {
        var openRules = existing
            .Where(r => r.ValidTo is null && r.ValidFrom < validFrom)
            .ToList();

        if (openRules.Count == 0)
        {
            return;
        }

        foreach (var rule in openRules)
        {
            rule.SetValidity(rule.ValidFrom, validFrom.AddDays(-1));
        }

        await repository.SaveChangesAsync(ct);
    }
}
