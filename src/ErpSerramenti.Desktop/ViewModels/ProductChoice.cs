using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Voce della scelta prodotto nel preventivo, con la miniatura dell'immagine principale.
/// </summary>
/// <param name="Product">Il prodotto commercializzato selezionato.</param>
/// <param name="Thumbnail">Byte dell'immagine principale, oppure <c>null</c> se assente.</param>
public sealed record ProductChoice(TradeProduct Product, byte[]? Thumbnail)
{
    /// <summary>
    /// Indica se è presente una miniatura valida.
    /// </summary>
    public bool HasThumbnail => Thumbnail is { Length: > 0 };
}
