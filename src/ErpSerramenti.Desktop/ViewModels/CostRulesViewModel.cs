using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per lo storico dei costi di acquisto.
/// </summary>
public partial class CostRulesViewModel : ViewModelBase
{
    private readonly CostRuleService service;
    private readonly CostItemKind kind;
    private readonly int itemId;

    /// <summary>
    /// Collezione delle regole di costo visualizzate.
    /// </summary>
    public ObservableCollection<CostRule> Items { get; } = [];

    /// <summary>
    /// Unità di misura selezionata per il nuovo costo.
    /// </summary>
    [ObservableProperty]
    private CostUnit unit;

    /// <summary>
    /// Importo del nuovo costo.
    /// </summary>
    [ObservableProperty]
    private decimal? amount;

    /// <summary>
    /// Quantità minima (solo per vetri).
    /// </summary>
    [ObservableProperty]
    private decimal? minimumQuantity;

    /// <summary>
    /// Data di inizio validità del nuovo costo.
    /// </summary>
    [ObservableProperty]
    private DateTimeOffset? validFrom = DateTimeOffset.Now;

    /// <summary>
    /// Messaggio di errore da mostrare.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Unità di misura disponibili in base al tipo di elemento.
    /// </summary>
    public IReadOnlyList<CostUnit> Units { get; }

    /// <summary>
    /// Indica se il tipo di elemento è un vetro.
    /// </summary>
    public bool IsGlass => kind == CostItemKind.Glass;

    /// <summary>
    /// Costruttore del ViewModel.
    /// </summary>
    /// <param name="service">Servizio regole di costo.</param>
    /// <param name="kind">Tipo di elemento.</param>
    /// <param name="itemId">Identificativo dell'elemento.</param>
    public CostRulesViewModel(CostRuleService service, CostItemKind kind, int itemId)
    {
        this.service = service;
        this.kind = kind;
        this.itemId = itemId;

        Units = kind switch
        {
            CostItemKind.Profile => [CostUnit.PerMeter, CostUnit.PerKilogram],
            CostItemKind.Glass => [CostUnit.PerSquareMeter],
            _ => Enum.GetValues<CostUnit>(),
        };

        unit = Units[0];
    }

    /// <summary>
    /// Carica le regole di costo dal servizio.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken ct)
    {
        var rules = await service.ListForAsync(kind, itemId, ct);
        Items.Clear();
        foreach (var rule in rules)
        {
            Items.Add(rule);
        }
    }

    /// <summary>
    /// Aggiunge una nuova regola di costo.
    /// </summary>
    [RelayCommand]
    private async Task AddAsync(CancellationToken ct)
    {
        ErrorMessage = null;
        try
        {
            var date = DateOnly.FromDateTime((ValidFrom ?? DateTimeOffset.Now).Date);

            switch (kind)
            {
                case CostItemKind.Profile:
                    await service.AddProfileCostAsync(itemId, Unit, Amount ?? 0, date, null, ct);
                    break;
                case CostItemKind.Article:
                    await service.AddArticleCostAsync(itemId, Unit, Amount ?? 0, date, null, ct);
                    break;
                case CostItemKind.Glass:
                    await service.AddGlassCostAsync(itemId, Amount ?? 0, MinimumQuantity ?? 0, date, null, ct);
                    break;
            }

            await LoadAsync(ct);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>
    /// Elimina una regola di costo.
    /// </summary>
    /// <param name="rule">La regola da eliminare.</param>
    [RelayCommand]
    private async Task DeleteAsync(CostRule? rule, CancellationToken ct)
    {
        if (rule is null)
        {
            return;
        }

        await service.DeleteAsync(rule.Id, ct);
        await LoadAsync(ct);
    }
}
