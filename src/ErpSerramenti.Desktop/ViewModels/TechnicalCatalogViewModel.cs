using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel contenitore per la pagina Catalogo tecnico.
/// </summary>
public partial class TechnicalCatalogViewModel : ViewModelBase, ILoadablePage
{
    public OpeningTypesViewModel OpeningTypes { get; }

    public OptionGroupsViewModel OptionGroups { get; }

    public KitsViewModel Kits { get; }

    public AccessoriesViewModel Accessories { get; }

    public HardwareRuleSetsViewModel RuleSets { get; }

    public TechnicalCatalogViewModel(OpeningTypesViewModel openingTypes, OptionGroupsViewModel optionGroups, KitsViewModel kits, AccessoriesViewModel accessories, HardwareRuleSetsViewModel ruleSets)
    {
        OpeningTypes = openingTypes;
        OptionGroups = optionGroups;
        Kits = kits;
        Accessories = accessories;
        RuleSets = ruleSets;
    }

    /// <summary>
    /// Comando per caricare tutti i sotto-ViewModel in sequenza.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await OpeningTypes.LoadCommand.ExecuteAsync(null);
        await OptionGroups.LoadCommand.ExecuteAsync(null);
        await Kits.LoadCommand.ExecuteAsync(null);
        await Accessories.LoadCommand.ExecuteAsync(null);
        await RuleSets.LoadCommand.ExecuteAsync(null);
    }
}
