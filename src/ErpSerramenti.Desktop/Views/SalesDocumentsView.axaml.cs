using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// View per la gestione dei preventivi e ordini.
/// </summary>
public partial class SalesDocumentsView : UserControl
{
    /// <summary>
    /// Istanzia una nuova istanza della view.
    /// </summary>
    public SalesDocumentsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
