using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Parties;
using System.Collections.ObjectModel;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione dei preventivi e ordini.
/// </summary>
public partial class SalesDocumentsViewModel : ViewModelBase, ILoadablePage
{
    private readonly SalesDocumentService service;
    private readonly SalesDocumentPrintService printService;
    private readonly PartyService parties;
    private readonly PriceListService priceLists;

    /// <summary>
    /// Editor di posizioni per finestre configurate.
    /// </summary>
    public PositionEditorViewModel Editor { get; }

    private readonly Func<PositionEditorViewModel> editorFactory;

    /// <summary>
    /// Collezione dei documenti visualizzati.
    /// </summary>
    public ObservableCollection<SalesDocument> Items { get; } = [];

    /// <summary>
    /// Collezione dei clienti disponibili.
    /// </summary>
    public ObservableCollection<Party> CustomerList { get; } = [];

    /// <summary>
    /// Collezione dei listini disponibili.
    /// </summary>
    public ObservableCollection<PriceList> PriceListList { get; } = [];

    /// <summary>
    /// Opzioni per il filtro del tipo documento.
    /// </summary>
    public IReadOnlyList<string> FilterOptions { get; } = ["Tutti", "Preventivi", "Ordini"];

    /// <summary>
    /// Valori enum per il filtro del tipo documento.
    /// </summary>
    public IReadOnlyList<SalesDocumentKind> KindValues { get; } = Enum.GetValues<SalesDocumentKind>();

    /// <summary>
    /// Documento selezionato nella lista.
    /// </summary>
    [ObservableProperty]
    private SalesDocument? selectedDocument;

    /// <summary>
    /// Indice del filtro per tipo documento (0=Tutti, 1=Preventivi, 2=Ordini).
    /// </summary>
    [ObservableProperty]
    private int filterIndex;

    /// <summary>
    /// Cliente selezionato per il documento corrente.
    /// </summary>
    [ObservableProperty]
    private Party? selectedCustomer;

    /// <summary>
    /// Listino selezionato per il documento corrente.
    /// </summary>
    [ObservableProperty]
    private PriceList? selectedPriceList;

    /// <summary>
    /// Data del documento corrente.
    /// </summary>
    [ObservableProperty]
    private DateTime? documentDate;

    /// <summary>
    /// Riferimento del documento corrente.
    /// </summary>
    [ObservableProperty]
    private string reference = string.Empty;

    /// <summary>
    /// Note del documento corrente.
    /// </summary>
    [ObservableProperty]
    private string notes = string.Empty;

    /// <summary>
    /// Sconto percentuale sul documento.
    /// </summary>
    [ObservableProperty]
    private decimal? discountPercent;

    /// <summary>
    /// Aliquota IVA sul documento.
    /// </summary>
    [ObservableProperty]
    private decimal? vatRate;

    /// <summary>
    /// Riga selezionata nella lista righe.
    /// </summary>
    [ObservableProperty]
    private SalesDocumentLine? selectedLine;

    /// <summary>
    /// Sconto percentuale da applicare alla riga selezionata.
    /// </summary>
    [ObservableProperty]
    private decimal? lineDiscount;

    /// <summary>
    /// Descrizione per la riga libera.
    /// </summary>
    [ObservableProperty]
    private string freeLineDescription = string.Empty;

    /// <summary>
    /// Quantità per la riga libera.
    /// </summary>
    [ObservableProperty]
    private int freeLineQuantity = 1;

    /// <summary>
    /// Prezzo unitario per la riga libera.
    /// </summary>
    [ObservableProperty]
    private decimal freeLinePrice;

    /// <summary>
    /// Costo unitario per la riga libera.
    /// </summary>
    [ObservableProperty]
    private decimal freeLineCost;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Avvertenze restituite dall'operazione corrente.
    /// </summary>
    [ObservableProperty]
    private string? warnings;

