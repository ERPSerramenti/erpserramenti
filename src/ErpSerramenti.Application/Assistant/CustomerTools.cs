using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Parties;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Provider di strumenti per la gestione dei clienti.
/// </summary>
public sealed class CustomerTools(PartyService partyService) : IAssistantToolProvider
{
    /// <inheritdoc />
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(SearchCustomersAsync, "search_customers", "Cerca clienti attivi per testo"),
            AssistantToolKind.Read,
            AssistantAreas.Customers);

        yield return new AssistantTool(
            AIFunctionFactory.Create(CreateCustomerAsync, "create_customer", "Crea un nuovo cliente"),
            AssistantToolKind.Write,
            AssistantAreas.Customers);

        yield return new AssistantTool(
            AIFunctionFactory.Create(UpdateCustomerAsync, "update_customer", "Aggiorna i dati di un cliente esistente"),
            AssistantToolKind.Write,
            AssistantAreas.Customers);
    }

    /// <summary>
    /// Cerca clienti attivi filtrando per testo opzionale.
    /// </summary>
    public async Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
        [Description("Testo di ricerca per codice o nome")] string? text = null,
        CancellationToken ct = default)
    {
        var results = await partyService.SearchAsync(text, PartyRoleFilter.Customers, false, ct);
        return results.Take(30).Select(MapToSummary).ToList();
    }

    /// <summary>
    /// Crea un nuovo cliente con i dati forniti.
    /// </summary>
    public async Task<CustomerSummary> CreateCustomerAsync(
        [Description("Codice univoco del cliente")] string code,
        [Description("Nome del cliente")] string name,
        [Description("Numero di partita IVA")] string? vatNumber = null,
        [Description("Codice fiscale")] string? taxCode = null,
        [Description("Codice SDI")] string? sdiCode = null,
        [Description("Indirizzo email")] string? email = null,
        [Description("Indirizzo PEC")] string? pec = null,
        [Description("Numero di telefono")] string? phone = null,
        [Description("Note")] string? notes = null,
        CancellationToken ct = default)
    {
        var input = new PartyInput(
            code, name,
            IsCustomer: true, IsSupplier: false, IsSystemManufacturer: false,
            vatNumber, taxCode, sdiCode, email, pec, phone,
            PaymentTermId: null, notes);

        var party = await partyService.CreateAsync(input, ct);
        return MapToSummary(party);
    }

    /// <summary>
    /// Aggiorna i dati di un cliente esistente, sostituendo solo i campi non null.
    /// </summary>
    public async Task<CustomerSummary> UpdateCustomerAsync(
        [Description("ID del cliente da aggiornare")] int id,
        [Description("Nuovo nome")] string? name = null,
        [Description("Nuovo numero di partita IVA")] string? vatNumber = null,
        [Description("Nuovo codice fiscale")] string? taxCode = null,
        [Description("Nuovo codice SDI")] string? sdiCode = null,
        [Description("Nuovo indirizzo email")] string? email = null,
        [Description("Nuovo indirizzo PEC")] string? pec = null,
        [Description("Nuovo numero di telefono")] string? phone = null,
        [Description("Nuove note")] string? notes = null,
        CancellationToken ct = default)
    {
        var existing = await partyService.GetAsync(id, ct);

        var input = new PartyInput(
            existing.Code,
            name ?? existing.Name,
            existing.IsCustomer, existing.IsSupplier, existing.IsSystemManufacturer,
            vatNumber ?? existing.VatNumber,
            taxCode ?? existing.TaxCode,
            sdiCode ?? existing.SdiCode,
            email ?? existing.Email,
            pec ?? existing.Pec,
            phone ?? existing.Phone,
            existing.PaymentTermId,
            notes ?? existing.Notes);

        var updated = await partyService.UpdateAsync(id, input, ct);
        return MapToSummary(updated);
    }

    private static CustomerSummary MapToSummary(Party p) =>
        new(p.Id, p.Code, p.Name, p.VatNumber, p.Email, p.Phone);
}

/// <summary>
/// Riepilogo sintetico di un cliente.
/// </summary>
public sealed record CustomerSummary(int Id, string Code, string Name, string? VatNumber, string? Email, string? Phone);
