using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Repository per le regole di costo.
/// </summary>
public interface ICostRuleRepository
{
    /// <summary>
    /// Elenca le regole di costo per un elemento, ordinate per ValidFrom decrescente.
    /// </summary>
    /// <param name="kind">Tipo di elemento.</param>
    /// <param name="itemId">Identificativo dell'elemento.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle regole di costo.</returns>
    Task<IReadOnlyList<CostRule>> ListForAsync(CostItemKind kind, int itemId, CancellationToken ct);

    /// <summary>
    /// Recupera una regola di costo per identificativo.
    /// </summary>
    /// <param name="id">Identificativo della regola.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La regola trovata, oppure null.</returns>
    Task<CostRule?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova regola di costo.
    /// </summary>
    /// <param name="rule">La regola da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(CostRule rule, CancellationToken ct);

    /// <summary>
    /// Rimuove una regola di costo.
    /// </summary>
    /// <param name="rule">La regola da rimuovere.</param>
    void Remove(CostRule rule);

    /// <summary>
    /// Salva le modifiche.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
