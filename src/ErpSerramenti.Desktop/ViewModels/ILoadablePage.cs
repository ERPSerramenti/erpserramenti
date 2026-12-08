using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Pagina di modulo che carica i dati quando viene aperta.
/// </summary>
public interface ILoadablePage
{
    /// <summary>
    /// Comando asincrono per il caricamento dei dati della pagina.
    /// </summary>
    IAsyncRelayCommand LoadCommand { get; }
}
