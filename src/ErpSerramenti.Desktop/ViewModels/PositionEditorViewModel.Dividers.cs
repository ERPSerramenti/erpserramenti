using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Una riga della griglia misure: un piantone o traverso con la sua quota in asse.
/// </summary>
public sealed partial class DividerRowViewModel : ObservableObject
{
    private readonly Action<DividerRowViewModel> onEdited;
    private bool suppress;

    public DividerRowViewModel(DividerAxis axis, Action<DividerRowViewModel> onEdited)
    {
        this.onEdited = onEdited;
        Key = axis.Key;
        Group = axis.Group;
        Label = axis.Label;
        isCustom = axis.IsCustom;
        Hint = axis.IsSash
            ? (axis.IsVertical ? "in asse dal bordo sinistro dell'anta" : "in asse dal bordo in basso dell'anta")
            : (axis.IsVertical ? "in asse dal bordo sinistro del telaio" : "in asse dal bordo in basso del telaio");
        suppress = true;
        Value = axis.AxisMm;
        suppress = false;
    }

    /// <summary>Chiave della quota nella geometria.</summary>
    public string Key { get; }

    /// <summary>Gruppo di divisioni che si misurano insieme.</summary>
    public string Group { get; }

    /// <summary>Etichetta, per esempio "Traverso 1 anta 2".</summary>
    public string Label { get; }

    /// <summary>Da dove si misura.</summary>
    public string Hint { get; }

    /// <summary>True se la quota è inserita a mano (si può tornare alle parti uguali).</summary>
    [ObservableProperty]
    private bool isCustom;

    /// <summary>Aggiorna quota e stato senza segnalarlo come modifica dell'utente.</summary>
    public void Update(DividerAxis axis)
    {
        suppress = true;
        if (Value != axis.AxisMm)
            Value = axis.AxisMm;
        IsCustom = axis.IsCustom;
        suppress = false;
    }

    /// <summary>Quota in asse in mm.</summary>
    [ObservableProperty]
    private decimal? value;

    partial void OnValueChanged(decimal? value)
    {
        if (!suppress)
            onEdited(this);
    }
}

/// <summary>
/// Misure di piantoni e traversi (del telaio e delle ante) nella posizione.
/// </summary>
public partial class PositionEditorViewModel
{
    /// <summary>Quote inserite a mano, solo dei gruppi personalizzati.</summary>
    private readonly Dictionary<string, decimal> customAxes = [];

    private bool refreshingDividers;

    /// <summary>Righe della griglia misure di piantoni e traversi.</summary>
    public ObservableCollection<DividerRowViewModel> DividerRows { get; } = [];

    /// <summary>Profilo di piantoni e traversi dentro le ante.</summary>
    [ObservableProperty]
    private Profile? sashMullionProfile;

    /// <summary>Messaggio sulle misure (per esempio quote non valide).</summary>
    [ObservableProperty]
    private string? dividerHint;

    /// <summary>True se la tipologia ha piantoni o traversi (telaio o ante).</summary>
    public bool HasDividers => DividerRows.Count > 0;

    /// <summary>True se la tipologia ha ante divise: serve il profilo del traverso anta.</summary>
    public bool HasSashGrids => SelectedOpeningType?.Layout is { } layout && LayoutHasSashGrids(layout);

    /// <summary>Quote inserite a mano, da salvare nella configurazione (null se nessuna).</summary>
    private Dictionary<string, decimal>? CustomAxesForConfiguration =>
        customAxes.Count > 0 ? new Dictionary<string, decimal>(customAxes) : null;

    private static bool LayoutHasSashGrids(FrameZone zone) =>
        zone.SashGrids.Any(g => g.HasDividers) || zone.Children.Any(LayoutHasSashGrids);

