using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Repository per i documenti di vendita.
/// </summary>
public interface ISalesDocumentRepository
{
    /// <summary>Elenca i documenti di vendita, opzionalmente filtrati per tipo, senza righe, ordinati per anno e numero decrescenti.</summary>
    Task<IReadOnlyList<SalesDocument>> ListAsync(SalesDocumentKind? kind, CancellationToken ct);

    /// <summary>Restituisce il documento di vendita con l'identificativo specificato, con righe incluse, o null.</summary>
    Task<SalesDocument?> GetAsync(int id, CancellationToken ct);

    /// <summary>Restituisce il prossimo numero progressivo per il tipo e l'anno specificati.</summary>
    Task<int> NextNumberAsync(SalesDocumentKind kind, int year, CancellationToken ct);

    /// <summary>Aggiunge un nuovo documento di vendita.</summary>
    Task AddAsync(SalesDocument document, CancellationToken ct);

    /// <summary>Rimuove un documento di vendita.</summary>
    void Remove(SalesDocument document);

    /// <summary>Salva le modifiche.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
