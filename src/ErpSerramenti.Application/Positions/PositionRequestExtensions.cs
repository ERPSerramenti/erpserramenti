using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Positions;

/// <summary>Conversione della configurazione salvata di una posizione nella richiesta di calcolo.</summary>
public static class PositionRequestExtensions
{
    /// <summary>Crea la richiesta di calcolo dalla configurazione, alla data del documento.</summary>
    public static PositionRequest ToRequest(this PositionConfiguration c, DateOnly date) =>
        new(c.OpeningTypeId, c.SystemId, c.WidthMm, c.HeightMm,
            c.FrameProfileId, c.SashProfileId, c.GlazingBeadProfileId, c.MullionProfileId,
            c.GlassId, c.FinishId, c.OptionValueIds, c.AccessoryIds, date,
            c.HardwareSheetId, c.Mirrored, c.HandleHeightMm,
            c.SashMullionProfileId, c.DividerAxes, c.SlantedHeightRightMm, c.ArchTotalHeightMm);
}
