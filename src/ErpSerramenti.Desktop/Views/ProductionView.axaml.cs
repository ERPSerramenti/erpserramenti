using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace ErpSerramenti.Desktop.Views;

/// <summary>View della pagina Produzione.</summary>
public partial class ProductionView : UserControl
{
    /// <summary>Costruttore.</summary>
    public ProductionView()
    {
        InitializeComponent();
        CuttingPdfButton.Click += OnCuttingPdfClickAsync;
    }

    private async void OnCuttingPdfClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.ProductionViewModel vm)
            return;

        var result = await vm.RenderCuttingPdfAsync();
        if (result is null)
            return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Salva PDF taglio profili",
            SuggestedFileName = result.Value.FileName,
            DefaultExtension = "pdf",
            FileTypeChoices =
            [
                new FilePickerFileType("PDF") { Patterns = ["*.pdf"] }
            ]
        });

        if (file is null)
            return;

        await using var stream = await file.OpenWriteAsync();
        await stream.WriteAsync(result.Value.Content);
    }
}
