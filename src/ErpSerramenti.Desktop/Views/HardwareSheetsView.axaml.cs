using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// View per la pagina Schede ferramenta.
/// </summary>
public partial class HardwareSheetsView : UserControl
{
    /// <summary>Inizializza una nuova istanza della view.</summary>
    public HardwareSheetsView()
    {
        InitializeComponent();
        ImportButton.Click += OnImportClick;
        TemplateButton.Click += OnTemplateClick;
    }

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not HardwareSheetsViewModel vm) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "File della scheda ferramenta",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("File CSV o di testo")
                {
                    Patterns = ["*.csv", "*.txt", "*.tsv"]
                },
                new FilePickerFileType("Tutti i file")
                {
                    Patterns = ["*"]
                }
            ]
        });

        if (files.Count == 0) return;

        var file = files[0];
        await using var stream = await file.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Latin1.GetString(bytes);
        }

        await vm.ImportFileAsync(text, file.Name);
    }

    private async void OnTemplateClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Salva il file di esempio",
            SuggestedFileName = "scheda-ferramenta-esempio.csv",
            DefaultExtension = "csv"
        });

        if (file is null) return;

        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(true));
        await writer.WriteAsync(HardwareSheetsViewModel.TemplateText);
    }
}
