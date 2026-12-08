using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Voce di un kit: collega un articolo a un kit con quantità e intervallo dimensionale.
/// </summary>
public class KitItem : Entity
{
    /// <summary>Identificatore del kit di appartenenza.</summary>
    public int KitId { get; private set; }

    /// <summary>Identificatore dell'articolo di ferramenta.</summary>
    public int ArticleId { get; private set; }

    /// <summary>Quantità dell'articolo nel kit.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Intervallo dimensionale di applicabilità.</summary>
    public SizeRange Range { get; private set; } = SizeRange.Any;

    /// <summary>Costruttore privato per EF Core.</summary>
    private KitItem() { }

    /// <summary>
    /// Crea una nuova voce di kit.
    /// </summary>
    /// <param name="kitId">Identificatore del kit.</param>
    /// <param name="articleId">Identificatore dell'articolo.</param>
    /// <param name="quantity">Quantità (deve essere positiva).</param>
    /// <param name="range">Intervallo dimensionale.</param>
    /// <exception cref="Domain.Common.DomainException">Se la quantità non è positiva o l'intervallo non è valido.</exception>
    internal KitItem(int kitId, int articleId, decimal quantity, SizeRange range)
    {
        Update(kitId, articleId, quantity, range);
    }

    /// <summary>
    /// Aggiorna i dati della voce di kit.
    /// </summary>
    /// <param name="kitId">Identificatore del kit.</param>
    /// <param name="articleId">Identificatore dell'articolo.</param>
    /// <param name="quantity">Quantità (deve essere positiva).</param>
    /// <param name="range">Intervallo dimensionale.</param>
    /// <exception cref="Domain.Common.DomainException">Se la quantità non è positiva o l'intervallo non è valido.</exception>
    internal void Update(int kitId, int articleId, decimal quantity, SizeRange range)
    {
        if (quantity <= 0)
            throw new Domain.Common.DomainException("La quantità deve essere maggiore di zero.");
        range.Validate();
        KitId = kitId;
        ArticleId = articleId;
        Quantity = quantity;
        Range = range;
    }
}
