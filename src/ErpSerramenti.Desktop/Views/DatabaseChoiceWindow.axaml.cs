using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>Finestra di scelta del database al primo avvio.</summary>
public partial class DatabaseChoiceWindow : Window
{
    /// <summary>Crea una nuova istanza della finestra.</summary>
    public DatabaseChoiceWindow()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is DatabaseChoiceViewModel vm)
        {
            vm.Completed += (_, _) => Close(true);
        }
    }
}
