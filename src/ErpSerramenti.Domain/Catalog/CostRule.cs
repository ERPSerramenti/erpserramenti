using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Regola di costo di acquisto, riferita a un profilo, un articolo o un vetro.
/// </summary>
public class CostRule : Entity
{
    private decimal _amount;
    private decimal _minimumQuantity;
    private DateOnly _validFrom;
    private DateOnly? _validTo;

    /// <summary>Costruttore vuoto per EF Core.</summary>
    private CostRule() { }

    /// <summary>
    /// Crea una regola di costo per un profilo.
    /// L'unità deve essere <see cref="CostUnit.PerMeter"/> o <see cref="CostUnit.PerKilogram"/>.
    /// </summary>
    /// <param name="profileId">Identificativo del profilo.</param>
    /// <param name="unit">Unità di costo (solo PerMeter o PerKilogram).</param>
    /// <param name="amount">Prezzo per unità (≥ 0).</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <exception cref="DomainException">Se l'unità non è ammessa o l'importo è negativo.</exception>
    public static CostRule ForProfile(int profileId, CostUnit unit, decimal amount, DateOnly validFrom)
    {
        if (unit is not (CostUnit.PerMeter or CostUnit.PerKilogram))
        {
            throw new DomainException("L'unità di costo per un profilo deve essere PerMeter o PerKilogram.");
        }

        if (amount < 0m)
        {
            throw new DomainException("L'importo della regola di costo non può essere negativo.");
        }

        return new CostRule
        {
            ProfileId = profileId,
            Unit = unit,
            Amount = amount,
            MinimumQuantity = 0m,
            ValidFrom = validFrom,
            ValidTo = null
        };
    }

    /// <summary>
    /// Crea una regola di costo per un articolo.
    /// </summary>
    /// <param name="articleId">Identificativo dell'articolo.</param>
    /// <param name="unit">Unità di costo.</param>
    /// <param name="amount">Prezzo per unità (≥ 0).</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <exception cref="DomainException">Se l'importo è negativo.</exception>
    public static CostRule ForArticle(int articleId, CostUnit unit, decimal amount, DateOnly validFrom)
    {
        if (amount < 0m)
        {
            throw new DomainException("L'importo della regola di costo non può essere negativo.");
        }

        return new CostRule
        {
            ArticleId = articleId,
            Unit = unit,
            Amount = amount,
            MinimumQuantity = 0m,
            ValidFrom = validFrom,
            ValidTo = null
        };
    }

    /// <summary>
    /// Crea una regola di costo per un vetro.
    /// L'unità è <see cref="CostUnit.PerSquareMeter"/>.
    /// </summary>
    /// <param name="glassId">Identificativo del vetro.</param>
    /// <param name="amountPerSquareMeter">Prezzo per metro quadrato (≥ 0).</param>
    /// <param name="minimumSquareMeters">Minimo fatturabile in metri quadrati (≥ 0).</param>
    /// <param name="validFrom">Data di inizio validità.</param>
    /// <exception cref="DomainException">Se l'importo o il minimo sono negativi.</exception>
    public static CostRule ForGlass(int glassId, decimal amountPerSquareMeter, decimal minimumSquareMeters, DateOnly validFrom)
    {
        if (amountPerSquareMeter < 0m)
        {
            throw new DomainException("L'importo della regola di costo non può essere negativo.");
        }

        if (minimumSquareMeters < 0m)
        {
            throw new DomainException("Il minimo fatturabile non può essere negativo.");
        }

        return new CostRule
        {
            GlassId = glassId,
            Unit = CostUnit.PerSquareMeter,
            Amount = amountPerSquareMeter,
            MinimumQuantity = minimumSquareMeters,
            ValidFrom = validFrom,
            ValidTo = null
        };
    }

    /// <summary>Identificativo del profilo collegato (esattamente uno tra ProfileId, ArticleId, GlassId).</summary>
    public int? ProfileId { get; private set; }

