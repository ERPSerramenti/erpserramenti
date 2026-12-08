namespace ErpSerramenti.Domain.Parties;

/// <summary>
/// Tipologia di indirizzo associato a un soggetto.
/// </summary>
public enum AddressKind
{
    /// <summary>Sede legale.</summary>
    Registered,

    /// <summary>Destinazione di consegna.</summary>
    Shipping,

    /// <summary>Fatturazione.</summary>
    Billing
}
