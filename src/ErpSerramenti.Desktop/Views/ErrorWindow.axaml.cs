using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia;
using Avalonia.Markup.Xaml;

namespace ErpSerramenti.Desktop.Views;

public partial class ErrorWindow : Window
{
    /// <summary>
    /// Costruttore senza parametri richiesto dal designer.
    /// </summary>
    public ErrorWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Crea la finestra di errore con il messaggio e il percorso del log.
    /// </summary>
    /// <param name="message">Messaggio di errore da mostrare.</param>
    /// <param name="logPath">Percorso del file di log (vuoto se non disponibile).</param>
    public ErrorWindow(string message, string logPath) : this()
    {
        MessageText.Text = message;

        if (!string.IsNullOrEmpty(logPath))
        {
            LogPathText.Text = "Dettagli salvati in: " + logPath;
            LogPathText.IsVisible = true;
        }
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnCloseButtonClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}
