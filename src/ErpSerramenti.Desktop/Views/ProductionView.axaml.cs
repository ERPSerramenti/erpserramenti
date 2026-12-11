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
        GlassPdfButton.Click += OnGlassPdfClickAsync;
        AccessoryPdfButton.Click += OnAccessoryPdfClickAsync;
        ArcPdfButton.Click += OnArcPdfClickAsync;
    }

    private async void OnCuttingPdfClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.ProductionViewModel vm)
            return;

        var result = await vm.RenderCuttingPdfAsync();
        await SavePdfAsync(result, "Salva PDF taglio profili");
    }

    private async void OnGlassPdfClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.ProductionViewModel vm)
            return;

        var result = await vm.RenderGlassPdfAsync();
        await SavePdfAsync(result, "Salva PDF distinta vetri");
    }

    private async void OnAccessoryPdfClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.ProductionViewModel vm)
            return;

        var result = await vm.RenderAccessoryPdfAsync();
        await SavePdfAsync(result, "Salva PDF distinta accessori");
    }

    private async void OnArcPdfClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ViewModels.ProductionViewModel vm)
            return;

        var result = await vm.RenderArcPdfAsync();
        await SavePdfAsync(result, "Salva PDF archi");
    }

    private async Task SavePdfAsync((string FileName, byte[] Content)? result, string title)
    {
        if (result is null)
            return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null)
            return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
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
