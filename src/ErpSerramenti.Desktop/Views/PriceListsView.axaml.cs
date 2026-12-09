using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei listini di vendita.
/// </summary>
public partial class PriceListsView : UserControl
{
    /// <summary>
    /// Costruttore della vista listini prezzi.
    /// </summary>
    public PriceListsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
