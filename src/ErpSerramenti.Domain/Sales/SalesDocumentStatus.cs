namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Stato del documento di vendita.
/// </summary>
public enum SalesDocumentStatus
{
    /// <summary>Bozza.</summary>
    Draft,

    /// <summary>Emesso.</summary>
    Issued,

    /// <summary>Accettato.</summary>
    Accepted,

    /// <summary>Rifiutato.</summary>
    Rejected,

    /// <summary>Annullato.</summary>
    Cancelled
}
