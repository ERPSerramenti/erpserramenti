using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Dati necessari per la stampa PDF di un documento di vendita.
/// LineImages: immagine principale (JPEG) del prodotto collegato alla riga, per Id della riga.
/// </summary>
public sealed record SalesDocumentPrintData(
    SalesDocument Document,
    Party Customer,
    CompanyProfile? Company,
    IReadOnlyDictionary<int, PositionPrintDetail>? Positions = null,
    IReadOnlyDictionary<int, byte[]>? LineImages = null);
