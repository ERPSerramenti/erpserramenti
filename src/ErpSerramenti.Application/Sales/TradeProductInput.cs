using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;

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
public sealed record TradeProductInput(
    string Code,
    string Name,
    CostUnit Unit,
    decimal PurchaseCost,
    decimal SalePrice,
    string? Notes);
