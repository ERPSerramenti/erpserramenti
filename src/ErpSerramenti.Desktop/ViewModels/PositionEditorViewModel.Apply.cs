using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

public partial class PositionEditorViewModel
{
    /// <summary>
    /// Riporta nell'editor una configurazione salvata, per modificarla.
    /// </summary>
    /// <param name="configuration">La configurazione salvata da applicare.</param>
    /// <param name="description">La descrizione da impostare.</param>
    /// <param name="quantity">La quantità da impostare.</param>
    public async Task ApplyAsync(PositionConfiguration configuration, string description, int quantity)
    {
        ErrorMessage = null;
        bool missingRequired = false;

        SelectedOpeningType = OpeningTypes.FirstOrDefault(o => o.Id == configuration.OpeningTypeId);
        if (SelectedOpeningType is null)
            missingRequired = true;

        Mirrored = configuration.Mirrored;

        SelectedSystem = Systems.FirstOrDefault(s => s.Id == configuration.SystemId);
        if (SelectedSystem is null)
            missingRequired = true;

        SelectedSystem = Systems.FirstOrDefault(s => s.Id == configuration.SystemId);
        await ProfilesLoading;

        FrameProfile = configuration.FrameProfileId is int frameId
            ? FrameProfiles.FirstOrDefault(p => p.Id == frameId)
            : null;
        if (FrameProfile is null)
            missingRequired = true;

        SashProfile = configuration.SashProfileId is int sashId
            ? SashProfiles.FirstOrDefault(p => p.Id == sashId)
            : null;

        GlazingBeadProfile = configuration.GlazingBeadProfileId is int glazingBeadId
            ? GlazingBeadProfiles.FirstOrDefault(p => p.Id == glazingBeadId)
            : null;

        MullionProfile = configuration.MullionProfileId is int mullionId
            ? MullionProfiles.FirstOrDefault(p => p.Id == mullionId)
            : null;

        SashMullionProfile = configuration.SashMullionProfileId is int sashMullionId
            ? MullionProfiles.FirstOrDefault(p => p.Id == sashMullionId)
            : MullionProfile;

        SelectedGlass = configuration.GlassId is int glassId
            ? Glasses.FirstOrDefault(g => g.Id == glassId)
            : null;
        if (SelectedGlass is null)
            missingRequired = true;

        SelectedFinish = configuration.FinishId is int finishId
            ? Finishes.FirstOrDefault(f => f.Id == finishId)
            : null;

        SelectedHardwareSheet = configuration.HardwareSheetId is int sheetId
            ? HardwareSheets.FirstOrDefault(s => s.Id == sheetId)
            : null;

        WidthMm = configuration.WidthMm;
        HeightMm = configuration.HeightMm;
        HeightRightMm = configuration.HeightRightMm;
        ArchHeightMm = configuration.ArchHeightMm;
        SelectedShape = configuration.Shape;
        Quantity = quantity;

        foreach (var option in Options)
            option.IsSelected = configuration.OptionValueIds.Contains(option.ValueId);

        SetAccessories(configuration.AccessoryIds);

        Description = description;

        // Le misure di piantoni e traversi dipendono da tipologia, misure e profili: vanno dopo.
        ApplyDividerAxes(configuration.DividerAxes);

        // L'altezza maniglia va per ultima: le altezze disponibili dipendono da misure, profili e scheda.
        RefreshHandleHeights();
        if (configuration.HandleHeightMm is decimal handleHeight && HandleHeights.Contains(handleHeight))
            SelectedHandleHeight = handleHeight;

        if (missingRequired)
            ErrorMessage = "Alcuni elementi della configurazione non esistono più o sono disattivati: controlla i campi vuoti.";
    }
}
