using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la lista dei profili di un sistema.
/// </summary>
public partial class ProfileListView : UserControl
{
    /// <summary>Crea una nuova istanza di <see cref="ProfileListView"/>.</summary>
    public ProfileListView()
    {
        InitializeComponent();
        AttachButton.Click += OnAttachButtonClickAsync;
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void OnAttachButtonClickAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ProfileListViewModel vm) return;

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Sezione del profilo",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Disegni CAD")
                {
                    Patterns = ["*.dxf", "*.dwg"]
                }
            ]
        });

        if (files.Count == 0) return;

        var file = files[0];
        await using var stream = await file.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();

        await vm.AttachSectionAsync(file.Name, bytes);
    }
}
