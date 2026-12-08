using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Regola di ferramenta: definisce un articolo o un kit da applicare in base a condizioni dimensionali e di fianco.
/// </summary>
public class HardwareRule : Entity
{
    /// <summary>Identificatore del set di regole di appartenenza.</summary>
    public int RuleSetId { get; private set; }

    /// <summary>Posizione sequenziale della regola nel set.</summary>
    public int Sequence { get; private set; }

    /// <summary>Identificatore dell'articolo (alternativo al kit).</summary>
    public int? ArticleId { get; private set; }

    /// <summary>Identificatore del kit (alternativo all'articolo).</summary>
    public int? KitId { get; private set; }

    /// <summary>Quantità da applicare.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Indice dell'anta (1-based); null = tutte le ante.</summary>
    public int? SashIndex { get; private set; }

    /// <summary>Fianco di apertura; None = qualsiasi fianco.</summary>
    public HandSide Side { get; private set; }

    /// <summary>Intervallo dimensionale di applicabilità.</summary>
    public SizeRange Range { get; private set; } = SizeRange.Any;

    /// <summary>Identificatore del valore opzionale richiesto; null = nessuna opzione richiesta.</summary>
    public int? OptionValueId { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private HardwareRule() { }

    /// <summary>
    /// Crea una nuova regola di ferramenta.
    /// </summary>
    /// <param name="ruleSetId">Identificatore del set di regole.</param>
    /// <param name="sequence">Posizione sequenziale.</param>
    /// <param name="articleId">Identificatore dell'articolo (opzionale).</param>
    /// <param name="kitId">Identificatore del kit (opzionale).</param>
    /// <param name="quantity">Quantità (deve essere positiva).</param>
    /// <param name="sashIndex">Indice dell'anta (opzionale, minimo 1).</param>
    /// <param name="side">Fianco di apertura.</param>
    /// <param name="range">Intervallo dimensionale.</param>
    /// <param name="optionValueId">Identificatore del valore opzionale (opzionale).</param>
    /// <exception cref="Domain.Common.DomainException">Se i parametri non sono validi.</exception>
    internal HardwareRule(
        int ruleSetId, int sequence, int? articleId, int? kitId,
        decimal quantity, int? sashIndex, HandSide side,
        SizeRange range, int? optionValueId)
    {
        Update(ruleSetId, sequence, articleId, kitId, quantity, sashIndex, side, range, optionValueId);
    }

    /// <summary>
    /// Aggiorna i dati della regola.
    /// </summary>
    internal void Update(
        int ruleSetId, int sequence, int? articleId, int? kitId,
        decimal quantity, int? sashIndex, HandSide side,
        SizeRange range, int? optionValueId)
    {
        if (quantity <= 0)
            throw new Domain.Common.DomainException("La quantità deve essere maggiore di zero.");
        if (sashIndex.HasValue && sashIndex.Value < 1)
            throw new Domain.Common.DomainException("L'indice dell'anta deve essere almeno 1.");
        range.Validate();
        RuleSetId = ruleSetId;
        Sequence = sequence;
        ArticleId = articleId;
        KitId = kitId;
        Quantity = quantity;
        SashIndex = sashIndex;
        Side = side;
        Range = range;
        OptionValueId = optionValueId;
    }
}
