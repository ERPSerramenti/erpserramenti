using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>Finestra a griglia per la compilazione della tabella prezzi (larghezze × altezze).</summary>
public partial class PriceTableEditorWindow : Window
{
    private bool _discardConfirmed;

    /// <summary>Inizializza la finestra, i pulsanti e gli handler di tastiera.</summary>
    public PriceTableEditorWindow()
    {
        InitializeComponent();

        PasteButton.Click += OnPasteClick;
        CopyButton.Click += OnCopyClick;
        RemoveColumnButton.Click += OnRemoveColumnClick;
        RemoveRowButton.Click += OnRemoveRowClick;
        ChangeColumnButton.Click += (_, _) => Vm?.ChangeWidthAt(SelectedPriceColumn() ?? -1);
        ChangeRowButton.Click += (_, _) => Vm?.ChangeHeight(PriceGrid.SelectedItem as PriceGridRowViewModel);
        CloseButton.Click += OnCloseClick;

        PriceGrid.AddHandler(KeyDownEvent, OnGridKeyDown, RoutingStrategies.Tunnel);

        DataContextChanged += OnDataContextChanged;
        Closing += OnClosing;
    }

    /// <summary>View model corrente, oppure <c>null</c> se il DataContext non è ancora impostato.</summary>
    private PriceTableEditorViewModel? Vm => DataContext as PriceTableEditorViewModel;

    /// <summary>Si iscrive a <see cref="PriceTableEditorViewModel.ColumnsChanged"/> e ricostruisce le colonne.</summary>
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (Vm is { } oldVm)
        {
            oldVm.ColumnsChanged -= OnColumnsChanged;
        }

        if (Vm is { } vm)
        {
            vm.ColumnsChanged += OnColumnsChanged;
        }

        RebuildColumns();
    }

    /// <summary>Handler dell'evento <see cref="PriceTableEditorViewModel.ColumnsChanged"/>.</summary>
    private void OnColumnsChanged(object? sender, EventArgs e) => RebuildColumns();

    /// <summary> Ricostruisce le colonne della <see cref="DataGrid"/> in base alle larghezze correnti. </summary>
    private void RebuildColumns()
    {
        PriceGrid.Columns.Clear();

        PriceGrid.Columns.Add(new DataGridTextColumn
        {
            Header = "H \\ L",
            Binding = new Binding(nameof(PriceGridRowViewModel.HeightMm)),
            IsReadOnly = true,
            Width = new DataGridLength(90),
            FontWeight = FontWeight.Bold,
        });

        if (Vm is not { } vm)
        {
            return;
        }

        for (int i = 0; i < vm.Widths.Count; i++)
        {
            int width = vm.Widths[i];
            PriceGrid.Columns.Add(new DataGridTextColumn
            {
                Header = width.ToString(),
                Binding = new Binding($"Cells[{i}].Text"),
                Width = new DataGridLength(95),
            });
        }
    }

    /// <summary>Gestisce i tasti sulla griglia: incolla, copia e cancellazione cella.</summary>
    private async void OnGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is TextBox)
        {
            return;
        }

        bool hasModifier = e.KeyModifiers.HasFlag(KeyModifiers.Meta)
                        || e.KeyModifiers.HasFlag(KeyModifiers.Control);

        if (hasModifier && e.Key == Key.V)
        {
            e.Handled = true;
            await PasteAsync();
            return;
        }

        if (hasModifier && e.Key == Key.C)
        {
            e.Handled = true;
            await CopyAsync();
            return;
        }

        if ((e.Key == Key.Delete || e.Key == Key.Back) && !hasModifier)
        {
            int? col = SelectedPriceColumn();
            if (col.HasValue
                && PriceGrid.SelectedItem is PriceGridRowViewModel row
                && col.Value < row.Cells.Count)
            {
                row.Cells[col.Value].Text = string.Empty;
                e.Handled = true;
            }
        }
    }

    /// <summary>Restituisce l'indice della colonna prezzo selezionata, oppure <c>null</c> se non valida.</summary>
    private int? SelectedPriceColumn()
    {
        if (PriceGrid.CurrentColumn is null)
        {
            return null;
        }

        int index = PriceGrid.CurrentColumn.DisplayIndex - 1;
        return index < 0 ? null : index;
    }

    /// <summary>Legge il testo dagli appunti e lo applica alla griglia a partire dalla cella selezionata.</summary>
    private async Task PasteAsync()
    {
        if (Vm is not { } vm)
        {
            return;
        }

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
        {
            return;
        }

        var text = await clipboard.TryGetTextAsync();
        if (string.IsNullOrEmpty(text))
        {
            vm.StatusMessage = "Gli appunti sono vuoti: copia prima le celle in Excel.";
            return;
        }

        int startRow = PriceGrid.SelectedIndex < 0 ? 0 : PriceGrid.SelectedIndex;
        int startColumn = SelectedPriceColumn() ?? 0;
        vm.ApplyPastedText(text, startRow, startColumn);
    }

    /// <summary>Copia l'intera tabella negli appunti come testo tab-delimitato.</summary>
    private async Task CopyAsync()
    {
        if (Vm is not { } vm)
        {
            return;
        }

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
        {
            return;
        }

        await clipboard.SetTextAsync(vm.ToClipboardText());
        vm.StatusMessage = "Tabella copiata: in Excel seleziona una cella e incolla.";
    }

    /// <summary>Handler del click su "Incolla da Excel".</summary>
    private async void OnPasteClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await PasteAsync();
        }
        catch (Exception ex)
        {
            if (Vm is { } vm)
            {
                vm.ErrorMessage = ex.Message;
            }
        }
    }

    /// <summary>Handler del click su "Copia per Excel".</summary>
    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await CopyAsync();
        }
        catch (Exception ex)
        {
            if (Vm is { } vm)
            {
                vm.ErrorMessage = ex.Message;
            }
        }
    }

    /// <summary>Handler del click su "Togli colonna selezionata".</summary>
    private void OnRemoveColumnClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm)
        {
            return;
        }

        int? col = SelectedPriceColumn();
        if (col.HasValue)
        {
            vm.RemoveWidthAt(col.Value);
        }
        else
        {
            vm.ErrorMessage = "Seleziona una cella nella colonna da togliere.";
        }
    }

    /// <summary>Handler del click su "Togli riga selezionata".</summary>
    private void OnRemoveRowClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm)
        {
            return;
        }

        if (PriceGrid.SelectedItem is PriceGridRowViewModel row)
        {
            vm.RemoveRow(row);
        }
        else
        {
            vm.ErrorMessage = "Seleziona una cella nella riga da togliere.";
        }
    }

    /// <summary>Handler del click su "Chiudi".</summary>
    private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();

    /// <summary>Conferma la chiusura quando ci sono modifiche non salvate.</summary>
    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (Vm?.IsDirty == true && !_discardConfirmed)
        {
            e.Cancel = true;
            _discardConfirmed = true;
            Vm.ErrorMessage = "Ci sono modifiche non salvate: premi Salva, oppure chiudi di nuovo per scartarle.";
        }
    }
}
