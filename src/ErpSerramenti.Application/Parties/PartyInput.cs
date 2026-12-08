namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Record dei dati di ingresso per la creazione o aggiornamento di un soggetto.
/// </summary>
/// <param name="Code">Codice fiscale o identificativo del soggetto.</param>
/// <param name="Name">Ragione sociale o nome completo.</param>
/// <param name="IsCustomer">Se il soggetto è un cliente.</param>
/// <param name="IsSupplier">Se il soggetto è un fornitore.</param>
/// <param name="IsSystemManufacturer">Se il soggetto è un produttore di sistema.</param>
/// <param name="VatNumber">Numero di partita IVA.</param>
/// <param name="TaxCode">Codice fiscale.</param>
/// <param name="SdiCode">Codice SDI.</param>
/// <param name="Email">Indirizzo email.</param>
/// <param name="Pec">Indirizzo PEC.</param>
/// <param name="Phone">Numero di telefono.</param>
/// <param name="PaymentTermId">Identificativo della condizione di pagamento.</param>
/// <param name="Notes">Note libere.</param>
public record PartyInput(
    string Code,
    string Name,
    bool IsCustomer,
    bool IsSupplier,
    bool IsSystemManufacturer,
    string? VatNumber,
    string? TaxCode,
    string? SdiCode,
    string? Email,
    string? Pec,
    string? Phone,
    int? PaymentTermId,
    string? Notes);
