namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Tipologia di supplemento applicato al listino.
/// </summary>
public enum SurchargeKind
{
    /// <summary>Finitura.</summary>
    Finish,

    /// <summary>Accessorio.</summary>
    Accessory,

    /// <summary>Valore di opzione.</summary>
    OptionValue,

    /// <summary>Forma della finestra (es. inclinata): l'id elemento è il valore della forma.</summary>
    Shape,

    /// <summary>Vetro: l'id elemento è il vetro scelto nella posizione.</summary>
    Glass
}
