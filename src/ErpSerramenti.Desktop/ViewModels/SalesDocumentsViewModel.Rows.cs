using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Riga tabellare per un documento di vendita.
/// </summary>
public sealed class SalesDocumentRow(SalesDocument document, string customer)
{
    /// <summary>Documento sorgente.</summary>
    public SalesDocument Document { get; } = document;

    /// <summary>Numero visualizzato del documento.</summary>
    public string Number { get; } = document.DisplayNumber;

    /// <summary>Etichetta del tipo documento (Preventivo/Ordine).</summary>
    public string KindLabel { get; } = document.Kind == SalesDocumentKind.Quote ? "Preventivo" : "Ordine";

    /// <summary>Data formattata in italiano.</summary>
    public string Date { get; } = document.Date.ToString("dd/MM/yyyy");

    /// <summary>Nome del cliente.</summary>
    public string Customer { get; } = customer;

    /// <summary>Riferimento del documento.</summary>
    public string Reference { get; } = document.Reference ?? "";

    /// <summary>Etichetta dello stato del documento.</summary>
    public string StatusLabel { get; } = EnumDisplayConverter.Label(document.Status);

    /// <summary>Numero di righe del documento.</summary>
    public int LinesCount { get; } = document.Lines.Count;

    /// <summary>Imponibile del documento.</summary>
    public decimal Taxable { get; } = document.Taxable;

    /// <summary>Totale del documento.</summary>
    public decimal Total { get; } = document.Total;

    /// <summary>Margine formattato come percentuale, oppure stringa vuota.</summary>
    public string MarginText { get; } = document.MarginPercent is null ? "" : $"{document.MarginPercent:N1}%";

    /// <summary>Costo totale del documento.</summary>
    public decimal TotalCost { get; } = document.TotalCost;
}

/// <summary>
/// Riga tabellare per una riga di documento di vendita.
/// </summary>
public sealed class SalesLineRow(SalesDocumentLine line)
{
    /// <summary>Riga di documento sorgente.</summary>
    public SalesDocumentLine Line { get; } = line;

    /// <summary>Progressivo della riga.</summary>
    public int Sequence { get; } = line.Sequence;

    /// <summary>Descrizione della riga.</summary>
    public string Description { get; } = line.Description;

    /// <summary>Tipo riga: Finestra o Riga libera.</summary>
    public string Kind { get; } = line.Configuration is not null ? "Finestra" : "Riga libera";

    /// <summary>Dimensioni formattate (Larghezza × Altezza), vuote se non configurata.</summary>
    public string Size { get; } = line.Configuration is null ? "" : $"{line.Configuration.WidthMm} × {line.Configuration.HeightMm}";

    /// <summary>Quantità.</summary>
    public int Quantity { get; } = line.Quantity;

    /// <summary>Prezzo unitario lordo.</summary>
    public decimal UnitPrice { get; } = line.UnitPrice;

    /// <summary>Percentuale di sconto.</summary>
    public decimal DiscountPercent { get; } = line.DiscountPercent;

    /// <summary>Prezzo unitario netto.</summary>
    public decimal NetUnitPrice { get; } = line.NetUnitPrice;

    /// <summary>Totale riga.</summary>
    public decimal LineTotal { get; } = line.LineTotal;

    /// <summary>Margine di riga.</summary>
    public decimal LineMargin { get; } = line.LineMargin;

    /// <summary>Costo unitario.</summary>
    public decimal UnitCost { get; } = line.UnitCost;

    /// <summary>Costo della riga.</summary>
    public decimal LineCost { get; } = line.LineCost;

    /// <summary>Margine della riga in percentuale sul totale riga, con una cifra decimale e il simbolo %.</summary>
    public string MarginPercentText { get; } = line.LineTotal == 0
        ? ""
        : $"{Math.Round(line.LineMargin / line.LineTotal * 100m, 1, MidpointRounding.AwayFromZero):N1}%";
}

public partial class SalesDocumentsViewModel
{
    /// <summary>Righe tabellari dei documenti filtrati.</summary>
    public ObservableCollection<SalesDocumentRow> Rows { get; } = [];

    /// <summary>Riga selezionata nella tabella documenti.</summary>
    [ObservableProperty]
    private SalesDocumentRow? selectedRow;

    /// <summary>Testo di ricerca per filtrare i documenti.</summary>
    [ObservableProperty]
    private string searchText = "";

    /// <summary>Righe tabellari delle righe di documento.</summary>
    public ObservableCollection<SalesLineRow> LineRows { get; } = [];

    /// <summary>Riga selezionata nella tabella righe di documento.</summary>
    [ObservableProperty]
    private SalesLineRow? selectedLineRow;

