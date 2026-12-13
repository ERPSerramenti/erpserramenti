using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei preventivi e ordini.
/// </summary>
public partial class SalesDocumentsView : UserControl
{
    /// <summary>Crea una nuova istanza di <see cref="SalesDocumentsView"/>.</summary>
    public SalesDocumentsView()
    {
        InitializeComponent();
        PrintButton.Click += OnPrintButtonClickAsync;
        PrintCostsButton.Click += OnPrintCostsButtonClickAsync;
        OpenLineButton.Click += (_, _) => OpenLine();
        LinesGrid.DoubleTapped += (_, _) => OpenLine();
        AddPositionButton.Click += (_, _) => AddLine(configured: true, preset: null);
        FreeLineItem.Click += (_, _) => AddLine(false, null);
        ProductItem.Click += (_, _) => AddLine(false, null);
        InstallItem.Click += (_, _) => AddLine(false, "Posa in opera");
        DisposalItem.Click += (_, _) => AddLine(false, "Smaltimento vecchi serramenti");
        TransportItem.Click += (_, _) => AddLine(false, "Trasporto");
        SurveyItem.Click += (_, _) => AddLine(false, "Rilievo misure");
        DataContextChanged += OnDataContextChangedForAmounts;
    }

    /// <summary>
    /// Apre la riga selezionata nella finestra con il disegno e, se salvata, ricarica il documento.
    /// </summary>
    private async void OpenLine()
    {
        if (DataContext is not SalesDocumentsViewModel vm) return;
        var editor = vm.CreateLineEditor();
        if (editor is null)
        {
            vm.ErrorMessage = "Seleziona una riga da aprire.";
            return;
        }

        try
        {
            await ShowEditorAsync(editor);
            if (editor.Saved) await vm.ReloadAfterLineEditAsync();
        }
        catch (Exception ex)
        {
            vm.ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Aggiunge una nuova riga al documento selezionato.
    /// </summary>
    private async void AddLine(bool configured, string? preset)
    {
        if (DataContext is not SalesDocumentsViewModel vm) return;
        var editor = vm.CreateNewLineEditor(configured, preset);
        if (editor is null) return;

        try
        {
            await ShowEditorAsync(editor);
            if (editor.Saved)
            {
                await vm.ReloadAfterLineEditAsync();
                vm.Warnings = editor.LastWarnings.Count > 0 ? string.Join("\n", editor.LastWarnings) : null;
                vm.ErrorMessage = null;
            }
        }
        catch (Exception ex)
        {
            vm.ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Carica e mostra la finestra dell'editor di riga.
    /// </summary>
    private async Task ShowEditorAsync(SalesLineEditorViewModel editor)
    {
        await editor.LoadAsync();
        var window = new SalesLineEditorWindow { DataContext = editor };
        if (TopLevel.GetTopLevel(this) is Window owner)
            await window.ShowDialog(owner);
        else
            window.Show();
    }

    private async void OnPrintButtonClickAsync(object? sender, RoutedEventArgs e)
    {
        await SaveAsync(includeCosts: false);
    }

    private async void OnPrintCostsButtonClickAsync(object? sender, RoutedEventArgs e)
    {
        await SaveAsync(includeCosts: true);
    }

    private async Task SaveAsync(bool includeCosts)
    {
        if (DataContext is not SalesDocumentsViewModel vm) return;

        var result = await vm.RenderPdfAsync(includeCosts);
        if (result is null) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Salva PDF",
            SuggestedFileName = result.Value.FileName,
            DefaultExtension = "pdf",
            FileTypeChoices =
            [
                new FilePickerFileType("PDF")
                {
                    Patterns = ["*.pdf"]
                }
            ]
        });

        if (file is null) return;

        await using var stream = await file.OpenWriteAsync();
        await stream.WriteAsync(result.Value.Content);
    }

    private SalesDocumentsViewModel? observedViewModel;

    /// <summary>
    /// Gestisce il cambio di DataContext: si aggancia al PropertyChanged
    /// del ViewModel corrente e applica la visibilità delle colonne.
    /// </summary>
    private void OnDataContextChangedForAmounts(object? sender, EventArgs e)
    {
        if (observedViewModel is not null)
            observedViewModel.PropertyChanged -= OnViewModelPropertyChangedForAmounts;

        observedViewModel = DataContext as SalesDocumentsViewModel;

        if (observedViewModel is not null)
        {
            observedViewModel.PropertyChanged += OnViewModelPropertyChangedForAmounts;
            ApplyAmountsView();
        }
    }

    /// <summary>
    /// Reagisce al PropertyChanged del ViewModel: se la proprietà riguarda
    /// ShowSale, ShowCost o ShowMargin (o è null/vuota) applica la visibilità.
    /// </summary>
    private void OnViewModelPropertyChangedForAmounts(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SalesDocumentsViewModel.ShowSale)
            or nameof(SalesDocumentsViewModel.ShowCost)
            or nameof(SalesDocumentsViewModel.ShowMargin)
            or null or "")
        {
            ApplyAmountsView();
        }
    }

    /// <summary>
    /// Imposta la visibilità delle colonne in base a ShowSale, ShowCost e ShowMargin del ViewModel.
    /// </summary>
    private void ApplyAmountsView()
    {
        if (observedViewModel is null)
            return;

        // Le colonne DataGrid non generano campi da x:Name: si riconoscono dall'intestazione.
        string[] saleHeaders = ["Imponibile", "Totale", "Prezzo", "Sconto %"];
        string[] costHeaders = ["Costo", "Costo unit.", "Costo riga"];
        string[] marginHeaders = ["Margine", "Margine %"];

        foreach (var col in DocumentsGrid.Columns.Concat(LinesGrid.Columns))
        {
            var header = col.Header as string;
            if (header == "Netto")
                col.IsVisible = observedViewModel.ShowSale && !observedViewModel.ShowMargin; // con i costi c'è poco spazio: basta il totale
            else if (saleHeaders.Contains(header))
                col.IsVisible = observedViewModel.ShowSale;
            else if (costHeaders.Contains(header))
                col.IsVisible = observedViewModel.ShowCost;
            else if (marginHeaders.Contains(header))
                col.IsVisible = observedViewModel.ShowMargin;
        }
    }
}
