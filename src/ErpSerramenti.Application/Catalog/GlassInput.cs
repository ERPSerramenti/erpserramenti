namespace ErpSerramenti.Application.Catalog;

/// <summary>
/// Dati di ingresso per la creazione o l'aggiornamento di un vetro.
/// </summary>
/// <param name="Code">Codice vetro.</param>
/// <param name="Description">Descrizione.</param>
/// <param name="ThicknessMm">Spessore in decimi di millimetro.</param>
/// <param name="Composition">Composizione (es. 4+16+4).</param>
/// <param name="IsInsulatedUnit">Se è un vetrocamera.</param>
/// <param name="Ug">Trasmittanza termica del vetro.</param>
/// <param name="G">Fattore g solare.</param>
/// <param name="Rw">Abbattimento acustico in dB.</param>
/// <param name="ManufacturerId">Identificativo del produttore.</param>
public record GlassInput(
    string Code,
    string Description,
    decimal ThicknessMm,
    string? Composition,
    bool IsInsulatedUnit,
    decimal? Ug,
    decimal? G,
    int? Rw,
    int? ManufacturerId);
