using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Dati di ingresso per la creazione o l'aggiornamento di un prodotto commercializzato.
/// </summary>
/// <param name="Code">Codice del prodotto.</param>
/// <param name="Name">Nome del prodotto.</param>
/// <param name="Unit">Unità di misura.</param>
/// <param name="PurchaseCost">Costo di acquisto.</param>
/// <param name="SalePrice">Prezzo di vendita.</param>
/// <param name="Notes">Note opzionali.</param>
/// <param name="CategoryId">Categoria del prodotto.</param>
/// <param name="Model">Modello della porta.</param>
/// <param name="Finish">Finitura o colore.</param>
/// <param name="OpeningType">Tipo di apertura.</param>
/// <param name="Supplier">Fornitore.</param>
public sealed record TradeProductInput(
    string Code,
    string Name,
    CostUnit Unit,
    decimal PurchaseCost,
    decimal SalePrice,
    string? Notes,
    int? CategoryId = null,
    string? Model = null,
    string? Finish = null,
    DoorOpeningType? OpeningType = null,
    string? Supplier = null);
