using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ErpSerramenti.Desktop.ViewModels;

public partial class PositionEditorViewModel
{
    /// <summary>
    /// Elenco delle altezze maniglia disponibili dalla scheda ferramenta selezionata.
    /// </summary>
    public ObservableCollection<decimal> HandleHeights { get; } = [];

    [ObservableProperty]
    private decimal? selectedHandleHeight;

    [ObservableProperty]
    private string? handleHeightHint;

    private void RefreshHandleHeights()
    {
        HandleHeights.Clear();

        if (SelectedOpeningType is null || SelectedHardwareSheet is null)
        {
            HandleHeightHint = SelectedHardwareSheet is null
                ? "Scegli la scheda ferramenta per vedere le altezze maniglia."
                : null;
            SelectedHandleHeight = null;
            return;
        }

        var geometry = Drawing.GeometryPreview.Build(
            SelectedOpeningType.Layout,
            Openings,
            WidthMm ?? 0,
            HeightMm ?? 0,
            FrameProfile?.Dimensions.FaceWidth ?? 0,
            MullionProfile?.Dimensions.FaceWidth ?? 0,
            SashProfile?.Dimensions.Overlap ?? 0,
            SashProfile?.MeetingOverlapMm ?? 0,
            Mirrored);

        if (geometry is null)
        {
            HandleHeightHint = "Imposta misure e profili: servono per calcolare l'altezza dell'anta.";
            return;
        }

        var sashesWithHandle = geometry.Sashes.Where(s => s.HasHandle).ToList();

        if (sashesWithHandle.Count == 0)
        {
            HandleHeightHint = "Questa tipologia non ha ante con maniglia.";
            SelectedHandleHeight = null;
            return;
        }

        var limit = sashesWithHandle.Min(s => s.Rect.Height);

        var distinctOpeningIds = sashesWithHandle
            .Select(s => s.OpeningId)
            .Distinct()
            .ToList();

        var heights = distinctOpeningIds
            .SelectMany(id => SelectedHardwareSheet.ItemsFor(id))
            .Where(item => item.HandleHeightMm is not null && item.HandleHeightMm <= limit)
            .Select(item => item.HandleHeightMm!.Value)
            .Distinct()
            .OrderBy(h => h)
            .ToList();

        foreach (var h in heights)
            HandleHeights.Add(h);

        if (heights.Count == 0)
            HandleHeightHint = $"Nessuna altezza maniglia negli articoli della scheda fino a {limit:0} mm (altezza anta).";
        else
            HandleHeightHint = $"Altezze dagli articoli della scheda, fino a {limit:0} mm (altezza anta).";

        if (SelectedHandleHeight is null || !HandleHeights.Contains(SelectedHandleHeight.Value))
            SelectedHandleHeight = HandleHeights.Count > 0 ? HandleHeights[0] : null;
    }
}