    /// <summary>
    /// Geometria della posizione con le misure e i profili scelti, per il disegno e i controlli.
    /// </summary>
    public WindowGeometry? BuildPreviewGeometry(out string? error) =>
        WithCornerJoints(Drawing.GeometryPreview.TryBuild(
            SelectedOpeningType?.Layout,
            Openings,
            WidthMm ?? 0m,
            HeightMm ?? 0m,
            FrameProfile?.Dimensions.FaceWidth ?? 70m,
            MullionProfile?.Dimensions.FaceWidth ?? 80m,
            SashProfile?.Dimensions.Overlap ?? 8m,
            SashProfile?.MeetingOverlapMm ?? 0m,
            Mirrored,
            SashProfile?.Dimensions.FaceWidth ?? 75m,
            SashMullionProfile?.Dimensions.FaceWidth ?? MullionProfile?.Dimensions.FaceWidth ?? 60m,
            customAxes,
            out error,
            HeightRightForGeometry,
            ArchHeightForGeometry));

    // Il disegno mostra se gli angoli di telaio e anta sono a 45° o a 90°
    private WindowGeometry? WithCornerJoints(WindowGeometry? geometry) =>
        geometry is null ? null : geometry with
        {
            FrameCornerJoint = FrameProfile?.CornerJoint ?? ErpSerramenti.Domain.Profiles.CornerJoint.Miter45,
            SashCornerJoint = SashProfile?.CornerJoint ?? ErpSerramenti.Domain.Profiles.CornerJoint.Miter45,
        };

    /// <summary>Torna alle parti uguali per il gruppo della riga.</summary>
    [RelayCommand]
    private void EqualParts(DividerRowViewModel? row)
    {
        if (row is null) return;
        foreach (var key in customAxes.Keys.Where(k => k.StartsWith(row.Group + "|", StringComparison.Ordinal)).ToList())
            customAxes.Remove(key);
        RefreshDividers();
    }

    /// <summary>Riparte da zero con le misure (nuova tipologia).</summary>
    private void ResetDividers()
    {
        customAxes.Clear();
        RefreshDividers();
    }

    /// <summary>Ricalcola le quote mostrate nella griglia.</summary>
    private void RefreshDividers()
    {
        if (refreshingDividers) return;
        refreshingDividers = true;
        try
        {
            var geometry = BuildPreviewGeometry(out var error);
            if (geometry is null)
            {
                DividerHint = error;
                if (error is null)
                    DividerRows.Clear();
            }
            else
            {
                DividerHint = null;
                // Le quote di gruppi che non esistono più non valgono
                var keys = geometry.Axes.Select(a => a.Key).ToHashSet();
                foreach (var stale in customAxes.Keys.Where(k => !keys.Contains(k)).ToList())
                    customAxes.Remove(stale);

                // Stesse righe: si aggiornano al loro posto (così il campo che si sta scrivendo resta attivo)
                if (DividerRows.Select(r => r.Key).SequenceEqual(geometry.Axes.Select(a => a.Key)))
                {
                    for (int i = 0; i < DividerRows.Count; i++)
                        DividerRows[i].Update(geometry.Axes[i]);
                }
                else
                {
                    DividerRows.Clear();
                    foreach (var axis in geometry.Axes)
                        DividerRows.Add(new DividerRowViewModel(axis, OnDividerEdited));
                }
            }
        }
        finally
        {
            refreshingDividers = false;
        }

        OnPropertyChanged(nameof(HasDividers));
        OnPropertyChanged(nameof(HasSashGrids));
    }

    /// <summary>Una quota cambiata a mano: tutto il suo gruppo diventa personalizzato.</summary>
    private void OnDividerEdited(DividerRowViewModel row)
    {
        foreach (var r in DividerRows.Where(r => r.Group == row.Group))
        {
            if (r.Value is decimal v)
                customAxes[r.Key] = v;
        }
        RefreshDividers();
    }

    /// <summary>Riprende le quote salvate nella configurazione.</summary>
    private void ApplyDividerAxes(IReadOnlyDictionary<string, decimal>? axes)
    {
        customAxes.Clear();
        if (axes is not null)
        {
            foreach (var (k, v) in axes)
                customAxes[k] = v;
        }
        RefreshDividers();
    }
}
