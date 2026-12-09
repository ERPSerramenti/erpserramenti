namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Modalità di calcolo del supplemento.
/// </summary>
public enum SurchargeMode
{
    /// <summary>Importo fisso per pezzo.</summary>
    FixedPerPiece,

    /// <summary>Percentuale sul prezzo base.</summary>
    PercentOfBase,

    /// <summary>Importo al metro quadro.</summary>
    PerSquareMeter
}