    /// <summary>Identificativo dell'articolo collegato (esattamente uno tra ProfileId, ArticleId, GlassId).</summary>
    public int? ArticleId { get; private set; }

    /// <summary>Identificativo del vetro collegato (esattamente uno tra ProfileId, ArticleId, GlassId).</summary>
    public int? GlassId { get; private set; }

    /// <summary>Identificativo del soggetto fornitore.</summary>
    public int? SupplierId { get; private set; }

    /// <summary>Unità di costo.</summary>
    public CostUnit Unit { get; private set; }

    /// <summary>Prezzo per unità (≥ 0).</summary>
    public decimal Amount
    {
        get => _amount;
        private set => _amount = value;
    }

    /// <summary>Quantità minima fatturabile (≥ 0).</summary>
    public decimal MinimumQuantity
    {
        get => _minimumQuantity;
        private set => _minimumQuantity = value;
    }

    /// <summary>Data di inizio validità.</summary>
    public DateOnly ValidFrom
    {
        get => _validFrom;
        private set => _validFrom = value;
    }

    /// <summary>Data di fine validità (opzionale, deve essere ≥ ValidFrom).</summary>
    public DateOnly? ValidTo
    {
        get => _validTo;
        private set => _validTo = value;
    }

    /// <summary>
    /// Imposta il nuovo importo della regola.
    /// </summary>
    /// <param name="amount">Nuovo importo (≥ 0).</param>
    /// <exception cref="DomainException">Se l'importo è negativo.</exception>
    public void SetAmount(decimal amount)
    {
        if (amount < 0m)
        {
            throw new DomainException("L'importo della regola di costo non può essere negativo.");
        }

        Amount = amount;
    }

    /// <summary>
    /// Imposta la quantità minima fatturabile.
    /// </summary>
    /// <param name="minimum">Nuovo minimo (≥ 0).</param>
    /// <exception cref="DomainException">Se il minimo è negativo.</exception>
    public void SetMinimum(decimal minimum)
    {
        if (minimum < 0m)
        {
            throw new DomainException("Il minimo fatturabile non può essere negativo.");
        }

        MinimumQuantity = minimum;
    }

    /// <summary>
    /// Imposta il periodo di validità della regola.
    /// </summary>
    /// <param name="from">Data di inizio validità.</param>
    /// <param name="to">Data di fine validità (opzionale, deve essere ≥ da).</param>
    /// <exception cref="DomainException">Se la data di fine è precedente alla data di inizio.</exception>
    public void SetValidity(DateOnly from, DateOnly? to)
    {
        if (to.HasValue && to.Value < from)
        {
            throw new DomainException("La data di fine validità deve essere uguale o successiva alla data di inizio.");
        }

        ValidFrom = from;
        ValidTo = to;
    }

    /// <summary>
    /// Imposta il fornitore della regola.
    /// </summary>
    /// <param name="supplierId">Identificativo del fornitore (opzionale).</param>
    public void SetSupplier(int? supplierId)
    {
        SupplierId = supplierId;
    }

    /// <summary>
    /// Verifica se la regola è valida in una data specifica.
    /// </summary>
    /// <param name="date">Data da verificare.</param>
    /// <returns>True se la data rientra nel periodo di validità.</returns>
    public bool IsValidOn(DateOnly date)
    {
        if (date < ValidFrom)
        {
            return false;
        }

        if (ValidTo.HasValue && date > ValidTo.Value)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Calcola il costo per una data quantità.
    /// Il costo è max(quantity, MinimumQuantity) × Amount, arrotondato a 4 decimali.
    /// </summary>
    /// <param name="quantity">Quantità richiesta.</param>
    /// <returns>Il costo calcolato.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Se la quantità è negativa.</exception>
    public decimal CostFor(decimal quantity)
    {
        if (quantity < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "La quantità non può essere negativa.");
        }

        var effective = Math.Max(quantity, MinimumQuantity);
        return Math.Round(effective * Amount, 4, MidpointRounding.AwayFromZero);
    }
}
