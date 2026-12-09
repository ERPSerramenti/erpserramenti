using System.Globalization;
using ErpSerramenti.Application.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

public sealed partial class PriceTableEditorViewModel
{
    /// <summary>
    /// Incolla un blocco di prezzi (senza intestazioni) a partire dalla cella indicata,
    /// allargando la griglia se il blocco esce dalla tabella.
    /// </summary>
    private void ApplyBlock(IReadOnlyList<IReadOnlyList<string>> block, int startRow, int startColumn)
    {
        if (block.Count == 0)
        {
            return;
        }

        startRow = Math.Max(startRow, 0);
        startColumn = Math.Max(startColumn, 0);

        int maxColsInBlock = 0;
        foreach (var row in block)
        {
            if (row.Count > maxColsInBlock)
            {
                maxColsInBlock = row.Count;
            }
        }

        int colsNeeded = startColumn + maxColsInBlock;
        int rowsNeeded = startRow + block.Count;

        int addedColumns = 0;
        int addedRows = 0;

        // ── Aggiungi colonne se necessario ──
        if (colsNeeded > Widths.Count)
        {
            int passo = (Widths.Count >= 2 && Widths[^1] - Widths[^2] > 0)
                ? Widths[^1] - Widths[^2]
                : 100;

            int nextWidth = Widths.Count > 0 ? Widths[^1] + passo : 500;

            int colsToAdd = colsNeeded - Widths.Count;
            for (int i = 0; i < colsToAdd; i++)
            {
                Widths.Add(nextWidth);
                nextWidth += passo;
            }

            addedColumns = colsToAdd;

            // Aggiungi celle vuote a ogni riga esistente
            foreach (var row in Rows)
            {
                for (int c = 0; c < addedColumns; c++)
                {
                    var cell = new PriceGridCellViewModel();
                    row.Cells.Add(cell);
                    HookCell(cell);
                }
            }

            if (addedColumns > 0)
            {
                ColumnsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        // ── Aggiungi righe se necessario ──
        if (rowsNeeded > Rows.Count)
        {
            int heightStep = (Rows.Count >= 2 && Rows[^1].HeightMm - Rows[^2].HeightMm > 0)
                ? Rows[^1].HeightMm - Rows[^2].HeightMm
                : 100;
            int nextHeight = Rows.Count > 0 ? Rows[^1].HeightMm + heightStep : 500;

            int rowsToAdd = rowsNeeded - Rows.Count;
            for (int i = 0; i < rowsToAdd; i++)
            {
                var newRow = new PriceGridRowViewModel(nextHeight, Widths.Count);
                foreach (var cell in newRow.Cells)
                {
                    HookCell(cell);
                }

                Rows.Add(newRow);
                addedRows++;
                nextHeight += heightStep;
            }
        }

        // ── Scrivi i valori ──
        int written = 0;
        int discarded = 0;

        for (int r = 0; r < block.Count; r++)
        {
            var blockRow = block[r];
            var gridRow = Rows[startRow + r];

            for (int c = 0; c < blockRow.Count; c++)
            {
                int col = startColumn + c;
                if (col >= gridRow.Cells.Count)
                {
                    discarded++;
                    continue;
                }

                if (PriceGridText.TryParsePrice(blockRow[c], CultureInfo.CurrentCulture, out decimal? price))
                {
                    gridRow.Cells[col].Text = price?.ToString("0.00", CultureInfo.CurrentCulture) ?? "";
                    written++;
                }
                else
                {
                    discarded++;
                }
            }
        }

        if (written > 0 || addedRows > 0 || addedColumns > 0)
        {
            IsDirty = true;
        }

        string status = $"Incollati {written} valori.";
        if (addedColumns > 0 || addedRows > 0)
        {
            status += $" Aggiunte {addedColumns} colonne e {addedRows} righe con misure provvisorie (in fondo alla tabella): correggi le misure prima di salvare, oppure incolla la tabella intera con le intestazioni.";
        }
        if (discarded > 0)
        {
            status += $" {discarded} valori non sono prezzi e sono stati saltati.";
        }

        StatusMessage = status;
    }
}
