using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Repository per l'accesso ai dati delle immagini dei prodotti commercializzati.
/// </summary>
public interface ITradeProductImageRepository
{
    /// <summary>
    /// Elenca le immagini di un prodotto commercializzato, ordinate per <see cref="TradeProductImage.SortOrder"/> e <c>Id</c>.
    /// </summary>
    /// <param name="tradeProductId">Identificativo del prodotto commercializzato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle immagini del prodotto.</returns>
    Task<IReadOnlyList<TradeProductImage>> ListAsync(int tradeProductId, CancellationToken ct);

    /// <summary>
    /// Recupera un'immagine per identificativo.
    /// </summary>
    /// <param name="id">Identificativo dell'immagine.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>L'immagine trovata, oppure <c>null</c>.</returns>
    Task<TradeProductImage?> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Restituisce le miniature delle immagini principali (quella con <see cref="TradeProductImage.SortOrder"/> più basso)
    /// per ogni prodotto indicato. I prodotti senza immagini sono assenti dal risultato.
    /// </summary>
    /// <param name="tradeProductIds">Identificativi dei prodotti commercializzati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Dictionary con chiave l'id prodotto e valore la miniatura JPEG.</returns>
    Task<IReadOnlyDictionary<int, byte[]>> MainThumbnailsAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct);

    /// <summary>
    /// Restituisce le immagini principali (quella con <see cref="TradeProductImage.SortOrder"/> più basso)
    /// per ogni prodotto indicato. I prodotti senza immagini sono assenti dal risultato.
    /// </summary>
    /// <param name="tradeProductIds">Identificativi dei prodotti commercializzati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Dictionary con chiave l'id prodotto e valore il contenuto JPEG.</returns>
    Task<IReadOnlyDictionary<int, byte[]>> MainImagesAsync(IReadOnlyCollection<int> tradeProductIds, CancellationToken ct);

    /// <summary>
    /// Aggiunge una nuova immagine di prodotto commercializzato.
    /// </summary>
    /// <param name="image">L'immagine da aggiungere.</param>
    /// <param name="ct">Token di annullamento.</param>
    Task AddAsync(TradeProductImage image, CancellationToken ct);

    /// <summary>
    /// Rimuove un'immagine di prodotto commercializzato.
    /// </summary>
    /// <param name="image">L'immagine da rimuovere.</param>
    void Remove(TradeProductImage image);

    /// <summary>
    /// Salva le modifiche sul database.
    /// </summary>
    /// <param name="ct">Token di annullamento.</param>
    Task SaveChangesAsync(CancellationToken ct);
}
