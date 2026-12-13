namespace ErpSerramenti.Desktop.Models;

/// <summary>
/// Indica quali importi mostrare nei preventivi.
/// </summary>
public enum AmountsView
{
    /// <summary>Mostra solo i prezzi di vendita.</summary>
    Sale,

    /// <summary>Mostra solo i costi.</summary>
    Cost,

    /// <summary>Mostra vendita, costi e margine.</summary>
    Both
}
