using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel contenitore per la pagina Catalogo tecnico.
/// </summary>
public partial class TechnicalCatalogViewModel : ViewModelBase, ILoadablePage
{
    public OpeningsViewModel Openings { get; }

    public OpeningTypesViewModel OpeningTypes { get; }

    public OptionGroupsViewModel OptionGroups { get; }

    
    public AccessoriesViewModel Accessories { get; }

    public HardwareSheetsViewModel RuleSets { get; }

    public TechnicalCatalogViewModel(OpeningsViewModel openings, OpeningTypesViewModel openingTypes, OptionGroupsViewModel optionGroups, AccessoriesViewModel accessories, HardwareSheetsViewModel ruleSets)
    {
        Openings = openings;
        OpeningTypes = openingTypes;
        OptionGroups = optionGroups;
        Accessories = accessories;
        RuleSets = ruleSets;
    }

    /// <summary>
    /// Comando per caricare tutti i sotto-ViewModel in sequenza.
    /// </summary>
    /// <summary>Scheda aperta: tornando su Tipologie si ricaricano le aperture appena create.</summary>
    [ObservableProperty]
    private int selectedTabIndex;

    partial void OnSelectedTabIndexChanged(int value)
    {
        if (value == 1)
            _ = OpeningTypes.RefreshOpeningsAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await Openings.LoadCommand.ExecuteAsync(null);
        await OpeningTypes.LoadCommand.ExecuteAsync(null);
        await OptionGroups.LoadCommand.ExecuteAsync(null);
        await Accessories.LoadCommand.ExecuteAsync(null);
        await RuleSets.LoadCommand.ExecuteAsync(null);
    }
}