    /// <summary>
    /// Costruttore del ViewModel documenti di vendita.
    /// </summary>
    /// <param name="service">Servizio applicativo documenti di vendita.</param>
    /// <param name="parties">Servizio applicativo controparti.</param>
    /// <param name="priceLists">Servizio applicativo listini prezzi.</param>
    /// <param name="editor">Editor di posizioni per finestre configurate.</param>
    public SalesDocumentsViewModel(
        SalesDocumentService service,
        PartyService parties,
        PriceListService priceLists,
        PositionEditorViewModel editor,
        SalesDocumentPrintService printService,
        Func<PositionEditorViewModel> editorFactory)
    {
        this.editorFactory = editorFactory;
        Items.CollectionChanged += (_, _) => RebuildRows();
        this.service = service;
        this.printService = printService;
        this.parties = parties;
        this.priceLists = priceLists;
        Editor = editor;
    }

    /// <summary>
    /// Ricarica la lista dei documenti e i dati di supporto.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var ct = CancellationToken.None;
        var kind = FilterIndex switch
        {
            1 => SalesDocumentKind.Quote,
            2 => SalesDocumentKind.Order,
            _ => (SalesDocumentKind?)null,
        };

        var docs = await service.ListAsync(kind, ct);
        Items.Clear();
        foreach (var doc in docs)
        {
            Items.Add(doc);
        }

        var custs = await parties.SearchAsync(null, PartyRoleFilter.Customers, false, ct);
        CustomerList.Clear();
        foreach (var c in custs)
        {
            CustomerList.Add(c);
        }

        var pls = await priceLists.ListAsync(false, ct);
        PriceListList.Clear();
        foreach (var pl in pls)
        {
            PriceListList.Add(pl);
        }

