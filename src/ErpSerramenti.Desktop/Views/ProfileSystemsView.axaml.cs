using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei sistemi di profilati.
/// </summary>
public partial class ProfileSystemsView : UserControl
{
    /// <summary>Crea una nuova istanza di <see cref="ProfileSystemsView"/>.</summary>
    public ProfileSystemsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
