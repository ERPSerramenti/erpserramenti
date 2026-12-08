using ErpSerramenti.Domain.Catalog;

namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Dati di ingresso per la creazione o l'aggiornamento di un articolo.
/// </summary>
/// <param name="Code">Codice articolo.</param>
/// <param name="Description">Descrizione.</param>
/// <param name="Category">Categoria.</param>
/// <param name="Unit">Unità di misura.</param>
/// <param name="SupplierId">Identificativo del fornitore.</param>
/// <param name="SupplierCode">Codice fornitore.</param>
public record ArticleInput(
    string Code,
    string Description,
    ArticleCategory Category,
    CostUnit Unit,
    int? SupplierId,
    string? SupplierCode);
