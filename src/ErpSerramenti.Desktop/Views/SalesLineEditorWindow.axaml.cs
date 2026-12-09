using Avalonia.Input;
using Avalonia.Controls;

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
}
