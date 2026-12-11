using System.Collections.ObjectModel;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Production;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Cutting;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>Riga della lista ordini in produzione.</summary>
public sealed class ProductionOrderRow(SalesDocument document, string customer)
{
    /// <summary>Documento di vendita sottostante.</summary>
    public SalesDocument Document { get; } = document;

    /// <summary>Numero visualizzato del documento.</summary>
    public string Number => Document.DisplayNumber;

    /// <summary>Data formattata in italiano.</summary>
    public string Date => Document.Date.ToString("dd/MM/yyyy");

    /// <summary>Nome del cliente.</summary>
    public string Customer { get; } = customer;

    /// <summary>Riferimento del documento.</summary>
    public string Reference => Document.Reference ?? "";

    /// <summary>Etichetta leggibile dello stato.</summary>
    public string StatusLabel => EnumDisplayConverter.Label(Document.Status);

    /// <summary>Numero totale di serramenti (righe con configurazione).</summary>
    public int Windows => Document.Lines
        .Where(l => l.Configuration is not null)
        .Sum(l => l.Quantity);
}

/// <summary>ViewModel della pagina Produzione.</summary>
public partial class ProductionViewModel : ViewModelBase, ILoadablePage
{
    private readonly SalesDocumentService documents;
    private readonly PartyService parties;
    private readonly CuttingReportService cutting;
    private readonly ICuttingReportPdfRenderer cuttingRenderer;
    private readonly GlassReportService glass;
    private readonly IGlassReportPdfRenderer glassRenderer;
    private readonly AccessoryReportService accessoryReport;
    private readonly IAccessoryReportPdfRenderer accessoryRenderer;
    private readonly ArcReportService arcReport;
    private readonly IArcReportPdfRenderer arcRenderer;
    private IReadOnlyList<SalesDocument> allDocuments = [];

    /// <summary>Collezione di righe ordine filtrate.</summary>
    public ObservableCollection<ProductionOrderRow> Orders { get; } = [];

    [ObservableProperty]
    private ProductionOrderRow? selectedOrder;

    [ObservableProperty]
    private string searchText = "";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? infoMessage;

    [ObservableProperty]
    private decimal bladeKerfMm = 3m;

    [ObservableProperty]
    private decimal headTrimMm = 10m;

    [ObservableProperty]
    private decimal minReusableOffcutMm = 500m;

    /// <summary>True se c'è un ordine selezionato.</summary>
    public bool HasSelection => SelectedOrder is not null;

    partial void OnSelectedOrderChanged(ProductionOrderRow? value)
        => OnPropertyChanged(nameof(HasSelection));

