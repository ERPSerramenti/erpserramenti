using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel contenitore per la pagina Materiali e costi.
/// </summary>
public partial class MaterialsViewModel : ViewModelBase, ILoadablePage
{
    /// <summary>
    /// ViewModel per la gestione dei colori e finiture.
    /// </summary>
    public FinishesViewModel Finishes { get; }

    /// <summary>
    /// ViewModel per la gestione degli articoli.
    /// </summary>
    public ArticlesViewModel Articles { get; }

    /// <summary>
    /// ViewModel per la gestione dei vetri.
    /// </summary>
    public GlassesViewModel Glasses { get; }

    /// <summary>ViewModel dei prodotti commercializzati.</summary>
    public TradeProductsViewModel TradeProducts { get; }

    /// <summary>ViewModel di manodopera, spese generali e ricarico.</summary>
    public CostSettingsViewModel CostSettings { get; }

    /// <summary>
    /// Costruttore del ViewModel.
    /// </summary>
    /// <param name="finishes">ViewModel finiture.</param>
    /// <param name="articles">ViewModel articoli.</param>
    /// <param name="glasses">ViewModel vetri.</param>
    public MaterialsViewModel(FinishesViewModel finishes, ArticlesViewModel articles, GlassesViewModel glasses, TradeProductsViewModel tradeProducts, CostSettingsViewModel costSettings)
    {
        CostSettings = costSettings;
        TradeProducts = tradeProducts;
        Finishes = finishes;
        Articles = articles;
        Glasses = glasses;
    }

    /// <summary>
    /// Comando per caricare tutti i sotto-ViewModel in sequenza.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await Finishes.LoadCommand.ExecuteAsync(null);
        await Articles.LoadCommand.ExecuteAsync(null);
        await Glasses.LoadCommand.ExecuteAsync(null);
        await TradeProducts.LoadCommand.ExecuteAsync(null);
        await CostSettings.LoadCommand.ExecuteAsync(null);
    }
}
