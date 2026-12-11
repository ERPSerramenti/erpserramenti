using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Configurazione di una posizione (tipologia di apertura, sistema, profili, vetri, finiture, opzioni e accessori).
/// </summary>
public sealed record PositionConfiguration
{
    /// <summary>Identificatore della tipologia di apertura.</summary>
    public int OpeningTypeId { get; init; }

    /// <summary>True se la tipologia è specchiata (le tipologie sono disegnate destre: specchiata = sinistra).</summary>
    public bool Mirrored { get; init; }

    /// <summary>Altezza maniglia scelta in mm (dagli articoli della scheda ferramenta), null se non scelta.</summary>
    public decimal? HandleHeightMm { get; init; }

    /// <summary>Identificatore del sistema.</summary>
    public int SystemId { get; init; }

    /// <summary>Larghezza in millimetri.</summary>
    public int WidthMm { get; init; }

    /// <summary>Altezza in millimetri.</summary>
    public int HeightMm { get; init; }

    /// <summary>Forma della finestra.</summary>
    public ErpSerramenti.Domain.Technical.WindowShape Shape { get; init; }

    /// <summary>Altezza a destra in mm per la forma inclinata (HeightMm è l'altezza a sinistra).</summary>
    public int? HeightRightMm { get; init; }

    /// <summary>Altezza a destra se la finestra è inclinata, altrimenti null.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int? SlantedHeightRightMm =>
        Shape == ErpSerramenti.Domain.Technical.WindowShape.Slanted && HeightRightMm is int hr && hr != HeightMm ? hr : null;

    /// <summary>Altezza in chiave scritta per l'arco ribassato (HeightMm è l'altezza ai lati).</summary>
    public int? ArchHeightMm { get; init; }

    /// <summary>Altezza totale in chiave se la finestra è ad arco, altrimenti null. Per il tutto sesto vale altezza ai lati + metà larghezza.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int? ArchTotalHeightMm => Shape switch
    {
        ErpSerramenti.Domain.Technical.WindowShape.RoundArch => HeightMm + (int)Math.Round(WidthMm / 2m, MidpointRounding.AwayFromZero),
        ErpSerramenti.Domain.Technical.WindowShape.SegmentalArch when ArchHeightMm is int ah && ah > HeightMm => ah,
        _ => null
    };

    /// <summary>Forma che vale davvero per calcolo e prezzo (rettangolare se mancano le misure della forma).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ErpSerramenti.Domain.Technical.WindowShape EffectiveShape =>
        SlantedHeightRightMm is not null || ArchTotalHeightMm is not null ? Shape : ErpSerramenti.Domain.Technical.WindowShape.Rectangle;

    /// <summary>Altezza massima della finestra: per l'inclinata il lato più alto, per l'arco l'altezza in chiave.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int MaxHeightMm => Math.Max(HeightMm, ArchTotalHeightMm ?? SlantedHeightRightMm ?? HeightMm);

    /// <summary>Identificatore del profilo telaio.</summary>
    public int FrameProfileId { get; init; }

    /// <summary>Identificatore del profilo anta (opzionale).</summary>
    public int? SashProfileId { get; init; }

    /// <summary>Identificatore del profilo di chiusura vetro (opzionale).</summary>
    public int? GlazingBeadProfileId { get; init; }

    /// <summary>Identificatore del profilo montante (opzionale).</summary>
    public int? MullionProfileId { get; init; }

    /// <summary>Profilo di piantoni e traversi dentro le ante (null se le ante non sono divise).</summary>
    public int? SashMullionProfileId { get; init; }

    /// <summary>
    /// Quote in asse di piantoni e traversi inserite dall'utente, per chiave della geometria.
    /// Un gruppo senza tutte le quote si ripartisce in parti uguali.
    /// </summary>
    public Dictionary<string, decimal>? DividerAxes { get; init; }

    /// <summary>Sovrapposizione anta-telaio in millimetri.</summary>
    [Obsolete("Il sormonto centrale ora viene dal profilo anta.")]
    public decimal SashMeetingOverlapMm { get; init; }

    /// <summary>Identificatore del vetro.</summary>
    public int GlassId { get; init; }

    /// <summary>Identificatore della finitura (opzionale).</summary>
    public int? FinishId { get; init; }

    /// <summary>Identificatori dei valori opzione selezionati.</summary>
    public IReadOnlyList<int> OptionValueIds { get; init; } = [];

    /// <summary>Identificatori degli accessori selezionati.</summary>
    public IReadOnlyList<int> AccessoryIds { get; init; } = [];

    /// <summary>Scheda ferramenta scelta per la riga; null = quella proposta per tipologia e sistema.</summary>
    public int? HardwareSheetId { get; init; }

    /// <summary>
    /// Valida la configurazione: le misure dimensionali devono essere maggiori di zero.
    /// </summary>
    /// <exception cref="DomainException">Se una misura non è valida.</exception>
    public void Validate()
    {
        if (WidthMm <= 0)
            throw new DomainException("La larghezza deve essere maggiore di zero.");
        if (HeightMm <= 0)
            throw new DomainException("L'altezza deve essere maggiore di zero.");
        if (Shape == ErpSerramenti.Domain.Technical.WindowShape.Slanted && HeightRightMm is not > 0)
            throw new DomainException("Per la finestra inclinata scrivi l'altezza a destra.");
        if (Shape == ErpSerramenti.Domain.Technical.WindowShape.SegmentalArch && (ArchHeightMm is null || ArchHeightMm <= HeightMm))
            throw new DomainException("Per l'arco ribassato scrivi l'altezza in chiave, maggiore dell'altezza ai lati.");
    }
}
