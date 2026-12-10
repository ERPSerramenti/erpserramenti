using Avalonia.Input;
using Avalonia.Controls;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Finestra per la modifica di una riga di preventivo.
/// </summary>
public partial class SalesLineEditorWindow : Window
{
    /// <summary>
    /// Inizializza la finestra, collega il pulsante di chiusura e gestisce il tasto Escape.
    /// </summary>
    public SalesLineEditorWindow()
    {
        InitializeComponent();
        CloseButton.Click += (_, _) => Close();
    }

    /// <summary>
    /// Gestisce la pressione dei tasti: Escape chiude la finestra.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    /// <summary>
    /// Si iscrive all'evento CloseRequested della view model per chiudere la finestra dopo il salvataggio.
    /// </summary>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is SalesLineEditorViewModel vm)
        {
            vm.CloseRequested += (_, _) => Close();
        }
    }
}
