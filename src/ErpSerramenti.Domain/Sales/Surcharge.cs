using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Supplemento applicato al listino di vendita.
/// </summary>
public class Surcharge : Entity
{
    /// <summary>Identificatore del listino di appartenenza.</summary>
    public int PriceListId { get; private set; }

    /// <summary>Tipologia del supplemento.</summary>
    public SurchargeKind Kind { get; private set; }

    /// <summary>Identificatore dell'elemento a cui si riferisce il supplemento.</summary>
    public int ItemId { get; private set; }

    /// <summary>Modalità di calcolo del supplemento.</summary>
    public SurchargeMode Mode { get; private set; }

    /// <summary>Importo del supplemento.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private Surcharge() { }

    /// <summary>
    /// Crea un nuovo supplemento.
    /// </summary>
    /// <param name="priceListId">Identificatore del listino.</param>
    /// <param name="kind">Tipologia del supplemento.</param>
    /// <param name="itemId">Identificatore dell'elemento.</param>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <param name="amount">Importo del supplemento.</param>
    /// <exception cref="DomainException">Se l'importo non è valido per la modalità indicata.</exception>
    internal Surcharge(int priceListId, SurchargeKind kind, int itemId, SurchargeMode mode, decimal amount)
    {
        Update(priceListId, kind, itemId, mode, amount);
    }

    /// <summary>
    /// Aggiorna i dati del supplemento.
    /// </summary>
    /// <param name="priceListId">Identificatore del listino.</param>
    /// <param name="kind">Tipologia del supplemento.</param>
    /// <param name="itemId">Identificatore dell'elemento.</param>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <param name="amount">Importo del supplemento.</param>
    /// <exception cref="DomainException">Se l'importo non è valido per la modalità indicata.</exception>
    internal void Update(int priceListId, SurchargeKind kind, int itemId, SurchargeMode mode, decimal amount)
    {
        ValidateAmount(mode, amount);
        PriceListId = priceListId;
        Kind = kind;
        ItemId = itemId;
        Mode = mode;
        Amount = amount;
    }

    /// <summary>
    /// Calcola l'importo del supplemento in base al prezzo base e alle dimensioni.
    /// </summary>
    /// <param name="basePrice">Prezzo base del prodotto.</param>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>Importo del supplemento arrotondato a 2 decimali.</returns>
    public decimal AmountFor(decimal basePrice, int widthMm, int heightMm)
    {
        var result = Mode switch
        {
            SurchargeMode.FixedPerPiece => Amount,
            SurchargeMode.PercentOfBase => basePrice * Amount / 100m,
            SurchargeMode.PerSquareMeter => (decimal)widthMm * heightMm / 1_000_000m * Amount,
            _ => throw new DomainException("Modalità di supplemento non riconosciuta.")
        };
        return Math.Round(result, 2, MidpointRounding.AwayFromZero);
    }

    private static void ValidateAmount(SurchargeMode mode, decimal amount)
    {
        if (mode == SurchargeMode.PercentOfBase)
        {
            if (amount <= -100m)
                throw new DomainException("La percentuale non può essere inferiore o uguale a -100.");
        }
        else
        {
            if (amount < 0)
                throw new DomainException("L'importo del supplemento non può essere negativo.");
        }
    }
}
