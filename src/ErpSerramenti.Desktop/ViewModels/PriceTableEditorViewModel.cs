using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// View model di una cella della griglia prezzi.
/// </summary>
public sealed partial class PriceGridCellViewModel : ObservableObject
{
    /// <summary>Testo della cella (prezzo formattato).</summary>
    [ObservableProperty]
    private string text = "";
}

/// <summary>
/// View model di una riga della griglia prezzi (un'altezza con le sue celle).
/// </summary>
public sealed partial class PriceGridRowViewModel : ObservableObject
{
    /// <summary>Altezza in millimetri della riga.</summary>
    public int HeightMm { get; }

    /// <summary>Celle della riga, una per ogni larghezza.</summary>
    public ObservableCollection<PriceGridCellViewModel> Cells { get; }

    /// <summary>Crea una riga con <paramref name="columns"/> celle vuote.</summary>
    public PriceGridRowViewModel(int heightMm, int columns)
    {
        HeightMm = heightMm;
        Cells = new ObservableCollection<PriceGridCellViewModel>();
        for (int i = 0; i < columns; i++)
        {
            Cells.Add(new PriceGridCellViewModel());
        }
    }
}

/// <summary>
/// View model per l'editor a foglio di calcolo della tabella prezzi.
/// </summary>
public sealed partial class PriceTableEditorViewModel : ViewModelBase
{
    private readonly PriceListService _service;
    private readonly int _priceListId;
    private readonly int _tableId;
    private bool _loading;

    /// <summary>Titolo della finestra.</summary>
    public string Title { get; }

    /// <summary>Larghezze in millimetri (colonne).</summary>
    public ObservableCollection<int> Widths { get; } = [];

    /// <summary>Righe della griglia (altezze).</summary>
    public ObservableCollection<PriceGridRowViewModel> Rows { get; } = [];

    /// <summary>Da sollevare ogni volta che cambiano le larghezze.</summary>
    public event EventHandler? ColumnsChanged;

    /// <summary>Messaggio di errore.</summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>Messaggio di stato.</summary>
    [ObservableProperty]
    private string? statusMessage;

    /// <summary>Nuova larghezza da aggiungere.</summary>
    [ObservableProperty]
    private decimal? newWidthMm;

    /// <summary>Nuova altezza da aggiungere.</summary>
    [ObservableProperty]
    private decimal? newHeightMm;

    /// <summary>True se ci sono modifiche non salvate.</summary>
    [ObservableProperty]
    private bool isDirty;

    /// <summary>True dopo almeno un salvataggio riuscito.</summary>
    public bool Saved { get; private set; }

    /// <summary>Crea il view model.</summary>
    public PriceTableEditorViewModel(PriceListService service, int priceListId, int tableId, string title)
    {
        _service = service;
        _priceListId = priceListId;
        _tableId = tableId;
        Title = title;
    }

    /// <summary>Carica i dati della tabella prezzi.</summary>
    public async Task LoadAsync()
    {
        _loading = true;
        try
        {
            var list = await _service.GetAsync(_priceListId, CancellationToken.None);
            if (list is null)
            {
                ErrorMessage = "Listino non trovato.";
                return;
            }

            var table = list.Tables.FirstOrDefault(t => t.Id == _tableId);
            if (table is null)
            {
                ErrorMessage = "Tabella non trovata.";
                return;
            }

            Widths.Clear();
            foreach (var w in table.WidthSteps())
            {
                Widths.Add(w);
            }

            Rows.Clear();
            var widths = table.WidthSteps();
            foreach (var h in table.HeightSteps())
            {
                var row = new PriceGridRowViewModel(h, widths.Count);
                for (int c = 0; c < widths.Count; c++)
                {
                    var cell = table.Cells.FirstOrDefault(pc => pc.WidthMm == widths[c] && pc.HeightMm == h);
                    if (cell is not null)
                    {
                        row.Cells[c].Text = cell.Price.ToString("0.00", CultureInfo.CurrentCulture);
                    }
                    row.Cells[c].PropertyChanged += (_, _) => { if (!_loading) IsDirty = true; };
                }
                Rows.Add(row);
            }

            ColumnsChanged?.Invoke(this, EventArgs.Empty);
            IsDirty = false;
        }
        finally
        {
            _loading = false;
        }
    }

