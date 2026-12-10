using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.ViewModels;

public partial class PriceListsViewModel
{
    [ObservableProperty]
    private OpeningType? tableOpeningType;

    [ObservableProperty]
    private ProfileSystem? tableSystem;

    private void FillTableAssignment(PriceTable? table)
    {
        if (table is null)
        {
            TableOpeningType = null;
            TableSystem = null;
            return;
        }

        TableOpeningType = OpeningTypeItems.FirstOrDefault(o => o.Id == table.OpeningTypeId);
        TableSystem = table.SystemId is int id
            ? SystemItems.FirstOrDefault(s => s.Id == id)
            : null;
    }

    [RelayCommand]
    private void ClearTableSystem() => TableSystem = null;

    [RelayCommand]
    private async Task ReassignTableAsync()
    {
        if (SelectedItem is null || SelectedTableRow is null)
            return;

        if (TableOpeningType is null)
        {
            ErrorMessage = "Scegli la tipologia della tabella.";
            return;
        }

        try
        {
            var tableId = SelectedTableRow.Table.Id;
            var otId = TableOpeningType.Id;
            var sysId = TableSystem?.Id;

            await service.EditAsync(SelectedItem.Id,
                l => l.ReassignTable(tableId, otId, sysId),
                CancellationToken.None);

            await ReloadSelectedAsync();
            SelectTable(TableItems.FirstOrDefault(t => t.Id == tableId));
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
