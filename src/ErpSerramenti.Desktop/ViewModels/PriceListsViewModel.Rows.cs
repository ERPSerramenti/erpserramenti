using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

public partial class PriceListsViewModel
{
    /// <summary>Righe della griglia delle liste prezzi.</summary>
    public ObservableCollection<PriceTableRow> TableRows { get; } = [];

    [ObservableProperty]
    private PriceTableRow? selectedTableRow;

    partial void OnSelectedTableRowChanged(PriceTableRow? value)
    {
        var table = value?.Table;
        FillTableAssignment(table);
        if (SelectedTable != table)
        {
            SelectedTable = table;
        }
    }

    /// <summary>
    /// Ricostruisce le righe della griglia a partire da <see cref="PriceListsViewModel.TableItems"/>.
    /// </summary>
    private void RebuildTableRows()
    {
        TableRows.Clear();

        foreach (var t in TableItems)
        {
            var tipologia = OpeningTypeItems.FirstOrDefault(ot => ot.Id == t.OpeningTypeId);
            var tipologiaLabel = tipologia is not null
                ? $"{tipologia.Code} – {tipologia.Name}"
                : $"Tipologia {t.OpeningTypeId}";

            var sistemaLabel = t.SystemId is null
                ? "Tutti i sistemi"
                : SystemItems.FirstOrDefault(s => s.Id == t.SystemId)?.Name
                  ?? $"Sistema {t.SystemId}";

            var title = $"{tipologiaLabel} · {sistemaLabel}";

            var details = EnumDisplayConverter.Label(t.Mode)
                + (t.Mode == PriceTableMode.Grid
                    ? $" · {t.Cells.Count} celle"
                    : $" · {t.PricePerSquareMeter:N2} €/m², minimo {t.MinimumSquareMeters:N2} m²");

            TableRows.Add(new PriceTableRow(t, title, details));
        }

        SelectedTableRow = TableRows.FirstOrDefault(r => r.Table == SelectedTable);
    }

    /// <summary>
    /// Seleziona la riga corrispondente alla lista prezzi indicata.
    /// </summary>
    private void SelectTable(PriceTable? table)
    {
        SelectedTableRow = TableRows.FirstOrDefault(r => r.Table == table);
    }

    /// <summary>
    /// Prepara la finestra a griglia per la tabella selezionata (solo tabelle a passi).
    /// </summary>
    public PriceTableEditorViewModel? CreateTableEditor()
    {
        if (SelectedItem is null || SelectedTableRow is null || SelectedTableRow.Table.Mode != PriceTableMode.Grid)
            return null;
        return new PriceTableEditorViewModel(service, SelectedItem.Id, SelectedTableRow.Table.Id,
            $"{SelectedItem.Name}: {SelectedTableRow.Title}");
    }

    /// <summary>
    /// Ricarica il listino dopo la chiusura della griglia, per aggiornare il numero di celle.
    /// </summary>
    public Task ReloadAfterTableEditAsync() => ReloadSelectedAsync();
}

/// <summary>
/// Riga della griglia delle liste prezzi.
/// </summary>
public sealed class PriceTableRow
{
    /// <summary>Lista prezzi associata alla riga.</summary>
    public PriceTable Table { get; }

    /// <summary>Testo principale della riga (tipologia e sistema).</summary>
    public string Title { get; }

    /// <summary>Testo secondario della riga (modalità e dettagli prezzo).</summary>
    public string Details { get; }

    /// <summary>
    /// Crea una nuova riga della griglia liste prezzi.
    /// </summary>
    /// <param name="table">Lista prezzi associata.</param>
    /// <param name="title">Testo principale.</param>
    /// <param name="details">Testo secondario.</param>
    public PriceTableRow(PriceTable table, string title, string details)
    {
        Table = table;
        Title = title;
        Details = details;
    }
}
