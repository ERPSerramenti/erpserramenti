namespace ErpSerramenti.Application.Positions;

/// <summary>
/// Rappresenta la richiesta di calcolo di una posizione (finestra configurata).
/// </summary>
/// <param name="OpeningTypeId">Identificativo del tipo di apertura.</param>
/// <param name="SystemId">Identificativo del sistema di profili.</param>
/// <param name="WidthMm">Larghezza della finestra in millimetri.</param>
/// <param name="HeightMm">Altezza della finestra in millimetri.</param>
/// <param name="FrameProfileId">Identificativo del profilo telaio.</param>
/// <param name="SashProfileId">Identificativo del profilo anta (opzionale).</param>
/// <param name="GlazingBeadProfileId">Identificativo del profilo battente vetro (opzionale).</param>
/// <param name="MullionProfileId">Identificativo del profilo montante (opzionale).</param>
/// <param name="GlassId">Identificativo del vetro.</param>
/// <param name="FinishId">Identificativo della finitura (opzionale).</param>
/// <param name="SelectedOptionValueIds">Identificativi dei valori opzione selezionati.</param>
/// <param name="AccessoryIds">Identificativi degli accessori selezionati.</param>
/// <param name="Date">Data di riferimento per i costi.</param>
/// <param name="Mirrored">True per specchiare la tipologia (da destra a sinistra).</param>
/// <param name="HandleHeightMm">Altezza maniglia scelta in mm (null = nessuna scelta).</param>
public sealed record PositionRequest(
    int OpeningTypeId,
    int SystemId,
    int WidthMm,
    int HeightMm,
    int FrameProfileId,
    int? SashProfileId,
    int? GlazingBeadProfileId,
    int? MullionProfileId,
    int GlassId,
    int? FinishId,
    IReadOnlyList<int> SelectedOptionValueIds,
    IReadOnlyList<int> AccessoryIds,
    DateOnly Date,
    int? HardwareSheetId = null,
    bool Mirrored = false,
    decimal? HandleHeightMm = null,
    int? SashMullionProfileId = null,
    IReadOnlyDictionary<string, decimal>? DividerAxes = null,
    int? HeightRightMm = null,
    int? ArchHeightMm = null)
{
    /// <summary>Altezza massima: per la finestra inclinata il lato più alto.</summary>
    public int MaxHeightMm => Math.Max(HeightMm, ArchHeightMm ?? HeightRightMm ?? HeightMm);
}
