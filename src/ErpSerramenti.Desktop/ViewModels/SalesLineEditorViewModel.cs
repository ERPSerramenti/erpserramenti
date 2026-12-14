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
    private SalesDocumentLine? line;

    /// <summary>
    /// Inizializza la view model per la modifica di una riga esistente.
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

    /// <summary>
    /// Inizializza la view model per la creazione di una nuova riga.
    /// </summary>
    public SalesLineEditorViewModel(
        SalesDocumentService service,
        int documentId,
        bool configured,
        PositionEditorViewModel editor,
        string? presetDescription = null)
    {
        this.service = service;
        this.documentId = documentId;
        line = null;
        IsNew = true;
        IsConfigured = configured;
        Editor = editor;

        Title = configured ? "Nuova posizione" : "Nuova riga: " + (presetDescription ?? "riga libera");

        description = presetDescription ?? "";
        quantity = 1;
        unitPrice = 0;
        unitCost = 0;
        discountPercent = 0;
        priceSummary = "";

        Editor.PropertyChanged += (_, _) => UpdateDrawing();
    }

    /// <summary>Titolo della finestra di modifica.</summary>
    public string Title { get; }

    /// <summary>True se la riga ha una configurazione di posizione.</summary>
    public bool IsConfigured { get; }

    /// <summary>True se la riga è libera (nessuna configurazione).</summary>
    public bool IsFreeLine => !IsConfigured;

    /// <summary>True se si sta creando una nuova riga.</summary>
    public bool IsNew { get; private set; }

    /// <summary>Editor di posizione per la configurazione geometrica.</summary>
    public PositionEditorViewModel Editor { get; }

    /// <summary>True se la riga è stata salvata con successo.</summary>
    public bool Saved { get; private set; }

    /// <summary>Avvisi restituiti dall'ultima operazione di salvataggio.</summary>
    public IReadOnlyList<string> LastWarnings { get; private set; } = [];

    /// <summary>Evento sollevato quando la riga è stata salvata e la finestra può chiudersi.</summary>
    public event EventHandler? CloseRequested;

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

    /// <summary>
    /// Carica i dati della riga: applica la configurazione all'editor e aggiorna il disegno.
    /// </summary>
    public async Task LoadAsync()
    {
        try
        {
            if (IsConfigured)
            {
                await Editor.LoadDataAsync(CancellationToken.None);

                if (line?.Configuration is not null)
                {
                    await Editor.ApplyAsync(line.Configuration, line.Description, line.Quantity);
                }

                if (Editor.ErrorMessage is not null)
                {
                    ErrorMessage = Editor.ErrorMessage;
                }
            }

            UpdateDrawing();
            await RefreshCostsAsync();
            await LoadProductsAsync();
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

            if (IsNew)
            {
                IReadOnlyList<string> newWarnings;

                if (IsConfigured)
                {
                    var config = Editor.Build();
                    if (config is null)
                    {
                        ErrorMessage = Editor.ErrorMessage ?? "La configurazione non è completa.";
                        return;
                    }

                    newWarnings = await service.AddConfiguredLineAsync(
                        documentId, Editor.Description, Editor.QuantityValue, config, ct);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(Description))
                    {
                        ErrorMessage = "Scrivi una descrizione.";
                        return;
                    }

                    await service.AddFreeLineAsync(
                        documentId, Description.Trim(),
                        (int)(Quantity ?? 1m), UnitPrice ?? 0m, UnitCost ?? 0m, ct);

                    newWarnings = [];
                }

                var created = await service.GetAsync(documentId, ct);
                var newLine = created?.Lines.OrderByDescending(l => l.Sequence).FirstOrDefault();

                if (newLine is not null)
                {
                    await SaveProductLinkAsync(newLine.Id, ct);
                }

                if ((DiscountPercent ?? 0m) > 0m && newLine is not null)
                {
                    await service.UpdateLineAsync(
                        documentId, newLine.Id, newLine.Description, newLine.Quantity,
                        newLine.Configuration, DiscountPercent!.Value, ct);
                }

                LastWarnings = newWarnings;
                Saved = true;
                CloseRequested?.Invoke(this, EventArgs.Empty);
                return;
            }

            if (IsConfigured)
            {
                var config = Editor.Build();
                if (config is null)
                {
                    ErrorMessage = Editor.ErrorMessage ?? "La configurazione non è completa.";
                    return;
                }

                var w = await service.UpdateLineAsync(
                    documentId, line!.Id, Editor.Description, Editor.QuantityValue,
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
                    documentId, line!.Id, Description.Trim(),
                    (int)(Quantity ?? 1m), null, DiscountPercent ?? 0m, ct);

                await service.SetLinePriceAsync(
                    documentId, line!.Id, UnitPrice ?? 0m, UnitCost ?? 0m, ct);

                await SaveProductLinkAsync(line!.Id, ct);
            }

            var doc = await service.GetAsync(documentId, ct);
            var updatedLine = doc?.Lines.FirstOrDefault(l => l.Id == line!.Id);
            if (updatedLine is not null)
            {
                line = updatedLine;
                PriceSummary = BuildPriceSummary(updatedLine);
                await RefreshCostsAsync();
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
        DrawingGeometry = Editor.BuildPreviewGeometry(out _);
    }

    private static string BuildPriceSummary(SalesDocumentLine line)
    {
        return $"Prezzo unitario {line.UnitPrice:N2} €  ·  sconto {line.DiscountPercent:N2}%  ·  netto {line.NetUnitPrice:N2} €\n" +
               $"Quantità {line.Quantity}  ·  totale riga {line.LineTotal:N2} €  ·  costo {line.LineCost:N2} €  ·  margine {line.LineMargin:N2} €";
    }
}
