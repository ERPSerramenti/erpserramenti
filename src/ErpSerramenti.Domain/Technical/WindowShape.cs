namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Forma della finestra, scelta nella posizione del preventivo o dell'ordine.
/// </summary>
public enum WindowShape
{
    /// <summary>Telaio rettangolare.</summary>
    Rectangle,

    /// <summary>Traverso superiore del telaio inclinato: altezza diversa a sinistra e a destra.</summary>
    Slanted
}
