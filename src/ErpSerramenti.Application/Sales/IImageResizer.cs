using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Riduce le immagini caricate dall'utente e le converte in JPEG.
/// </summary>
public interface IImageResizer
{
    /// <summary>
    /// Ridimensiona l'immagine in modo che il lato più lungo non superi <paramref name="maxSide"/> pixel
    /// (le immagini più piccole non vengono ingrandite) e restituisce i byte JPEG risultanti.
    /// </summary>
    /// <param name="source">Contenuto dell'immagine sorgente.</param>
    /// <param name="maxSide">Lato massimo in pixel.</param>
    /// <param name="quality">Qualità JPEG (1-100).</param>
    /// <returns>I byte JPEG dell'immagine ridotta.</returns>
    /// <exception cref="DomainException">Se i byte non rappresentano un'immagine leggibile.</exception>
    byte[] ResizeToJpeg(byte[] source, int maxSide, int quality);
}
