using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Immagine di un prodotto commercializzato (es. foto di una porta interna),
/// già ridotta e salvata in JPEG.
/// </summary>
public class TradeProductImage : Entity
{
    /// <summary>Costruttore privato vuoto per EF Core.</summary>
    private TradeProductImage()
    {
        Content = [];
        Thumbnail = [];
    }

    /// <summary>Crea una nuova immagine per un prodotto commercializzato.</summary>
    /// <param name="tradeProductId">Id del prodotto commercializzato.</param>
    /// <param name="fileName">Nome del file immagine.</param>
    /// <param name="content">Contenuto JPEG dell'immagine.</param>
    /// <param name="thumbnail">Contenuto JPEG della miniatura.</param>
    /// <param name="sortOrder">Ordine di visualizzazione (la più bassa è l'immagine principale).</param>
    public TradeProductImage(int tradeProductId, string fileName, byte[] content, byte[] thumbnail, int sortOrder)
    {
        TradeProductId = ValidateTradeProductId(tradeProductId);
        FileName = ValidateFileName(fileName);
        Content = ValidateContent(content, "L'immagine");
        Thumbnail = ValidateContent(thumbnail, "La miniatura");
        SortOrder = ValidateSortOrder(sortOrder);
    }

    /// <summary>Id del prodotto commercializzato di riferimento.</summary>
    public int TradeProductId { get; private set; }

    /// <summary>Nome del file immagine.</summary>
    public string FileName { get; private set; } = null!;

    /// <summary>Contenuto JPEG dell'immagine.</summary>
    public byte[] Content { get; private set; } = [];

    /// <summary>Contenuto JPEG della miniatura.</summary>
    public byte[] Thumbnail { get; private set; } = [];

    /// <summary>Ordine di visualizzazione (la più bassa è l'immagine principale).</summary>
    public int SortOrder { get; private set; }

    /// <summary>
    /// Imposta l'ordine di visualizzazione dell'immagine.
    /// </summary>
    /// <param name="sortOrder">Nuovo ordine di visualizzazione (deve essere >= 0).</param>
    public void SetSortOrder(int sortOrder)
    {
        SortOrder = ValidateSortOrder(sortOrder);
    }

    private static int ValidateTradeProductId(int tradeProductId)
    {
        if (tradeProductId <= 0)
            throw new DomainException("L'Id del prodotto è obbligatorio.");

        return tradeProductId;
    }

    private static string ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new DomainException("Il nome del file è obbligatorio.");

        var trimmed = fileName.Trim();
        if (trimmed.Length > 200)
            trimmed = trimmed[^200..];

        return trimmed;
    }

    private static byte[] ValidateContent(byte[] content, string fieldName)
    {
        if (content is null || content.Length == 0)
            throw new DomainException($"{fieldName} non può essere vuota.");

        return content;
    }

    private static int ValidateSortOrder(int sortOrder)
    {
        if (sortOrder < 0)
            throw new DomainException("L'ordine di visualizzazione non può essere negativo.");

        return sortOrder;
    }
}
