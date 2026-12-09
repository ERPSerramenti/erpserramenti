using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei set di regole di ferramenta.
/// </summary>
public partial class HardwareRuleSetsView : UserControl
{
    /// <summary>
    /// Costruttore della vista.
    /// </summary>
    public HardwareRuleSetsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