    /// <summary>Costruttore.</summary>
    public ProductionViewModel(
        SalesDocumentService documents,
        PartyService parties,
        CuttingReportService cutting,
        ICuttingReportPdfRenderer cuttingRenderer,
        GlassReportService glass,
        IGlassReportPdfRenderer glassRenderer,
        AccessoryReportService accessoryReport,
        IAccessoryReportPdfRenderer accessoryRenderer,
        ArcReportService arcReport,
        IArcReportPdfRenderer arcRenderer)
    {
        this.documents = documents;
        this.parties = parties;
        this.cutting = cutting;
        this.cuttingRenderer = cuttingRenderer;
        this.glass = glass;
        this.glassRenderer = glassRenderer;
        this.accessoryReport = accessoryReport;
        this.arcReport = arcReport;
        this.arcRenderer = arcRenderer;
        this.accessoryRenderer = accessoryRenderer;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        ErrorMessage = null;
        try
        {
            var customers = await parties.SearchAsync(
                null, PartyRoleFilter.Customers, true, CancellationToken.None);
            var customerMap = customers.ToDictionary(c => c.Id, c => c.Name);

            allDocuments = await documents.ListAsync(
                SalesDocumentKind.Order, CancellationToken.None);

            RebuildRows(customerMap);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    partial void OnSearchTextChanged(string value) => RebuildRows();

    private void RebuildRows(IReadOnlyDictionary<int, string>? customerMap = null)
    {
        if (customerMap is null)
        {
            // Ricostruisci la mappa dai dati già caricati (chiamata da OnSearchTextChanged)
            // Per semplicità teniamo una cache interna.
            customerMap = cachedCustomerMap;
        }
        else
        {
            cachedCustomerMap = customerMap;
        }

        var previousId = SelectedOrder?.Document.Id;

        var query = allDocuments.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var lower = SearchText.Trim().ToLowerInvariant();
            query = query.Where(d =>
                d.DisplayNumber.Contains(lower, StringComparison.OrdinalIgnoreCase) ||
                (d.Reference?.Contains(lower, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (customerMap.TryGetValue(d.CustomerId, out var name) &&
                 name.Contains(lower, StringComparison.OrdinalIgnoreCase)));
        }

        var rows = query
            .OrderByDescending(d => d.Date)
            .ThenByDescending(d => d.DisplayNumber, StringComparer.OrdinalIgnoreCase)
            .Select(d => new ProductionOrderRow(d,
                customerMap.TryGetValue(d.CustomerId, out var n) ? n : ""))
            .ToList();

        Orders.Clear();
        foreach (var row in rows)
            Orders.Add(row);

        SelectedOrder = rows.FirstOrDefault(r => r.Document.Id == previousId);
    }

    private IReadOnlyDictionary<int, string> cachedCustomerMap = new Dictionary<int, string>();

    /// <summary>Genera il PDF di ottimizzazione taglio per l'ordine selezionato.</summary>
    public async Task<(string FileName, byte[] Content)?> RenderCuttingPdfAsync()
    {
        if (SelectedOrder is null)
        {
            ErrorMessage = "Seleziona un ordine.";
            return null;
        }

        if (SelectedOrder.Windows == 0)
        {
            ErrorMessage = "L'ordine non ha posizioni di serramento.";
            return null;
        }

        ErrorMessage = null;
        try
        {
            var settings = new CuttingSettings(BladeKerfMm, HeadTrimMm, MinReusableOffcutMm);
            var report = await cutting.BuildAsync(
                SelectedOrder.Document.Id, settings, CancellationToken.None);
            var bytes = cuttingRenderer.Render(report);

            InfoMessage = report.Warnings.Count == 0
                ? null
                : string.Join("\n", report.Warnings);

            var safeName = SelectedOrder.Number.Replace('/', '-');
            return ($"Taglio-{safeName}.pdf", bytes);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
    }

    /// <summary>Genera il PDF della distinta vetri per l'ordine selezionato.</summary>
    public async Task<(string FileName, byte[] Content)?> RenderGlassPdfAsync()
    {
        if (SelectedOrder is null)
        {
            ErrorMessage = "Seleziona un ordine.";
            return null;
        }

        if (SelectedOrder.Windows == 0)
        {
            ErrorMessage = "L'ordine non ha posizioni di serramento.";
            return null;
        }

        ErrorMessage = null;
        try
        {
            var report = await glass.BuildAsync(
                SelectedOrder.Document.Id, CancellationToken.None);
            var bytes = glassRenderer.Render(report);

            InfoMessage = report.Warnings.Count == 0
                ? null
                : string.Join("\n", report.Warnings);

            var safeName = SelectedOrder.Number.Replace('/', '-');
            return ($"Vetri-{safeName}.pdf", bytes);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
    }

    /// <summary>Genera il PDF della distinta accessori per l'ordine selezionato.</summary>
    public async Task<(string FileName, byte[] Content)?> RenderAccessoryPdfAsync()
    {
        if (SelectedOrder is null)
        {
            ErrorMessage = "Seleziona un ordine.";
            return null;
        }

        if (SelectedOrder.Windows == 0)
        {
            ErrorMessage = "L'ordine non ha posizioni di serramento.";
            return null;
        }

        ErrorMessage = null;
        try
        {
            var report = await accessoryReport.BuildAsync(
                SelectedOrder.Document.Id, CancellationToken.None);
            var bytes = accessoryRenderer.Render(report);

            InfoMessage = report.Warnings.Count == 0
                ? null
                : string.Join("\n", report.Warnings);

            var safeName = SelectedOrder.Number.Replace('/', '-');
            return ($"Accessori-{safeName}.pdf", bytes);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
    }

    /// <summary>Genera il PDF della stampa archi per l'ordine selezionato.</summary>
    public async Task<(string FileName, byte[] Content)?> RenderArcPdfAsync()
    {
        if (SelectedOrder is null)
        {
            ErrorMessage = "Seleziona un ordine.";
            return null;
        }

        if (SelectedOrder.Windows == 0)
        {
            ErrorMessage = "L'ordine non ha posizioni di serramento.";
            return null;
        }

        ErrorMessage = null;
        try
        {
            var report = await arcReport.BuildAsync(
                SelectedOrder.Document.Id, CancellationToken.None);
            var bytes = arcRenderer.Render(report);

            InfoMessage = report.Warnings.Count == 0
                ? null
                : string.Join("\n", report.Warnings);

            var safeName = SelectedOrder.Number.Replace('/', '-');
            return ($"Archi-{safeName}.pdf", bytes);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
    }
}
