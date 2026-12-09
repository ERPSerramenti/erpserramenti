using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Cella di prezzo in una griglia dimensionale del listino.
/// </summary>
public class PriceCell : Entity
{
    /// <summary>Identificatore del listino di appartenenza.</summary>
    public int PriceTableId { get; private set; }

    /// <summary>Larghezza in millimetri.</summary>
    public int WidthMm { get; private set; }

    /// <summary>Altezza in millimetri.</summary>
    public int HeightMm { get; private set; }

    /// <summary>Prezzo della cella (>= 0).</summary>
    public decimal Price { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private PriceCell() { }

    /// <summary>
    /// Crea una nuova cella di prezzo.
    /// </summary>
    /// <param name="priceTableId">Identificatore del listino.</param>
    /// <param name="widthMm">Larghezza in millimetri (deve essere positiva).</param>
    /// <param name="heightMm">Altezza in millimetri (deve essere positiva).</param>
    /// <param name="price">Prezzo (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se le misure o il prezzo non sono validi.</exception>
    internal PriceCell(int priceTableId, int widthMm, int heightMm, decimal price)
    {
        Update(priceTableId, widthMm, heightMm, price);
    }

    /// <summary>
    /// Aggiorna i dati della cella di prezzo.
    /// </summary>
    /// <param name="priceTableId">Identificatore del listino.</param>
    /// <param name="widthMm">Larghezza in millimetri (deve essere positiva).</param>
    /// <param name="heightMm">Altezza in millimetri (deve essere positiva).</param>
    /// <param name="price">Prezzo (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se le misure o il prezzo non sono validi.</exception>
    internal void Update(int priceTableId, int widthMm, int heightMm, decimal price)
    {
        if (widthMm <= 0)
            throw new DomainException("La larghezza deve essere maggiore di zero.");
        if (heightMm <= 0)
            throw new DomainException("L'altezza deve essere maggiore di zero.");
        if (price < 0)
            throw new DomainException("Il prezzo non può essere negativo.");
        PriceTableId = priceTableId;
        WidthMm = widthMm;
        HeightMm = heightMm;
        Price = price;
    }

    /// <summary>
    /// Aggiorna il prezzo della cella.
    /// </summary>
    /// <param name="price">Nuovo prezzo (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se il prezzo è negativo.</exception>
    internal void SetPrice(decimal price)
    {
        if (price < 0)
            throw new DomainException("Il prezzo non può essere negativo.");
        Price = price;
    }
}
