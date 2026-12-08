using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;

namespace ErpSerramenti.Application.Parties;

/// <summary>
/// Servizio applicativo per la gestione dei soggetti anagrafici.
/// </summary>
public sealed class PartyService
{
    private readonly IPartyRepository repository;

    /// <summary>
    /// Costruttore del servizio soggetti.
    /// </summary>
    /// <param name="repository">Repository dei soggetti.</param>
    public PartyService(IPartyRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Cerca i soggetti in base ai criteri specificati.
    /// </summary>
    /// <param name="text">Testo di ricerca.</param>
    /// <param name="role">Filtro per ruolo.</param>
    /// <param name="includeInactive">Se includere anche i soggetti disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei soggetti trovati.</returns>
    public Task<IReadOnlyList<Party>> SearchAsync(string? text, PartyRoleFilter role, bool includeInactive, CancellationToken ct)
        => repository.SearchAsync(text, role, includeInactive, ct);

    /// <summary>
    /// Recupera un soggetto per identificativo, con indirizzi e contatti.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il soggetto trovato.</returns>
    /// <exception cref="DomainException">Se il soggetto non esiste.</exception>
    public async Task<Party> GetAsync(int id, CancellationToken ct)
    {
        return await repository.GetAsync(id, ct)
            ?? throw new DomainException("Soggetto non trovato.");
    }

    /// <summary>
    /// Crea un nuovo soggetto anagrafico.
    /// </summary>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il soggetto creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<Party> CreateAsync(PartyInput input, CancellationToken ct)
    {
        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var party = new Party(normalizedCode, input.Name, input.IsCustomer, input.IsSupplier, input.IsSystemManufacturer);

        party.UpdateFiscalData(input.VatNumber, input.TaxCode, input.SdiCode);
        party.UpdateContactData(input.Email, input.Pec, input.Phone);
        party.SetPaymentTerm(input.PaymentTermId);
        party.SetNotes(input.Notes);

        await repository.AddAsync(party, ct);
        await repository.SaveChangesAsync(ct);

        return party;
    }

    /// <summary>
    /// Aggiorna un soggetto anagrafico esistente.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il soggetto aggiornato.</returns>
    /// <exception cref="DomainException">Se il soggetto non esiste o il codice è duplicato.</exception>
    public async Task<Party> UpdateAsync(int id, PartyInput input, CancellationToken ct)
    {
        var party = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Soggetto non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        party.UpdateIdentity(normalizedCode, input.Name);
        party.SetRoles(input.IsCustomer, input.IsSupplier, input.IsSystemManufacturer);
        party.UpdateFiscalData(input.VatNumber, input.TaxCode, input.SdiCode);
        party.UpdateContactData(input.Email, input.Pec, input.Phone);
        party.SetPaymentTerm(input.PaymentTermId);
        party.SetNotes(input.Notes);

        await repository.SaveChangesAsync(ct);

        return party;
    }

    /// <summary>
    /// Attiva o disattiva un soggetto anagrafico.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il soggetto non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var party = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Soggetto non trovato.");

        if (active)
        {
            party.Activate();
        }
        else
        {
            party.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un soggetto anagrafico. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var party = await repository.GetAsync(id, ct);

        if (party is null)
        {
            return;
        }

        repository.Remove(party);
        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Carica un soggetto e applica le modifiche a indirizzi e contatti tramite il delegato fornito.
    /// </summary>
    /// <param name="id">Identificativo del soggetto.</param>
    /// <param name="edit">Delegato che applica le modifiche al soggetto.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il soggetto aggiornato.</returns>
    /// <exception cref="DomainException">Se il soggetto non esiste.</exception>
    public async Task<Party> SaveAddressesAndContactsAsync(int id, Action<Party> edit, CancellationToken ct)
    {
        var party = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Soggetto non trovato.");

        edit(party);

        await repository.SaveChangesAsync(ct);

        return party;
    }
}
