using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei prodotti commercializzati.
/// </summary>
public partial class TradeProductsView : UserControl
{
    /// <summary>
    /// Costruttore della vista prodotti commercializzati.
    /// </summary>
    public TradeProductsView()
    {
        InitializeComponent();
        AddImagesButton.Click += OnAddImagesClick;
        DragDrop.AddDragOverHandler(ImageDropZone, OnDragOver);
        DragDrop.AddDropHandler(ImageDropZone, OnDrop);
    }

    private async void OnAddImagesClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Immagini del prodotto",
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType("Immagini")
                {
                    Patterns = ["*.jpg", "*.jpeg", "*.png", "*.webp"]
                }
            ]
        });

        await SendAsync(files);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.TryGetFiles() is { Length: > 0 }
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        var items = e.DataTransfer.TryGetFiles();
        if (items is null) return;
        await SendAsync(items.OfType<IStorageFile>().ToList());
    }

    private async Task SendAsync(IReadOnlyList<IStorageFile> files)
    {
        if (DataContext is not TradeProductsViewModel vm || files.Count == 0) return;

        var list = new List<(string Name, byte[] Content)>();
        foreach (var file in files)
        {
            await using var stream = await file.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            list.Add((file.Name, ms.ToArray()));
        }

        await vm.AddImagesAsync(list);
    }
}
