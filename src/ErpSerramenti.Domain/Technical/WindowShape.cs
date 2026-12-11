namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Forma della finestra, scelta nella posizione del preventivo o dell'ordine.
/// </summary>
public enum WindowShape
{
    /// <summary>Telaio rettangolare.</summary>
    Rectangle,

    /// <summary>Traverso superiore del telaio inclinato: altezza diversa a sinistra e a destra.</summary>
    Slanted,

    /// <summary>Arco a tutto sesto: semicerchio, freccia pari a metà larghezza.</summary>
    RoundArch,

    /// <summary>Arco ribassato: freccia minore di metà larghezza, data dall'altezza in chiave.</summary>
    SegmentalArch
}
