using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Desktop.Models;
using ErpSerramenti.Desktop.Services;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel dei documenti di vendita: gestisce la scelta della visualizzazione degli importi.
/// </summary>
public partial class SalesDocumentsViewModel
{
    /// <summary>
    /// Opzioni di visualizzazione degli importi (indice = valore dell'enum).
    /// </summary>
    public IReadOnlyList<string> AmountsViewOptions { get; } = ["Vendita", "Costi", "Vendita e costi"];

    private AmountsView amountsView = AmountsView.Both;

    /// <summary>
    /// Indice dell'opzione di visualizzazione importi selezionata (0 = Vendita, 1 = Costi, 2 = Vendita e costi).
    /// </summary>
    public int AmountsViewIndex
    {
        get => (int)amountsView;
        set
        {
            if (value is < 0 or > 2 || value == (int)amountsView)
            {
                return;
            }

            amountsView = (AmountsView)value;
            amountsViewStore.Save(currentUser.User?.Username, amountsView);
            OnPropertyChanged(nameof(AmountsViewIndex));
            OnPropertyChanged(nameof(ShowSale));
            OnPropertyChanged(nameof(ShowCost));
            OnPropertyChanged(nameof(ShowMargin));
            OnPropertyChanged(nameof(ShowOnlyCost));
        }
    }

    /// <summary>
    /// Indica se mostrare i prezzi di vendita.
    /// </summary>
    public bool ShowSale => amountsView is AmountsView.Sale or AmountsView.Both;

    /// <summary>
    /// Indica se mostrare i costi.
    /// </summary>
    public bool ShowCost => amountsView is AmountsView.Cost or AmountsView.Both;

    /// <summary>
    /// Indica se mostrare il margine (solo quando si visualizzano sia vendita sia costi).
    /// </summary>
    public bool ShowMargin => amountsView == AmountsView.Both;

    /// <summary>
    /// Indica se la vista è impostata su sola modalità costi.
    /// </summary>
    public bool ShowOnlyCost => amountsView == AmountsView.Cost;

    /// <summary>
    /// Carica la preferenza di visualizzazione importi dall'archivio senza salvare.
    /// </summary>
    private void LoadAmountsView()
    {
        amountsView = amountsViewStore.Load(currentUser.User?.Username);
        OnPropertyChanged(nameof(AmountsViewIndex));
        OnPropertyChanged(nameof(ShowSale));
        OnPropertyChanged(nameof(ShowCost));
        OnPropertyChanged(nameof(ShowMargin));
        OnPropertyChanged(nameof(ShowOnlyCost));
    }
}
