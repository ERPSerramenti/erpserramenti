namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Filtro per ruolo del soggetto anagrafico.
/// </summary>
public enum PartyRoleFilter
{
    /// <summary>Tutti i soggetti.</summary>
    All,

    /// <summary>Solo clienti.</summary>
    Customers,

    /// <summary>Solo fornitori.</summary>
    Suppliers,

    /// <summary>Solo produttori di sistema.</summary>
    SystemManufacturers
}
