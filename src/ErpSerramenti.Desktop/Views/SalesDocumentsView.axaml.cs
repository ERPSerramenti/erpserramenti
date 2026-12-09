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
            await editor.LoadAsync();
            var window = new SalesLineEditorWindow { DataContext = editor };
            if (TopLevel.GetTopLevel(this) is Window owner)
                await window.ShowDialog(owner);
            else
                window.Show();
            if (editor.Saved) await vm.ReloadAfterLineEditAsync();
        }
        catch (Exception ex)
        {
            vm.ErrorMessage = ex.Message;
        }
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
}