    private void LoadData(PriceGridData data)
    {
        _loading = true;
        try
        {
            Widths.Clear();
            foreach (var w in data.Widths)
            {
                Widths.Add(w);
            }

            Rows.Clear();
            for (int r = 0; r < data.Heights.Count; r++)
            {
                var row = new PriceGridRowViewModel(data.Heights[r], data.Widths.Count);
                for (int c = 0; c < data.Widths.Count; c++)
                {
                    var price = data.Prices[r, c];
                    if (price.HasValue)
                    {
                        row.Cells[c].Text = price.Value.ToString("0.00", CultureInfo.CurrentCulture);
                    }
                    row.Cells[c].PropertyChanged += (_, _) => { if (!_loading) IsDirty = true; };
                }
                Rows.Add(row);
            }

            ColumnsChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>Aggiunge una nuova larghezza (colonna).</summary>
    [RelayCommand]
    private void AddWidth()
    {
        ErrorMessage = null;
        if (NewWidthMm is null or <= 0)
        {
            ErrorMessage = "Inserisci una larghezza in mm.";
            return;
        }

        int w = (int)NewWidthMm.Value;
        if (Widths.Contains(w))
        {
            ErrorMessage = $"Larghezza {w} già presente.";
            return;
        }

        int insertIndex = 0;
        while (insertIndex < Widths.Count && Widths[insertIndex] < w)
        {
            insertIndex++;
        }

        Widths.Insert(insertIndex, w);

        foreach (var row in Rows)
        {
            var cell = new PriceGridCellViewModel();
            cell.PropertyChanged += (_, _) => { if (!_loading) IsDirty = true; };
            row.Cells.Insert(insertIndex, cell);
        }

        NewWidthMm = null;
        IsDirty = true;
        ColumnsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Aggiunge una nuova altezza (riga).</summary>
    [RelayCommand]
    private void AddHeight()
    {
        ErrorMessage = null;
        if (NewHeightMm is null or <= 0)
        {
            ErrorMessage = "Inserisci un'altezza in mm.";
            return;
        }

        int h = (int)NewHeightMm.Value;
        if (Rows.Any(r => r.HeightMm == h))
        {
            ErrorMessage = $"Altezza {h} già presente.";
            return;
        }

        int insertIndex = 0;
        while (insertIndex < Rows.Count && Rows[insertIndex].HeightMm < h)
        {
            insertIndex++;
        }

        var newRow = new PriceGridRowViewModel(h, Widths.Count);
        for (int c = 0; c < newRow.Cells.Count; c++)
        {
            newRow.Cells[c].PropertyChanged += (_, _) => { if (!_loading) IsDirty = true; };
        }

        Rows.Insert(insertIndex, newRow);
        NewHeightMm = null;
        IsDirty = true;
    }

    /// <summary>Rimuove la larghezza all'indice specificato.</summary>
    public void RemoveWidthAt(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= Widths.Count)
        {
            return;
        }

        Widths.RemoveAt(columnIndex);
        foreach (var row in Rows)
        {
            if (columnIndex < row.Cells.Count)
            {
                row.Cells.RemoveAt(columnIndex);
            }
        }

        IsDirty = true;
        ColumnsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Rimuove la riga specificata.</summary>
    public void RemoveRow(PriceGridRowViewModel row)
    {
        Rows.Remove(row);
        IsDirty = true;
    }

    /// <summary>Applica il testo incollato (tabella completa o celle sparse).</summary>
    public void ApplyPastedText(string text, int startRow, int startColumn)
    {
        ErrorMessage = null;

        if (PriceGridText.LooksLikeFullTable(text))
        {
            try
            {
                var data = PriceGridText.ParseFullTable(text, CultureInfo.CurrentCulture);
                LoadData(data);
                IsDirty = true;
                StatusMessage = $"Incollata una tabella con {data.Widths.Count} larghezze e {data.Heights.Count} altezze. Premi Salva per registrarla.";
            }
            catch (FormatException ex)
            {
                ErrorMessage = ex.Message;
            }
            return;
        }

        var grid = PriceGridText.SplitCells(text);
        int written = 0;
        int ignored = 0;

        for (int r = 0; r < grid.Count; r++)
        {
            int targetRow = startRow + r;
            for (int c = 0; c < grid[r].Count; c++)
            {
                int targetCol = startColumn + c;
                if (targetRow < 0 || targetRow >= Rows.Count || targetCol < 0 || targetCol >= Widths.Count)
                {
                    ignored++;
                    continue;
                }

                if (PriceGridText.TryParsePrice(grid[r][c], CultureInfo.CurrentCulture, out decimal? price))
                {
                    Rows[targetRow].Cells[targetCol].Text = price.HasValue
                        ? price.Value.ToString("0.00", CultureInfo.CurrentCulture)
                        : "";
                    written++;
                }
                else
                {
                    ignored++;
                }
            }
        }

        if (written > 0)
        {
            IsDirty = true;
        }

        StatusMessage = $"Incollati {written} valori.";
        if (ignored > 0)
        {
            StatusMessage += $" {ignored} valori fuori dalla tabella sono stati ignorati: aggiungi prima le larghezze e le altezze, oppure incolla la tabella intera con le intestazioni.";
        }
    }

    /// <summary>Converte la griglia in testo per gli appunti.</summary>
    public string ToClipboardText()
    {
        var widths = Widths.ToList();
        var heights = Rows.Select(r => r.HeightMm).ToList();
        var prices = new decimal?[Rows.Count, Widths.Count];

        for (int r = 0; r < Rows.Count; r++)
        {
            for (int c = 0; c < Widths.Count; c++)
            {
                if (PriceGridText.TryParsePrice(Rows[r].Cells[c].Text, CultureInfo.CurrentCulture, out decimal? price))
                {
                    prices[r, c] = price;
                }
            }
        }

        var data = new PriceGridData(widths, heights, prices);
        return PriceGridText.Format(data, CultureInfo.CurrentCulture);
    }

    /// <summary>Salva i prezzi sulla tabella.</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;

        var cells = new List<(int WidthMm, int HeightMm, decimal Price)>();

        for (int r = 0; r < Rows.Count; r++)
        {
            for (int c = 0; c < Widths.Count; c++)
            {
                string cellText = Rows[r].Cells[c].Text;
                if (string.IsNullOrWhiteSpace(cellText))
                {
                    continue;
                }

                if (!PriceGridText.TryParsePrice(cellText, CultureInfo.CurrentCulture, out decimal? price) || !price.HasValue)
                {
                    ErrorMessage = $"Prezzo non valido per {Widths[c]} × {Rows[r].HeightMm}: '{cellText}'.";
                    return;
                }

                cells.Add((Widths[c], Rows[r].HeightMm, price.Value));
            }
        }

        try
        {
            await _service.EditAsync(_priceListId, list =>
            {
                list.Tables.First(t => t.Id == _tableId).ReplaceCells(cells);
            }, CancellationToken.None);

            IsDirty = false;
            Saved = true;
            StatusMessage = $"Salvato: {cells.Count} prezzi.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