        await Editor.LoadDataAsync(ct);
        RebuildRows();
    }

    partial void OnFilterIndexChanged(int value) => _ = LoadAsync();

    /// <summary>Vero se il documento selezionato è un preventivo (si può trasformare in ordine).</summary>
    public bool IsQuoteSelected => SelectedDocument?.Kind == SalesDocumentKind.Quote;

    /// <summary>Spiega perché il documento selezionato non si può modificare (null se è in bozza).</summary>
    public string? LockedHint => SelectedDocument switch
    {
        null => null,
        { Status: SalesDocumentStatus.Draft } => null,
        { Status: SalesDocumentStatus.Cancelled } => "Documento annullato: non si può modificare.",
        { Kind: SalesDocumentKind.Quote, Status: SalesDocumentStatus.Accepted } =>
            "Preventivo accettato: per modificarlo premi \"Riapri\". Se è già diventato un ordine, modifica l'ordine.",
        var d => $"Documento {SalesDocument.StatusLabel(d.Status)}: per modificarlo premi \"Riapri\"."
    };

    partial void OnSelectedDocumentChanged(SalesDocument? value)
    {
        OnPropertyChanged(nameof(IsQuoteSelected));
        OnPropertyChanged(nameof(LockedHint));
        RebuildLineRows();
        SyncSelectedRow();
        if (value is not null)
        {
            SelectedCustomer = CustomerList.FirstOrDefault(c => c.Id == value.CustomerId);
            SelectedPriceList = PriceListList.FirstOrDefault(p => p.Id == value.PriceListId);
            DocumentDate = value.Date.ToDateTime(new TimeOnly(0, 0));
            Reference = value.Reference ?? string.Empty;
            Notes = value.Notes ?? string.Empty;
            DiscountPercent = value.DiscountPercent;
            VatRate = value.VatRate;
            SelectedLine = null;
            LineDiscount = null;
            Warnings = null;
        }
    }

    partial void OnSelectedLineChanged(SalesDocumentLine? value)
    {
        if (!ReferenceEquals(SelectedLineRow?.Line, value))
            SelectedLineRow = LineRows.FirstOrDefault(r => ReferenceEquals(r.Line, value));
        if (value is not null)
        {
            LineDiscount = value.DiscountPercent;
        }
    }

    /// <summary>
    /// Crea un nuovo preventivo.
    /// </summary>
    [RelayCommand]
    private async Task NewQuoteAsync()
    {
        await CreateDocumentAsync(SalesDocumentKind.Quote);
    }

    /// <summary>
    /// Crea un nuovo ordine.
    /// </summary>
    [RelayCommand]
    private async Task NewOrderAsync()
    {
        await CreateDocumentAsync(SalesDocumentKind.Order);
    }

    /// <summary>
    /// Salva l'intestazione del documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task SaveHeaderAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        try
        {
            var date = DocumentDate.HasValue ? DateOnly.FromDateTime(DocumentDate.Value) : SelectedDocument.Date;
            await service.UpdateAsync(
                SelectedDocument.Id,
                date,
                SelectedCustomer?.Id ?? SelectedDocument.CustomerId,
                SelectedPriceList?.Id ?? SelectedDocument.PriceListId,
                string.IsNullOrWhiteSpace(Reference) ? null : Reference,
                string.IsNullOrWhiteSpace(Notes) ? null : Notes,
                DiscountPercent ?? 0m,
                VatRate ?? 22m,
                CancellationToken.None);

            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorMessage = "Il record è stato modificato da un'altra postazione. Ricarica e riprova.";
        }
    }

    /// <summary>
    /// Sposta la riga selezionata verso l'alto.
    /// </summary>
    [RelayCommand]
    private async Task MoveLineUpAsync()
    {
        if (SelectedDocument is null || SelectedLine is null)
        {
            return;
        }

        try
        {
            await service.MoveLineAsync(SelectedDocument.Id, SelectedLine.Id, -1, CancellationToken.None);
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Sposta la riga selezionata verso il basso.
    /// </summary>
    [RelayCommand]
    private async Task MoveLineDownAsync()
    {
        if (SelectedDocument is null || SelectedLine is null)
        {
            return;
        }

        try
        {
            await service.MoveLineAsync(SelectedDocument.Id, SelectedLine.Id, 1, CancellationToken.None);
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Elimina la riga selezionata.
    /// </summary>
    [RelayCommand]
    private async Task RemoveLineAsync()
    {
        if (SelectedDocument is null || SelectedLine is null)
        {
            return;
        }

        try
        {
            await service.RemoveLineAsync(SelectedDocument.Id, SelectedLine.Id, CancellationToken.None);
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Ricalcola i prezzi dell'intero documento.
    /// </summary>
    [RelayCommand]
    private async Task RecalculateAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        try
        {
            var msgs = await service.RecalculateAsync(SelectedDocument.Id, CancellationToken.None);
            Warnings = msgs.Count > 0 ? string.Join("\n", msgs) : null;
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Applica lo sconto alla riga selezionata.
    /// </summary>
    [RelayCommand]
    private async Task ApplyLineDiscountAsync()
    {
        if (SelectedDocument is null || SelectedLine is null)
        {
            return;
        }

        try
        {
            await service.UpdateLineAsync(
                SelectedDocument.Id,
                SelectedLine.Id,
                SelectedLine.Description,
                SelectedLine.Quantity,
                SelectedLine.Configuration,
                LineDiscount ?? 0m,
                CancellationToken.None);

            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Aggiunge una riga libera al documento.
    /// </summary>
    [RelayCommand]
    private async Task AddFreeLineAsync()
    {
        if (SelectedDocument is null)
        {
            ErrorMessage = "Prima crea un preventivo con \"Nuovo preventivo\" oppure selezionane uno nell'elenco a sinistra.";
            return;
        }

        try
        {
            await service.AddFreeLineAsync(
                SelectedDocument.Id,
                FreeLineDescription,
                FreeLineQuantity,
                FreeLinePrice,
                FreeLineCost,
                CancellationToken.None);

            FreeLineDescription = string.Empty;
            FreeLineQuantity = 1;
            FreeLinePrice = 0m;
            FreeLineCost = 0m;
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Aggiunge una finestra configurata al documento.
    /// </summary>
    [RelayCommand]
    private async Task AddConfiguredLineAsync()
    {
        if (SelectedDocument is null)
        {
            ErrorMessage = "Prima crea un preventivo con \"Nuovo preventivo\" oppure selezionane uno nell'elenco a sinistra.";
            return;
        }

        try
        {
            var config = Editor.Build();
            if (config is null)
            {
                ErrorMessage = "La finestra non è completa: " + (Editor.ErrorMessage ?? "controlla i dati della configurazione.");
                return;
            }

            var msgs = await service.AddConfiguredLineAsync(
                SelectedDocument.Id,
                Editor.Description,
                Editor.QuantityValue,
                config,
                CancellationToken.None);

            Warnings = msgs.Count > 0 ? string.Join("\n", msgs) : null;
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Emette il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task IssueAsync()
    {
        await ExecuteStatusAsync(id => service.IssueAsync(id, CancellationToken.None));
    }

    /// <summary>
    /// Accetta il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task AcceptAsync()
    {
        await ExecuteStatusAsync(id => service.AcceptAsync(id, CancellationToken.None));
    }

    /// <summary>
    /// Rifiuta il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task RejectAsync()
    {
        await ExecuteStatusAsync(id => service.RejectAsync(id, CancellationToken.None));
    }

    /// <summary>
    /// Riapre il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task ReopenAsync()
    {
        await ExecuteStatusAsync(id => service.ReopenAsync(id, CancellationToken.None));
    }

    /// <summary>
    /// Annulla il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task CancelDocumentAsync()
    {
        await ExecuteStatusAsync(id => service.CancelAsync(id, CancellationToken.None));
    }

    /// <summary>
    /// Crea un ordine dal preventivo selezionato.
    /// </summary>
    [RelayCommand]
    private async Task CreateOrderAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        try
        {
            var order = await service.CreateOrderFromQuoteAsync(SelectedDocument.Id, CancellationToken.None);
            await LoadAsync();
            SelectedDocument = Items.FirstOrDefault(i => i.Id == order.Id);
            ErrorMessage = null;
            Warnings = $"Creato l'ordine {order.DisplayNumber}: lo trovi anche in Produzione.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Elimina il documento selezionato.
    /// </summary>
    [RelayCommand]
    private async Task DeleteDocumentAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        try
        {
            await service.DeleteAsync(SelectedDocument.Id, CancellationToken.None);
            SelectedDocument = null;
            await LoadAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private async Task CreateDocumentAsync(SalesDocumentKind kind)
    {
        try
        {
            var customer = CustomerList.FirstOrDefault();
            var priceList = PriceListList.FirstOrDefault();
            if (customer is null || priceList is null)
            {
                ErrorMessage = "Nessun cliente o listino disponibile.";
                return;
            }

            var doc = await service.CreateAsync(
                kind,
                customer.Id,
                priceList.Id,
                DateOnly.FromDateTime(DateTime.Today),
                CancellationToken.None);

            await LoadAsync();
            SelectedDocument = Items.FirstOrDefault(i => i.Id == doc.Id);
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private async Task ExecuteStatusAsync(Func<int, Task> action)
    {
        if (SelectedDocument is null)
        {
            return;
        }

        try
        {
            await action(SelectedDocument.Id);
            await ReloadSelectedAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private async Task ReloadSelectedAsync()
    {
        if (SelectedDocument is null)
        {
            return;
        }

        var id = SelectedDocument.Id;
        var refreshed = await service.GetAsync(id, CancellationToken.None);
        if (refreshed is not null)
        {
            var index = Items.IndexOf(SelectedDocument);
            if (index >= 0)
            {
                Items[index] = refreshed;
            }

            // Il documento ricaricato può essere lo stesso oggetto già selezionato (con righe nuove):
            // lo deseleziono e riseleziono perché la pagina aggiorni righe e totali.
            SelectedDocument = null;
            SelectedDocument = refreshed;
        }
    }
}
