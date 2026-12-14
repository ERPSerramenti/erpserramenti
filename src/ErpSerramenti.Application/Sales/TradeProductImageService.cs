using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio applicativo per la gestione delle immagini dei prodotti commercializzati.
/// </summary>
public sealed class TradeProductImageService
{
    /// <summary>
    /// Numero massimo di immagini per prodotto.
    /// </summary>
    public const int MaxImagesPerProduct = 12;

    /// <summary>
    /// Dimensione massima del file sorgente in byte (30 MB).
    /// </summary>
    public const int MaxSourceBytes = 30 * 1024 * 1024;

    /// <summary>
    /// Lato massimo in pixel per l'immagine principale.
    /// </summary>
    public const int ImageMaxSide = 1600;

    /// <summary>
    /// Lato massimo in pixel per la miniatura.
    /// </summary>
    public const int ThumbnailMaxSide = 240;

    private const int JpegQuality = 85;

    private readonly ITradeProductImageRepository images;
    private readonly ITradeProductRepository products;
    private readonly IImageResizer resizer;

    /// <summary>
    /// Costruttore del servizio immagini prodotto.
    /// </summary>
    /// <param name="images">Repository delle immagini.</param>
    /// <param name="products">Repository dei prodotti commercializzati.</param>
    /// <param name="resizer">Servizio di ridimensionamento immagini.</param>
    public TradeProductImageService(ITradeProductImageRepository images, ITradeProductRepository products, IImageResizer resizer)
    {
        this.images = images;
        this.products = products;
        this.resizer = resizer;
    }

    /// <summary>
    /// Elenca le immagini di un prodotto commercializzato.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle immagini del prodotto.</returns>
    public Task<IReadOnlyList<TradeProductImage>> ListAsync(int tradeProductId, CancellationToken ct)
        => images.ListAsync(tradeProductId, ct);

    /// <summary>
    /// Aggiunge una nuova immagine a un prodotto commercializzato.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <param name="fileName">Nome del file sorgente.</param>
    /// <param name="content">Contenuto binario del file sorgente.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'immagine creata.</returns>
    /// <exception cref="DomainException">Se il prodotto non esiste, il file è vuoto, troppo grande o il limite è raggiunto.</exception>
    public async Task<TradeProductImage> AddAsync(int tradeProductId, string fileName, byte[] content, CancellationToken ct)
    {
        _ = await products.GetAsync(tradeProductId, ct)
            ?? throw new DomainException("Prodotto non trovato.");

        if (content.Length == 0)
        {
            throw new DomainException("Il file è vuoto.");
        }

        if (content.Length > MaxSourceBytes)
        {
            throw new DomainException($"L'immagine è troppo grande: massimo {MaxSourceBytes / (1024 * 1024)} MB.");
        }

        var existing = await images.ListAsync(tradeProductId, ct);

        if (existing.Count >= MaxImagesPerProduct)
        {
            throw new DomainException($"Puoi caricare al massimo {MaxImagesPerProduct} immagini per prodotto.");
        }

        var big = resizer.ResizeToJpeg(content, ImageMaxSide, JpegQuality);
        var thumb = resizer.ResizeToJpeg(big, ThumbnailMaxSide, JpegQuality);

        var sortOrder = existing.Count == 0 ? 0 : existing.Max(i => i.SortOrder) + 1;

        var image = new TradeProductImage(tradeProductId, fileName, big, thumb, sortOrder);

        await images.AddAsync(image, ct);
        await images.SaveChangesAsync(ct);

        return image;
    }

    /// <summary>
    /// Rimuove un'immagine e rinumera le immagini rimanenti del prodotto.
    /// </summary>
    /// <param name="imageId">Identificativo dell'immagine.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'immagine non esiste.</exception>
    public async Task RemoveAsync(int imageId, CancellationToken ct)
    {
        var image = await images.GetAsync(imageId, ct);

        if (image is null)
        {
            return;
        }

        var tradeProductId = image.TradeProductId;
        images.Remove(image);

        var remaining = await images.ListAsync(tradeProductId, ct);
        var order = 0;

        foreach (var img in remaining)
        {
            if (img.Id != imageId)
            {
                img.SetSortOrder(order);
                order++;
            }
        }

        await images.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Imposta un'immagine come principale (SortOrder 0) e rinumera le altre.
    /// </summary>
    /// <param name="imageId">Identificativo dell'immagine da rendere principale.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se l'immagine non esiste.</exception>
    public async Task SetMainAsync(int imageId, CancellationToken ct)
    {
        var image = await images.GetAsync(imageId, ct)
            ?? throw new DomainException("Immagine non trovata.");

        var tradeProductId = image.TradeProductId;
        var allImages = await images.ListAsync(tradeProductId, ct);

        var order = 1;

        foreach (var img in allImages)
        {
            if (img.Id == imageId)
            {
                img.SetSortOrder(0);
            }
            else
            {
                img.SetSortOrder(order);
                order++;
            }
        }

        await images.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Restituisce le miniature delle immagini principali per ogni prodotto indicato.
    /// </summary>
    /// <param name="tradeProductIds">Identificativi dei prodotti commercializzati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Dictionary con chiave l'id prodotto e valore la miniatura JPEG.</returns>
    public async Task<IReadOnlyDictionary<int, byte[]>> MainThumbnailsAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct)
    {
        if (tradeProductIds.Count == 0)
        {
            return new Dictionary<int, byte[]>();
        }

        return await images.MainThumbnailsAsync(tradeProductIds, ct);
    }

    /// <summary>
    /// Restituisce le immagini principali per ogni prodotto indicato.
    /// </summary>
    /// <param name="tradeProductIds">Identificativi dei prodotti commercializzati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Dictionary con chiave l'id prodotto e valore il contenuto JPEG.</returns>
    public async Task<IReadOnlyDictionary<int, byte[]>> MainImagesAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct)
    {
        if (tradeProductIds.Count == 0)
        {
            return new Dictionary<int, byte[]>();
        }

        return await images.MainImagesAsync(tradeProductIds, ct);
    }
}
