using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Dati di ingresso per la creazione o aggiornamento di una finitura.
/// </summary>
/// <param name="Code">Codice univoco della finitura.</param>
/// <param name="Name">Nome descrittivo.</param>
/// <param name="Type">Tipologia di finitura.</param>
/// <param name="Side">Lato di applicazione.</param>
/// <param name="ColorReference">Riferimento colore (opzionale).</param>
/// <param name="CostUnit">Unità di misura del costo.</param>
/// <param name="CostAmount">Importo del costo.</param>
/// <param name="SalesSurchargePercent">Percentuale di maggiorazione per la vendita.</param>
public sealed record FinishInput(
    string Code,
    string Name,
    FinishType Type,
    FinishSide Side,
    string? ColorReference,
    CostUnit CostUnit,
    decimal CostAmount,
    decimal SalesSurchargePercent);
