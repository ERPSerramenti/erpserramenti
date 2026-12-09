using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ErpSerramenti.Desktop.ViewModels;

namespace ErpSerramenti.Desktop.Views;

/// <summary>
/// Vista per la gestione dei listini di vendita.
/// </summary>
public partial class PriceListsView : UserControl
{
    /// <summary>
    /// Costruttore della vista listini prezzi.
    /// </summary>
    public PriceListsView()
    {
        InitializeComponent();
        OpenGridButton.Click += OnOpenGridClick;
        TableList.DoubleTapped += OnTableDoubleTapped;
    }

    private void OnOpenGridClick(object? sender, RoutedEventArgs e) => OpenGrid();

    private void OnTableDoubleTapped(object? sender, TappedEventArgs e) => OpenGrid();

    /// <summary>
    /// Apre la griglia dei prezzi della tabella selezionata e, alla chiusura, ricarica il listino.
    /// </summary>
    private async void OpenGrid()
    {
        if (DataContext is not PriceListsViewModel vm) return;
        var editor = vm.CreateTableEditor();
        if (editor is null) return;
        try
        {
            await editor.LoadAsync();
            var window = new PriceTableEditorWindow { DataContext = editor };
            if (TopLevel.GetTopLevel(this) is Window owner)
                await window.ShowDialog(owner);
            else
                window.Show();
            if (editor.Saved) await vm.ReloadAfterTableEditAsync();
        }
        catch (Exception ex)
        {
            vm.ErrorMessage = ex.Message;
        }
    }
}