    /// <summary>Indica se è presente un documento selezionato.</summary>
    public bool HasSelectedDocument => SelectedDocument is not null;

    /// <summary>
    /// Ricostruisce le righe della tabella documenti applicando il filtro di ricerca.
    /// </summary>
    private void RebuildRows()
    {
        Rows.Clear();

        foreach (var d in Items)
        {
            var customerName = CustomerList.FirstOrDefault(c => c.Id == d.CustomerId)?.Name ?? "";

            if (!string.IsNullOrEmpty(SearchText))
            {
                var match = d.DisplayNumber.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                         || customerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                         || (d.Reference?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false);

                if (!match)
                    continue;
            }

            Rows.Add(new SalesDocumentRow(d, customerName));
        }

        SyncSelectedRow();
    }

    /// <summary>
    /// Sincronizza la riga selezionata con il documento selezionato.
    /// </summary>
    private void SyncSelectedRow()
    {
        var row = SelectedDocument is null
            ? null
            : Rows.FirstOrDefault(r => r.Document.Id == SelectedDocument.Id);

        if (!ReferenceEquals(row, SelectedRow))
            SelectedRow = row;
    }

    /// <summary>
    /// Reagisce alla modifica del testo di ricerca ricostruendo le righe.
    /// </summary>
    partial void OnSearchTextChanged(string value) => RebuildRows();

    /// <summary>
    /// Reagisce alla selezione di una riga tabellare aggiornando il documento selezionato.
    /// </summary>
    partial void OnSelectedRowChanged(SalesDocumentRow? value)
    {
        if (value is not null && !ReferenceEquals(value.Document, SelectedDocument))
            SelectedDocument = value.Document;
    }

    /// <summary>
    /// Ricostruisce le righe della tabella dettagli del documento selezionato.
    /// </summary>
    private void RebuildLineRows()
    {
        var selectedId = SelectedLine?.Id;

        LineRows.Clear();

        if (SelectedDocument is not null)
        {
            foreach (var line in SelectedDocument.Lines)
                LineRows.Add(new SalesLineRow(line));
        }

        SelectedLineRow = LineRows.FirstOrDefault(r => r.Line.Id == selectedId);
        OnPropertyChanged(nameof(HasSelectedDocument));
    }

    /// <summary>
    /// Reagisce alla selezione di una riga di documento aggiornando la riga selezionata.
    /// </summary>
    partial void OnSelectedLineRowChanged(SalesLineRow? value)
    {
        if (!ReferenceEquals(value?.Line, SelectedLine))
            SelectedLine = value?.Line;
    }

    /// <summary>
    /// Crea un editor per la riga di documento selezionata.
    /// </summary>
    /// <returns>Il viewmodel dell'editor, oppure null se non c'è una selezione valida.</returns>
    public SalesLineEditorViewModel? CreateLineEditor()
    {
        if (SelectedDocument is null || SelectedLineRow is null)
            return null;

        var editor = new SalesLineEditorViewModel(service, SelectedDocument.Id, SelectedLineRow.Line, editorFactory());
        editor.ConfigureCosts(costAnalysisService, SelectedDocument.Date, ShowCost, ShowMargin);
        editor.ConfigureProducts(tradeProductService, tradeProductImageService, SelectedDocument.PriceListId);
        return editor;
    }

    /// <summary>
    /// Ricarica il documento selezionato dopo la modifica di una riga.
    /// </summary>
    public Task ReloadAfterLineEditAsync() => ReloadSelectedAsync();

    /// <summary>
    /// Crea un editor per una nuova riga nel documento selezionato.
    /// </summary>
    /// <param name="configured">True se la riga è configurata (finestra), false se riga libera.</param>
    /// <param name="presetDescription">Descrizione predefinita per righe libere.</param>
    /// <returns>Un'istanza di <see cref="SalesLineEditorViewModel"/> oppure null se nessun documento è selezionato.</returns>
    public SalesLineEditorViewModel? CreateNewLineEditor(bool configured, string? presetDescription = null)
    {
        if (SelectedDocument is null)
        {
            ErrorMessage = "Prima crea un preventivo con \"Nuovo preventivo\" oppure selezionane uno nell'elenco.";
            return null;
        }

        var editor = new SalesLineEditorViewModel(service, SelectedDocument.Id, configured, editorFactory(), presetDescription);
        editor.ConfigureCosts(costAnalysisService, SelectedDocument.Date, ShowCost, ShowMargin);
        editor.ConfigureProducts(tradeProductService, tradeProductImageService, SelectedDocument.PriceListId);
        return editor;
    }
}
