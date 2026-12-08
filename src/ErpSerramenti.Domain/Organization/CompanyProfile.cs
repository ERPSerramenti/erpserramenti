using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Organization;

/// <summary>
/// Profilo aziendale dell'organizzazione che utilizza l'ERP.
/// È presente una sola riga in anagrafica.
/// </summary>
public class CompanyProfile : Entity
{
    /// <summary>
    /// Ragione sociale dell'azienda.
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Numero di partita IVA.
    /// </summary>
    public string? VatNumber { get; set; }

    /// <summary>
    /// Codice fiscale.
    /// </summary>
    public string? TaxCode { get; set; }

    /// <summary>
    /// Indirizzo della sede.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Codice postale (CAP).
    /// </summary>
    public string? PostalCode { get; set; }

    /// <summary>
    /// Città.
    /// </summary>
    public string? City { get; set; }

    /// <summary>
    /// Provincia.
    /// </summary>
    public string? Province { get; set; }

    /// <summary>
    /// Paese (default "IT").
    /// </summary>
    public string Country { get; set; } = "IT";

    /// <summary>
    /// Indirizzo email aziendale.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Numero di telefono aziendale.
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// Logo aziendale in formato binario.
    /// </summary>
    public byte[]? Logo { get; set; }

    /// <summary>
    /// Costruttore privato senza parametri richiesto da EF Core.
    /// </summary>
    private CompanyProfile()
    {
    }

    /// <summary>
    /// Crea un nuovo profilo aziendale con la ragione sociale specificata.
    /// </summary>
    /// <param name="name">Ragione sociale (obbligatoria).</param>
    /// <exception cref="DomainException">Se il nome è vuoto o composto solo da spazi.</exception>
    public CompanyProfile(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("La ragione sociale è obbligatoria.");
        }

        Name = name;
    }

    /// <summary>
    /// Rinomina l'azienda aggiornando la ragione sociale.
    /// </summary>
    /// <param name="name">La nuova ragione sociale.</param>
    /// <exception cref="DomainException">Se il nome è vuoto o composto solo da spazi.</exception>
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("La ragione sociale è obbligatoria.");
        }

        Name = name;
    }
}
