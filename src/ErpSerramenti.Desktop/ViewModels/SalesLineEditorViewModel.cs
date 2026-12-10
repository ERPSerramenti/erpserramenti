using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// View model della finestra di modifica di una riga di preventivo/ordine.
/// </summary>
public sealed partial class SalesLineEditorViewModel : ViewModelBase
{
    private readonly SalesDocumentService service;
    private readonly int documentId;
    private readonly SalesDocumentLine line;

    /// <summary>
    /// Inizializza la view model con i dati della riga e il riferimento all'editor di posizione.
    /// </summary>
    public SalesLineEditorViewModel(
        SalesDocumentService service,
        int documentId,
        SalesDocumentLine line,
        PositionEditorViewModel editor)
    {
        this.service = service;
        this.documentId = documentId;
        this.line = line;
        Editor = editor;

        Title = $"Riga {line.Sequence}: {line.Description}";
        IsConfigured = line.Configuration is not null;

        description = line.Description;
        quantity = line.Quantity;
        unitPrice = line.UnitPrice;
        unitCost = line.UnitCost;
        discountPercent = line.DiscountPercent;
        priceSummary = BuildPriceSummary(line);

        Editor.PropertyChanged += (_, _) => UpdateDrawing();
    }

    /// <summary>Titolo della finestra di modifica.</summary>
    public string Title { get; }

    /// <summary>True se la riga ha una configurazione di posizione.</summary>
    public bool IsConfigured { get; }

    /// <summary>True se la riga è libera (nessuna configurazione).</summary>
    public bool IsFreeLine => !IsConfigured;

    /// <summary>Editor di posizione per la configurazione geometrica.</summary>
    public PositionEditorViewModel Editor { get; }

    [ObservableProperty]
    private string description;

    [ObservableProperty]
    private decimal? quantity;

    [ObservableProperty]
    private decimal? unitPrice;

    [ObservableProperty]
    private decimal? unitCost;

    [ObservableProperty]
    private decimal? discountPercent;

    [ObservableProperty]
    private string priceSummary = "";

    /// <summary>Geometria della finestra da disegnare.</summary>
    [ObservableProperty]
    private ErpSerramenti.Calc.Bom.WindowGeometry? drawingGeometry;

    /// <summary>Altezza maniglia per il disegno (null = a metà anta).</summary>
    [ObservableProperty]
    private double? drawingHandleHeightMm;

    [ObservableProperty]
    private double sashFaceMm = 80;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? warnings;

    [ObservableProperty]
    private string? statusMessage;

    /// <summary>True se la riga è stata salvata con successo.</summary>
    public bool Saved { get; private set; }

    /// <summary>
    /// Carica i dati della riga: applica la configurazione all'editor e aggiorna il disegno.
    /// </summary>
    public async Task LoadAsync()
    {
        try
        {
            if (IsConfigured && line.Configuration is not null)
            {
                await Editor.LoadDataAsync(CancellationToken.None);
                await Editor.ApplyAsync(line.Configuration, line.Description, line.Quantity);

                if (Editor.ErrorMessage is not null)
                {
                    ErrorMessage = Editor.ErrorMessage;
                }
            }

            UpdateDrawing();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Salva la riga sul server e aggiorna il riepilogo prezzi.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        Warnings = null;

        try
        {
            var ct = CancellationToken.None;

            if (IsConfigured)
            {
                var config = Editor.Build();
                if (config is null)
                {
                    ErrorMessage = Editor.ErrorMessage ?? "La configurazione non è completa.";
                    return;
                }

                var w = await service.UpdateLineAsync(
                    documentId, line.Id, Editor.Description, Editor.QuantityValue,
                    config, DiscountPercent ?? 0m, ct);

                Warnings = w.Count > 0 ? string.Join("\n", w) : null;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(Description))
                {
                    ErrorMessage = "Scrivi una descrizione.";
                    return;
                }

                await service.UpdateLineAsync(
                    documentId, line.Id, Description.Trim(),
                    (int)(Quantity ?? 1m), null, DiscountPercent ?? 0m, ct);

                await service.SetLinePriceAsync(
                    documentId, line.Id, UnitPrice ?? 0m, UnitCost ?? 0m, ct);
            }

            var doc = await service.GetAsync(documentId, ct);
            var updatedLine = doc?.Lines.FirstOrDefault(l => l.Id == line.Id);
            if (updatedLine is not null)
            {
                PriceSummary = BuildPriceSummary(updatedLine);
            }

            Saved = true;
            StatusMessage = "Riga salvata.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private void UpdateDrawing()
    {
        SashFaceMm = (double)(Editor.SashProfile?.Dimensions.FaceWidth ?? 75m);
        DrawingHandleHeightMm = (double?)Editor.SelectedHandleHeight;
        DrawingGeometry = ErpSerramenti.Desktop.Drawing.GeometryPreview.Build(
            Editor.SelectedOpeningType?.Layout,
            Editor.Openings,
            Editor.WidthMm ?? 0m,
            Editor.HeightMm ?? 0m,
            Editor.FrameProfile?.Dimensions.FaceWidth ?? 70m,
            Editor.MullionProfile?.Dimensions.FaceWidth ?? 80m,
            Editor.SashProfile?.Dimensions.Overlap ?? 8m,
            Editor.SashProfile?.MeetingOverlapMm ?? 0m,
            Editor.Mirrored);
    }

    private static string BuildPriceSummary(SalesDocumentLine line)
    {
        return $"Prezzo unitario {line.UnitPrice:N2} €  ·  sconto {line.DiscountPercent:N2}%  ·  netto {line.NetUnitPrice:N2} €\n" +
               $"Quantità {line.Quantity}  ·  totale riga {line.LineTotal:N2} €  ·  costo {line.LineCost:N2} €  ·  margine {line.LineMargin:N2} €";
    }
}
